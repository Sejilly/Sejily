"""Application settings, loaded from environment variables / .env (prefix F7_)."""
from functools import lru_cache

from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    """All tunable values live here; nothing is hardcoded in the code."""

    model_config = SettingsConfigDict(env_file=".env", env_prefix="F7_", extra="ignore")

    service_name: str = "sejily-f7-ai"
    contract_version: str = "0.2"
    extractor_model_version: str = "mock-extractor-0.1"
    explainer_model_version: str = "mock-explainer-0.1"
    prompt_version: str = "mock-p-0.1"
    dictionary_version: str = "mock-d-0.1"
    log_level: str = "INFO"
    api_key: str = ""
    allowed_file_types: list[str] = ["pdf"]
    max_file_size_bytes: int = 10 * 1024 * 1024
    max_pdf_pages: int = 20
    extraction_concurrency: int = 2
    explanation_requests_per_minute: int = 5
    mock_processing_seconds: float = 4.0


@lru_cache
def get_settings() -> Settings:
    """Return a cached Settings instance (overridable in tests)."""
    return Settings()
