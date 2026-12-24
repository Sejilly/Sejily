from datetime import date

import pytest

from app.config import Settings
from app.dates import find_dates, parse_date
from app.ingestion.pdf_reader import PdfText
from app.normalization.dictionary import Dictionary, load_dictionary
from app.pipeline import extract_document
from app.schemas import ReportType
from tests.fakes import FakeLLMClient
from tests.pdf_utils import make_pdf


# ---------- dates ----------
@pytest.mark.parametrize("text", [
    "2026-09-20", "2026/09/20", "2026.09.20", "20/09/2026", "20-09-2026", "20.09.2026",
    "20 Sep 2026", "20-Sep-2026", "Sep 20, 2026", "September 20 2026", "20th September 2026",
    "٢٠٢٦/٠٩/٢٠", "٢٠/٠٩/٢٠٢٦", "٢٠ سبتمبر ٢٠٢٦", "Date: 20/09/2026 14:30",
])
def test_many_printed_formats_parse_to_the_same_date(text):
    assert parse_date(text) == date(2026, 9, 20)


def test_day_first_unless_clearly_month_first():
    assert parse_date("03/04/2026") == date(2026, 4, 3)       # day first (Egypt)
    assert parse_date("09/20/2026") == date(2026, 9, 20)      # 20 cannot be a month
    assert parse_date("31/02/2026") is None and parse_date("20/09/26") is None
    assert parse_date("") is None and parse_date(None) is None


def test_find_dates_returns_every_date_in_a_report():
    text = "Collected 19/09/2026  Reported: 20-Sep-2026"
    assert find_dates(text) == [date(2026, 9, 19), date(2026, 9, 20)]


# ---------- dictionary ----------
@pytest.fixture(scope="module")
def dictionary():
    return load_dictionary("d-0.1")


def test_shipped_dictionary_has_the_backend_lists(dictionary):
    labs = [c for c, e in dictionary.exams.items() if e["kind"] == "laboratory"]
    rads = [c for c, e in dictionary.exams.items() if e["kind"] == "radiology"]
    assert len(labs) >= 46 and len(rads) == 10
    for entry in dictionary.exams.values():
        for test_id in entry["tests"]:
            assert test_id in dictionary.tests, f"unknown test_id {test_id}"


@pytest.mark.parametrize("hint, code", [
    ("صورة دم كاملة (CBC)", "cbc"), ("cbc", "cbc"), ("CBC", "cbc"), ("صورة دم كاملة", "cbc"),
    ("السكر التراكمي (HbA1c)", "hba1c"), ("Lipid Profile", "lipid_profile"),
    ("زمن وحالة السيولة (PT / INR)", "pt_inr"), ("INR", "pt_inr"),
])
def test_exam_hints_resolve_from_label_code_or_either_language(dictionary, hint, code):
    assert dictionary.find_exam(hint, "laboratory") == code


def test_radiology_hints_only_resolve_to_radiology_exams(dictionary):
    assert dictionary.find_exam("رنين مغناطيسي (MRI)", "radiology") == "mri"
    assert dictionary.find_exam("أشعة عادية / سينية (X-Ray)", "radiology") == "x_ray"
    assert dictionary.find_exam("MRI", "laboratory") is None
    assert dictionary.find_exam("something unknown", "laboratory") is None


def test_exam_is_recognised_in_text_by_its_tests_even_without_its_name(dictionary):
    cbc = dictionary.find_exam("CBC", "laboratory")
    assert dictionary.exam_in_text(cbc, "Hemoglobin 10.2 g/dL\nWBC 7.1")
    assert not dictionary.exam_in_text(cbc, "TSH 2.1 mIU/L")
    assert dictionary.exam_in_text(dictionary.find_exam("MRI", "radiology"), "MRI BRAIN WITHOUT CONTRAST")


def test_test_ids_match_exactly_and_never_guess(dictionary):
    assert dictionary.match_test("Hemoglobin") == "hemoglobin"
    assert dictionary.match_test(" HGB ") == "hemoglobin"
    assert dictionary.match_test("الهيموجلوبين") == "hemoglobin"
    assert dictionary.match_test("HDL Cholesterol") == "hdl"
    assert dictionary.match_test("Some Rare Test") is None
    assert dictionary.match_test("Hemoglobin A1c") == "hba1c"     # not confused with hemoglobin


