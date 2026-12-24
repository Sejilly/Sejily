"""Find and parse dates as they are printed on reports (numeric, with month names, Arabic digits).

Rules (documented in the contract):
  * Y-M-D  (2026-09-20, 2026/09/20, 2026.09.20)
  * D-M-Y  (20/09/2026, 20-09-2026, 20.09.2026): day first, as used in Egypt.
    If the middle number is above 12 and the first is not, it is read month-first (09/20/2026).
  * D Month Y / Month D, Y with English or Arabic month names (20 Sep 2026, Sep 20, 2026, ٢٠ سبتمبر ٢٠٢٦)
  * Arabic-Indic and Persian digits are converted first. Two-digit years are NOT accepted.
"""
import re
import unicodedata
from datetime import date

_DIGITS = str.maketrans("٠١٢٣٤٥٦٧٨٩۰۱۲۳۴۵۶۷۸۹", "01234567890123456789")

_MONTHS = {
    "jan": 1, "january": 1, "feb": 2, "february": 2, "mar": 3, "march": 3, "apr": 4,
    "april": 4, "may": 5, "jun": 6, "june": 6, "jul": 7, "july": 7, "aug": 8, "august": 8,
    "sep": 9, "sept": 9, "september": 9, "oct": 10, "october": 10, "nov": 11,
    "november": 11, "dec": 12, "december": 12,
    "يناير": 1, "فبراير": 2, "مارس": 3, "ابريل": 4, "أبريل": 4, "إبريل": 4, "مايو": 5,
    "يونيو": 6, "يوليو": 7, "اغسطس": 8, "أغسطس": 8, "سبتمبر": 9, "اكتوبر": 10,
    "أكتوبر": 10, "نوفمبر": 11, "ديسمبر": 12,
}
_YMD = re.compile(r"(?<!\d)(\d{4})[-/.](\d{1,2})[-/.](\d{1,2})(?!\d)")
_DMY = re.compile(r"(?<!\d)(\d{1,2})[-/.](\d{1,2})[-/.](\d{4})(?!\d)")
_D_MON_Y = re.compile(r"(?<!\d)(\d{1,2})(?:st|nd|rd|th)?[\s\-./,]*([A-Za-z]{3,9}|[\u0600-\u06ff]{4,8})"
                      r"[\s\-./,]*(\d{4})(?!\d)")
_MON_D_Y = re.compile(r"(?<![A-Za-z])([A-Za-z]{3,9})\.?\s+(\d{1,2})(?:st|nd|rd|th)?,?\s+(\d{4})(?!\d)")


def _normalize(text: str) -> str:
    return unicodedata.normalize("NFKC", text).translate(_DIGITS)


def _make(year: int, month: int, day: int) -> date | None:
    try:
        return date(year, month, day)
    except ValueError:
        return None


def find_dates(text: str) -> list[date]:
    """Every valid date printed in `text`, in order of appearance."""
    text = _normalize(text)
    found: list[tuple[int, date]] = []
    for m in _YMD.finditer(text):
        if d := _make(int(m[1]), int(m[2]), int(m[3])):
            found.append((m.start(), d))
    for m in _DMY.finditer(text):
        first, second, year = int(m[1]), int(m[2]), int(m[3])
        day, month = (second, first) if second > 12 >= first else (first, second)
        if d := _make(year, month, day):
            found.append((m.start(), d))
    for m in _D_MON_Y.finditer(text):
        month = _MONTHS.get(m[2].casefold())
        if month and (d := _make(int(m[3]), month, int(m[1]))):
            found.append((m.start(), d))
    for m in _MON_D_Y.finditer(text):
        month = _MONTHS.get(m[1].casefold())
        if month and (d := _make(int(m[3]), month, int(m[2]))):
            found.append((m.start(), d))
    return [d for _, d in sorted(found, key=lambda item: item[0])]


def parse_date(value: str | None) -> date | None:
    """The first date printed in `value`, or None."""
    if not value:
        return None
    dates = find_dates(value)
    return dates[0] if dates else None
