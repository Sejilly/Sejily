"""Mock patient-friendly explanations. Descriptive only: no diagnosis, no treatment."""
from enum import Enum

from app.config import Settings
from app.errors import ApiError
from app.schemas import (
    ErrorCode, ExplainObservation, ExplainRequest, ExplainResponse, ExplainStatus,
    ExplanationItem, Flag, ReportType,
)


class ExplainScenario(str, Enum):
    success = "success"
    insufficient_data = "insufficient_data"
    technical_failure = "technical_failure"


DISCLAIMER = {
    "ar": "هذا الشرح للتوعية ولا يغني عن استشارة طبيبك",
    "en": "This explanation is for awareness only and does not replace consulting your doctor.",
}
INSUFFICIENT_MESSAGE = {
    "ar": "تعذر توليد الشرح لعدم كفاية البيانات، راجع ملف الـ PDF الأصلي.",
    "en": "Could not generate an explanation: not enough data. Please review the original PDF.",
}
_FLAG_PHRASE = {
    "ar": {Flag.low: "أقل من المدى المرجعي المكتوب في التقرير.",
           Flag.high: "أعلى من المدى المرجعي المكتوب في التقرير.",
           Flag.normal: "ضمن المدى المرجعي المكتوب في التقرير.",
           Flag.undetermined: "لا يوجد مدى مرجعي واضح في التقرير للمقارنة."},
    "en": {Flag.low: "Below the reference range written in the report.",
           Flag.high: "Above the reference range written in the report.",
           Flag.normal: "Within the reference range written in the report.",
           Flag.undetermined: "No clear reference range in the report to compare with."},
}
_SUMMARY = {
    "ar": "التقرير فيه {n} نتيجة، منها {k} خارج المدى المرجعي المكتوب في التقرير. راجع طبيبك لتفسير النتائج.",
    "en": "The report has {n} results, {k} of them outside the reference range written in the report. Please review them with your doctor.",
}
_RADIOLOGY = {
    "ar": "ملخص مبسط لتقرير الأشعة: {text}",
    "en": "Simple summary of the radiology report: {text}",
}
_TECH_FAILURE_MESSAGE = "Explanation service is temporarily unavailable"
_HTTP_UNAVAILABLE = 503


def _display_value(obs: ExplainObservation) -> str:
    return f"{obs.value} {obs.unit or ''}".strip()


def _radiology_text(payload: ExplainRequest) -> str | None:
    if payload.radiology is None:
        return None
    return payload.radiology.impression or payload.radiology.findings


def _has_usable_data(payload: ExplainRequest) -> bool:
    if payload.report_type is ReportType.laboratory:
        return bool(payload.observations)
    return bool(_radiology_text(payload))


def build_explanation(
    payload: ExplainRequest, scenario: ExplainScenario | None, settings: Settings
) -> ExplainResponse:
    """Return the explanation, or raise ApiError(503) for a simulated technical failure."""
    if scenario is ExplainScenario.technical_failure:
        raise ApiError(_HTTP_UNAVAILABLE, ErrorCode.EXPLAIN_UNAVAILABLE,
                       _TECH_FAILURE_MESSAGE, payload.request_id,
                       headers={"Retry-After": "5"})

    lang = payload.language
    common = {"request_id": payload.request_id, "contract_version": settings.contract_version,
              "model_version": settings.explainer_model_version,
              "prompt_version": settings.prompt_version}

    if scenario is ExplainScenario.insufficient_data or not _has_usable_data(payload):
        return ExplainResponse(status=ExplainStatus.insufficient_data,
                               message=INSUFFICIENT_MESSAGE[lang], **common)

    if payload.report_type is ReportType.radiology:
        return ExplainResponse(
            status=ExplainStatus.ok, explanations=[],
            overall_summary=_RADIOLOGY[lang].format(text=_radiology_text(payload)),
            disclaimer=DISCLAIMER[lang], **common)

    items = [
        ExplanationItem(observation_id=o.observation_id,
                        text=f"{o.name}: {_display_value(o)}. {_FLAG_PHRASE[lang][o.flag]}")
        for o in payload.observations
    ]
    outside = sum(1 for o in payload.observations if o.flag in (Flag.low, Flag.high))
    return ExplainResponse(
        status=ExplainStatus.ok, explanations=items,
        overall_summary=_SUMMARY[lang].format(n=len(items), k=outside),
        disclaimer=DISCLAIMER[lang], **common)
