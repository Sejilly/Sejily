import pytest

from app.ingestion.layout import Word, build_layout_text
from app.ingestion.pdf_reader import InvalidPdf, TooManyPages, read_pdf
from tests.pdf_utils import make_pdf


def test_text_layer_and_page_count():
    result = read_pdf(make_pdf("Hemoglobin 10.2 g/dL 12 - 16", pages=2))
    assert result.pages == 2
    assert result.extraction_method == "text_layer"
    assert "Hemoglobin" in result.raw_text


def test_invalid_and_too_many_pages():
    with pytest.raises(InvalidPdf):
        read_pdf(b"not a pdf")
    with pytest.raises(TooManyPages):
        read_pdf(make_pdf("abc", pages=21))


def test_layout_keeps_rows_and_columns():
    words = [Word("Hb", 10, 10, 20, 10, (1, 1, 1)),
             Word("10.2", 100, 11, 25, 10, (1, 1, 1)),
             Word("WBC", 10, 30, 25, 10, (1, 1, 2)),
             Word("7.1", 100, 31, 18, 10, (1, 1, 2))]
    text = build_layout_text(words)
    assert text.splitlines() == ["Hb | 10.2", "WBC | 7.1"]
