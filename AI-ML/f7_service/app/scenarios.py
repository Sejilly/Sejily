"""Fake extraction results (contract v0.2). All data is synthetic.

Replace build_result() with the real pipeline later; the API layer stays the same.
"""
from datetime import date
from enum import Enum

from app.config import Settings
from app.jobs import Job
from app.schemas import (
    DocumentInfo, ErrorCode, ExtractionMethod, ExtractResult, Flag, IdentityCheck,
    JobError, JobStatus, Observation, RadiologyResult, ReportInfo, ReportType,
)

LOW_QUALITY_SCORE = 0.62
GOOD_QUALITY_SCORE = 0.93
SCANNED_QUALITY_SCORE = 0.91
DOCUMENT_LANGUAGE = "ar+en"
MOCK_REPORT_DATE = date(2026, 9, 20)
MOCK_FACILITY = "ABC Laboratory"
MOCK_PATIENT_NAME = "Ahmed M. S."


class ExtractScenario(str, Enum):
    lab_success = "lab_success"
    lab_not_explainable = "lab_not_explainable"  # success but no reliable data -> explainable=false
    radiology_success = "radiology_success"
    low_confidence = "low_confidence"
    no_text = "no_text"
    ocr_failed = "ocr_failed"
    timeout = "timeout"
    internal_error = "internal_error"
    http_busy = "http_busy"  # POST returns 429
    http_unavailable = "http_unavailable"  # POST returns 503


# Scenarios where the POST itself fails (no job is created): (HTTP status, code, message)
HTTP_FAILURES: dict[ExtractScenario, tuple[int, ErrorCode, str]] = {
    ExtractScenario.http_busy: (429, ErrorCode.BUSY, "Service is busy, retry after a few seconds"),
    ExtractScenario.http_unavailable: (503, ErrorCode.UNAVAILABLE, "Service temporarily unavailable"),
}

_JOB_FAILURES: dict[ExtractScenario, JobError] = {
    ExtractScenario.no_text: JobError(code=ErrorCode.NO_TEXT_FOUND, message="No text found in the file", retryable=False),
    ExtractScenario.ocr_failed: JobError(code=ErrorCode.OCR_FAILED, message="OCR failed", retryable=True),
    ExtractScenario.timeout: JobError(code=ErrorCode.TIMEOUT, message="Processing timed out", retryable=True),
    ExtractScenario.internal_error: JobError(code=ErrorCode.INTERNAL_ERROR, message="Internal error", retryable=True),
}

_FILENAME_HINTS: tuple[tuple[str, ExtractScenario], ...] = (
    ("busy", ExtractScenario.http_busy),
    ("unavailable", ExtractScenario.http_unavailable),
    ("internal", ExtractScenario.internal_error),
    ("lowconf", ExtractScenario.low_confidence),
    ("notext", ExtractScenario.no_text),
    ("ocrfail", ExtractScenario.ocr_failed),
    ("timeout", ExtractScenario.timeout),
    ("noexplain", ExtractScenario.lab_not_explainable),
    ("radiology", ExtractScenario.radiology_success),
    ("xray", ExtractScenario.radiology_success),
    ("mri", ExtractScenario.radiology_success),
)

_LAB_RAW_TEXT = (
    "ABC Laboratory\nHemoglobin 10.2 g/dL (12 - 16)\nWBC 11.8 10^3/uL\n"
    "Glucose (Fasting) 7.9 mmol/L (3.9 - 5.6)\nUrine Protein Negative (Negative)"
)
_RADIOLOGY_RAW_TEXT = (
    "ABC Imaging Center - Chest X-Ray\n"
    "FINDINGS: Mild enlargement of the cardiac silhouette. Lungs are clear.\n"
    "IMPRESSION: Mild cardiomegaly. No evidence of pleural effusion."
)
_LOW_CONF_RAW_TEXT = "Hemogl0bin 1?.2 g/dL ... W8C 1l.? ..."
_NOT_EXPLAINABLE_RAW_TEXT = "Smudged scan ... Creatinine ... mg/dL"


def guess_scenario(filename: str | None, hint: ReportType) -> ExtractScenario:
    """Pick a scenario from filename keywords, else from the (required) report_type_hint."""
    name = (filename or "").lower()
    for keyword, scenario in _FILENAME_HINTS:
        if keyword in name:
            return scenario
    if hint is ReportType.radiology:
        return ExtractScenario.radiology_success
    return ExtractScenario.lab_success


