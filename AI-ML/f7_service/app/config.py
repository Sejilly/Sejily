"""Application settings, loaded from environment variables / .env (prefix F7_)."""
from functools import lru_cache

from pydantic import Field, field_validator
from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    """All tunable values live here; nothing is hardcoded in the code."""

    model_config = SettingsConfigDict(
        env_file=".env", env_prefix="F7_", extra="ignore", populate_by_name=True,
    )

    service_name: str = "sejily-f7-ai"
    contract_version: str = "0.2"
    prompt_version: str = "p-0.4"
    dictionary_version: str = "d-0.1"
    log_level: str = "INFO"
    api_key: str = ""
    allowed_file_types: list[str] = ["pdf"]
    max_file_size_bytes: int = 10 * 1024 * 1024
    max_pdf_pages: int = 20
    extraction_concurrency: int = 2
    explanation_requests_per_minute: int = 5
    gemini_api_key: str = Field(default="", validation_alias="GEMINI_API_KEY")
    llm_provider: str = Field(default="gemini", validation_alias="LLM_PROVIDER")
    raw_text_provider: str = Field(default="gemini", validation_alias="RAW_TEXT_PROVIDER")
    gemini_model: str = Field(default="gemini-3.1-flash-lite", validation_alias="GEMINI_MODEL")
    raw_text_model: str = Field(default="", validation_alias="RAW_TEXT_MODEL")
    extractor_model: str = Field(default="", validation_alias="EXTRACTOR_MODEL")
    explainer_model: str = Field(default="", validation_alias="EXPLAINER_MODEL")
    # Per-stage provider timeouts. Worst case for one extraction job is
    # raw_text + extractor (40 + 30 = 70 s) < JOB_TIMEOUT_SECONDS (80) < backend timeout (90).
    gemini_timeout_seconds: float = Field(default=45.0, gt=0,
                                          validation_alias="GEMINI_TIMEOUT_SECONDS")
    raw_text_timeout_seconds: float = Field(default=40.0, gt=0,
                                            validation_alias="RAW_TEXT_TIMEOUT_SECONDS")
    extractor_timeout_seconds: float = Field(default=30.0, gt=0,
                                             validation_alias="EXTRACTOR_TIMEOUT_SECONDS")
    explainer_timeout_seconds: float = Field(default=45.0, gt=0,
                                             validation_alias="EXPLAINER_TIMEOUT_SECONDS")
    # Internal limit for one extraction job (must stay below the backend's 90 s timeout).
    job_timeout_seconds: float = Field(default=80.0, gt=0, validation_alias="JOB_TIMEOUT_SECONDS")
    # Finished jobs (and the raw_text inside them) are purged from memory after this long.
    job_ttl_seconds: int = Field(default=24 * 3600, gt=0, validation_alias="JOB_TTL_SECONDS")
    gemini_synthetic_demo_only: bool = Field(default=False,
                                             validation_alias="GEMINI_SYNTHETIC_DEMO_ONLY")
    # Threshold for text-layer PDFs; OCR uses its own when set, otherwise this one.
    low_confidence_threshold: float = Field(default=0.80, ge=0, le=1,
                                            validation_alias="LOW_CONFIDENCE_THRESHOLD")
    # pypdf often garbles Arabic (reversed / presentation-form letters). If more than this share of
    # the letters in a text layer is Arabic, the PDF is read visually by Gemini instead.
    # 1.0 disables the rule (always trust the text layer).
    text_layer_arabic_max_share: float = Field(
        default=0.10, ge=0, le=1, validation_alias="TEXT_LAYER_ARABIC_MAX_SHARE")
    low_confidence_threshold_ocr: float | None = Field(
        default=None, ge=0, le=1, validation_alias="LOW_CONFIDENCE_THRESHOLD_OCR")
    # Gemini reports no OCR confidence: this fixed prior is NOT a measurement.
    ocr_quality_prior: float = Field(default=0.85, ge=0, le=1, validation_alias="OCR_QUALITY_PRIOR")
    ocr_language: str = Field(default="ara+eng", validation_alias="OCR_LANGUAGE")
    ocr_dpi: int = Field(default=300, gt=0, validation_alias="OCR_DPI")
    ocr_min_text_chars: int = Field(default=30, ge=1, validation_alias="OCR_MIN_TEXT_CHARS")
    poppler_path: str | None = Field(default=None, validation_alias="POPPLER_PATH")
    tesseract_cmd: str | None = Field(default=None, validation_alias="F7_TESSERACT_CMD")

    @field_validator("low_confidence_threshold_ocr", mode="before")
    @classmethod
    def _blank_means_unset(cls, value):
        """`LOW_CONFIDENCE_THRESHOLD_OCR=` (empty) in .env means: use the general threshold."""
        return None if isinstance(value, str) and not value.strip() else value

    def threshold_for(self, extraction_method: str) -> float:
        if extraction_method == "ocr" and self.low_confidence_threshold_ocr is not None:
            return self.low_confidence_threshold_ocr
        return self.low_confidence_threshold


@lru_cache
def get_settings() -> Settings:
    """Return a cached Settings instance (overridable in tests)."""
    return Settings()
