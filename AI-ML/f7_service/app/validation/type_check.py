"""Rule-based check: does the document look like the report type the system said it is?

Deterministic and cheap on purpose (no LLM). It only says "mismatch" when the OPPOSITE type is
clearly dominant and the hinted type has almost no evidence; otherwise we trust the hint.
"""
import re

_I = re.IGNORECASE
_RADIOLOGY_PATTERNS = tuple(re.compile(p, f) for p, f in (
    (r"\bimpression\b", _I), (r"\bfindings?\b", _I), (r"\btechnique\b", _I),
    (r"\bindication\b", _I), (r"\bradiolog\w*", _I), (r"\bx-?ray\b", _I),
    (r"\bultrasound\b|\bsonograph\w*", _I), (r"\bmammograph\w*", _I),
    (r"\bMRI\b", 0), (r"\bCT\b", 0),                      # case-sensitive on purpose
    (r"الانطباع|الاستنتاج|الخلاصة", 0), (r"الأشعة|اشعة|أشعة", 0), (r"الرنين|المقطعية|الموجات فوق", 0),
))
_LAB_KEYWORD_PATTERNS = tuple(re.compile(p, f) for p, f in (
    (r"\breference (range|interval)s?\b", _I), (r"\bnormal range\b", _I),
    (r"\bref\.? range\b", _I), (r"المدى المرجعي|القيم المرجعية|المعدل الطبيعي", 0),
))
# a result row: something, then a number, then a unit-like token or a range
_NUM = r"[<>≤≥]?\s*\d+(?:[.,٫]\d+)?"
_ROW = re.compile(
    rf"(?i)[^\W\d_].*?{_NUM}\s*(?:\|\s*)?(?:[\w%µμ^][\w%/^.*µμ-]*\s*)?(?:\|\s*)?"
    rf"(?:{_NUM}\s*[-–—]\s*{_NUM}|[<>≤≥]\s*\d|negative|positive)"
)


def _score_radiology(text: str) -> int:
    return sum(bool(pattern.search(text)) for pattern in _RADIOLOGY_PATTERNS)


def lab_row_count(text: str) -> int:
    """Lines that look like a result row (a number followed by a range / limit)."""
    return _lab_rows(text)


def _lab_rows(text: str) -> int:
    return sum(bool(_ROW.search(line)) for line in text.splitlines())


def _lab_keywords(text: str) -> int:
    return sum(bool(pattern.search(text)) for pattern in _LAB_KEYWORD_PATTERNS)


def looks_mismatched(text: str, report_type_hint: str) -> bool:
    """True only when the document clearly looks like the OTHER type."""
    radiology_score = _score_radiology(text)
    lab_rows = _lab_rows(text)
    lab_keywords = _lab_keywords(text)
    if report_type_hint == "laboratory":
        return lab_rows == 0 and lab_keywords == 0 and radiology_score >= 2
    if report_type_hint == "radiology":
        return lab_rows >= 3 and radiology_score == 0
    return False
