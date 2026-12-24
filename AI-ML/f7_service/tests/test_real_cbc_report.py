"""Regression: a real scanned CBC (two tables, multipliers in the ranges, bracketed names)."""
from datetime import date

from app.config import Settings
from app.ingestion.pdf_reader import PdfText
from app.ingestion.text import ExtractedText
from app.pipeline import extract_document
from app.schemas import ReportType
from tests.fakes import FakeLLMClient
from tests.pdf_utils import make_pdf

RAW = """Request Date | 31-Jul-2025 10:13 PM
HEMATOLOGY REPORT
Blood Picture: | Reference Range :
Hgb | : | 10.5 | g/dL | Low | Normal : 12.0 - 16.5 g/dL
RBCs (Red Blood Cells) | : | 3.4 | L | Normal : 3.85 - 5.1 x 100³ Cells/uL
Hct (Hematocrit) | : | 27.5 | % | L | Normal : 34.8 - 45 %
MCV | : | 80.9 | Normal : 78.5 - 96.4 µm³
MCH | : | 30.9 | Normal : 26.4 - 33.2 pg
MCHC | : | 38.2 | % | H | Normal : 31.8 - 35.9 %
Plt (Platelet) | : | 180 | Normal : 150 - 450 x 10³/mm³
WBCs (TLC) (Leukocytes) | : | 5.5 | Normal : 4.0 - 11.0 x 10³ Cells/mm³
Test | Relative count % | Absolute count K/µL
Neutrophil | : 38 | L 55 - 70 % | 2.09 | 2.0 - 7.5 K/µL
Segmented | : 36 | L 39 - 70 % | 1.98 |
Band | : 2 | 1 - 5 % | 0.11 |
Lymphocytes | : 55 | H 25 - 40 % | 3.02 | 1.5 - 4.0 K/µL
Monocytes | : 5 | 2 - 8 % | 0.28 |
Eosinophils | : 2 | 1 - 4 % | 0.11 |
Basophils | : 0 | 0 - 1 % | 0 |"""


def row(name, value, unit, ref):
    return {"name_original": name, "value_raw": value, "unit_original": unit, "ref_range_text": ref}


CBC = [
    row("Hgb", "10.5", "g/dL", "12.0 - 16.5 g/dL"),
    row("RBCs (Red Blood Cells)", "3.4", "x 100³ Cells/uL", "3.85 - 5.1 x 100³ Cells/uL"),
    row("Hct (Hematocrit)", "27.5", "%", "34.8 - 45 %"),
    row("MCV", "80.9", "µm³", "78.5 - 96.4 µm³"), row("MCH", "30.9", "pg", "26.4 - 33.2 pg"),
    row("MCHC", "38.2", "%", "31.8 - 35.9 %"),
    row("Plt (Platelet)", "180", "x 10³/mm³", "150 - 450 x 10³/mm³"),
    row("WBCs (TLC) (Leukocytes)", "5.5", "x 10³ Cells/mm³", "4.0 - 11.0 x 10³ Cells/mm³"),
]
DIFF = [
    row("Neutrophil", "38", "%", "55 - 70 %"), row("Neutrophil", "2.09", "K/µL", "2.0 - 7.5 K/µL"),
    row("Segmented", "36", "%", "39 - 70 %"), row("Segmented", "1.98", None, None),
    row("Band", "2", "%", "1 - 5 %"), row("Band", "0.11", None, None),
    row("Lymphocytes", "55", "%", "25 - 40 %"), row("Lymphocytes", "3.02", "K/µL", "1.5 - 4.0 K/µL"),
    row("Monocytes", "5", "%", "2 - 8 %"), row("Monocytes", "0.28", None, None),
    row("Eosinophils", "2", "%", "1 - 4 %"), row("Eosinophils", "0.11", None, None),
    row("Basophils", "0", "%", "0 - 1 %"), row("Basophils", "0", None, None),
]


class Extractor:
    def extract(self, **kwargs):
        return ExtractedText(RAW, "ocr")


class NoOcr:
    def extract_pages(self, *a, **k):
        raise AssertionError


def _run(rows):
    llm = FakeLLMClient({"report_date": "31-Jul-2025", "observations": rows})
    return extract_document(
        data=make_pdf("x"), request_id="r", report_type_hint=ReportType.laboratory,
        exam_name_hint="صورة دم كاملة (CBC)", body_part_hint=None, settings=Settings(_env_file=None),
        llm=llm, ocr=NoOcr(), parsed_pdf=PdfText(1, "", "ocr", [0], [""]), text_extractor=Extractor())


def test_every_row_is_grounded_and_flags_match_the_printed_L_H_marks():
    result = _run(CBC + DIFF)
    assert result.status.value == "success"
    # the only warnings: the 5 absolute counts that have no printed range
    assert sorted(result.warnings) == sorted(
        f"ref_range_missing:{n}" for n in ("Segmented", "Band", "Monocytes", "Eosinophils", "Basophils"))
    assert result.report.report_date == date(2025, 7, 31)
    assert all(o.grounded for o in result.observations) and len(result.observations) == 22
    flags = {(o.name_original, o.unit_original): o.flag.value for o in result.observations}
    assert flags[("Hgb", "g/dL")] == "low"
    assert flags[("RBCs (Red Blood Cells)", "x 100³ Cells/uL")] == "low"      # printed "L"
    assert flags[("Hct (Hematocrit)", "%")] == "low"
    assert flags[("MCHC", "%")] == "high"                                      # printed "H"
    assert flags[("MCV", "µm³")] == "normal"
    assert flags[("Plt (Platelet)", "x 10³/mm³")] == "normal"
    assert flags[("WBCs (TLC) (Leukocytes)", "x 10³ Cells/mm³")] == "normal"
    assert flags[("Neutrophil", "%")] == "low" and flags[("Neutrophil", "K/µL")] == "normal"
    assert flags[("Lymphocytes", "%")] == "high"
    assert flags[("Segmented", None)] == "undetermined"                        # no range printed


def test_test_ids_handle_brackets_and_relative_vs_absolute_counts():
    ids = {(o.name_original, o.unit_original): o.test_id for o in _run(CBC + DIFF).observations}
    assert ids[("Hgb", "g/dL")] == "hemoglobin"
    assert ids[("RBCs (Red Blood Cells)", "x 100³ Cells/uL")] == "rbc"
    assert ids[("Hct (Hematocrit)", "%")] == "hematocrit"
    assert ids[("Plt (Platelet)", "x 10³/mm³")] == "platelets"
    assert ids[("WBCs (TLC) (Leukocytes)", "x 10³ Cells/mm³")] == "wbc"
    assert ids[("Neutrophil", "%")] == "neutrophils_pct"
    assert ids[("Neutrophil", "K/µL")] == "neutrophils_abs"
    assert ids[("Segmented", None)] is None                 # unit unknown AND not in the dictionary


def test_dropping_the_second_table_is_noticed():
    result = _run(CBC)              # what the model did before: only the first 8 rows
    assert result.status.value == "success"
    assert "rows_possibly_missing" in result.warnings
