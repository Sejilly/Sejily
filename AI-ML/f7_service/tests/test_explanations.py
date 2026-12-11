import json

import pytest
from pydantic import ValidationError

from app.config import Settings
from app.explanations import DISCLAIMER, build_explanation
from app.extraction.schemas import ExplanationDraft
from app.llm.client import LLMError
from app.schemas import ExplainRequest
from tests.fakes import FakeLLMClient


def _payload():
    return ExplainRequest.model_validate({"request_id": "r", "language": "en", "report_type": "laboratory",
        "observations": [{"observation_id": "Opaque-ID", "name": "Hb", "value": 10.2,
                          "unit": "g/dL", "flag": "low"}]})


def test_original_ids_units_and_disclaimer_are_preserved():
    payload = _payload()
    fake = FakeLLMClient({"explanations": ["Hb result is 10.2 g/dL."], "overall_summary": "A supplied result is described."})
    result = build_explanation(payload, Settings(_env_file=None), fake)
    assert result.explanations[0].observation_id == "Opaque-ID"
    assert "10.2 g/dL" in result.explanations[0].text
    assert result.disclaimer == DISCLAIMER
    assert "Opaque-ID" not in fake.calls[0]["user"]


@pytest.mark.parametrize("draft", [
    {"explanations": [], "overall_summary": "Summary"},
    {"explanations": ["10.2 g/dL", "extra"], "overall_summary": "Summary"},
    {"explanations": ["Take this medication: 10.2 g/dL"], "overall_summary": "Summary"},
])
def test_missing_extra_or_unsafe_drafts_are_rejected(draft):
    with pytest.raises(LLMError):
        build_explanation(_payload(), Settings(_env_file=None), FakeLLMClient(draft))


def test_insufficient_data_does_not_need_provider():
    payload = ExplainRequest.model_validate({"request_id": "r", "report_type": "laboratory", "observations": []})
    result = build_explanation(payload, Settings(_env_file=None), None)
    assert result.status.value == "insufficient_data" and result.explanations == []


@pytest.mark.parametrize("patch", [
    {"report_type": "radiology", "radiology": {"findings": "Clear"},
     "observations": [{"observation_id": "id", "name": "Hb", "value": 1, "flag": "normal"}]},
    {"report_type": "laboratory", "radiology": {"findings": "Clear"}},
    {"report_type": "laboratory", "observations": [
        {"observation_id": "same", "name": "Hb", "value": 1, "flag": "normal"},
        {"observation_id": "same", "name": "WBC", "value": 2, "flag": "normal"}]},
])
def test_explain_rejects_payloads_that_violate_contract(patch):
    body = {"request_id": "r", "report_type": "laboratory", "observations": []}
    body.update(patch)
    with pytest.raises(ValidationError):
        ExplainRequest.model_validate(body)
