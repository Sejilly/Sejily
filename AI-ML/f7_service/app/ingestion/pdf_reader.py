"""Read a PDF: use the text layer when it exists, flag pages that need OCR."""
import logging
from dataclasses import dataclass, field

import pymupdf  # PyMuPDF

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
        doc = pymupdf.open(stream=data, filetype="pdf")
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
        return PdfText(doc.page_count, "\n\n".join(texts), method, scanned)
