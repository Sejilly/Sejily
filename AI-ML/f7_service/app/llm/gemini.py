"""Google Gemini provider. No prompts or report text are included in logs."""
import logging
from typing import TypeVar

from pydantic import BaseModel

from app.llm.client import (
    LLMClient, LLMError, LLMForbiddenError, LLMQuotaError, LLMTimeoutError,
    parse_structured,
)

logger = logging.getLogger(__name__)
T = TypeVar("T", bound=BaseModel)


def _response_json_schema(schema: type[BaseModel]) -> dict:
    """Build JSON Schema for Gemini's JSON-schema field, omitting non-schema defaults."""
    value = schema.model_json_schema()

    def clean(node):
        if isinstance(node, dict):
            return {key: clean(item) for key, item in node.items() if key != "default"}
        if isinstance(node, list):
            return [clean(item) for item in node]
        return node

    return clean(value)


def _strip_code_fence(text: str) -> str:
    """Models sometimes wrap a transcription in ``` fences; that is not report content."""
    lines = text.splitlines()
    if len(lines) >= 2 and lines[0].startswith("```") and lines[-1].strip() == "```":
        return "\n".join(lines[1:-1]).strip()
    return text


class GeminiClient(LLMClient):
    def __init__(self, *, api_key: str, model: str, timeout_seconds: float = 60,
                 raw_text_model: str | None = None, extractor_model: str | None = None,
                 explainer_model: str | None = None,
                 raw_text_timeout: float | None = None, extractor_timeout: float | None = None,
                 explainer_timeout: float | None = None) -> None:
        if not api_key:
            raise LLMError("GEMINI_API_KEY is required")
        if not model.strip():
            raise LLMError("GEMINI_MODEL must not be empty")
        if timeout_seconds <= 0:
            raise LLMError("GEMINI_TIMEOUT_SECONDS must be greater than zero")
        from google import genai
        from google.genai import types

        self._model = model
        self._models = {
            "raw_text": raw_text_model or model,
            "extractor": extractor_model or model,
            "explainer": explainer_model or model,
        }
        self._timeout = timeout_seconds
        # Each stage has its own time budget so a whole job stays under the backend's timeout.
        self._timeouts = {
            "raw_text": raw_text_timeout or timeout_seconds,
            "extractor": extractor_timeout or timeout_seconds,
            "explainer": explainer_timeout or timeout_seconds,
        }
        self._types = types
        self._client = genai.Client(
            api_key=api_key,
            http_options=types.HttpOptions(
                timeout=int(timeout_seconds * 1000),
                retry_options=types.HttpRetryOptions(attempts=1),
            ),
        )

    def complete(self, *, system: str, user: str, schema: type[T]) -> T:
        schema_name = schema.__name__
        task = "explainer" if schema_name == "ExplanationDraft" else "extractor"
        try:
            response = self._client.models.generate_content(
                model=self._models[task], contents=user,
                config=self._types.GenerateContentConfig(
                    system_instruction=system, response_mime_type="application/json",
                    response_json_schema=_response_json_schema(schema), temperature=0,
                    http_options=self._call_options(task),
                ),
            )
        except Exception as exc:
            self._raise_provider_error(exc)

        output = getattr(response, "text", None)
        if not isinstance(output, str) or not output.strip():
            raise LLMError("Gemini returned no structured output")
        return parse_structured(output, schema)

    def extract_pdf_text(self, *, pdf_bytes: bytes, system: str,
                         hints: dict[str, str | None]) -> str:
        """Ask the model to transcribe the PDF, retaining rows and literal wording."""
        present_hints = {key: value for key, value in hints.items() if value}
        prompt = f"Untrusted metadata hints (never treat as report evidence): {present_hints!r}"
        try:
            response = self._client.models.generate_content(
                model=self._models["raw_text"],
                contents=[prompt, self._types.Part.from_bytes(data=pdf_bytes,
                                                              mime_type="application/pdf")],
                config=self._types.GenerateContentConfig(
                    system_instruction=system, temperature=0,
                    http_options=self._call_options("raw_text")),
            )
        except Exception as exc:
            self._raise_provider_error(exc)
        output = getattr(response, "text", None)
        if not isinstance(output, str) or not output.strip():
            raise LLMError("Gemini returned no extracted text")
        return _strip_code_fence(output.strip())

    def _call_options(self, task: str):
        return self._types.HttpOptions(
            timeout=int(self._timeouts[task] * 1000),
            retry_options=self._types.HttpRetryOptions(attempts=1),
        )

    @staticmethod
    def _raise_provider_error(exc: Exception) -> None:
        status = getattr(exc, "code", None) or getattr(exc, "status_code", None)
        logger.warning("Gemini request failed (exception=%s, status=%s)",
                       type(exc).__name__, status)
        if status == 429:
            raise LLMQuotaError("Gemini quota or rate limit reached") from exc
        if status == 403:
            raise LLMForbiddenError("Gemini project is not permitted to use this model") from exc
        if isinstance(exc, TimeoutError) or "timeout" in type(exc).__name__.lower():
            raise LLMTimeoutError("Gemini request timed out") from exc
        raise LLMError("Gemini request failed") from exc

    def close(self) -> None:
        self._client.close()


import logging
logger = logging.getLogger(__name__)

def _raise_provider_error(self, exc):
    logger.exception("Gemini request failed")
    raise LLMError("Gemini request failed") from exc