"""OCR for scanned PDF pages: render -> (optional) preprocess -> Tesseract."""
import logging
from dataclasses import dataclass

import cv2
import numpy as np
import pymupdf
import pytesseract

logger = logging.getLogger(__name__)


class OcrUnavailable(Exception):
    """Tesseract is not installed or cannot be found."""


@dataclass
class OcrResult:
    """OCR output for one or more pages."""

    text: str
    mean_confidence: float  # 0..1, average over recognised words
    word_count: int


def render_page(data: bytes, page_index: int, dpi: int = 200) -> np.ndarray:
    """Render one PDF page to a grayscale image (numpy array)."""
    with pymupdf.open(stream=data, filetype="pdf") as doc:
        png = doc[page_index].get_pixmap(dpi=dpi).tobytes("png")
    return cv2.imdecode(np.frombuffer(png, dtype=np.uint8), cv2.IMREAD_GRAYSCALE)


def preprocess(
    gray: np.ndarray, *, denoise: bool = False, binarize: bool = False
) -> np.ndarray:
    """Optional cleanup. Both steps are off by default: measure before using."""
    out = gray
    if denoise:
        out = cv2.fastNlMeansDenoising(out, None, 10, 7, 21)
    if binarize:
        _, out = cv2.threshold(out, 0, 255, cv2.THRESH_BINARY + cv2.THRESH_OTSU)
    return out


def ocr_image(
    image: np.ndarray,
    *,
    langs: str = "ara+eng",
    psm: int = 6,
    tesseract_cmd: str | None = None,
) -> OcrResult:
    """Run Tesseract on one image and return text + confidence."""
    if tesseract_cmd:
        pytesseract.pytesseract.tesseract_cmd = tesseract_cmd
    try:
        data = pytesseract.image_to_data(
            image,
            lang=langs,
            config=f"--psm {psm}",
            output_type=pytesseract.Output.DICT,
        )
    except pytesseract.TesseractNotFoundError as exc:
        raise OcrUnavailable("tesseract executable not found") from exc

    lines: dict[tuple[int, int, int], list[str]] = {}
    confidences: list[float] = []
    for i, word in enumerate(data["text"]):
        word = word.strip()
        conf = float(data["conf"][i])
        if not word or conf < 0:  # conf -1 = not a real word
            continue
        key = (data["block_num"][i], data["par_num"][i], data["line_num"][i])
        lines.setdefault(key, []).append(word)
        confidences.append(conf)

    text = "\n".join(" ".join(words) for words in lines.values())
    mean = (sum(confidences) / len(confidences) / 100.0) if confidences else 0.0
    return OcrResult(text=text, mean_confidence=mean, word_count=len(confidences))


def ocr_pdf(
    data: bytes,
    page_indexes: list[int],
    *,
    langs: str = "ara+eng",
    dpi: int = 200,
    psm: int = 6,
    denoise: bool = False,
    binarize: bool = False,
    tesseract_cmd: str | None = None,
) -> OcrResult:
    """OCR the given pages of a PDF and merge the results."""
    texts: list[str] = []
    weighted_conf = 0.0
    total_words = 0
    for index in page_indexes:
        image = preprocess(
            render_page(data, index, dpi), denoise=denoise, binarize=binarize
        )
        result = ocr_image(image, langs=langs, psm=psm, tesseract_cmd=tesseract_cmd)
        texts.append(result.text)
        weighted_conf += result.mean_confidence * result.word_count
        total_words += result.word_count
        logger.info(
            "ocr page=%d words=%d conf=%.2f", index, result.word_count, result.mean_confidence
        )
    mean = weighted_conf / total_words if total_words else 0.0
    return OcrResult("\n\n".join(texts), mean, total_words)
