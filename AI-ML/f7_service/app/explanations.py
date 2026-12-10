"""Gemini-backed patient explanation with Python-owned IDs and output checks."""
import json
import logging
import re
from pathlib import Path

from app.config import Settings
from app.extraction.schemas import ExplanationDraft
from app.llm.client import LLMClient, LLMError
from app.schemas import (
    ExplainObservation, ExplainRequest, ExplainResponse, ExplainStatus, ExplanationItem,
    ReportType,
)

logger = logging.getLogger(__name__)
PROMPT_PATH = Path(__file__).parent / "llm" / "prompts" / "explain_p-0.2.txt"
DISCLAIMER = "هذا الشرح للتوعية ولا يغني عن استشارة طبيبك"
INSUFFICIENT_MESSAGE = {
    "ar": "تعذر توليد الشرح لعدم كفاية البيانات، راجع ملف الـ PDF الأصلي.",
    "en": "Could not generate an explanation: not enough data. Please review the original PDF.",
}
_UNSAFE = re.compile(
    r"(?i)\b(diagnos\w*|treat\w*|medication\w*|prescri\w*|you have|caused by|take this)\b"
    r"|تشخيص|علاج|دواء|تناول|خذ هذا|بسبب|ناتج عن|يجب عليك"
)


def _usable(payload: ExplainRequest) -> bool:
    if payload.report_type is ReportType.laboratory:
        return bool(payload.observations) and all(
            obs.name.strip() and str(obs.value).strip() for obs in payload.observations
        )
    if payload.radiology is None:
        return False
    return bool((payload.radiology.findings or "").strip()
                or (payload.radiology.impression or "").strip())


def has_usable_data(payload: ExplainRequest) -> bool:
    """Public check so routes can avoid initializing/calling Gemini for empty input."""
    return _usable(payload)


def _unsafe(text: str) -> bool:
    return bool(_UNSAFE.search(text))


def _lab_input(payload: ExplainRequest) -> str:
    return json.dumps({
        "language": payload.language,
        "report_type": payload.report_type.value,
        "observations": [
            obs.model_dump(exclude={"observation_id"}) for obs in payload.observations
        ],
    }, ensure_ascii=False)


def _validate_lab_drafts(draft: ExplanationDraft,
                         observations: list[ExplainObservation]) -> list[ExplanationItem]:
    if len(draft.explanations) != len(observations):
        raise LLMError("provider returned an incomplete explanation set")
    items: list[ExplanationItem] = []
    for obs, text in zip(observations, draft.explanations):
        if not text.strip() or _unsafe(text):
            raise LLMError("provider returned unsafe or empty explanation content")
        if str(obs.value) not in text:
            raise LLMError("provider changed or omitted an original result value")
        if obs.unit and obs.unit not in text:
            raise LLMError("provider changed or omitted an original result unit")
        items.append(ExplanationItem(observation_id=obs.observation_id, text=text.strip()))
    return items


def build_explanation(
    payload: ExplainRequest, settings: Settings, llm: LLMClient | None,
) -> ExplainResponse:
    common = {
        "request_id": payload.request_id,
        "contract_version": settings.contract_version,
        "model_version": settings.explainer_model or settings.gemini_model,
        "prompt_version": settings.prompt_version,
    }
    if not _usable(payload):
        return ExplainResponse(status=ExplainStatus.insufficient_data,
                               message=INSUFFICIENT_MESSAGE[payload.language], **common)
    if llm is None:
        raise LLMError("an LLM provider is required for usable explanation input")

    system = PROMPT_PATH.read_text(encoding="utf-8")
    if payload.report_type is ReportType.laboratory:
        try:
            draft = llm.complete(system=system, user=_lab_input(payload), schema=ExplanationDraft)
            items = _validate_lab_drafts(draft, payload.observations)
        except LLMError:
            raise
        except Exception as exc:
            logger.warning("explanation validation failed (%s)", type(exc).__name__)
            raise LLMError("provider returned invalid explanation") from exc
        if not draft.overall_summary.strip() or _unsafe(draft.overall_summary):
            raise LLMError("provider returned unsafe or empty summary")
        return ExplainResponse(status=ExplainStatus.ok, explanations=items,
                               overall_summary=draft.overall_summary.strip(),
                               disclaimer=DISCLAIMER, **common)

    radiology = payload.radiology
    assert radiology is not None
    user = json.dumps({
        "language": payload.language,
        "report_type": "radiology",
        "radiology": radiology.model_dump(),
    }, ensure_ascii=False)
    try:
        draft = llm.complete(system=system, user=user, schema=ExplanationDraft)
    except LLMError:
        raise
    except Exception as exc:
        logger.warning("explanation validation failed (%s)", type(exc).__name__)
        raise LLMError("provider returned invalid explanation") from exc
    if draft.explanations or not draft.overall_summary.strip() or _unsafe(draft.overall_summary):
        raise LLMError("provider returned invalid radiology explanation")
    return ExplainResponse(status=ExplainStatus.ok, explanations=[],
                           overall_summary=draft.overall_summary.strip(),
                           disclaimer=DISCLAIMER, **common)
