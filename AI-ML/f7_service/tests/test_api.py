import uuid

import pymupdf as fitz
import pytest

def _pdf_bytes(pages=1):
    doc = fitz.open()
    for _ in range(pages):
        doc.new_page()
    data = doc.tobytes()
    doc.close()
    return data


PDF = _pdf_bytes(2)
PNG = b"\x89PNG\r\n\x1a\n" + b"0" * 16
URL = "/v1/documents/extract"
EXPLAIN = "/v1/observations/explain"
LAB_PAYLOAD = {
    "request_id": "c2b7", "language": "ar", "report_type": "laboratory",
    "observations": [{"observation_id": "obs_101", "test_id": "hba1c", "name": "HbA1c", "value": 8.2, "unit": "%",
                      "ref_range_text": "4.0 - 5.6", "flag": "high"}],
}


def _post(client, name="cbc_report.pdf", content=PDF, hint="laboratory", headers=None, rid=None, **form):
    data = {"request_id": rid or str(uuid.uuid4()), "report_type_hint": hint, **form}
    return client.post(URL, files={"file": (name, content, "application/pdf")},
                       data=data, headers=headers or {})


def _result(client, **kwargs):
    job = _post(client, **kwargs)
    assert job.status_code == 202, job.text
    return client.get(f"{URL}/{job.json()['job_id']}").json()


def test_health(make_client):
    body = make_client().get("/health").json()
    assert body["status"] == "ok" and body["contract_version"] == "0.2"


def test_post_returns_202_with_contract_version(make_client):
    res = _post(make_client())
    assert res.status_code == 202
    assert res.json()["status"] == "processing" and res.json()["contract_version"] == "0.2"


def test_lab_success(make_client):
    res = _result(make_client())
    assert res["status"] == "success" and res["explainable"] is True
    assert res["report"]["report_type"] == "laboratory" and res["radiology"] is None
    assert len(res["observations"]) == 4
    hb = res["observations"][0]
    assert hb["flag"] == "low" and hb["ref_range_text"] == "12 - 16"
    assert "ref_range_missing:WBC" in res["warnings"]
    for key in ("contract_version", "model_version", "prompt_version", "dictionary_version"):
        assert res[key]


def test_processing_state(make_client):
    res = _result(make_client(mock_processing_seconds=60))
    assert res["status"] == "processing" and res["explainable"] is False and res["document"] is None


def test_radiology_by_hint(make_client):
    res = _result(make_client(), name="scan.pdf", hint="radiology")
    assert res["radiology"]["body_part"] == "Chest" and res["observations"] == []
    assert res["explainable"] is True and "type_mismatch" not in res["warnings"]


def test_type_mismatch_warning(make_client):
    res = _result(make_client(), name="chest_xray.pdf", hint="laboratory")
    assert "type_mismatch" in res["warnings"]


def test_body_part_hint_mismatch(make_client):
    res = _result(make_client(), hint="radiology", body_part_hint="Knee")
    assert "hint_mismatch:body_part" in res["warnings"]


@pytest.mark.parametrize("name,code,retryable", [
    ("notext.pdf", "NO_TEXT_FOUND", False), ("ocrfail.pdf", "OCR_FAILED", True),
    ("timeout.pdf", "TIMEOUT", True), ("internal.pdf", "INTERNAL_ERROR", True)])
def test_job_failures(make_client, name, code, retryable):
    res = _result(make_client(), name=name)
    assert res["status"] == "failed" and res["document"] is None and res["explainable"] is False
    assert res["error"] == {"code": code, "message": res["error"]["message"], "retryable": retryable}


def test_low_confidence(make_client):
    res = _result(make_client(), name="lowconf.pdf")
    assert res["status"] == "low_confidence" and res["explainable"] is False
    assert res["document"]["quality_score"] < 0.80


def test_success_but_not_explainable(make_client):
    res = _result(make_client(), name="noexplain.pdf")
    assert res["status"] == "success" and res["explainable"] is False
    assert res["observations"][0]["grounded"] is False


@pytest.mark.parametrize("name,status,code", [("busy.pdf", 429, "BUSY"),
                                              ("unavailable.pdf", 503, "UNAVAILABLE")])
def test_http_failures_are_retryable(make_client, name, status, code):
    res = _post(make_client(), name=name)
    err = res.json()["error"]
    assert res.status_code == status and err["code"] == code and err["retryable"] is True
    assert err["request_id"]
    assert res.headers["retry-after"] == "5"


def test_header_overrides_filename(make_client):
    res = _result(make_client(), headers={"X-Mock-Scenario": "radiology_success"})
    assert res["radiology"] is not None


def test_rejects_non_pdf(make_client):
    res = _post(make_client(), content=b"hello")
    assert res.status_code == 415 and res.json()["error"]["code"] == "UNSUPPORTED_FILE"


