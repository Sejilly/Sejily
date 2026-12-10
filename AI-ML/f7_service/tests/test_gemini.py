from types import SimpleNamespace

import pytest

from app.extraction.schemas import LabLLMOutput
from app.llm.client import LLMError
from app.llm.gemini import GeminiClient


class Models:
    def __init__(self, response):
        self.response = response
        self.kwargs = None

    def generate_content(self, **kwargs):
        self.kwargs = kwargs
        return self.response


class FakeSdkClient:
    def __init__(self, response):
        self.models = Models(response)
        self.closed = False

    def close(self):
        self.closed = True


def test_gemini_uses_structured_json(monkeypatch):
    sdk = FakeSdkClient(SimpleNamespace(text='{"observations": []}'))
    monkeypatch.setattr("google.genai.Client", lambda **kwargs: sdk)
    provider = GeminiClient(api_key="test-secret", model="test-model")
    parsed = provider.complete(system="rules", user="synthetic report", schema=LabLLMOutput)
    assert parsed.observations == []
    assert sdk.models.kwargs["config"].response_mime_type == "application/json"
    response_schema = sdk.models.kwargs["config"].response_json_schema
    assert response_schema["$defs"]["RawObservation"]["additionalProperties"] is False
    assert "default" not in str(response_schema)
    provider.close()
    assert sdk.closed


def test_malformed_output_is_rejected_without_content_in_error(monkeypatch):
    sdk = FakeSdkClient(SimpleNamespace(text="patient secret, not json"))
    monkeypatch.setattr("google.genai.Client", lambda **kwargs: sdk)
    provider = GeminiClient(api_key="test-secret", model="test-model")
    with pytest.raises(LLMError) as err:
        provider.complete(system="rules", user="patient secret", schema=LabLLMOutput)
    assert "patient secret" not in str(err.value)
    assert "test-secret" not in str(err.value)
