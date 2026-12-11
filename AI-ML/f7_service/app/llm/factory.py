"""Single provider selection point used by API routes."""
from app.config import Settings
from app.llm.client import LLMClient, LLMError
from app.llm.gemini import GeminiClient


def get_llm_client(settings: Settings) -> LLMClient:
    provider = settings.llm_provider.strip().lower()
    if provider != "gemini":
        raise LLMError(f"Unsupported LLM_PROVIDER: {provider}")
    if not settings.gemini_synthetic_demo_only:
        raise LLMError("Gemini calls are disabled outside synthetic-only demo mode")
    if not settings.gemini_api_key:
        raise LLMError("GEMINI_API_KEY is not configured")
    default_model = settings.gemini_model
    return GeminiClient(
        api_key=settings.gemini_api_key,
        model=default_model,
        raw_text_model=settings.raw_text_model or default_model,
        extractor_model=settings.extractor_model or default_model,
        explainer_model=settings.explainer_model or default_model,
        timeout_seconds=settings.gemini_timeout_seconds,
        raw_text_timeout=settings.raw_text_timeout_seconds,
        extractor_timeout=settings.extractor_timeout_seconds,
        explainer_timeout=settings.explainer_timeout_seconds,
    )
