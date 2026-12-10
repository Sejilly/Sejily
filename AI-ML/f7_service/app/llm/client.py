"""LLM access behind one tiny interface, so the provider/model is just config."""
import json
import logging
import re
from typing import Protocol

logger = logging.getLogger(__name__)


class LLMError(Exception):
    """The LLM call failed or returned something that is not a JSON object."""


class LLMClient(Protocol):
    """Anything that can turn (system, user) prompts into a JSON object."""

    def complete_json(self, *, system: str, user: str) -> dict: ...


def parse_json_object(text: str) -> dict:
    """Parse a JSON object from a model reply (tolerates ``` fences / extra prose)."""
    cleaned = re.sub(r"^```(?:json)?\s*|\s*```$", "", text.strip())
    try:
        obj = json.loads(cleaned)
    except json.JSONDecodeError:
        start, end = cleaned.find("{"), cleaned.rfind("}")
        if start == -1 or end <= start:
            raise LLMError("no JSON object in model reply") from None
        try:
            obj = json.loads(cleaned[start : end + 1])
        except json.JSONDecodeError as exc:
            raise LLMError("model reply is not valid JSON") from exc
    if not isinstance(obj, dict):
        raise LLMError("model reply is JSON but not an object")
    return obj


class FakeLLMClient:
    """Returns a fixed reply. For tests and for building the pipeline offline."""

    def __init__(self, reply: dict | str) -> None:
        self._reply = reply
        self.calls: list[dict[str, str]] = []

    def complete_json(self, *, system: str, user: str) -> dict:
        self.calls.append({"system": system, "user": user})
        return parse_json_object(self._reply) if isinstance(self._reply, str) else self._reply


class OpenAICompatibleClient:
    """Works with any server exposing an OpenAI-style chat API (Groq, Ollama, ...).

    Needs `pip install openai`. Verify base_url / model names in the provider docs.
    """

    def __init__(
        self,
        *,
        base_url: str,
        api_key: str,
        model: str,
        timeout_s: float = 60.0,
        temperature: float = 0.0,
    ) -> None:
        from openai import OpenAI  # lazy import: tests do not need it

        self._client = OpenAI(base_url=base_url, api_key=api_key, timeout=timeout_s)
        self._model = model
        self._temperature = temperature

    def complete_json(self, *, system: str, user: str) -> dict:
        try:
            response = self._client.chat.completions.create(
                model=self._model,
                temperature=self._temperature,
                messages=[
                    {"role": "system", "content": system},
                    {"role": "user", "content": user},
                ],
            )
        except Exception as exc:  # network / auth / rate-limit errors differ per provider
            logger.warning("llm call failed: %s", type(exc).__name__)
            raise LLMError("llm call failed") from exc
        return parse_json_object(response.choices[0].message.content or "")
