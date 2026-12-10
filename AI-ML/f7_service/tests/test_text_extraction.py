from app.ingestion.pdf_reader import PdfText
from app.ingestion.text import ExtractedText, GeminiPdfTextExtractor, is_usable_report_text


def test_gemini_text_provider_uses_existing_pdf_text_without_model_call():
    class NeverCall:
        def extract_pdf_text(self, **kwargs):
            raise AssertionError("Gemini should not be called when text layer exists")

    provider = GeminiPdfTextExtractor(NeverCall())
    text = "Hemoglobin 13.2 g/dL reference interval 12 to 16"
    parsed = PdfText(1, text, "text_layer", [], [text])
    result = provider.extract(pdf_bytes=b"unused", parsed=parsed, report_type="laboratory",
                             hints={})
    assert result == ExtractedText(text, "text_layer")


def test_gemini_text_provider_sends_original_pdf_when_page_is_scanned():
    calls = {}

    class PdfModel:
        def extract_pdf_text(self, **kwargs):
            calls.update(kwargs)
            return "[PAGE 2]\nHemoglobin | 13.2 | g/dL | 12 - 16"

    provider = GeminiPdfTextExtractor(PdfModel())
    parsed = PdfText(2, "Digital page", "ocr", [1], ["Digital page", ""])
    result = provider.extract(pdf_bytes=b"original-pdf-bytes", parsed=parsed,
                             report_type="laboratory", hints={"exam_name_hint": "CBC"})

    assert calls["pdf_bytes"] == b"original-pdf-bytes"
    assert "laboratory" in calls["system"].lower()
    assert calls["hints"]["exam_name_hint"] == "CBC"
    assert result == ExtractedText("[PAGE 2]\nHemoglobin | 13.2 | g/dL | 12 - 16", "ocr")


def test_unusable_pypdf_text_selects_gemini_fallback():
    assert is_usable_report_text("Hemoglobin | 13.2 | g/dL | Ref: 12 - 16", "laboratory")
    assert not is_usable_report_text("Unrecognized encoding ###", "laboratory")

    class PdfModel:
        def extract_pdf_text(self, **kwargs):
            assert kwargs["pdf_bytes"] == b"original-pdf"
            return "Hemoglobin | 13.2 | g/dL | Ref: 12 - 16"

    parsed = PdfText(1, "Unrecognized encoding ###", "text_layer", [],
                     ["Unrecognized encoding ###"])
    extracted = GeminiPdfTextExtractor(PdfModel()).extract(
        pdf_bytes=b"original-pdf", parsed=parsed,
        report_type="laboratory", hints={},
    )
    assert extracted.method == "ocr"
    assert "Hemoglobin" in extracted.text
