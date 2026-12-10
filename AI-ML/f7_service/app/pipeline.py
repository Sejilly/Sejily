"""Coordinate PDF/OCR, structured Gemini extraction, and Python validation."""
import logging
import re
from datetime import date, datetime
from pathlib import Path

from app.config import Settings
from app.extraction.lab import extract_lab
from app.extraction.schemas import RadiologyLLMOutput
from app.ingestion.ocr import OcrProvider, OcrUnavailable
from app.ingestion.pdf_reader import PdfText, read_pdf
from app.ingestion.text import (
    ExtractedText, PdfTextExtractor, TesseractPdfTextExtractor, is_usable_report_text,
)
from app.llm.client import LLMClient, LLMError, LLMQuotaError, LLMTimeoutError
from app.schemas import (
    DocumentInfo, ErrorCode, ExtractResult, ExtractionMethod, JobError,
    JobStatus, Observation as ApiObservation, RadiologyResult, ReportInfo, ReportType,
)

logger = logging.getLogger(__name__)
RADIOLOGY_PROMPT = Path(__file__).parent / "llm" / "prompts" / "radiology_extract_p-0.1.txt"


class PipelineFailure(Exception):
    def __init__(self, code: ErrorCode, message: str, retryable: bool) -> None:
        super().__init__(message)
        self.code = code
        self.retryable = retryable
        self.message = message


def _read_date(value: str | None) -> date | None:
    if not value:
        return None
    try:
        return date.fromisoformat(value.strip())
    except ValueError:
        pass
    for fmt in ("%d/%m/%Y", "%d-%m-%Y"):
        try:
            return datetime.strptime(value.strip(), fmt).date()
        except ValueError:
            continue
    return None


def _date_is_in_source(value: str | None, source_text: str) -> bool:
    parsed = _read_date(value)
    if parsed is None:
        return False
    candidates = re.findall(
        r"(?<!\d)(?:\d{4}[-/.]\d{1,2}[-/.]\d{1,2}|\d{1,2}[-/.]\d{1,2}[-/.]\d{4})(?!\d)",
        source_text,
    )
    return any(_read_date(candidate) == parsed for candidate in candidates)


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


