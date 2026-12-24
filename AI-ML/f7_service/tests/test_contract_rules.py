"""Rules agreed in the contract: type mismatch, comparators, closed warnings, ocr threshold, TTL."""
import time
import uuid

from app import warnings as W
from app.config import Settings
from app.extraction.lab import build_observation, parse_ref_range
from app.extraction.schemas import RawObservation
from app.ingestion.pdf_reader import PdfText
from app.ingestion.text import ExtractedText
from app.jobs import JobStore
from app.pipeline import extract_document
from app.schemas import ReportType
from app.validation.plausibility import is_implausible
from app.validation.type_check import looks_mismatched
from tests.fakes import FakeLLMClient
from tests.pdf_utils import make_pdf

LAB = "Hemoglobin | 10.2 | g/dL | 12 - 16\nWBC | 7.1 | 10^3/uL | 4.0 - 11.0\nCRP | <0.5 | mg/L | < 5"
RAD = "CHEST X-RAY\nFindings: Lungs are clear.\nImpression: Normal chest radiograph."


class NoOcr:
    def extract_pages(self, *a, **k):
        raise AssertionError("unexpected OCR call")


def _run(text, hint, llm, **settings):
    parsed = PdfText(1, text, "text_layer", [], [text])
    return extract_document(
        data=make_pdf("x"), request_id="r", report_type_hint=hint, exam_name_hint=None,
        body_part_hint=None, settings=Settings(_env_file=None, **settings), llm=llm,
        ocr=NoOcr(), parsed_pdf=parsed)


# ---------- type mismatch ----------
def test_type_detector_only_flags_clear_cases():
    assert looks_mismatched(RAD, "laboratory") is True
    assert looks_mismatched(LAB, "radiology") is True
    assert looks_mismatched(LAB, "laboratory") is False
    assert looks_mismatched(RAD, "radiology") is False
    assert looks_mismatched("Some unclear text 12", "laboratory") is False


def test_type_mismatch_returns_low_confidence_without_calling_the_model():
    fake = FakeLLMClient({})          # would raise if called: FakeLLMClient({}) has no fixtures
    result = _run(RAD, ReportType.laboratory, fake)
    assert result.status.value == "low_confidence"
    assert result.warnings == [W.TYPE_MISMATCH]
    assert result.observations == [] and result.radiology is None and result.explainable is False
    assert result.error is None and not fake.calls


# ---------- comparator values ----------
def test_comparator_value_is_kept_as_text_with_a_certain_flag():
    raw = RawObservation(name_original="CRP", value_raw="<0.5", unit_original="mg/L",
                         ref_range_text="< 5")
    obs = build_observation(raw, "CRP | <0.5 | mg/L | < 5")
    assert obs.value_numeric is None and obs.value_text == "<0.5"
    assert obs.flag == "normal" and obs.grounded is True        # <0.5 is certainly within "< 5"
    assert build_observation(raw, "CRP | 0.5 | mg/L | < 5").grounded is False   # symbol missing


def test_pipeline_adds_comparator_warning():
    fake = FakeLLMClient({"observations": [
        {"name_original": "CRP", "value_raw": "<0.5", "unit_original": "mg/L", "ref_range_text": "< 5"}]})
    result = _run(LAB, ReportType.laboratory, fake)
    assert "comparator_value:CRP" in result.warnings
    assert result.observations[0].flag.value == "normal"


def test_reference_range_with_label_and_unit_is_parsed():
    assert parse_ref_range("Normal : 12.0 - 16.5 g/dL", "g/dL") == (12.0, 16.5)
    assert parse_ref_range("Normal: 34.8 - 45 %", "%") == (34.8, 45.0)
    assert parse_ref_range("M: 13 - 17 / F: 12 - 15") == (None, None)       # complex -> unknown


# ---------- plausibility ----------
def test_percent_outside_0_100_is_implausible():
    assert is_implausible(140, "%") and is_implausible(-1, "%")
    assert not is_implausible(45, "%") and not is_implausible(-3, "mmol/L")


# ---------- closed list of warnings ----------
def test_every_warning_the_pipeline_emits_is_in_the_closed_list():
    fake = FakeLLMClient({"report_date": "2026-01-01", "facility_name": "Ghost Lab", "observations": [
        {"name_original": "Hemoglobin", "value_raw": "999", "unit_original": "g/dL",
         "ref_range_text": None},
        {"name_original": "CRP", "value_raw": "<0.5", "unit_original": "mg/L", "ref_range_text": "< 5"}]})
    result = _run(LAB, ReportType.laboratory, fake)
    assert result.warnings
    assert {W.code_of(w) for w in result.warnings} <= W.KNOWN_CODES


# ---------- per-method threshold ----------
def test_ocr_can_have_a_stricter_threshold_than_text_layer():
    class Ocr:
        def extract(self, **kwargs):
            return ExtractedText(LAB, "ocr")      # no engine confidence -> prior 0.85
    fake = FakeLLMClient({"observations": [
        {"name_original": "Hemoglobin", "value_raw": "10.2", "unit_original": "g/dL",
         "ref_range_text": "12 - 16"}]})
    parsed = PdfText(1, "", "ocr", [0], [""])

    def run(**kw):
        return extract_document(
            data=make_pdf("x"), request_id="r", report_type_hint=ReportType.laboratory,
            exam_name_hint=None, body_part_hint=None, llm=fake, ocr=NoOcr(), parsed_pdf=parsed,
            text_extractor=Ocr(), settings=Settings(_env_file=None, **kw))

    assert run().status.value == "success"                                       # 0.85 >= 0.80
    assert run(low_confidence_threshold_ocr=0.90).status.value == "low_confidence"


# ---------- job store ----------
def test_finished_jobs_are_purged_after_ttl_and_request_id_is_free_again():
    store = JobStore()
    rid = str(uuid.uuid4())
    job, created = store.create(rid, ReportType.laboratory, None, ttl_seconds=0.05)
    assert created
    from app.schemas import ExtractResult, JobStatus
    store.finish(job.job_id, ExtractResult(
        job_id=job.job_id, request_id=rid, status=JobStatus.success, contract_version="0.2",
        model_version="m", prompt_version="p", dictionary_version="d", explainable=False))
    time.sleep(0.1)
    again, created_again = store.create(str(uuid.uuid4()), ReportType.laboratory, None,
                                        ttl_seconds=0.05)
    assert store.get(job.job_id) is None and created_again


import pytest
from app.extraction.lab import compute_comparator_flag


@pytest.mark.parametrize("symbol, limit, low, high, expected", [
    ("<", 0.5, None, 5, "normal"), ("<", 10, None, 5, "undetermined"),
    ("<", 0.5, 12, 16, "low"), ("<", 12, 12, 16, "low"), ("<=", 12, 12, 16, "undetermined"),
    ("<", 14, 12, 16, "undetermined"), ("<", 0.5, None, None, "undetermined"),
    (">", 200, None, 100, "high"), (">", 100, None, 100, "high"), (">=", 100, None, 100, "undetermined"),
    (">", 20, 12, 16, "high"), (">", 20, 12, None, "normal"), (">", 5, 12, 16, "undetermined"),
    (">", 200, None, None, "undetermined"), (">", None, None, 100, "undetermined"),
])
def test_comparator_flag_only_when_every_possible_value_agrees(symbol, limit, low, high, expected):
    assert compute_comparator_flag(symbol, limit, low, high) == expected
