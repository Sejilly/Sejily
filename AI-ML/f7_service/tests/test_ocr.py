import shutil

import numpy as np
import pymupdf
import pytest

from app.ingestion.ocr import ocr_pdf, preprocess


def test_preprocess_binarize_keeps_shape_and_only_black_white():
    gray = np.random.default_rng(0).integers(0, 256, (50, 80)).astype(np.uint8)
    out = preprocess(gray, binarize=True)
    assert out.shape == gray.shape
    assert set(np.unique(out)) <= {0, 255}


@pytest.mark.skipif(shutil.which("tesseract") is None, reason="tesseract not on PATH")
def test_ocr_reads_english_text_from_rendered_page():
    doc = pymupdf.open()
    doc.new_page().insert_text((72, 100), "Hemoglobin 10.2 g/dL", fontsize=20)
    result = ocr_pdf(doc.tobytes(), [0], langs="eng", dpi=200)
    assert "Hemoglobin" in result.text
    assert 0.0 <= result.mean_confidence <= 1.0