def test_rejects_malformed_pdf(make_client):
    res = _post(make_client(), content=b"%PDF-1.4\\nnot a valid pdf")
    assert res.status_code == 415 and res.json()["error"]["code"] == "UNSUPPORTED_FILE"


def test_rejects_more_than_20_pages(make_client):
    res = _post(make_client(), content=_pdf_bytes(21))
    assert res.status_code == 413 and res.json()["error"]["code"] == "TOO_MANY_PAGES"


def test_png_accepted_only_when_configured(make_client):
    assert _post(make_client(), content=PNG).status_code == 415
    assert _post(make_client(allowed_file_types=["pdf", "png"]), content=PNG).status_code == 415


def test_file_too_large(make_client):
    res = _post(make_client(max_file_size_bytes=10))
    assert res.status_code == 413 and res.json()["error"]["code"] == "FILE_TOO_LARGE"


def test_same_request_id_same_job(make_client):
    client, rid = make_client(), str(uuid.uuid4())
    assert _post(client, rid=rid).json()["job_id"] == _post(client, rid=rid).json()["job_id"]


def test_extraction_concurrency_is_limited_to_two(make_client):
    client = make_client(mock_processing_seconds=60)
    assert _post(client).status_code == 202
    assert _post(client).status_code == 202
    busy = _post(client)
    assert busy.status_code == 429 and busy.json()["error"]["code"] == "BUSY"
    assert busy.headers["retry-after"] == "5"


def test_job_not_found(make_client):
    res = make_client().get(f"{URL}/nope")
    assert res.status_code == 404 and res.json()["error"]["code"] == "JOB_NOT_FOUND"


def test_missing_report_type_hint_is_400(make_client):
    res = make_client().post(URL, files={"file": ("a.pdf", PDF, "application/pdf")},
                             data={"request_id": str(uuid.uuid4())})
    assert res.status_code == 400 and res.json()["error"]["code"] == "INVALID_REQUEST"


def test_bad_request_id_is_400(make_client):
    assert _post(make_client(), rid="not-a-uuid").status_code == 400


def test_api_key(make_client):
    client = make_client(api_key="secret")
    assert _post(client).status_code == 401
    assert _post(client, headers={"X-API-Key": "secret"}).status_code == 202
    assert client.get("/health").status_code == 200


def test_explain_ok(make_client):
    res = make_client().post(EXPLAIN, json=LAB_PAYLOAD)
    body = res.json()
    assert res.status_code == 200 and body["status"] == "ok"
    assert body["explanations"][0]["observation_id"] == "obs_101" and body["overall_summary"]
    assert body["disclaimer"] == "هذا الشرح للتوعية ولا يغني عن استشارة طبيبك"


def test_explain_insufficient_data(make_client):
    res = make_client().post(EXPLAIN, json={**LAB_PAYLOAD, "observations": []})
    body = res.json()
    assert res.status_code == 200 and body["status"] == "insufficient_data"
    assert body["message"] and body["explanations"] == [] and body["disclaimer"] is None


def test_explain_rejects_more_than_100_observations(make_client):
    observation = {"observation_id": "obs", "name": "Test", "value": 1, "flag": "normal"}
    res = make_client().post(EXPLAIN, json={**LAB_PAYLOAD, "observations": [observation] * 101})
    assert res.status_code == 400 and res.json()["error"]["code"] == "INVALID_REQUEST"


def test_explain_rate_limit_is_five_per_minute(make_client):
    client = make_client()
    for _ in range(5):
        assert client.post(EXPLAIN, json=LAB_PAYLOAD).status_code == 200
    limited = client.post(EXPLAIN, json=LAB_PAYLOAD)
    assert limited.status_code == 429
    assert limited.json()["error"]["code"] == "BUSY"
    assert limited.headers["retry-after"]


def test_explain_technical_failure(make_client):
    res = make_client().post(EXPLAIN, json=LAB_PAYLOAD, headers={"X-Mock-Scenario": "technical_failure"})
    err = res.json()["error"]
    assert res.status_code == 503 and err["code"] == "EXPLAIN_UNAVAILABLE"
    assert err["retryable"] is True and err["request_id"] == "c2b7"
    assert res.headers["retry-after"] == "5"


def test_explain_radiology(make_client):
    payload = {"request_id": "e2", "report_type": "radiology",
               "radiology": {"impression": "Mild cardiomegaly."}}
    body = make_client().post(EXPLAIN, json=payload).json()
    assert body["status"] == "ok" and body["explanations"] == []
    assert "Mild cardiomegaly." in body["overall_summary"]


def test_explain_radiology_without_radiology_is_400(make_client):
    res = make_client().post(EXPLAIN, json={"request_id": "e3", "report_type": "radiology"})
    assert res.status_code == 400 and res.json()["error"]["code"] == "INVALID_REQUEST"
