"""Small provider contract shared by Gemini and deterministic test doubles."""
import json
import logging
from typing import Protocol, TypeVar

from pydantic import BaseModel

logger = logging.getLogger(__name__)
T = TypeVar("T", bound=BaseModel)


class LLMError(Exception):
    """A provider error safe to map to an API contract error."""


class LLMQuotaError(LLMError):
    """The provider refused the request because a quota or rate limit was reached."""


class LLMForbiddenError(LLMError):
    """Provider project or model access is not allowed."""


class LLMTimeoutError(LLMError):
    """The provider request exceeded its configured timeout."""


class LLMClient(Protocol):
    def complete(self, *, system: str, user: str, schema: type[T]) -> T: ...

    def extract_pdf_text(self, *, pdf_bytes: bytes, system: str,
                         hints: dict[str, str | None]) -> str: ...



def parse_structured(text: str, schema: type[T]) -> T:
    """Strictly parse the complete JSON response; do not recover arbitrary prose."""
    try:
        value = json.loads(text)
        return schema.model_validate(value)
    except (json.JSONDecodeError, TypeError, ValueError) as exc:
        logger.warning("provider returned invalid structured output (%s)", type(exc).__name__)
        raise LLMError("provider returned invalid structured output") from exc


