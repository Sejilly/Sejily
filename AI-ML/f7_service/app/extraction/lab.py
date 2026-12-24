"""Grounded lab-row construction and contract flag calculation."""
import logging
import re
import unicodedata
from decimal import Decimal, InvalidOperation
from pathlib import Path

from app import warnings as W
from app.extraction.schemas import LabLLMOutput, LabResult, Observation, RawObservation
from app.llm.client import LLMClient, LLMError
from app.validation.plausibility import is_implausible

logger = logging.getLogger(__name__)
PROMPT_PATH = Path(__file__).resolve().parents[1] / "llm" / "prompts" / "lab_extract_p-0.4.txt"
_DIGITS = str.maketrans("٠١٢٣٤٥٦٧٨٩۰۱۲۳۴۵۶۷۸۹", "01234567890123456789")
_ARABIC_COMMA = "٬"
_ARABIC_DECIMAL = "٫"
_NUMBER_TOKEN = re.compile(r"(?<![\w])[-+−]?[٠-٩۰-۹0-9]+(?:[.,٫٬][٠-٩۰-۹0-9]+)*(?![\w])")


_COMPARATOR = re.compile(r"^\s*(<=|>=|≤|≥|<|>)\s*(.+?)\s*$")
_REF_LABEL = re.compile(
    r"^\s*(?:normal|ref(?:erence)?(?:\s+range)?|range|المعدل الطبيعي|المدى المرجعي|الطبيعي)"
    r"\s*[:：-]?\s*", re.IGNORECASE)


def split_comparator(value: str) -> tuple[str | None, str]:
    """'<0.5' -> ('<', '0.5'); '≥ 200' -> ('>=', '200'); '10.2' -> (None, '10.2')."""
    match = _COMPARATOR.match(unicodedata.normalize("NFKC", value))
    if not match:
        return None, value.strip()
    symbol = {"≤": "<=", "≥": ">="}.get(match[1], match[1])
    return symbol, match[2]


class ExtractionError(Exception):
    """The model reply could not be turned into valid lab rows."""


def _text_norm(value: str) -> str:
    value = unicodedata.normalize("NFKC", value).translate(_DIGITS).lower()
    value = re.sub(r"[\u064b-\u065f\u0670]", "", value)
    return re.sub(r"[^\w%/]+", " ", value).strip()


def _number_options(value: str) -> set[Decimal]:
    """Return safe numeric interpretations; ambiguous separators remain ambiguous."""
    raw = unicodedata.normalize("NFKC", value).translate(_DIGITS).strip()
    raw = raw.replace("−", "-").replace(_ARABIC_COMMA, "").replace(_ARABIC_DECIMAL, ".")
    sign = ""
    if raw.startswith(("+", "-")):
        sign, raw = raw[0], raw[1:]
    options: set[str] = set()
    if "." in raw:
        options.add(sign + raw.replace(",", ""))
    elif "," in raw:
        groups = raw.split(",")
        if len(groups) == 2 and 1 <= len(groups[-1]) <= 2:
            options.add(sign + ".".join(groups))
        elif len(groups) == 2 and len(groups[-1]) == 3:
            options.add(sign + "".join(groups))
            options.add(sign + ".".join(groups))
        elif all(len(group) == 3 for group in groups[1:]):
            options.add(sign + "".join(groups))
        else:
            return set()
    else:
        options.add(sign + raw)
    try:
        return {Decimal(option) for option in options}
    except InvalidOperation:
        return set()


def _to_float(value: str) -> float | None:
    options = _number_options(value)
    if len(options) != 1:
        return None
    try:
        return float(next(iter(options)))
    except (OverflowError, ValueError):
        return None


_RANGE_TAIL = re.compile(r"^\s*(?:[x×*]\s*\d+\^?\d*\s*)?(?:[A-Za-zµμ%/^.]+\d*\s*)*$")


