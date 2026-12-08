"""Create the real-pipeline files next to the existing mock service.

Safe by design: it NEVER overwrites a file that already exists.
Run from AI-ML/f7_service:  python scripts/scaffold_real_pipeline.py
"""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

FILES: dict[str, str] = {
    # ---- empty packages for the next steps (one folder per pipeline stage)
    "app/ingestion/__init__.py": "",
    "app/extraction/__init__.py": "",
    "app/validation/__init__.py": "",
    "app/normalization/__init__.py": "",
    "app/llm/__init__.py": "",

    # ---- file type detection
    "app/ingestion/file_type.py": '''"""Detect the REAL file type from magic bytes (not from the extension)."""

_SIGNATURES: tuple[tuple[bytes, str], ...] = (
    (b"%PDF-", "pdf"),
    (b"\\xff\\xd8\\xff", "jpg"),
    (b"\\x89PNG\\r\\n\\x1a\\n", "png"),
)


def detect_file_kind(data: bytes) -> str | None:
    """Return "pdf" / "jpg" / "png" from the first bytes, or None if unknown."""
    for signature, kind in _SIGNATURES:
        if data.startswith(signature):
            return kind
    return None


def is_allowed(data: bytes, allowed_kinds: list[str]) -> bool:
    """True if the real type of `data` is in the allowed list (from config)."""
    kind = detect_file_kind(data)
    return kind is not None and kind in {k.lower() for k in allowed_kinds}
''',

    # ---- PDF reading (text layer vs scanned)
    "app/ingestion/pdf_reader.py": '''"""Read a PDF: use the text layer when it exists, flag pages that need OCR."""
import logging
from dataclasses import dataclass, field

import fitz  # PyMuPDF

logger = logging.getLogger(__name__)


class InvalidPdf(Exception):
    """The file is corrupt, encrypted, or cannot be opened."""


class TooManyPages(Exception):
    """The PDF has more pages than allowed."""


@dataclass
class PdfText:
    """Result of reading a PDF."""

    pages: int
    raw_text: str
    extraction_method: str  # "text_layer" | "ocr"
    scanned_pages: list[int] = field(default_factory=list)  # 0-based


def read_pdf(data: bytes, *, max_pages: int = 20, min_text_chars: int = 30) -> PdfText:
    """Extract text page by page.

    A page with fewer than `min_text_chars` characters is treated as scanned
    (an image) and must go through OCR. If ANY page is scanned, the whole
    document is marked "ocr" (the safer, lower-confidence label).
    """
    try:
        doc = fitz.open(stream=data, filetype="pdf")
    except Exception as exc:  # PyMuPDF raises several exception types
        raise InvalidPdf("cannot open PDF") from exc

    with doc:
        if doc.needs_pass:
            raise InvalidPdf("PDF is password protected")
        if doc.page_count > max_pages:
            raise TooManyPages(f"{doc.page_count} pages, max {max_pages}")

        texts: list[str] = []
        scanned: list[int] = []
        for index, page in enumerate(doc):
            text = page.get_text("text").strip()
            if len(text) < min_text_chars:
                scanned.append(index)
            texts.append(text)

        method = "ocr" if scanned else "text_layer"
        logger.info("pdf read: pages=%d method=%s scanned=%s", doc.page_count, method, scanned)
        return PdfText(doc.page_count, "\\n\\n".join(texts), method, scanned)
''',

    # ---- tests
    "tests/test_ingestion.py": '''import fitz
import pytest

from app.ingestion.file_type import detect_file_kind, is_allowed
from app.ingestion.pdf_reader import InvalidPdf, TooManyPages, read_pdf


def _make_pdf(*page_texts: str) -> bytes:
    doc = fitz.open()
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
    assert detect_file_kind(b"MZ\\x90\\x00 renamed.exe") is None
    assert is_allowed(b"%PDF-1.7", ["pdf"]) is True
    assert is_allowed(b"\\x89PNG\\r\\n\\x1a\\n", ["pdf"]) is False
''',

    # ---- manual try-out script
    "scripts/try_read_pdf.py": '''"""Quick manual check: python scripts/try_read_pdf.py path/to/file.pdf"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from app.ingestion.file_type import detect_file_kind  # noqa: E402
from app.ingestion.pdf_reader import read_pdf  # noqa: E402


def main(path: str) -> None:
    data = Path(path).read_bytes()
    print("real type  :", detect_file_kind(data))
    result = read_pdf(data)
    print("pages      :", result.pages)
    print("method     :", result.extraction_method)
    print("scanned pgs:", result.scanned_pages)
    print("--- first 600 chars of raw_text ---")
    print(result.raw_text[:600])


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("usage: python scripts/try_read_pdf.py <file.pdf>")
    main(sys.argv[1])
''',
}


def main() -> None:
    created, skipped = 0, 0
    for rel_path, content in FILES.items():
        target = ROOT / rel_path
        target.parent.mkdir(parents=True, exist_ok=True)
        if target.exists():
            print(f"skip    {rel_path} (already exists)")
            skipped += 1
            continue
        target.write_text(content, encoding="utf-8")
        print(f"created {rel_path}")
        created += 1
    print(f"done: {created} created, {skipped} skipped")


if __name__ == "__main__":
    main()