"""Replaceable full-document text extraction providers."""
import re
from dataclasses import dataclass
from pathlib import Path
from typing import Protocol

from app.ingestion.ocr import OcrProvider
from app.ingestion.pdf_reader import PdfText

PROMPTS = Path(__file__).parents[1] / "llm" / "prompts"


@dataclass(frozen=True)
class ExtractedText:
    text: str
    method: str
    confidence: float | None = None  # OCR engine confidence 0..1, if it reports one


class PdfTextExtractor(Protocol):
    def extract(self, *, pdf_bytes: bytes, parsed: PdfText, report_type: str,
                hints: dict[str, str | None]) -> ExtractedText: ...


def is_usable_report_text(text: str, report_type: str, minimum: int = 30) -> bool:
    """Shared heuristic for deciding whether a local text layer can be used."""
    stripped = text.strip()
    words = len(re.findall(r"[^\W_]+", stripped, flags=re.UNICODE))
    if not stripped or words < 3:
        return False
    if report_type == "radiology":
        if re.search(r"(?im)^\s*(findings|impression)\s*:\s*\S+", stripped):
            return True
        return len(stripped) >= minimum
    has_result_signal = bool(re.search(r"\d", stripped)) or bool(
        re.search(r"(?i)\b(negative|positive|trace|reactive|non-reactive)\b", stripped)
    )
    return len(stripped) >= minimum and has_result_signal


_ARABIC_LETTER = re.compile(r"[\u0600-\u06ff\u0750-\u077f\ufb50-\ufdff\ufe70-\ufeff]")
_ANY_LETTER = re.compile(r"[^\W\d_]", re.UNICODE)


def arabic_share(text: str) -> float:
    """Share of letters that are Arabic (0..1). Presentation-form letters count too."""
    letters = len(_ANY_LETTER.findall(text))
    return len(_ARABIC_LETTER.findall(text)) / letters if letters else 0.0


class GeminiPdfTextExtractor:
    """Adapter keeping the PDF transcription stage independent from JSON extraction."""

    def __init__(self, llm, *, min_text_chars: int = 30,
                 arabic_max_share: float = 1.0) -> None:
        self.llm = llm
        self.min_text_chars = min_text_chars
        self.arabic_max_share = arabic_max_share

    def extract(self, *, pdf_bytes: bytes, parsed: PdfText, report_type: str,
                hints: dict[str, str | None]) -> ExtractedText:
        prompt_name = ("raw_text_lab_p-0.1.txt" if report_type == "laboratory"
                       else "raw_text_radiology_p-0.1.txt")
        system = (PROMPTS / prompt_name).read_text(encoding="utf-8")
        text_layer = "\n\n".join(page for page in parsed.page_texts if page.strip()).strip()
        if (not parsed.scanned_pages
                and is_usable_report_text(text_layer, report_type, self.min_text_chars)
                and arabic_share(text_layer) <= self.arabic_max_share):
            return ExtractedText(text_layer, "text_layer")
        # Scanned, unusable, or Arabic-heavy text layer: read the PDF visually instead.

        return ExtractedText(
            self.llm.extract_pdf_text(pdf_bytes=pdf_bytes, system=system, hints=hints),
            "ocr",
        )


class TesseractPdfTextExtractor:
    """Local fallback that combines embedded text and Tesseract for scanned pages."""

    def __init__(self, ocr: OcrProvider) -> None:
        self.ocr = ocr

    def extract(self, *, pdf_bytes: bytes, parsed: PdfText, report_type: str,
                hints: dict[str, str | None]) -> ExtractedText:
        del report_type, hints
        pages = list(parsed.page_texts)
        confidence = None
        if parsed.scanned_pages:
            result = self.ocr.extract_pages(pdf_bytes, parsed.scanned_pages)
            confidence = result.mean_confidence
            for index, text in zip(parsed.scanned_pages, result.page_texts or [result.text]):
                if index < len(pages):
                    pages[index] = "\n".join(
                        part for part in (pages[index].strip(), text.strip()) if part
                    )
        method = "ocr" if parsed.scanned_pages else "text_layer"
        return ExtractedText("\n\n".join(pages).strip(), method, confidence)


def get_pdf_text_extractor(settings, *, llm, ocr: OcrProvider) -> PdfTextExtractor:
    provider = settings.raw_text_provider.strip().lower()
    if provider == "gemini":
        return GeminiPdfTextExtractor(
            llm, min_text_chars=settings.ocr_min_text_chars,
            arabic_max_share=settings.text_layer_arabic_max_share)
    if provider == "tesseract":
        return TesseractPdfTextExtractor(ocr)
    raise ValueError("RAW_TEXT_PROVIDER must be gemini or tesseract")