def _parse_ref(text: str | None, unit: str | None) -> tuple[float | None, float | None, bool]:
    """(low, high, scaled). `scaled` = the range was followed by a multiplier like 'x 10³'."""
    if not text:
        return None, None, False
    value = unicodedata.normalize("NFKC", text).translate(_DIGITS).replace("−", "-")
    value = value.replace(_ARABIC_DECIMAL, ".").replace(_ARABIC_COMMA, "")
    value = _REF_LABEL.sub("", value).strip()
    if unit:
        unit_text = unicodedata.normalize("NFKC", unit).strip()
        if unit_text and value.lower().endswith(unit_text.lower()):
            value = value[: -len(unit_text)].strip()
    n = r"[-+]?\d+(?:[.,]\d+)?"
    if match := re.fullmatch(rf"\s*({n})\s*[-–—]\s*({n})\s*", value):
        low, high = (_to_float(part.replace(",", ".")) for part in match.groups())
        return low, high, False
    if match := re.fullmatch(rf"\s*[<≤]\s*=?\s*({n})\s*", value):
        return None, _to_float(match[1].replace(",", ".")), False
    if match := re.fullmatch(rf"\s*[>≥]\s*=?\s*({n})\s*", value):
        return _to_float(match[1].replace(",", ".")), None, False
    # "3.85 - 5.1 x 10³ Cells/uL", "2.0 - 7.5 K/µL": a range followed only by a multiplier / unit
    if (match := re.match(rf"\s*({n})\s*[-–—]\s*({n})(.*)$", value)) and _RANGE_TAIL.match(match[3]):
        low, high = (_to_float(part.replace(",", ".")) for part in match.groups()[:2])
        return low, high, bool(re.search(r"[x×*]\s*\d", match[3]))
    return None, None, False


def parse_ref_range(text: str | None, unit: str | None = None) -> tuple[float | None, float | None]:
    """Parse simple inclusive ranges and one-sided limits; leave complex forms unknown.

    Accepts a leading label ("Normal : 12 - 16"), a trailing unit ("12.0 - 16.5 g/dL") and a
    trailing multiplier ("3.85 - 5.1 x 10³ Cells/uL"). Per-sex / per-age ranges stay unknown.
    """
    low, high, _ = _parse_ref(text, unit)
    return low, high


def compute_comparator_flag(symbol: str, limit: float | None,
                            ref_low: float | None, ref_high: float | None) -> str:
    """Flag for a value printed as '<x', '<=x', '>x', '>=x' (the exact value is unknown).

    We only answer when EVERY value the result could be gives the same answer; otherwise
    'undetermined'. Examples (ref range given as low-high):
      '<0.5' vs '< 5'   -> normal      (anything below 0.5 is also below 5, no lower limit)
      '<0.5' vs '12-16' -> low         (anything below 0.5 is below 12)
      '>200' vs '< 100' -> high
      '<10'  vs '< 5'   -> undetermined (could be 3 or 8)
      '<=12' vs '12-16'-> undetermined (could be exactly 12, which is normal)
    """
    if limit is None:
        return "undetermined"
    strict = not symbol.endswith("=")
    if symbol.startswith("<"):
        if ref_low is not None and (limit < ref_low or (strict and limit == ref_low)):
            return "low"
        if ref_low is None and ref_high is not None and limit <= ref_high:
            return "normal"
    else:
        if ref_high is not None and (limit > ref_high or (strict and limit == ref_high)):
            return "high"
        if ref_high is None and ref_low is not None and limit >= ref_low:
            return "normal"
    return "undetermined"


def compute_flag(
    value_numeric: float | None, value_text: str | None, ref_text: str | None,
    ref_low: float | None, ref_high: float | None,
) -> str:
    if value_numeric is not None and (ref_low is not None or ref_high is not None):
        if ref_low is not None and value_numeric < ref_low:
            return "low"
        if ref_high is not None and value_numeric > ref_high:
            return "high"
        return "normal"
    if value_text and ref_text and _text_norm(value_text) == _text_norm(ref_text):
        return "normal"
    return "undetermined"


def _same_row_support(raw: RawObservation, raw_text: str) -> bool:
    name_tokens = [token for token in _text_norm(raw.name_original).split() if len(token) >= 2]
    comparator, core = split_comparator(raw.value_raw.strip())
    value_number = _number_options(core)
    normalized_value = _text_norm(core)
    unit = _text_norm(raw.unit_original or "")
    for line in raw_text.splitlines():
        normalized_line = _text_norm(line)
        if not name_tokens or not all(token in normalized_line.split() for token in name_tokens):
            continue
        if unit and unit not in normalized_line:
            continue
        scan_line = line
        if comparator:
            scan_line = unicodedata.normalize("NFKC", line).replace("≤", "<=").replace("≥", ">=")
        if value_number:
            for match in _NUMBER_TOKEN.finditer(scan_line):
                source_options = _number_options(match.group(0))
                if len(source_options) != 1 or not (value_number & source_options):
                    continue
                if comparator and not re.search(
                    re.escape(comparator) + r"\s*$", scan_line[:match.start()]
                ):
                    # same number, but NOT preceded by the same "<" / ">" symbol
                    continue
                return True
        elif normalized_value and normalized_value in normalized_line:
            if len(_number_options(core)) > 1:
                continue
            return True
    return False


