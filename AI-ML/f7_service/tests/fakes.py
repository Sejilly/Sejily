"""Deterministic provider doubles used only by the test suite."""
from pydantic import BaseModel
from typing import TypeVar

from app.llm.client import parse_structured

T = TypeVar("T", bound=BaseModel)


class FakeLLMClient:
    def __init__(self, reply: dict | str | BaseModel) -> None:
        self._reply = reply
        self.calls: list[dict[str, str]] = []

    def complete(self, *, system: str, user: str, schema: type[T]) -> T:
        self.calls.append({"system": system, "user": user})
        if isinstance(self._reply, BaseModel):
            return schema.model_validate(self._reply.model_dump())
        if isinstance(self._reply, str):
            return parse_structured(self._reply, schema)
        return schema.model_validate(self._reply)

    def extract_pdf_text(self, *, pdf_bytes: bytes, system: str,
                         hints: dict[str, str | None]) -> str:
        raise AssertionError("FakeLLMClient has no PDF transcription fixture")