def _lab_observations() -> list[Observation]:
    return [
        Observation(name_original="Hemoglobin", test_id="hemoglobin", value_numeric=10.2,
                    unit_original="g/dL", value_std=10.2, unit_std="g/dL",
                    ref_range_text="12 - 16", ref_low=12.0, ref_high=16.0, flag=Flag.low),
        # no reference range in the report -> undetermined + warning (never guessed)
        Observation(name_original="WBC", test_id="wbc", value_numeric=11.8,
                    unit_original="10^3/uL", value_std=11.8, unit_std="10^3/uL",
                    flag=Flag.undetermined),
        # unit conversion example: 7.9 mmol/L x 18.016 = 142.3 mg/dL (factor from the dictionary)
        Observation(name_original="Glucose (Fasting)", test_id="glucose_fasting",
                    value_numeric=7.9, unit_original="mmol/L", value_std=142.3, unit_std="mg/dL",
                    ref_range_text="3.9 - 5.6", ref_low=3.9, ref_high=5.6, flag=Flag.high),
        # test not in dictionary -> test_id null; text result
        Observation(name_original="Urine Protein", test_id=None, value_text="Negative",
                    ref_range_text="Negative", flag=Flag.normal, page=2),
    ]


def _radiology() -> RadiologyResult:
    return RadiologyResult(
        modality="X-Ray", body_part="Chest",
        findings="Mild enlargement of the cardiac silhouette. Lungs are clear.",
        impression="Mild cardiomegaly. No evidence of pleural effusion.",
    )


def _document(raw: str, method: ExtractionMethod, quality: float, pages: int = 1) -> DocumentInfo:
    return DocumentInfo(pages=pages, language=DOCUMENT_LANGUAGE, extraction_method=method,
                        raw_text=raw, quality_score=quality)


def _report(report_type: ReportType) -> ReportInfo:
    return ReportInfo(report_type=report_type, report_date=MOCK_REPORT_DATE,
                      facility_name=MOCK_FACILITY,
                      identity_check=IdentityCheck(name_in_report=MOCK_PATIENT_NAME))


def _is_explainable(
    status: JobStatus, observations: list[Observation], radiology: RadiologyResult | None
) -> bool:
    """Section 6.3: success AND (>=1 grounded observation OR non-empty impression/findings)."""
    if status is not JobStatus.success:
        return False
    if radiology is not None:
        return bool(radiology.impression or radiology.findings)
    return any(o.grounded for o in observations)


def _hint_warnings(job: Job, report: ReportInfo | None, radiology: RadiologyResult | None) -> list[str]:
    """Compare the doctor's hints with what the report says (section 6.2)."""
    warnings: list[str] = []
    if report and report.report_type is not job.report_type_hint:
        warnings.append("type_mismatch")
    if radiology and radiology.body_part and job.body_part_hint:
        if job.body_part_hint.strip().lower() != radiology.body_part.lower():
            warnings.append("hint_mismatch:body_part")
    return warnings


def _base(job: Job, settings: Settings) -> dict[str, str]:
    return {
        "job_id": job.job_id,
        "request_id": job.request_id,
        "contract_version": settings.contract_version,
        "model_version": settings.extractor_model_version,
        "prompt_version": settings.prompt_version,
        "dictionary_version": settings.dictionary_version,
    }


def processing_result(job: Job, settings: Settings) -> ExtractResult:
    return ExtractResult(status=JobStatus.processing, explainable=False, **_base(job, settings))


def build_result(job: Job, settings: Settings) -> ExtractResult:
    """Build the final (non-processing) result for a job."""
    scenario = ExtractScenario(job.scenario)
    base = _base(job, settings)

    if scenario in _JOB_FAILURES:
        return ExtractResult(status=JobStatus.failed, error=_JOB_FAILURES[scenario],
                             explainable=False, **base)

    if scenario is ExtractScenario.low_confidence:
        return ExtractResult(
            status=JobStatus.low_confidence,
            document=_document(_LOW_CONF_RAW_TEXT, ExtractionMethod.ocr, LOW_QUALITY_SCORE),
            report=_report(job.report_type_hint), explainable=False,
            warnings=["low_ocr_confidence"], **base)

    observations: list[Observation] = []
    radiology: RadiologyResult | None = None
    warnings: list[str] = []

    if scenario is ExtractScenario.radiology_success:
        report = _report(ReportType.radiology)
        radiology = _radiology()
        document = _document(_RADIOLOGY_RAW_TEXT, ExtractionMethod.ocr, SCANNED_QUALITY_SCORE)
    elif scenario is ExtractScenario.lab_not_explainable:
        report = _report(ReportType.laboratory)
        observations = [Observation(name_original="Creatinine", test_id="creatinine",
                                    value_numeric=0.9, unit_original="mg/dL",
                                    flag=Flag.undetermined, grounded=False)]
        warnings = ["ungrounded_value:Creatinine"]
        document = _document(_NOT_EXPLAINABLE_RAW_TEXT, ExtractionMethod.ocr, SCANNED_QUALITY_SCORE)
    else:
        report = _report(ReportType.laboratory)
        observations = _lab_observations()
        warnings = ["ref_range_missing:WBC"]
        document = _document(_LAB_RAW_TEXT, ExtractionMethod.text_layer, GOOD_QUALITY_SCORE, pages=2)

    warnings += _hint_warnings(job, report, radiology)
    return ExtractResult(
        status=JobStatus.success, document=document, report=report, observations=observations,
        radiology=radiology, explainable=_is_explainable(JobStatus.success, observations, radiology),
        warnings=warnings, **base)