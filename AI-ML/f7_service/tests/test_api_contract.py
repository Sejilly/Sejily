"""HTTP-level contract checks: ids are dynamic, errors have one shape, 500 is contract-shaped."""
import uuid

from tests.pdf_utils import make_pdf
from tests.test_api import DemoLLM, _post


def test_ids_are_generated_per_job_and_request_id_is_echoed_exactly(make_client, monkeypatch):
    from app.routers import documents
    monkeypatch.setattr(documents, "get_llm_client", lambda _: DemoLLM())
    client = make_client()
    upper = str(uuid.uuid4()).upper()                       # backend may send any UUID spelling
    first = _post(client, rid=upper).json()
    second = _post(client, rid=str(uuid.uuid4())).json()
    assert first["request_id"] == upper
    assert first["job_id"] != second["job_id"]
    assert len(first["job_id"]) >= 16 and first["job_id"] != "j_123"


def test_invalid_request_id_is_a_contract_400(make_client):
    response = _post(make_client(), rid="not-a-uuid")
    assert response.status_code == 400
    assert response.json()["error"]["code"] == "INVALID_REQUEST"
    assert response.json()["error"]["retryable"] is False


def test_unexpected_exception_returns_contract_shaped_500(make_client, monkeypatch):
    from fastapi.testclient import TestClient
    from app.routers import documents

    def boom(_):
        raise RuntimeError("bug")
    monkeypatch.setattr(documents, "read_pdf", boom)
    client = make_client()
    client = TestClient(client.app, raise_server_exceptions=False)
    response = _post(client, content=make_pdf("Hemoglobin 10.2 g/dL 12 - 16"))
    assert response.status_code == 500
    body = response.json()["error"]
    assert body["code"] == "INTERNAL_ERROR" and body["retryable"] is True


def test_every_response_carries_versions(make_client, monkeypatch):
    from app.routers import documents
    monkeypatch.setattr(documents, "get_llm_client", lambda _: DemoLLM())
    client = make_client()
    job = _post(client).json()
    result = client.get("/v1/documents/extract/" + job["job_id"]).json()
    for key in ("contract_version", "model_version", "prompt_version", "dictionary_version"):
        assert result[key]
    assert "identity_check" not in (result["report"] or {})
    assert result["radiology"] is None and isinstance(result["observations"], list)
