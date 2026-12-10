"""POST /v1/documents/extract (202 + job_id) and GET /v1/documents/extract/{job_id} (polling)."""
import logging
import time
import uuid
from datetime import date

import pymupdf as fitz
from fastapi import APIRouter, Depends, File, Form, Header, UploadFile

from app.config import Settings, get_settings
from app.errors import ApiError
from app.files import detect_file_type
from app.jobs import JobStore, get_job_store
from app.scenarios import (
    HTTP_FAILURES, ExtractScenario, build_result, guess_scenario, processing_result,
)
from app.schemas import ErrorCode, ErrorResponse, ExtractJobCreated, ExtractResult, ReportType
from app.security import verify_api_key

logger = logging.getLogger(__name__)
router = APIRouter(prefix="/v1/documents", tags=["documents"], dependencies=[Depends(verify_api_key)])

_ERRORS = {code: {"model": ErrorResponse} for code in (400, 401, 404, 413, 415, 429, 503)}


@router.post("/extract", status_code=202, response_model=ExtractJobCreated, responses=_ERRORS)
async def create_extract_job(
    file: UploadFile = File(...),
    request_id: uuid.UUID = Form(...),
    report_type_hint: ReportType = Form(...),
    # Accepted per the contract; the mock does not use these two (the real pipeline compares them)
    exam_name_hint: str | None = Form(default=None, max_length=200),
    procedure_date_hint: date | None = Form(default=None),
    body_part_hint: str | None = Form(default=None, max_length=100),
    x_mock_scenario: ExtractScenario | None = Header(
        default=None, description="MOCK ONLY: force a scenario (see ExtractScenario values)."),
    settings: Settings = Depends(get_settings),
    store: JobStore = Depends(get_job_store),
) -> ExtractJobCreated:
    """Validate the file and create one job per file. Poll GET /extract/{job_id} for the result."""
    rid = str(request_id)
    data = await file.read(settings.max_file_size_bytes + 1)
    if len(data) > settings.max_file_size_bytes:
        raise ApiError(413, ErrorCode.FILE_TOO_LARGE, "File is larger than the allowed size", rid)
    if detect_file_type(data) != "pdf":
        raise ApiError(415, ErrorCode.UNSUPPORTED_FILE, "Unsupported file type", rid)

    try:
        with fitz.open(stream=data, filetype="pdf") as pdf:
            if pdf.needs_pass:
                raise ValueError("Password-protected PDF")
            page_count = pdf.page_count
    except Exception as exc:
        raise ApiError(415, ErrorCode.UNSUPPORTED_FILE,
                       "Invalid or password-protected PDF", rid) from exc
    if page_count > settings.max_pdf_pages:
        raise ApiError(413, ErrorCode.TOO_MANY_PAGES,
                       "PDF exceeds the maximum page count", rid)

    scenario = x_mock_scenario or guess_scenario(file.filename, report_type_hint)
    if scenario in HTTP_FAILURES:
        status_code, code, message = HTTP_FAILURES[scenario]
        raise ApiError(status_code, code, message, rid, headers={"Retry-After": "5"})

    job = store.create(rid, scenario.value, report_type_hint, body_part_hint,
                       max_active=settings.extraction_concurrency,
                       active_seconds=settings.mock_processing_seconds)
    if job is None:
        raise ApiError(429, ErrorCode.BUSY, "Maximum concurrent jobs reached", rid,
                       headers={"Retry-After": "5"})
    logger.info("job created job_id=%s scenario=%s size=%d", job.job_id, scenario.value, len(data))
    return ExtractJobCreated(job_id=job.job_id, request_id=job.request_id,
                             contract_version=settings.contract_version)


@router.get("/extract/{job_id}", response_model=ExtractResult, responses=_ERRORS)
def get_extract_result(
    job_id: str,
    settings: Settings = Depends(get_settings),
    store: JobStore = Depends(get_job_store),
) -> ExtractResult:
    """status=processing until the (simulated) processing time passes, then the final result."""
    job = store.get(job_id)
    if job is None:
        raise ApiError(404, ErrorCode.JOB_NOT_FOUND, "Job not found")
    if time.monotonic() - job.created_at < settings.mock_processing_seconds:
        return processing_result(job, settings)
    return build_result(job, settings)
