"""Feature 7 PDF submission and polling routes."""
import logging
import uuid
from datetime import date

from fastapi import APIRouter, BackgroundTasks, Depends, File, Form, Header, UploadFile

from app.dates import parse_date
from app.config import Settings, get_settings
from app.errors import ApiError
from app.files import detect_file_type
from app.ingestion.ocr import TesseractOcrProvider
from app.ingestion.pdf_reader import InvalidPdf, TooManyPages, read_pdf
from app.ingestion.text import get_pdf_text_extractor
from app.jobs import Job, JobStore, get_job_store
from app.llm.client import LLMError
from app.llm.factory import get_llm_client
from app.pipeline import PipelineFailure, extract_document, failure_result
from app.schemas import ErrorCode, ErrorResponse, ExtractJobCreated, ExtractResult, JobStatus, ReportType
from app.security import verify_api_key

logger = logging.getLogger(__name__)
router = APIRouter(prefix="/v1/documents", tags=["documents"], dependencies=[Depends(verify_api_key)])
_ERRORS = {code: {"model": ErrorResponse} for code in (400, 401, 404, 413, 415, 429, 503)}


def _run_job(
    *, store: JobStore, job: Job, data: bytes, parsed_pdf, settings: Settings,
    llm, ocr: TesseractOcrProvider,
) -> None:
    try:
        result = extract_document(
            data=data, parsed_pdf=parsed_pdf, request_id=job.request_id,
            report_type_hint=job.report_type_hint, exam_name_hint=job.exam_name_hint,
            procedure_date_hint=job.procedure_date_hint, body_part_hint=job.body_part_hint,
            settings=settings, llm=llm, ocr=ocr,
            text_extractor=get_pdf_text_extractor(settings, llm=llm, ocr=ocr),
        )
    except PipelineFailure as exc:
        result = failure_result(job.request_id, settings, exc)
    except Exception as exc:
        logger.error("extraction job failed job_id=%s exception=%s",
                     job.job_id, type(exc).__name__)
        result = failure_result(
            job.request_id, settings,
            PipelineFailure(ErrorCode.INTERNAL_ERROR, "Extraction failed", True),
        )
    finally:
        close = getattr(llm, "close", None)
        if close:
            try:
                close()
            except Exception as exc:
                logger.warning("provider cleanup failed job_id=%s exception=%s",
                               job.job_id, type(exc).__name__)
    store.finish(job.job_id, result.model_copy(update={"job_id": job.job_id}))
    logger.info("extraction job completed job_id=%s status=%s",
                job.job_id, result.status.value)


def _clean_hint(value: str | None) -> str | None:
    """Optional hints may arrive absent, empty, or as the text "null" from form clients."""
    if value is None:
        return None
    value = value.strip()
    return None if value.lower() in {"", "null", "none", "undefined"} else value


@router.post("/extract", status_code=202, response_model=ExtractJobCreated, responses=_ERRORS)
async def create_extract_job(
    background_tasks: BackgroundTasks,
    file: UploadFile = File(...),
    request_id: str = Form(..., max_length=64),
    report_type_hint: ReportType = Form(...),
    exam_name_hint: str | None = Form(default=None, max_length=200),
    procedure_date_hint: str | None = Form(default=None, max_length=40),
    body_part_hint: str | None = Form(default=None, max_length=100),
    settings: Settings = Depends(get_settings),
    store: JobStore = Depends(get_job_store),
) -> ExtractJobCreated:
    """Validate the PDF, start in-process work, and return an idempotent job ID."""
    # Echo the id exactly as the backend sent it (no re-formatting), but insist it is a UUID.
    rid = request_id.strip()
    try:
        uuid.UUID(rid)
    except ValueError:
        raise ApiError(400, ErrorCode.INVALID_REQUEST, "request_id must be a UUID") from None
    exam_name_hint = _clean_hint(exam_name_hint)
    body_part_hint = _clean_hint(body_part_hint)
    date_text = _clean_hint(procedure_date_hint)
    procedure_date_hint = parse_date(date_text) if date_text else None
    if date_text and procedure_date_hint is None:
        raise ApiError(400, ErrorCode.INVALID_REQUEST,
                       "procedure_date_hint is not a recognizable date (use YYYY-MM-DD)", rid)
    data = await file.read(settings.max_file_size_bytes + 1)
    if len(data) > settings.max_file_size_bytes:
        raise ApiError(413, ErrorCode.FILE_TOO_LARGE, "File is larger than the allowed size", rid)
    if detect_file_type(data) != "pdf":
        raise ApiError(415, ErrorCode.UNSUPPORTED_FILE, "Unsupported file type", rid)
    try:
        parsed_pdf = read_pdf(data, max_pages=settings.max_pdf_pages,
                              min_text_chars=settings.ocr_min_text_chars)
    except TooManyPages as exc:
        raise ApiError(413, ErrorCode.TOO_MANY_PAGES,
                       "PDF exceeds the maximum page count", rid) from exc
    except InvalidPdf as exc:
        raise ApiError(415, ErrorCode.UNSUPPORTED_FILE,
                       "Invalid or password-protected PDF", rid) from exc

    try:
        llm = get_llm_client(settings)
    except LLMError as exc:
        raise ApiError(503, ErrorCode.UNAVAILABLE,
                       "AI provider is unavailable or not configured", rid,
                       headers={"Retry-After": "5"}) from exc
    ocr = TesseractOcrProvider(
        languages=settings.ocr_language, dpi=settings.ocr_dpi,
        tesseract_cmd=settings.tesseract_cmd, poppler_path=settings.poppler_path,
    )
    job, created = store.create(
        rid, report_type_hint, body_part_hint, exam_name_hint, procedure_date_hint,
        max_active=settings.extraction_concurrency, ttl_seconds=settings.job_ttl_seconds,
    )
    if job is None:
        close = getattr(llm, "close", None)
        if close:
            close()
        raise ApiError(429, ErrorCode.BUSY, "Maximum concurrent jobs reached", rid,
                       headers={"Retry-After": "5"})
    if created:
        background_tasks.add_task(
            _run_job, store=store, job=job, data=data, parsed_pdf=parsed_pdf,
            settings=settings, llm=llm, ocr=ocr,
        )
    else:
        close = getattr(llm, "close", None)
        if close:
            close()
    logger.info("extraction job accepted job_id=%s pages=%d size=%d",
                job.job_id, parsed_pdf.pages, len(data))
    return ExtractJobCreated(job_id=job.job_id, request_id=job.request_id,
                             contract_version=settings.contract_version)


@router.get("/extract/{job_id}", response_model=ExtractResult, responses=_ERRORS)
def get_extract_result(
    job_id: str,
    settings: Settings = Depends(get_settings),
    store: JobStore = Depends(get_job_store),
) -> ExtractResult:
    job = store.get(job_id)
    if job is None:
        raise ApiError(404, ErrorCode.JOB_NOT_FOUND, "Job not found")
    result = job.result
    if result is None:
        return ExtractResult(
            job_id=job.job_id, request_id=job.request_id, status=JobStatus.processing,
            contract_version=settings.contract_version,
            model_version=settings.extractor_model or settings.gemini_model,
            prompt_version=settings.prompt_version, dictionary_version=settings.dictionary_version,
            explainable=False,
        )
    return result
