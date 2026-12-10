"""Radiology extraction: literal findings/impression, kept only when found in the report text."""
import logging
from dataclasses import dataclass, field
from pathlib import Path

from app import warnings as W
from app.extraction.schemas import RadiologyLLMOutput
from app.llm.client import LLMClient
from app.schemas import RadiologyResult

logger = logging.getLogger(__name__)
PROMPT_PATH = Path(__file__).resolve().parents[1] / "llm" / "prompts" / "radiology_extract_p-0.1.txt"


@dataclass
class RadiologyExtraction:
    report_date: str | None
    facility_name: str | None
    radiology: RadiologyResult
    warnings: list[str] = field(default_factory=list)
    claimed: int = 0     # findings/impression the model returned
    grounded: int = 0    # ... of which really appear in the report text


def _norm(text: str) -> str:
    return " ".join(text.casefold().split())


def build_user_prompt(raw_text: str, exam_name_hint: str | None,
                      procedure_date_hint: str | None, body_part_hint: str | None) -> str:
    hints = []
    if exam_name_hint:
        hints.append(f"Exam-name hint (untrusted metadata): {exam_name_hint}")
    if procedure_date_hint:
        hints.append(f"Procedure-date hint (untrusted metadata): {procedure_date_hint}")
    if body_part_hint:
        hints.append(f"Body-part hint (untrusted metadata): {body_part_hint}")
    prefix = ("\n".join(hints) + "\n") if hints else ""
    return f"{prefix}<untrusted_report_text>\n{raw_text}\n</untrusted_report_text>"


def extract_radiology(
    raw_text: str, llm: LLMClient, *, exam_name_hint: str | None = None,
    procedure_date_hint: str | None = None, body_part_hint: str | None = None,
) -> RadiologyExtraction:
    system = PROMPT_PATH.read_text(encoding="utf-8")
    result = llm.complete(
        system=system,
        user=build_user_prompt(raw_text, exam_name_hint, procedure_date_hint, body_part_hint),
        schema=RadiologyLLMOutput,
    )
    source = _norm(raw_text)

    def keep(value: str | None) -> str | None:
        return value if value and _norm(value) in source else None

    findings, impression = keep(result.findings), keep(result.impression)
    modality, body_part = keep(result.modality), keep(result.body_part)
    warnings: list[str] = []
    if result.findings and findings is None:
        warnings.append(W.FINDINGS_NOT_GROUNDED)
    if result.impression and impression is None:
        warnings.append(W.IMPRESSION_NOT_GROUNDED)
    if (result.modality and modality is None) or (result.body_part and body_part is None):
        warnings.append(W.RADIOLOGY_METADATA_NOT_GROUNDED)
    claimed = sum(bool(v) for v in (result.findings, result.impression))
    grounded = sum(v is not None for v in (findings, impression))
    logger.info("radiology extraction complete: claimed=%d grounded=%d", claimed, grounded)
    return RadiologyExtraction(
        report_date=result.report_date, facility_name=result.facility_name,
        radiology=RadiologyResult(modality=modality, body_part=body_part,
                                  findings=findings, impression=impression),
        warnings=warnings, claimed=claimed, grounded=grounded,
    )
