"""Coordinate text extraction, structured extraction and Python-side validation.

Stages (each one is replaceable through settings, see app/llm/factory.py and app/ingestion/text.py):
  1. raw text   : text layer of the PDF, or an OCR/vision provider (Gemini | Tesseract)
  2. structure  : raw text -> JSON rows (LLM), then Python grounding / flags / quality
  3. explanation: separate endpoint (app/explanations.py)
"""
import logging
import re
import time
from datetime import date

from app import warnings as W
from app.config import Settings
from app.dates import find_dates, parse_date
from app.extraction.lab import extract_lab
from app.extraction.radiology import extract_radiology
from app.ingestion.ocr import OcrProvider, OcrUnavailable
from app.ingestion.pdf_reader import PdfText, read_pdf
from app.ingestion.text import (
    ExtractedText, PdfTextExtractor, TesseractPdfTextExtractor, is_usable_report_text,
)
from app.normalization.dictionary import Dictionary, load_dictionary
from app.llm.client import LLMClient, LLMError, LLMForbiddenError, LLMQuotaError, LLMTimeoutError
from app.schemas import (
    DocumentInfo, ErrorCode, ExtractResult, ExtractionMethod, JobError,
    JobStatus, Observation as ApiObservation, ReportInfo, ReportType,
)
from app.validation import quality
from app.validation.type_check import lab_row_count, looks_mismatched

logger = logging.getLogger(__name__)


class PipelineFailure(Exception):
    def __init__(self, code: ErrorCode, message: str, retryable: bool) -> None:
        super().__init__(message)
        self.code = code
        self.retryable = retryable
        self.message = message


def _llm_failure(exc: Exception, what: str) -> PipelineFailure:
    """One place that maps provider errors to contract errors."""
    if isinstance(exc, LLMQuotaError):
        return PipelineFailure(ErrorCode.INTERNAL_ERROR,
                               "AI provider quota is temporarily exhausted", True)
    if isinstance(exc, LLMTimeoutError):
        return PipelineFailure(ErrorCode.TIMEOUT, f"AI {what} timed out", True)
    if isinstance(exc, LLMForbiddenError):
        # Access/permission problem: retrying cannot fix it.
        return PipelineFailure(ErrorCode.INTERNAL_ERROR,
                               "AI provider access is not permitted", False)
    return PipelineFailure(ErrorCode.INTERNAL_ERROR, f"AI {what} failed", True)


def _read_date(value: str | None) -> date | None:
    return parse_date(value)


def _date_is_in_source(value: str | None, source_text: str) -> bool:
    parsed = parse_date(value)
    return parsed is not None and parsed in find_dates(source_text)


def _document_info(parsed: PdfText, raw_text: str, method: str, score: float,
                   language: str) -> DocumentInfo:
    return DocumentInfo(pages=parsed.pages, language=language,
                        extraction_method=ExtractionMethod(method), raw_text=raw_text,
                        quality_score=round(max(0.0, min(score, 1.0)), 3))


def _normalize_report_text(text: str) -> str:
    return " ".join(text.casefold().split())


def _detect_language(text: str) -> str:
    """Report the scripts actually found in extracted content, not OCR config."""
    has_arabic = bool(re.search(r"[\u0600-\u06ff]", text))
    has_latin = bool(re.search(r"[A-Za-z]", text))
    if has_arabic and has_latin:
        return "ar+en"
    return "ar" if has_arabic else "en"


def _apply_dictionary(observations, dictionary: Dictionary):
    out = []
    for obs in observations:
        test_id = dictionary.match_test(obs.name_original, obs.unit_original)
        value_std, unit_std = dictionary.standardize(test_id, obs.value_numeric, obs.unit_original)
        out.append(obs.model_copy(update={"test_id": test_id, "value_std": value_std,
                                          "unit_std": unit_std}))
    return out


