"""Layout-aware OCR text: keep visual columns apart instead of merging them."""
import statistics
from dataclasses import dataclass

import numpy as np
import pytesseract

from app.ingestion.ocr import OcrUnavailable

COLUMN_SEPARATOR = " | "


@dataclass
class Word:
    text: str
    left: int
    top: int
    width: int
    height: int

    @property
    def right(self) -> int:
        return self.left + self.width

    @property
    def center_y(self) -> float:
        return self.top + self.height / 2


def build_layout_text(
    words: list[Word], *, line_tolerance: float = 0.6, gap_ratio: float = 1.5
) -> str:
    """Group words into lines by vertical position; insert a separator when
    the horizontal gap between two words is large (= different column).

    line_tolerance: max vertical distance (x median word height) for the same line.
    gap_ratio: gap (x median word height) above which we start a new column.
    """
    if not words:
        return ""
    median_h = statistics.median(w.height for w in words)
    lines: list[list[Word]] = []
    for word in sorted(words, key=lambda w: w.center_y):
        if lines:
            ref_y = statistics.mean(w.center_y for w in lines[-1])
            if abs(word.center_y - ref_y) <= line_tolerance * median_h:
                lines[-1].append(word)
                continue
        lines.append([word])

    out: list[str] = []
    for line in lines:
        line.sort(key=lambda w: w.left)
        parts = [line[0].text]
        for prev, cur in zip(line, line[1:]):
            gap = cur.left - prev.right
            parts.append((COLUMN_SEPARATOR if gap > gap_ratio * median_h else " ") + cur.text)
        out.append("".join(parts))
    return "\n".join(out)


def ocr_layout_text(
    image: np.ndarray,
    *,
    langs: str = "ara+eng",
    psm: int = 6,
    gap_ratio: float = 1.5,
    tesseract_cmd: str | None = None,
) -> str:
    """OCR one image and return text that preserves column gaps."""
    if tesseract_cmd:
        pytesseract.pytesseract.tesseract_cmd = tesseract_cmd
    try:
        data = pytesseract.image_to_data(
            image, lang=langs, config=f"--psm {psm}", output_type=pytesseract.Output.DICT
        )
    except pytesseract.TesseractNotFoundError as exc:
        raise OcrUnavailable("tesseract executable not found") from exc
    words = [
        Word(t.strip(), data["left"][i], data["top"][i], data["width"][i], data["height"][i])
        for i, t in enumerate(data["text"])
        if t.strip() and float(data["conf"][i]) >= 0
    ]
    return build_layout_text(words, gap_ratio=gap_ratio)