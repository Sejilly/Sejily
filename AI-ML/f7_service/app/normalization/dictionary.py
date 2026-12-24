"""The lab dictionary: test names -> test_id, and exam names -> keywords/tests to look for.

One JSON file (app/data/dictionary_<version>.json), edited by hand:
  tests: { "<test_id>": { "names": [aliases...], "std_unit": "g/dL", "conversions": {"g/l": 0.1} } }
  exams: { "<code>": { "kind": "laboratory|radiology", "label": "...", "names": [...], "tests": [test_id...] } }

* Matching is exact on a normalized form (case, punctuation, Arabic alef/diacritics ignored).
  Unknown names stay null: we never guess a test_id.
* value_std / unit_std are filled ONLY from std_unit / conversions that you wrote in the file.
"""
import json
import re
import unicodedata
from dataclasses import dataclass, field
from functools import lru_cache
from pathlib import Path

DATA_DIR = Path(__file__).resolve().parents[1] / "data"
_DIGITS = str.maketrans("٠١٢٣٤٥٦٧٨٩۰۱۲۳۴۵۶۷۸۹", "01234567890123456789")
_ARABIC_MARKS = re.compile(r"[\u064b-\u065f\u0670\u0640]")
_NON_WORD = re.compile(r"[^\w]+", re.UNICODE)


def normalize(text: str) -> str:
    text = unicodedata.normalize("NFKC", text).translate(_DIGITS).casefold()
    text = _ARABIC_MARKS.sub("", text)
    text = text.translate(str.maketrans("أإآٱ", "اااا")).replace("ى", "ي")
    return _NON_WORD.sub(" ", text.replace("_", " ")).strip()


def _unit_key(unit: str | None) -> str:
    return re.sub(r"\s+", "", (unit or "").casefold().replace("µ", "u").replace("μ", "u"))


def _present(keyword: str, haystack: str) -> bool:
    """Latin keywords must match whole words; Arabic ones may carry prefixes (بال / وال)."""
    if keyword.isascii():
        return f" {keyword} " in f" {haystack} "
    return keyword in haystack


@dataclass
class Dictionary:
    version: str = "d-0.1"
    tests: dict[str, dict] = field(default_factory=dict)
    exams: dict[str, dict] = field(default_factory=dict)

    def __post_init__(self) -> None:
        self._test_index: dict[str, list[str]] = {}
        for test_id, entry in self.tests.items():
            for alias in [test_id, *entry.get("names", [])]:
                ids = self._test_index.setdefault(normalize(alias), [])
                if test_id not in ids:
                    ids.append(test_id)
        self._exam_index: dict[tuple[str, str], str] = {}
        for code, entry in self.exams.items():
            for alias in [code, entry.get("label", ""), *entry.get("names", [])]:
                if alias:
                    self._exam_index.setdefault((entry.get("kind", ""), normalize(alias)), code)

    # ---- tests ----
    def _eligible(self, test_id: str, unit: str | None) -> bool:
        """Some names exist twice (e.g. neutrophils as % and as absolute count): the unit decides."""
        entry = self.tests[test_id]
        key = _unit_key(unit)
        if entry.get("units") and key not in {_unit_key(u) for u in entry["units"]}:
            return False
        return not (entry.get("units_not") and key in {_unit_key(u) for u in entry["units_not"]})

    def match_test(self, name: str, unit: str | None = None) -> str | None:
        """test_id for a printed name. 'Hct (Hematocrit)' is tried as 'Hct', 'Hematocrit' and
        the whole text; if they point to different tests, or the unit cannot decide, -> None."""
        outside = re.sub(r"\([^)]*\)", " ", name)
        parts = [outside, *re.findall(r"\(([^)]*)\)", name), name]
        found: set[str] = set()
        for part in parts:
            key = normalize(part)
            if not key:
                continue
            ids = [t for t in self._test_index.get(key, []) if self._eligible(t, unit)]
            if len(ids) == 1:
                found.add(ids[0])
            elif len(ids) > 1:
                return None
        return next(iter(found)) if len(found) == 1 else None

    def standardize(self, test_id: str | None, value: float | None,
                    unit: str | None) -> tuple[float | None, str | None]:
        entry = self.tests.get(test_id or "")
        if not entry or value is None or not entry.get("std_unit"):
            return None, None
        std_unit = entry["std_unit"]
        if _unit_key(unit) == _unit_key(std_unit):
            return value, std_unit
        factor = {_unit_key(k): v for k, v in entry.get("conversions", {}).items()}.get(_unit_key(unit))
        return (round(value * factor, 6), std_unit) if factor is not None else (None, None)

    # ---- exams ----
    def find_exam(self, hint: str | None, kind: str) -> str | None:
        """Resolve what the backend sent (code, full label, Arabic or English name)."""
        if not hint or not normalize(hint):
            return None
        wanted = normalize(hint)
        if (code := self._exam_index.get((kind, wanted))):
            return code
        # fallback: the longest known alias that appears inside the hint, if it is unambiguous
        hits: dict[str, int] = {}
        for (entry_kind, alias), code in self._exam_index.items():
            if entry_kind == kind and len(alias) >= 3 and _present(alias, wanted):
                hits[code] = max(hits.get(code, 0), len(alias))
        if not hits:
            return None
        best = max(hits.values())
        winners = [code for code, size in hits.items() if size == best]
        return winners[0] if len(winners) == 1 else None

    def exam_keywords(self, code: str) -> set[str]:
        entry = self.exams.get(code, {})
        words = {normalize(n) for n in entry.get("names", [])}
        for test_id in entry.get("tests", []):
            words |= {normalize(n) for n in self.tests.get(test_id, {}).get("names", [])}
        return {w for w in words if len(w) >= 2}

    def exam_in_text(self, code: str, text: str) -> bool:
        """True if the report text shows any name / test of this exam."""
        haystack = normalize(text)
        return any(_present(word, haystack) for word in self.exam_keywords(code))


@lru_cache
def load_dictionary(version: str = "d-0.1") -> Dictionary:
    path = DATA_DIR / f"dictionary_{version}.json"
    if not path.exists():
        raise FileNotFoundError(f"dictionary file not found: {path}")
    raw = json.loads(path.read_text(encoding="utf-8"))
    return Dictionary(version=raw.get("version", version), tests=raw.get("tests", {}),
                      exams=raw.get("exams", {}))
