"""quality_score and the low_confidence decision.

quality_score = read_quality x grounding_ratio          (both between 0 and 1)

* read_quality     - how trustworthy the TEXT is:
                     text layer of a digital PDF -> 1.0;
                     OCR -> the OCR engine's own mean confidence if it reports one (Tesseract),
                     otherwise a fixed prior (Gemini does not report one: it is NOT a measurement).
* grounding_ratio  - share of extracted items that were found in the report text.
                     Nothing extracted -> 1.0 (nothing was claimed that could be wrong).

Threshold is per extraction_method (LOW_CONFIDENCE_THRESHOLD, LOW_CONFIDENCE_THRESHOLD_OCR).
status = low_confidence  when  quality_score < threshold  (equal passes).
"""


def read_quality(method: str, ocr_confidence: float | None, ocr_prior: float) -> float:
    if method == "text_layer":
        return 1.0
    value = ocr_confidence if ocr_confidence is not None else ocr_prior
    return max(0.0, min(1.0, value))


def grounding_ratio(grounded: int, total: int) -> float:
    return 1.0 if total == 0 else grounded / total


def quality_score(read_q: float, ratio: float) -> float:
    return round(max(0.0, min(1.0, read_q * ratio)), 3)


def is_low_confidence(score: float, threshold: float) -> bool:
    return score < threshold