def build_observation(raw: RawObservation, raw_text: str) -> Observation:
    comparator, comparator_core = split_comparator(raw.value_raw)
    unit = raw.unit_original.strip() if raw.unit_original else None
    ref_low, ref_high, scaled = _parse_ref(raw.ref_range_text, unit)
    if comparator:
        # "<0.5" / ">200": the exact number is unknown, so value_numeric stays null, but the flag
        # is still computed when every possible value gives the same answer.
        numeric, value_text = None, raw.value_raw.strip()
        flag = compute_comparator_flag(comparator, _to_float(comparator_core), ref_low, ref_high)
    else:
        numeric = _to_float(raw.value_raw)
        value_text = None if numeric is not None else raw.value_raw.strip()
        low_for_flag, high_for_flag = ref_low, ref_high
        if scaled and numeric is not None and (
            (ref_high and numeric > 100 * ref_high) or (ref_low and 0 < numeric < ref_low / 100)
        ):
            # the range says "x 10³" but the value is on a very different scale: do not compare
            low_for_flag = high_for_flag = None
        flag = compute_flag(numeric, value_text, raw.ref_range_text, low_for_flag, high_for_flag)
    return Observation(
        name_original=raw.name_original.strip(), value_numeric=numeric,
        value_text=value_text, unit_original=unit,
        value_std=None, unit_std=None,
        ref_range_text=raw.ref_range_text.strip() if raw.ref_range_text else None,
        ref_low=ref_low, ref_high=ref_high, flag=flag,
        grounded=bool(raw.value_raw.strip()) and _same_row_support(raw, raw_text),
    )


def build_user_prompt(raw_text: str, exam_name_hint: str | None,
                      procedure_date_hint: str | None = None) -> str:
    hints = []
    if exam_name_hint:
        hints.append(f"Exam name hint (untrusted metadata): {exam_name_hint}")
    if procedure_date_hint:
        hints.append(f"Procedure date hint (untrusted metadata): {procedure_date_hint}")
    prefix = "\n".join(hints)
    return f"{prefix}\n\n<untrusted_report_text>\n{raw_text}\n</untrusted_report_text>"


def extract_lab(raw_text: str, llm: LLMClient, *, exam_name_hint: str | None = None,
                procedure_date_hint: str | None = None) -> LabResult:
    system = PROMPT_PATH.read_text(encoding="utf-8")
    try:
        parsed = llm.complete(system=system, user=build_user_prompt(
            raw_text, exam_name_hint, procedure_date_hint),
                              schema=LabLLMOutput)
    except LLMError:
        raise
    except Exception as exc:
        raise ExtractionError("structured lab extraction failed") from exc
    observations = [build_observation(row, raw_text) for row in parsed.observations]
    warnings: list[str] = []
    if not observations:
        warnings.append(W.NO_OBSERVATIONS)
    for raw, obs in zip(parsed.observations, observations):
        if not obs.grounded:
            warnings.append(W.tag(W.VALUE_NOT_GROUNDED, obs.name_original))
        if obs.ref_range_text is None:
            warnings.append(W.tag(W.REF_RANGE_MISSING, obs.name_original))
        if split_comparator(raw.value_raw)[0]:
            warnings.append(W.tag(W.COMPARATOR_VALUE, obs.name_original))
        if is_implausible(obs.value_numeric, obs.unit_original):
            warnings.append(W.tag(W.IMPLAUSIBLE_VALUE, obs.name_original))
    logger.info("lab extraction complete: observations=%d warnings=%d",
                len(observations), len(warnings))
    return LabResult(report_date=parsed.report_date, facility_name=parsed.facility_name,
                     observations=observations, warnings=warnings)