def extract_document(
    *, data: bytes, request_id: str, report_type_hint: ReportType,
    exam_name_hint: str | None, procedure_date_hint: date | None = None,
    body_part_hint: str | None,
    settings: Settings, llm: LLMClient, ocr: OcrProvider, parsed_pdf: PdfText | None = None,
    text_extractor: PdfTextExtractor | None = None, dictionary: Dictionary | None = None,
) -> ExtractResult:
    """Run one document through extraction without writing the upload to disk."""
    started = time.monotonic()
    dictionary = dictionary or load_dictionary(settings.dictionary_version)

    def check_deadline() -> None:
        # Internal limit < the backend's 90 s timeout, so the backend gets a clean TIMEOUT
        # (retryable) instead of cutting the connection while we are still working.
        if time.monotonic() - started > settings.job_timeout_seconds:
            raise PipelineFailure(ErrorCode.TIMEOUT,
                                  "Processing exceeded the internal time limit", True)

    base = {
        "job_id": "", "request_id": request_id,
        "contract_version": settings.contract_version,
        "model_version": settings.extractor_model or settings.gemini_model,
        "prompt_version": settings.prompt_version,
        "dictionary_version": settings.dictionary_version,
    }
    hint_date = procedure_date_hint.isoformat() if procedure_date_hint else None
    parsed = parsed_pdf or read_pdf(data, max_pages=settings.max_pdf_pages,
                                    min_text_chars=settings.ocr_min_text_chars)
    text_extractor = text_extractor or TesseractPdfTextExtractor(ocr)

    # ---------------- stage 1: raw text ----------------
    ocr_confidence: float | None = None
    try:
        extracted = text_extractor.extract(
            pdf_bytes=data, parsed=parsed, report_type=report_type_hint.value,
            hints={"exam_name_hint": exam_name_hint, "procedure_date_hint": hint_date,
                   "body_part_hint": body_part_hint},
        )
        if isinstance(extracted, ExtractedText):
            raw_text, method = extracted.text.strip(), extracted.method
            ocr_confidence = extracted.confidence
        else:  # a provider that returns a bare string
            raw_text = extracted.strip()
            pypdf_text = "\n\n".join(p for p in parsed.page_texts if p.strip()).strip()
            usable = (not parsed.scanned_pages and is_usable_report_text(
                pypdf_text, report_type_hint.value, settings.ocr_min_text_chars))
            method = "text_layer" if usable else "ocr"
    except LLMError as exc:
        raise _llm_failure(exc, "text extraction") from exc
    except OcrUnavailable as exc:
        raise PipelineFailure(ErrorCode.OCR_FAILED, "PDF page rendering failed", True) from exc
    except Exception as exc:
        if parsed.scanned_pages and isinstance(text_extractor, TesseractPdfTextExtractor):
            raise PipelineFailure(ErrorCode.OCR_FAILED, "OCR processing failed", True) from exc
        raise PipelineFailure(ErrorCode.INTERNAL_ERROR, "AI text extraction failed", True) from exc

    language = _detect_language(raw_text)
    check_deadline()

    # Wrong document type for this exam: do not waste a model call and never return numbers.
    # (Checked BEFORE the usable-text rule: a digit-free radiology report sent as a lab is a
    # type mismatch, not "no text".)
    if looks_mismatched(raw_text, report_type_hint.value):
        return ExtractResult(
            status=JobStatus.low_confidence,
            document=_document_info(parsed, raw_text, method, 0.0, language),
            report=ReportInfo(report_type=report_type_hint),
            observations=[], radiology=None, explainable=False,
            warnings=[W.TYPE_MISMATCH], **base)

    if not is_usable_report_text(raw_text, report_type_hint.value, settings.ocr_min_text_chars):
        raise PipelineFailure(ErrorCode.NO_TEXT_FOUND, "No usable report text found", False)

    # ---------------- stage 2: structure + Python validation ----------------
    warnings: list[str] = []
    try:
        if report_type_hint is ReportType.laboratory:
            lab = extract_lab(raw_text, llm, exam_name_hint=exam_name_hint,
                              procedure_date_hint=hint_date)
            report_date_raw, facility_raw = lab.report_date, lab.facility_name
            observations, radiology = _apply_dictionary(lab.observations, dictionary), None
            warnings += lab.warnings
            candidates = lab_row_count(raw_text)
            if candidates >= 4 and len(lab.observations) < 0.7 * candidates:
                # the text looks like it has more result rows than were extracted
                warnings.append(W.ROWS_POSSIBLY_MISSING)
            explainable_data = any(item.grounded for item in observations)
            ratio = quality.grounding_ratio(sum(i.grounded for i in observations), len(observations))
        else:
            rad = extract_radiology(raw_text, llm, exam_name_hint=exam_name_hint,
                                    procedure_date_hint=hint_date, body_part_hint=body_part_hint)
            report_date_raw, facility_raw = rad.report_date, rad.facility_name
            observations, radiology = [], rad.radiology
            warnings += rad.warnings
            explainable_data = bool(radiology.findings or radiology.impression)
            ratio = quality.grounding_ratio(rad.grounded, rad.claimed)
    except LLMError as exc:
        raise _llm_failure(exc, "extraction") from exc
    except Exception as exc:
        raise PipelineFailure(ErrorCode.INTERNAL_ERROR, "AI extraction failed", True) from exc

    report_date = _read_date(report_date_raw)
    facility = facility_raw
    if report_date_raw and not _date_is_in_source(report_date_raw, raw_text):
        report_date = None
        warnings.append(W.REPORT_DATE_NOT_GROUNDED)
    if facility_raw and _normalize_report_text(facility_raw) not in _normalize_report_text(raw_text):
        facility = None
        warnings.append(W.FACILITY_NAME_NOT_GROUNDED)

    source = _normalize_report_text(raw_text)
    exam_code = dictionary.find_exam(exam_name_hint, report_type_hint.value)
    # Only warn when we KNOW the exam (it is in the dictionary) and the report shows nothing of it.
    if exam_code and not dictionary.exam_in_text(exam_code, raw_text):
        warnings.append(W.EXAM_NAME_HINT_MISMATCH)
    if procedure_date_hint and report_date and procedure_date_hint != report_date:
        warnings.append(W.PROCEDURE_DATE_HINT_MISMATCH)
    if (body_part_hint and report_type_hint is ReportType.radiology
            and _normalize_report_text(body_part_hint) not in source):
        warnings.append(W.BODY_PART_HINT_MISMATCH)

    # ---------------- quality + status ----------------
    score = quality.quality_score(
        quality.read_quality(method, ocr_confidence, settings.ocr_quality_prior), ratio)
    report = ReportInfo(report_type=report_type_hint, report_date=report_date,
                        facility_name=facility)
    doc_info = _document_info(parsed, raw_text, method, score, language)
    if quality.is_low_confidence(score, settings.threshold_for(method)):
        return ExtractResult(
            status=JobStatus.low_confidence, document=doc_info, report=report,
            observations=[], radiology=None, explainable=False,
            warnings=W.finalize(warnings + [W.LOW_QUALITY_SCORE]), **base)
    return ExtractResult(
        status=JobStatus.success, document=doc_info, report=report,
        observations=[ApiObservation.model_validate(item.model_dump()) for item in observations],
        radiology=radiology, explainable=explainable_data,
        warnings=W.finalize(warnings), **base)


def failure_result(request_id: str, settings: Settings, failure: PipelineFailure) -> ExtractResult:
    return ExtractResult(
        job_id="", request_id=request_id, status=JobStatus.failed,
        error=JobError(code=failure.code, message=failure.message,
                       retryable=failure.retryable),
        contract_version=settings.contract_version,
        model_version=settings.extractor_model or settings.gemini_model,
        prompt_version=settings.prompt_version,
        dictionary_version=settings.dictionary_version,
        explainable=False,
    )