def test_standardization_uses_only_what_the_file_defines():
    d = Dictionary(tests={"hemoglobin": {"names": ["hb"], "std_unit": "g/dL", "conversions": {"g/L": 0.1}},
                          "x": {"names": ["x"]}})
    assert d.standardize("hemoglobin", 10.2, "g/dL") == (10.2, "g/dL")
    assert d.standardize("hemoglobin", 102, "g/L") == (10.2, "g/dL")
    assert d.standardize("hemoglobin", 5, "mmol/L") == (None, None)     # unknown unit
    assert d.standardize("x", 5, "u") == (None, None)                   # no std_unit defined
    assert d.standardize(None, 5, "u") == (None, None)


# ---------- pipeline integration ----------
class NoOcr:
    def extract_pages(self, *a, **k):
        raise AssertionError("no OCR expected")


def _run(text, hint, exam, llm, dictionary=None):
    return extract_document(
        data=make_pdf("x"), request_id="r", report_type_hint=hint, exam_name_hint=exam,
        body_part_hint=None, settings=Settings(_env_file=None), llm=llm, ocr=NoOcr(),
        parsed_pdf=PdfText(1, text, "text_layer", [], [text]), dictionary=dictionary)


CBC_TEXT = "Hemoglobin | 10.2 | g/dL | 12 - 16\nWBC | 7.1 | 10^3/uL | 4.0 - 11.0\nXYZ-Rare | 250 | 10^3/uL | 150 - 450"
CBC_ROWS = {"observations": [
    {"name_original": "Hemoglobin", "value_raw": "10.2", "unit_original": "g/dL", "ref_range_text": "12 - 16"},
    {"name_original": "WBC", "value_raw": "7.1", "unit_original": "10^3/uL", "ref_range_text": "4.0 - 11.0"},
    {"name_original": "XYZ-Rare", "value_raw": "250", "unit_original": "10^3/uL", "ref_range_text": "150 - 450"}]}


def test_pipeline_fills_test_id_and_leaves_unknown_null():
    result = _run(CBC_TEXT, ReportType.laboratory, "CBC", FakeLLMClient(CBC_ROWS))
    ids = {o.name_original: o.test_id for o in result.observations}
    assert ids == {"Hemoglobin": "hemoglobin", "WBC": "wbc", "XYZ-Rare": None}
    assert all(o.value_std is None and o.unit_std is None for o in result.observations)


def test_exam_hint_warning_only_when_exam_is_known_and_absent_from_report():
    llm = lambda: FakeLLMClient(CBC_ROWS)
    # CBC named by its abbreviation while the report only lists its tests: NO false warning
    assert "exam_name_hint_mismatch" not in _run(CBC_TEXT, ReportType.laboratory, "CBC", llm()).warnings
    # a thyroid exam against a CBC report: warning
    assert "exam_name_hint_mismatch" in _run(CBC_TEXT, ReportType.laboratory, "TSH", llm()).warnings
    # a hint we do not know cannot be verified: no warning either
    assert "exam_name_hint_mismatch" not in _run(CBC_TEXT, ReportType.laboratory, "Custom panel", llm()).warnings


def test_report_date_in_any_printed_format_is_grounded():
    text = CBC_TEXT + "\nReport date: 20-Sep-2026"
    rows = {**CBC_ROWS, "report_date": "20-Sep-2026"}
    result = _run(text, ReportType.laboratory, None, FakeLLMClient(rows))
    assert result.report.report_date == date(2026, 9, 20)
    assert "report_date_not_grounded" not in result.warnings


def test_shipped_env_example_loads_without_errors():
    settings = Settings(_env_file=".env.example")
    assert settings.low_confidence_threshold_ocr is None
    assert settings.threshold_for("ocr") == settings.low_confidence_threshold
    assert settings.dictionary_version == load_dictionary().version
