from PIL import Image
import pytest

from app.ingestion.ocr import OcrUnavailable, TesseractOcrProvider


def test_ocr_uses_word_data_and_keeps_rows(monkeypatch):
    data = {
        "text": ["Hemoglobin", "10.2", "WBC", "7.1"],
        "conf": ["95", "92", "90", "91"],
        "left": [10, 180, 10, 180], "top": [10, 11, 40, 41],
        "width": [90, 25, 30, 18], "height": [12, 12, 12, 12],
        "block_num": [1, 1, 1, 1], "par_num": [1, 1, 1, 1],
        "line_num": [1, 1, 2, 2],
    }
    called = []
    monkeypatch.setattr("app.ingestion.ocr.pytesseract.image_to_data",
                        lambda *args, **kwargs: called.append(kwargs) or data)
    result = TesseractOcrProvider(languages="eng")._ocr_image(Image.new("RGB", (300, 100)))
    assert called and "image_to_data" in TesseractOcrProvider._ocr_image.__code__.co_names
    assert result.text.splitlines() == ["Hemoglobin | 10.2", "WBC | 7.1"]
    assert result.word_count == 4 and 0 < result.mean_confidence <= 1


def test_missing_tesseract_language_fails_explicitly(monkeypatch):
    monkeypatch.setattr("app.ingestion.ocr.pytesseract.get_languages", lambda config="": ["eng"])
    with pytest.raises(OcrUnavailable, match="ara"):
        TesseractOcrProvider(languages="ara+eng")._check_install()
