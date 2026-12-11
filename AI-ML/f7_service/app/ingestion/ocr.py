"""Replaceable OCR provider and its Tesseract implementation."""
import logging
import statistics
from dataclasses import dataclass
from typing import Protocol

import pytesseract
from pdf2image import convert_from_bytes
from PIL import Image, ImageOps

from app.ingestion.layout import Word, build_layout_text

logger = logging.getLogger(__name__)


class OcrUnavailable(Exception):
    """Tesseract, Poppler, or one of the requested language packs is unavailable."""


@dataclass
class OcrResult:
    text: str
    mean_confidence: float
    word_count: int
    page_texts: list[str] | None = None


class OcrProvider(Protocol):
    def extract_pages(self, pdf_bytes: bytes, page_indexes: list[int]) -> OcrResult: ...


class TesseractOcrProvider:
    """OCR scanned pages while preserving rows and visual column boundaries."""

    def __init__(
        self, *, languages: str = "ara+eng", dpi: int = 300,
        tesseract_cmd: str | None = None, poppler_path: str | None = None, psm: int = 6,
    ) -> None:
        self.languages = languages
        self.dpi = dpi
        self.tesseract_cmd = tesseract_cmd
        self.poppler_path = poppler_path
        self.psm = psm

    def _check_install(self) -> None:
        if self.tesseract_cmd:
            pytesseract.pytesseract.tesseract_cmd = self.tesseract_cmd
        try:
            installed = set(pytesseract.get_languages(config=""))
        except (pytesseract.TesseractNotFoundError, pytesseract.TesseractError) as exc:
            raise OcrUnavailable("Tesseract executable is unavailable") from exc
        requested = set(self.languages.split("+"))
        missing = requested - installed
        if missing:
            raise OcrUnavailable("Missing Tesseract language data: " + ", ".join(sorted(missing)))

    def _ocr_image(self, image: Image.Image) -> OcrResult:
        image = ImageOps.grayscale(image)
        try:
            data = pytesseract.image_to_data(
                image, lang=self.languages, config=f"--psm {self.psm}",
                output_type=pytesseract.Output.DICT,
            )
        except (pytesseract.TesseractNotFoundError, pytesseract.TesseractError) as exc:
            raise OcrUnavailable("Tesseract OCR failed") from exc

        words: list[Word] = []
        confidences: list[float] = []
        for i, value in enumerate(data["text"]):
            text = value.strip()
            confidence = float(data["conf"][i])
            if not text or confidence < 0:
                continue
            line_key = (data["block_num"][i], data["par_num"][i], data["line_num"][i])
            words.append(Word(text, data["left"][i], data["top"][i],
                              data["width"][i], data["height"][i], line_key))
            confidences.append(confidence)
        mean = statistics.fmean(confidences) / 100 if confidences else 0.0
        return OcrResult(build_layout_text(words), mean, len(words))

    def extract_pages(self, pdf_bytes: bytes, page_indexes: list[int]) -> OcrResult:
        self._check_install()
        texts: list[str] = []
        confidence_sum = 0.0
        word_count = 0
        for index in page_indexes:
            try:
                images = convert_from_bytes(
                    pdf_bytes, dpi=self.dpi, first_page=index + 1, last_page=index + 1,
                    fmt="png", thread_count=1, poppler_path=self.poppler_path,
                )
            except Exception as exc:
                raise OcrUnavailable("PDF rendering failed; verify Poppler installation") from exc
            if not images:
                raise OcrUnavailable("PDF renderer returned no page image")
            result = self._ocr_image(images[0])
            texts.append(result.text)
            confidence_sum += result.mean_confidence * result.word_count
            word_count += result.word_count
            logger.info("ocr page=%d words=%d", index + 1, result.word_count)
        confidence = confidence_sum / word_count if word_count else 0.0
        return OcrResult("\n\n".join(texts), confidence, word_count, texts)