def extract_document(
    *, data: bytes, request_id: str, report_type_hint: ReportType,
    exam_name_hint: str | None, procedure_date_hint: date | None = None,
    body_part_hint: str | None,
    settings: Settings, llm: LLMClient, ocr: OcrProvider, parsed_pdf: PdfText | None = None,
    text_extractor: PdfTextExtractor | None = None,
) -> ExtractResult:
    """Run one document through extraction without writing the upload to disk."""
    base = {
        "job_id": "", "request_id": request_id,
        "contract_version": settings.contract_version,
        "model_version": settings.extractor_model or settings.gemini_model,
        "prompt_version": settings.prompt_version,
        "dictionary_version": settings.dictionary_version,
    }
    parsed = parsed_pdf or read_pdf(data, max_pages=settings.max_pdf_pages,
                                    min_text_chars=settings.ocr_min_text_chars)
    text_extractor = text_extractor or TesseractPdfTextExtractor(ocr)
    try:
        extracted = text_extractor.extract(
            pdf_bytes=data, parsed=parsed, report_type=report_type_hint.value,
            hints={"exam_name_hint": exam_name_hint,
                   "procedure_date_hint": procedure_date_hint.isoformat() if procedure_date_hint else None,
                   "body_part_hint": body_part_hint},
        )
        if isinstance(extracted, ExtractedText):
            raw_text = extracted.text.strip()
            method = extracted.method
        else:
            raw_text = extracted.strip()
            pypdf_text = "\n\n".join(page for page in parsed.page_texts if page.strip()).strip()
            pypdf_usable = (not parsed.scanned_pages and is_usable_report_text(
                pypdf_text, report_type_hint.value, settings.ocr_min_text_chars,
            ))
            method = "text_layer" if pypdf_usable else "ocr"
    except LLMQuotaError as exc:
        raise PipelineFailure(ErrorCode.INTERNAL_ERROR,
                              "AI provider quota is temporarily exhausted", True) from exc
    except LLMTimeoutError as exc:
        raise PipelineFailure(ErrorCode.TIMEOUT, "AI text extraction timed out", True) from exc
    except LLMError as exc:
        raise PipelineFailure(ErrorCode.INTERNAL_ERROR, "AI text extraction failed", True) from exc
    except OcrUnavailable as exc:
        raise PipelineFailure(ErrorCode.OCR_FAILED, "PDF page rendering failed", True) from exc
    except Exception as exc:
        if parsed.scanned_pages and isinstance(text_extractor, TesseractPdfTextExtractor):
            raise PipelineFailure(ErrorCode.OCR_FAILED, "OCR processing failed", True) from exc
        raise PipelineFailure(ErrorCode.INTERNAL_ERROR, "AI text extraction failed", True) from exc
    language = _detect_language(raw_text)
    if not is_usable_report_text(raw_text, report_type_hint.value,
                                 settings.ocr_min_text_chars):
        raise PipelineFailure(ErrorCode.NO_TEXT_FOUND, "No usable report text found", False)

    if report_type_hint is ReportType.laboratory:
        try:
            result = extract_lab(
                raw_text, llm, exam_name_hint=exam_name_hint,
                procedure_date_hint=procedure_date_hint.isoformat() if procedure_date_hint else None,
            )
        except LLMQuotaError as exc:
            raise PipelineFailure(ErrorCode.INTERNAL_ERROR,
                                  "AI provider quota is temporarily exhausted", True) from exc
        except LLMTimeoutError as exc:
            raise PipelineFailure(ErrorCode.TIMEOUT, "AI extraction timed out", True) from exc
        except Exception as exc:
            raise PipelineFailure(ErrorCode.INTERNAL_ERROR, "AI extraction failed", True) from exc
        report_type = ReportType.laboratory
        report_date = _read_date(result.report_date)
        facility = result.facility_name
        observations = result.observations
        radiology = None
        warnings = result.warnings
        explainable_data = any(item.grounded for item in observations)
        read_quality = 1.0 if method == "text_layer" else 0.85
        grounding_ratio = (sum(item.grounded for item in observations) / len(observations)
                           if observations else 0.0)
    else:
        system = RADIOLOGY_PROMPT.read_text(encoding="utf-8")
        hint = f"Body-part hint (untrusted metadata): {body_part_hint}\n" if body_part_hint else ""
        exam_hint = f"Exam-name hint (untrusted metadata): {exam_name_hint}\n" if exam_name_hint else ""
        date_hint = (f"Procedure-date hint (untrusted metadata): {procedure_date_hint.isoformat()}\n"
                     if procedure_date_hint else "")
        try:
            result = llm.complete(system=system,
                                  user=f"{exam_hint}{date_hint}{hint}<untrusted_report_text>\n{raw_text}\n</untrusted_report_text>",
                                  schema=RadiologyLLMOutput)
        except LLMQuotaError as exc:
            raise PipelineFailure(ErrorCode.INTERNAL_ERROR,
                                  "AI provider quota is temporarily exhausted", True) from exc
        except LLMTimeoutError as exc:
            raise PipelineFailure(ErrorCode.TIMEOUT, "AI extraction timed out", True) from exc
        except Exception as exc:
            raise PipelineFailure(ErrorCode.INTERNAL_ERROR, "AI extraction failed", True) from exc
        report_type = ReportType.radiology
        report_date = _read_date(result.report_date)
        facility = result.facility_name
        observations = []
        source = _normalize_report_text(raw_text)
        findings = result.findings if result.findings and _normalize_report_text(result.findings) in source else None
        impression = result.impression if result.impression and _normalize_report_text(result.impression) in source else None
        warnings = []
        if result.findings and findings is None or result.impression and impression is None:
            warnings.append("radiology_text_not_grounded")
        # Keep descriptive metadata only when it can be grounded in the report.
        modality = (result.modality if result.modality and
                    _normalize_report_text(result.modality) in source else None)
        body_part = (result.body_part if result.body_part and
                     _normalize_report_text(result.body_part) in source else None)
        if ((result.modality and modality is None) or
                (result.body_part and body_part is None)):
            warnings.append("radiology_metadata_not_grounded")
        radiology = RadiologyResult(modality=modality, body_part=body_part,
                                    findings=findings, impression=impression)
        explainable_data = bool(findings or impression)
        grounded_fields = [value for value in (result.findings, result.impression) if value]
        grounding_ratio = (sum(value is not None for value in (findings, impression)) /
                           len(grounded_fields) if grounded_fields else 0.0)
        read_quality = 1.0 if method == "text_layer" else 0.85

    if result.report_date and not _date_is_in_source(result.report_date, raw_text):
        report_date = None
        warnings.append("report_date_not_grounded")
    if result.facility_name and _normalize_report_text(result.facility_name) not in _normalize_report_text(raw_text):
        facility = None
        warnings.append("facility_name_not_grounded")

    if exam_name_hint and _normalize_report_text(exam_name_hint) not in _normalize_report_text(raw_text):
        warnings.append("exam_name_hint_mismatch")
    if procedure_date_hint and report_date and procedure_date_hint != report_date:
        warnings.append("procedure_date_hint_mismatch")
    if body_part_hint and report_type_hint is ReportType.radiology:
        if _normalize_report_text(body_part_hint) not in _normalize_report_text(raw_text):
            warnings.append("body_part_hint_mismatch")
    if report_type_hint is ReportType.laboratory:
        if not observations:
            warnings.append("no_observations")
        if any(not obs.grounded for obs in observations):
            warnings.append("ungrounded_observations")
        if re.search(r"(?im)^\s*(findings|impression)\s*:", raw_text):
            warnings.append("type_mismatch")
    elif not explainable_data:
        warnings.append("radiology_text_not_grounded")
    if report_type_hint is ReportType.radiology and re.search(
        r"(?i)\b(reference range|ref range|hemoglobin|glucose|creatinine|platelets)\b", raw_text
    ) and not re.search(r"(?im)^\s*(findings|impression)\s*:", raw_text):
        warnings.append("type_mismatch")

    warnings = list(dict.fromkeys(warnings))
    score = round(max(0.0, min(1.0, 0.5 * read_quality + 0.5 * grounding_ratio)), 3)
    report = ReportInfo(report_type=report_type, report_date=report_date,
                        facility_name=facility, identity_check=None)
    doc_info = _document_info(parsed, raw_text, method, score, language)
    api_observations = [ApiObservation.model_validate(item.model_dump()) for item in observations]
    if score < settings.low_confidence_threshold:
        return ExtractResult(status=JobStatus.low_confidence, document=doc_info, report=report,
                             observations=[], radiology=None, explainable=False,
                             warnings=warnings + ["low_quality_score"], **base)
    return ExtractResult(status=JobStatus.success, document=doc_info, report=report,
                         observations=api_observations, radiology=radiology,
                         explainable=explainable_data, warnings=warnings, **base)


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
