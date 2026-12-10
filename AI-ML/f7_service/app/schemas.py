"""Pydantic models = the API contract v0.2. FastAPI turns these into /openapi.json."""
from datetime import date
from enum import Enum
from typing import Literal

from pydantic import BaseModel, Field, model_validator


class ReportType(str, Enum):
    laboratory = "laboratory"
    radiology = "radiology"


class JobStatus(str, Enum):
    processing = "processing"
    success = "success"
    low_confidence = "low_confidence"
    failed = "failed"


class ExtractionMethod(str, Enum):
    text_layer = "text_layer"
    ocr = "ocr"


class Flag(str, Enum):
    low = "low"
    normal = "normal"
    high = "high"
    undetermined = "undetermined"


class ErrorCode(str, Enum):
    # HTTP-level
    INVALID_REQUEST = "INVALID_REQUEST"  # 400
    UNAUTHORIZED = "UNAUTHORIZED"  # 401
    JOB_NOT_FOUND = "JOB_NOT_FOUND"  # 404
    FILE_TOO_LARGE = "FILE_TOO_LARGE"  # 413
    TOO_MANY_PAGES = "TOO_MANY_PAGES"  # 413
    UNSUPPORTED_FILE = "UNSUPPORTED_FILE"  # 415
    BUSY = "BUSY"  # 429
    UNAVAILABLE = "UNAVAILABLE"  # 503
    EXPLAIN_UNAVAILABLE = "EXPLAIN_UNAVAILABLE"  # 503 (explain endpoint)
    # inside a job with status=failed
    NO_TEXT_FOUND = "NO_TEXT_FOUND"
    OCR_FAILED = "OCR_FAILED"
    TIMEOUT = "TIMEOUT"
    INTERNAL_ERROR = "INTERNAL_ERROR"


class JobError(BaseModel):
    """Error inside a finished job (status=failed)."""

    code: ErrorCode
    message: str
    retryable: bool


class HttpErrorBody(BaseModel):
    code: ErrorCode
    message: str
    request_id: str | None = None
    retryable: bool = False


class ErrorResponse(BaseModel):
    """Shape of every HTTP error returned by this service (section 6.4)."""

    error: HttpErrorBody


class DocumentInfo(BaseModel):
    pages: int
    language: str
    extraction_method: ExtractionMethod
    raw_text: str  # internal storage only, never shown to the patient
    quality_score: float = Field(ge=0, le=1)


class IdentityCheck(BaseModel):
    name_in_report: str | None = None


class ReportInfo(BaseModel):
    report_type: ReportType
    report_date: date | None = None
    facility_name: str | None = None
    identity_check: IdentityCheck | None = None


class Observation(BaseModel):
    """One lab result row (extract output)."""

    name_original: str
    test_id: str | None = None
    value_numeric: float | None = None
    value_text: str | None = None
    unit_original: str | None = None
    value_std: float | None = None
    unit_std: str | None = None
    ref_range_text: str | None = None
    ref_low: float | None = None
    ref_high: float | None = None
    flag: Flag = Flag.undetermined
    grounded: bool = True


class RadiologyResult(BaseModel):
    modality: str | None = None
    body_part: str | None = None
    findings: str | None = None
    impression: str | None = None


class ExtractJobCreated(BaseModel):
    job_id: str
    request_id: str
    status: JobStatus = JobStatus.processing
    contract_version: str


class ExtractResult(BaseModel):
    job_id: str
    request_id: str
    status: JobStatus
    error: JobError | None = None
    contract_version: str
    model_version: str
    prompt_version: str
    dictionary_version: str
    document: DocumentInfo | None = None
    report: ReportInfo | None = None
    observations: list[Observation] = Field(default_factory=list)  # empty for radiology
    radiology: RadiologyResult | None = None  # null for laboratory
    explainable: bool
    warnings: list[str] = Field(default_factory=list)


# ---------- explain ----------
class ExplainStatus(str, Enum):
    ok = "ok"
    insufficient_data = "insufficient_data"


class ExplainObservation(BaseModel):
    observation_id: str = Field(min_length=1, max_length=128)
    test_id: str | None = None
    name: str
    value: float | str
    unit: str | None = None
    ref_range_text: str | None = None
    flag: Flag


class ExplainRadiology(BaseModel):
    body_part: str | None = None
    findings: str | None = None
    impression: str | None = None


class ExplainRequest(BaseModel):
    request_id: str = Field(min_length=1, max_length=128)
    language: Literal["ar", "en"] = "ar"
    report_type: ReportType
    observations: list[ExplainObservation] = Field(default_factory=list, max_length=100)
    radiology: ExplainRadiology | None = None

    @model_validator(mode="after")
    def _check_payload(self) -> "ExplainRequest":
        if len({item.observation_id for item in self.observations}) != len(self.observations):
            raise ValueError("observation_id values must be unique")
        if self.report_type is ReportType.radiology:
            if self.radiology is None:
                raise ValueError("radiology is required for radiology reports")
            if self.observations:
                raise ValueError("radiology reports must not include observations")
        elif self.radiology is not None:
            raise ValueError("laboratory reports must not include radiology data")
        return self


class ExplanationItem(BaseModel):
    observation_id: str
    text: str


class ExplainResponse(BaseModel):
    request_id: str
    status: ExplainStatus
    explanations: list[ExplanationItem] = Field(default_factory=list)
    overall_summary: str | None = None
    disclaimer: str | None = None
    message: str | None = None  # only when status = insufficient_data
    contract_version: str
    model_version: str
    prompt_version: str


class HealthResponse(BaseModel):
    status: Literal["ok"] = "ok"
    contract_version: str
    model_version: str
