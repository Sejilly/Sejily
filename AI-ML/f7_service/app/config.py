"""Application settings, loaded from environment variables / .env (prefix F7_)."""
from functools import lru_cache

from pydantic import Field
from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    """All tunable values live here; nothing is hardcoded in the code."""

    model_config = SettingsConfigDict(
        env_file=".env", env_prefix="F7_", extra="ignore", populate_by_name=True,
    )

    service_name: str = "sejily-f7-ai"
    contract_version: str = "0.2"
    prompt_version: str = "p-0.2"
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
    gemini_timeout_seconds: float = Field(default=60.0, gt=0,
                                          validation_alias="GEMINI_TIMEOUT_SECONDS")
    gemini_synthetic_demo_only: bool = Field(default=False,
                                             validation_alias="GEMINI_SYNTHETIC_DEMO_ONLY")
    low_confidence_threshold: float = Field(default=0.80, ge=0, le=1,
                                            validation_alias="LOW_CONFIDENCE_THRESHOLD")
    ocr_language: str = Field(default="ara+eng", validation_alias="OCR_LANGUAGE")
    ocr_dpi: int = Field(default=300, gt=0, validation_alias="OCR_DPI")
    ocr_min_text_chars: int = Field(default=30, ge=1, validation_alias="OCR_MIN_TEXT_CHARS")
    poppler_path: str | None = Field(default=None, validation_alias="POPPLER_PATH")
    tesseract_cmd: str | None = Field(default=None, validation_alias="F7_TESSERACT_CMD")


@lru_cache
def get_settings() -> Settings:
    """Return a cached Settings instance (overridable in tests)."""
    return Settings()
