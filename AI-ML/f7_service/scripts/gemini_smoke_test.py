"""Run all Gemini stages against one fixed synthetic PDF only."""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from app.config import get_settings  # noqa: E402
from app.explanations import build_explanation  # noqa: E402
from app.extraction.lab import extract_lab  # noqa: E402
from app.ingestion.pdf_reader import read_pdf  # noqa: E402
from app.llm.gemini import GeminiClient  # noqa: E402
from app.schemas import ExplainObservation, ExplainRequest, ReportType  # noqa: E402
from tests.pdf_utils import make_pdf  # noqa: E402

SYNTHETIC_REPORT = (
    "SYNTHETIC DEMO REPORT - NO PATIENT\n"
    "Reference Teaching Laboratory\n"
    "Date: 2026-12-01\n"
    "Hemoglobin | 13.2 | g/dL | 12.0 - 16.0\n"
    "White Blood Cell Count | 7.1 | 10^3/uL | 4.0 - 11.0\n"
)


def main() -> int:
    settings = get_settings()
    if not settings.gemini_api_key:
        print("Set GEMINI_API_KEY in local .env to run this synthetic-only smoke test.", file=sys.stderr)
        return 2
    if not settings.gemini_synthetic_demo_only:
        print("Set GEMINI_SYNTHETIC_DEMO_ONLY=true only on a synthetic-only local instance.",
              file=sys.stderr)
        return 2

    pdf_bytes = make_pdf(SYNTHETIC_REPORT)
    parsed_pdf = read_pdf(pdf_bytes)
    llm = GeminiClient(
        api_key=settings.gemini_api_key,
        model=settings.gemini_model,
        raw_text_model=settings.raw_text_model or settings.gemini_model,
        extractor_model=settings.extractor_model or settings.gemini_model,
        explainer_model=settings.explainer_model or settings.gemini_model,
        timeout_seconds=settings.gemini_timeout_seconds,
    )
    try:
        raw_text = llm.extract_pdf_text(
            pdf_bytes=pdf_bytes,
            system=(Path(__file__).parents[1] / "app/llm/prompts/raw_text_lab_p-0.1.txt")
            .read_text(encoding="utf-8"),
            hints={"exam_name_hint": "CBC", "procedure_date_hint": "2026-12-01"},
        )
        print("=== Gemini raw text ===")
        print(raw_text)

        extracted = extract_lab(
            raw_text, llm, exam_name_hint="CBC", procedure_date_hint="2026-12-01",
        )
        grounded = [row for row in extracted.observations if row.grounded]
        print(f"=== Structured extraction: {len(extracted.observations)} observations; "
              f"{len(grounded)} grounded ===")
        if not grounded:
            print("No grounded synthetic observations were returned.", file=sys.stderr)
            return 1

        explain_rows = [ExplainObservation(
            observation_id=f"synthetic-{index}",
            name=row.name_original,
            value=row.value_numeric if row.value_numeric is not None else row.value_text or "",
            unit=row.unit_original,
            ref_range_text=row.ref_range_text,
            flag=row.flag,
        ) for index, row in enumerate(grounded, start=1)]
        response = build_explanation(
            ExplainRequest(request_id="synthetic-smoke", language="en",
                           report_type=ReportType.laboratory, observations=explain_rows),
            settings, llm,
        )
        print("=== Synthetic explanation ===")
        print(response.overall_summary)
        return 0
    except Exception as exc:
        print(f"Gemini pipeline smoke test failed: {type(exc).__name__}", file=sys.stderr)
        # This script sends only the fixed synthetic report above. Show Google's
        # error message (not the response payload or submitted input) for diagnosis.
        provider_error = exc.__cause__
        provider_message = getattr(provider_error, "message", None)
        provider_status = getattr(provider_error, "status", None)
        if provider_message:
            print(f"Gemini API detail ({provider_status or 'unknown status'}): "
                  f"{provider_message}", file=sys.stderr)
        return 1
    finally:
        llm.close()


if __name__ == "__main__":
    raise SystemExit(main())
