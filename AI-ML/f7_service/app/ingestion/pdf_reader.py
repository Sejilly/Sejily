"""Read PDF text layers and identify pages that need the OCR provider."""
import io
import logging
from dataclasses import dataclass, field

from pypdf import PdfReader
from pypdf.errors import PdfReadError

logger = logging.getLogger(__name__)


class InvalidPdf(Exception):
    """The file is corrupt, encrypted, or cannot be opened."""


class TooManyPages(Exception):
    """The PDF has more pages than allowed."""


@dataclass
class PdfText:
    pages: int
    raw_text: str
    extraction_method: str
    scanned_pages: list[int] = field(default_factory=list)
    page_texts: list[str] = field(default_factory=list)


def _page_has_image(page) -> bool:
    """Check image XObjects so blank pages are not mistaken for scanned reports."""
    try:
        resources = page.get("/Resources")
        if resources is None:
            return False
        xobjects = resources.get("/XObject")
        if xobjects is None:
            return False
        return any(obj.get_object().get("/Subtype") == "/Image" for obj in xobjects.values())
    except Exception:
        return False


def read_pdf(data: bytes, *, max_pages: int = 20, min_text_chars: int = 30) -> PdfText:
    """Read pages without writing the uploaded medical document to disk."""
    try:
        reader = PdfReader(io.BytesIO(data), strict=True)
        if reader.is_encrypted:
            if not reader.decrypt(""):
                raise InvalidPdf("PDF is password protected")
        page_count = len(reader.pages)
        if page_count > max_pages:
            raise TooManyPages(f"{page_count} pages, max {max_pages}")
        page_texts = [(page.extract_text() or "").strip() for page in reader.pages]
    except (InvalidPdf, TooManyPages):
        raise
    except (PdfReadError, OSError, ValueError, TypeError, KeyError, IndexError) as exc:
        raise InvalidPdf("cannot read PDF") from exc
    except Exception as exc:
        # pypdf surfaces parser failures from several internal exception types.
        raise InvalidPdf("cannot read PDF") from exc
    scanned = [
        i for i, (page, text) in enumerate(zip(reader.pages, page_texts))
        if len(text) < min_text_chars and _page_has_image(page)
    ]
    method = "ocr" if scanned else "text_layer"
    logger.info("pdf read: pages=%d method=%s scanned_pages=%d", page_count, method, len(scanned))
    return PdfText(page_count, "\n\n".join(page_texts), method, scanned, page_texts)
