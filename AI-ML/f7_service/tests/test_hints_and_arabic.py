import uuid

import pytest

from app.ingestion.pdf_reader import PdfText
from app.ingestion.text import GeminiPdfTextExtractor, arabic_share
from tests.pdf_utils import make_pdf
from tests.test_api import DemoLLM

ENGLISH = "Hemoglobin | 10.2 | g/dL | 12 - 16\nWBC | 7.1 | 10^3/uL | 4.0 - 11.0\nPlatelet | 250 | 10^3/uL | 150 - 450"
ARABIC = "الهيموجلوبين | 10.2 | g/dL | 12 - 16\nكرات الدم البيضاء | 7.1 | 10^3/uL | 4.0 - 11.0\nالصفائح | 250 | 10^3/uL"


def _post(client, **extra):
    data = {"request_id": str(uuid.uuid4()), "report_type_hint": "laboratory", **extra}
    return client.post("/v1/documents/extract", data=data,
                       files={"file": ("document.pdf", make_pdf(ENGLISH), "application/pdf")})


@pytest.mark.parametrize("value", ["", "  ", "null", "None"])
def test_optional_hints_may_be_empty_or_null_text(make_client, monkeypatch, value):
    from app.routers import documents
    monkeypatch.setattr(documents, "get_llm_client", lambda _: DemoLLM())
    client = make_client()
    response = _post(client, exam_name_hint=value, body_part_hint=value, procedure_date_hint=value)
    assert response.status_code == 202


def test_a_real_but_malformed_date_is_still_rejected(make_client):
    response = _post(make_client(), procedure_date_hint="tomorrow morning")
    assert response.status_code == 400 and response.json()["error"]["code"] == "INVALID_REQUEST"


class FakeVisionLLM:
    def __init__(self):
        self.calls = 0

    def extract_pdf_text(self, **kwargs):
        self.calls += 1
        return "VISION " + ENGLISH


def _extract(text, **kw):
    llm = FakeVisionLLM()
    parsed = PdfText(1, text, "text_layer", [], [text])
    result = GeminiPdfTextExtractor(llm, **kw).extract(
        pdf_bytes=b"", parsed=parsed, report_type="laboratory", hints={})
    return result, llm


def test_english_text_layer_is_used_directly():
    result, llm = _extract(ENGLISH, arabic_max_share=0.10)
    assert result.method == "text_layer" and llm.calls == 0


def test_arabic_heavy_text_layer_goes_to_gemini():
    assert arabic_share(ARABIC) > 0.10
    result, llm = _extract(ARABIC, arabic_max_share=0.10)
    assert result.method == "ocr" and llm.calls == 1


def test_arabic_rule_can_be_disabled():
    result, llm = _extract(ARABIC, arabic_max_share=1.0)
    assert result.method == "text_layer" and llm.calls == 0
