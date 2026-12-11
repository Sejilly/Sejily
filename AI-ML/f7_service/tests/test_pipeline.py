import pytest

from app.config import Settings
from app.extraction.schemas import LabLLMOutput, RadiologyLLMOutput
from app.ingestion.pdf_reader import PdfText
from app.ingestion.text import ExtractedText
from app.pipeline import PipelineFailure, _detect_language, extract_document
from app.schemas import ErrorCode, ReportType
from tests.fakes import FakeLLMClient
from tests.pdf_utils import make_pdf


class NoOcr:
    def extract_pages(self, pdf_bytes, page_indexes):
        raise AssertionError("unexpected OCR call")


def test_radiology_without_digits_is_usable_and_explainable():
    class RadiologyFake:
        def complete(self, *, system, user, schema):
            assert schema is RadiologyLLMOutput
            return schema(findings="Lungs are clear", impression="No acute finding",
                          modality="X-ray", body_part="Chest")

    text = "Findings: Lungs are clear\nImpression: No acute finding"
    parsed = PdfText(1, text, "text_layer", [], [text])
    result = extract_document(data=make_pdf(text), request_id="opaque", report_type_hint=ReportType.radiology,
                             exam_name_hint=None, body_part_hint=None, settings=Settings(_env_file=None),
                             llm=RadiologyFake(), ocr=NoOcr(), parsed_pdf=parsed)
    assert result.status.value == "success" and result.explainable is True
    assert result.radiology.findings == "Lungs are clear"
    assert result.radiology.body_part is None
    assert "radiology_metadata_not_grounded" in result.warnings


@pytest.mark.parametrize(("text", "expected"), [
    ("Hemoglobin 12 g/dL", "en"),
    ("الهيموجلوبين ١٢", "ar"),
    ("Hb الهيموجلوبين 12", "ar+en"),
])
def test_language_comes_from_extracted_report_text(text, expected):
    assert _detect_language(text) == expected


def test_report_metadata_must_be_grounded_in_source_text():
    text = "CBC Hemoglobin 10.2 g/dL 12 - 16"
    parsed = PdfText(1, text, "text_layer", [], [text])

    class MetadataFake:
        def complete(self, *, system, user, schema):
            return schema(report_date="2026-12-01", facility_name="Invented Lab",
                          observations=[])

    result = extract_document(
        data=make_pdf(text), request_id="r", report_type_hint=ReportType.laboratory,
        exam_name_hint=None, body_part_hint=None, settings=Settings(_env_file=None),
        llm=MetadataFake(), ocr=NoOcr(), parsed_pdf=parsed,
    )
    assert result.report.report_date is None
    assert result.report.facility_name is None
    assert "report_date_not_grounded" in result.warnings
    assert "facility_name_not_grounded" in result.warnings


def test_unusable_text_fails_without_calling_llm():
    text = "123456789 987654321"
    parsed = PdfText(1, text, "text_layer", [], [text])
    with pytest.raises(PipelineFailure) as err:
        extract_document(data=make_pdf(text), request_id="r", report_type_hint=ReportType.laboratory,
                         exam_name_hint=None, body_part_hint=None, settings=Settings(_env_file=None),
                         llm=FakeLLMClient({}), ocr=NoOcr(), parsed_pdf=parsed)
    assert err.value.code is ErrorCode.NO_TEXT_FOUND


def test_low_confidence_boundary_is_strict_less_than():
    # 5 rows, 4 grounded -> ratio 0.8, text layer read quality 1.0 -> score exactly 0.8
    rows = [("Hemoglobin", "10.2"), ("WBC", "7.1"), ("RBC", "4.5"), ("MCV", "80.9"), ("MCH", "30.9")]
    text = "\n".join(f"{name} | {value} | g/dL | 1 - 99" for name, value in rows)
    parsed = PdfText(1, text, "text_layer", [], [text])
    llm_rows = [{"name_original": n, "value_raw": v, "unit_original": "g/dL", "ref_range_text": "1 - 99"}
                for n, v in rows]
    llm_rows[-1]["value_raw"] = "999"   # not in the report -> ungrounded
    fake = FakeLLMClient({"observations": llm_rows})

    def run(threshold):
        return extract_document(
            data=make_pdf(text), request_id="r", report_type_hint=ReportType.laboratory,
            exam_name_hint=None, body_part_hint=None, parsed_pdf=parsed, ocr=NoOcr(), llm=fake,
            settings=Settings(_env_file=None, low_confidence_threshold=threshold))

    equal = run(0.8)
    assert equal.document.quality_score == 0.8 and equal.status.value == "success"
    assert run(0.81).status.value == "low_confidence"


def test_ocr_quality_and_ungrounded_observations_trigger_low_confidence():
    text = "Hemoglobin 10.2 g/dL 12 - 16"
    parsed = PdfText(1, "", "ocr", [0], [""])
    class Ocr:
        def extract_pages(self, pdf_bytes, page_indexes):
            from app.ingestion.ocr import OcrResult
            return OcrResult(text, 0.8, 5, [text])
    fake = FakeLLMClient({"observations": [{"name_original": "Hemoglobin", "value_raw": "999",
                                             "unit_original": "g/dL", "ref_range_text": "12 - 16"}]})
    result = extract_document(data=make_pdf(text), request_id="r", report_type_hint=ReportType.laboratory,
                              exam_name_hint=None, body_part_hint=None,
                              settings=Settings(_env_file=None, ocr_min_text_chars=20,
                                                low_confidence_threshold=0.81),
                              llm=fake, ocr=Ocr(), parsed_pdf=parsed)
    assert result.status.value == "low_confidence"
    assert result.explainable is False and result.observations == []


def test_replaceable_pdf_text_provider_runs_before_structured_extraction():
    text = "CBC Hemoglobin 10.2 g/dL 12 - 16"
    parsed = PdfText(1, text, "text_layer", [], [text])

    class RecordingProvider:
        called = False

        def extract(self, *, pdf_bytes, parsed, report_type, hints):
            self.called = True
            assert report_type == "laboratory"
            assert hints["exam_name_hint"] == "CBC"
            return ExtractedText(text, "text_layer")

    provider = RecordingProvider()
    fake = FakeLLMClient({"observations": [{"name_original": "Hemoglobin",
                                             "value_raw": "10.2", "unit_original": "g/dL",
                                             "ref_range_text": "12 - 16"}]})
    result = extract_document(
        data=make_pdf(text), request_id="r", report_type_hint=ReportType.laboratory,
        exam_name_hint="CBC", procedure_date_hint=None, body_part_hint=None,
        settings=Settings(_env_file=None, ocr_min_text_chars=20), llm=fake, ocr=NoOcr(),
        parsed_pdf=parsed, text_extractor=provider,
    )
    assert provider.called
    assert result.document.raw_text == text
    assert result.document.quality_score == 1.0
    assert result.observations[0].grounded is True
