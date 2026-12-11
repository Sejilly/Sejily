import pytest

from app.config import Settings
from app.llm.client import LLMError, LLMTimeoutError
from app.explanations import build_explanation
from app.schemas import ExplainRequest


def _payload(value=8.0, unit="%", language="ar"):
    return ExplainRequest.model_validate({
        "request_id": "r", "language": language, "report_type": "laboratory",
        "observations": [{"observation_id": "id-1", "name": "HbA1c", "value": value,
                          "unit": unit, "flag": "high"}]})


class Scripted:
    def __init__(self, *replies):
        self.replies, self.calls = list(replies), 0

    def complete(self, *, system, user, schema):
        self.calls += 1
        reply = self.replies.pop(0)
        if isinstance(reply, Exception):
            raise reply
        return schema.model_validate(reply)


def test_arabic_indic_digits_and_integer_form_of_value_are_accepted():
    llm = Scripted({"explanations": ["النتيجة ٨ %"], "overall_summary": "ملخص بسيط."})
    result = build_explanation(_payload(8.0), Settings(_env_file=None), llm)
    assert result.explanations[0].observation_id == "id-1"


def test_invalid_draft_is_retried_once_then_succeeds():
    llm = Scripted({"explanations": ["no value here %"], "overall_summary": "s"},
                   {"explanations": ["HbA1c is 8.0 %"], "overall_summary": "s"})
    assert build_explanation(_payload(language="en"), Settings(_env_file=None), llm).status.value == "ok"
    assert llm.calls == 2


def test_invalid_twice_fails_but_timeout_is_not_retried():
    bad = {"explanations": ["nothing"], "overall_summary": "s"}
    llm = Scripted(bad, bad)
    with pytest.raises(LLMError):
        build_explanation(_payload(language="en"), Settings(_env_file=None), llm)
    assert llm.calls == 2
    timeout = Scripted(LLMTimeoutError("slow"), bad)
    with pytest.raises(LLMTimeoutError):
        build_explanation(_payload(language="en"), Settings(_env_file=None), timeout)
    assert timeout.calls == 1
