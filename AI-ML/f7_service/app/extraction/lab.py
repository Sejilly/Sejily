"""Lab extraction: text -> LLM -> validated rows -> grounding, ranges, flags (code)."""
import logging
import re
from pathlib import Path

from pydantic import ValidationError

from app.extraction.schemas import LabLLMOutput, LabResult, Observation, RawObservation
from app.llm.client import LLMClient

logger = logging.getLogger(__name__)

PROMPT_VERSION = "p-0.1"
PROMPT_PATH = (
    Path(__file__).resolve().parents[1] / "llm" / "prompts" / f"lab_extract_{PROMPT_VERSION}.txt"
)
_NUM = r"[-+]?\d+(?:\.\d+)?"


class ExtractionError(Exception):
    """The LLM reply could not be turned into a valid lab result."""


def _norm(text: str) -> str:
    """Lowercase + collapse whitespace, for literal matching against raw_text."""
    return re.sub(r"\s+", " ", text.lower()).strip()


def parse_ref_range(text: str | None) -> tuple[float | None, float | None]:
    """Read (low, high) from '12 - 16', '< 200' or '> 5'. Anything else -> (None, None)."""
    if not text:
        return None, None
    t = text.strip()
    if m := re.fullmatch(rf"({_NUM})\s*[-–]\s*({_NUM})", t):
        return float(m[1]), float(m[2])
    if m := re.fullmatch(rf"[<≤]\s*=?\s*({_NUM})", t):
        return None, float(m[1])
    if m := re.fullmatch(rf"[>≥]\s*=?\s*({_NUM})", t):
        return float(m[1]), None
    return None, None


def compute_flag(
    value_numeric: float | None,
    value_text: str | None,
    ref_text: str | None,
    ref_low: float | None,
    ref_high: float | None,
) -> str:
    """Flag rules from the contract. Plain code, never the LLM. No range -> undetermined."""
    if value_numeric is not None and (ref_low is not None or ref_high is not None):
        if ref_low is not None and value_numeric < ref_low:
            return "low"
        if ref_high is not None and value_numeric > ref_high:
            return "high"
        return "normal"
    if value_text and ref_text and _norm(value_text) == _norm(ref_text):
        return "normal"
    return "undetermined"


def _to_float(value_raw: str) -> float | None:
    try:
        return float(value_raw.strip())
    except ValueError:
        return None


def build_observation(raw: RawObservation, normalized_text: str) -> Observation:
    """Turn one LLM row into a contract observation (grounding + range + flag)."""
    numeric = _to_float(raw.value_raw)
    value_text = None if numeric is not None else raw.value_raw.strip()
    ref_low, ref_high = parse_ref_range(raw.ref_range_text)
    return Observation(
        name_original=raw.name_original.strip(),
        value_numeric=numeric,
        value_text=value_text,
        unit_original=raw.unit_original,
        ref_range_text=raw.ref_range_text,
        ref_low=ref_low,
        ref_high=ref_high,
        flag=compute_flag(numeric, value_text, raw.ref_range_text, ref_low, ref_high),
        grounded=bool(raw.value_raw.strip()) and _norm(raw.value_raw) in normalized_text,
    )


def build_user_prompt(raw_text: str, exam_name_hint: str | None) -> str:
    hint = f"Exam name hint (from the lab): {exam_name_hint}\n\n" if exam_name_hint else ""
    return f"{hint}<report_text>\n{raw_text}\n</report_text>"


def extract_lab(
    raw_text: str, llm: LLMClient, *, exam_name_hint: str | None = None
) -> LabResult:
    """Run the lab extraction stage on already-extracted text."""
    system = PROMPT_PATH.read_text(encoding="utf-8")
    reply = llm.complete_json(system=system, user=build_user_prompt(raw_text, exam_name_hint))
    try:
        parsed = LabLLMOutput.model_validate(reply)
    except ValidationError as exc:
        raise ExtractionError("LLM reply does not match the expected schema") from exc

    normalized = _norm(raw_text)
    observations = [build_observation(row, normalized) for row in parsed.observations]
    warnings: list[str] = []
    if not observations:
        warnings.append("no_observations")
    for obs in observations:
        if not obs.grounded:
            warnings.append(f"not_grounded:{obs.name_original}")
        if obs.ref_range_text is None:
            warnings.append(f"ref_range_missing:{obs.name_original}")
    logger.info("lab extraction: rows=%d warnings=%d", len(observations), len(warnings))
    return LabResult(
        report_date=parsed.report_date,
        facility_name=parsed.facility_name,
        observations=observations,
        warnings=warnings,
    )
