import pymupdf
import pytest

from app.ingestion.file_type import detect_file_kind, is_allowed
from app.ingestion.pdf_reader import InvalidPdf, TooManyPages, read_pdf


def _make_pdf(*page_texts: str) -> bytes:
    doc = pymupdf.open()
    for text in page_texts:
        page = doc.new_page()
        if text:
            page.insert_text((72, 72), text)
    return doc.tobytes()


def test_digital_pdf_uses_text_layer():
    result = read_pdf(_make_pdf("Hemoglobin 10.2 g/dL Ref 12 - 16 " * 3))
    assert result.extraction_method == "text_layer"
    assert "Hemoglobin" in result.raw_text
    assert result.scanned_pages == []


def test_blank_page_is_flagged_for_ocr():
    result = read_pdf(_make_pdf(""))
    assert result.extraction_method == "ocr"
    assert result.scanned_pages == [0]


def test_mixed_pdf_marks_only_the_scanned_page():
    result = read_pdf(_make_pdf("Glucose 95 mg/dL Ref 70 - 100 " * 3, ""))
    assert result.scanned_pages == [1]
    assert result.extraction_method == "ocr"


def test_too_many_pages_rejected():
    with pytest.raises(TooManyPages):
        read_pdf(_make_pdf("x" * 50, "x" * 50, "x" * 50), max_pages=2)


def test_garbage_bytes_rejected():
    with pytest.raises(InvalidPdf):
        read_pdf(b"not a pdf at all")


def test_magic_bytes_ignore_fake_extension():
    assert detect_file_kind(b"%PDF-1.7 ...") == "pdf"
    assert detect_file_kind(b"MZ\x90\x00 renamed.exe") is None
    assert is_allowed(b"%PDF-1.7", ["pdf"]) is True
    assert is_allowed(b"\x89PNG\r\n\x1a\n", ["pdf"]) is False
