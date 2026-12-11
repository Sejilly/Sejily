import json
import uuid

from app.extraction.schemas import ExplanationDraft, LabLLMOutput, RadiologyLLMOutput
from app.llm.client import LLMError
from tests.pdf_utils import make_pdf
from tests.fakes import FakeLLMClient

PDF_TEXT = "CBC Hemoglobin 10.2 g/dL 12 - 16"
PDF = make_pdf(PDF_TEXT)


class DemoLLM:
    def complete(self, *, system, user, schema):
        if schema is LabLLMOutput:
            return schema(observations=[{"name_original": "Hemoglobin", "value_raw": "10.2", "unit_original": "g/dL", "ref_range_text": "12 - 16"}])
        if schema is RadiologyLLMOutput:
            report = user.split("<untrusted_report_text>\n")[-1].split("\n</untrusted_report_text>")[0]
            return schema(findings=report if "Findings:" in report else None,
                          impression=report if "Impression:" in report else None,
                          body_part="Chest", modality="X-ray")
        if schema is ExplanationDraft:
            data = json.loads(user)
            vals = [f"{x['name']}: {x['value']} {x.get('unit') or ''}" for x in data.get("observations", [])]
            return schema(explanations=vals, overall_summary="The supplied report data is summarized.")
        raise AssertionError(schema)


def _post(client, content=PDF, report_type="laboratory", rid=None):
    return client.post("/v1/documents/extract", files={"file": ("document.pdf", content, "application/pdf")},
                       data={"request_id": rid or str(uuid.uuid4()), "report_type_hint": report_type})


def test_extract_success_and_job_not_found(make_client, monkeypatch):
    from app.routers import documents
    monkeypatch.setattr(documents, "get_llm_client", lambda _: DemoLLM())
    client = make_client()
    accepted = _post(client)
    assert accepted.status_code == 202
    result = client.get("/v1/documents/extract/" + accepted.json()["job_id"]).json()
    assert result["status"] == "success"
    assert result["observations"][0]["grounded"] is True
    assert client.get("/v1/documents/extract/missing").status_code == 404


def test_same_request_id_reuses_job_id(make_client, monkeypatch):
    from app.routers import documents
    monkeypatch.setattr(documents, "get_llm_client", lambda _: DemoLLM())
    client = make_client()
    rid = str(uuid.uuid4())
    first = _post(client, rid=rid).json()
    second = _post(client, rid=rid).json()
    assert first["job_id"] == second["job_id"]
    assert first["request_id"] == second["request_id"] == rid

    another = _post(client, rid=str(uuid.uuid4())).json()
    assert another["job_id"] != first["job_id"]


def test_rejects_invalid_and_oversized_page_count(make_client):
    client = make_client()
    assert _post(client, b"not pdf").status_code == 415
    from tests.pdf_utils import make_pdf
    too_many = _post(client, make_pdf("page", pages=21))
    assert too_many.status_code == 413 and too_many.json()["error"]["code"] == "TOO_MANY_PAGES"


def test_validation_errors_use_contract_400_and_keep_request_id(make_client):
    rid = str(uuid.uuid4())
    response = _post(make_client(), report_type="not-a-report-type", rid=rid)
    assert response.status_code == 400
    assert response.json()["error"]["code"] == "INVALID_REQUEST"
    assert response.json()["error"]["request_id"] == rid


def test_unconfigured_provider_returns_contract_503(make_client, monkeypatch):
    from app.routers import documents
    def unavailable(_):
        raise LLMError("provider disabled")
    monkeypatch.setattr(documents, "get_llm_client", unavailable)
    response = _post(make_client())
    assert response.status_code == 503
    assert response.json()["error"]["code"] == "UNAVAILABLE"
    assert response.headers["retry-after"] == "5"


def test_provider_failure_finishes_job_as_failed(make_client, monkeypatch):
    from app.routers import documents
    class BrokenLLM:
        def complete(self, **kwargs):
            raise LLMError("provider unavailable")
    monkeypatch.setattr(documents, "get_llm_client", lambda _: BrokenLLM())
    client = make_client()
    accepted = _post(client)
    result = client.get("/v1/documents/extract/" + accepted.json()["job_id"]).json()
    assert result["status"] == "failed"
    assert result["error"]["code"] == "INTERNAL_ERROR"
    assert result["error"]["retryable"] is True


def test_explain_maps_original_ids_and_insufficient_data(make_client, monkeypatch):
    from app.routers import observations
    monkeypatch.setattr(observations, "get_llm_client", lambda _: DemoLLM())
    client = make_client()
    body = {"request_id": "opaque", "language": "en", "report_type": "laboratory",
            "observations": [{"observation_id": "ID/unchanged", "name": "Hb", "value": 10.2,
                              "unit": "g/dL", "flag": "low"}]}
    response = client.post("/v1/observations/explain", json=body)
    assert response.status_code == 200
    assert response.json()["explanations"][0]["observation_id"] == "ID/unchanged"
    empty = client.post("/v1/observations/explain", json={**body, "observations": []})
    assert empty.json()["status"] == "insufficient_data"


def test_explanation_rate_limit_returns_429(make_client, monkeypatch):
    from app.routers import observations
    monkeypatch.setattr(observations, "get_llm_client", lambda _: DemoLLM())
    client = make_client()
    body = {"request_id": "r", "language": "en", "report_type": "laboratory",
            "observations": [{"observation_id": "id", "name": "Hb", "value": 10.2,
                              "unit": "g/dL", "flag": "low"}]}
    responses = [client.post("/v1/observations/explain", json=body) for _ in range(6)]
    assert all(response.status_code == 200 for response in responses[:5])
    assert responses[-1].status_code == 429
    assert responses[-1].json()["error"]["code"] == "BUSY"


def test_openapi_documents_contract_errors_and_upload_fields(make_client):
    schema = make_client().get("/openapi.json").json()
    operation = schema["paths"]["/v1/documents/extract"]["post"]
    responses = operation["responses"]
    assert "400" in responses and "422" not in responses
    upload_schema = schema["components"]["schemas"][
        "Body_create_extract_job_v1_documents_extract_post"
    ]
    assert set(upload_schema["properties"]) == {
        "file", "request_id", "report_type_hint", "exam_name_hint",
        "procedure_date_hint", "body_part_hint",
    }
