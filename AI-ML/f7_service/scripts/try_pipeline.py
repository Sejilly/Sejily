"""Run the REAL pipeline (Gemini) on one local PDF and print what happens at each stage.

    python scripts/try_pipeline.py my_report.pdf --type laboratory --synthetic-confirmed
    python scripts/try_pipeline.py my_report.pdf --type laboratory --raw-only --synthetic-confirmed
    python scripts/try_pipeline.py xray.pdf --type radiology --body-part Chest --explain --synthetic-confirmed

Needs, in your local .env:  GEMINI_API_KEY=...  and  GEMINI_SYNTHETIC_DEMO_ONLY=true
The file is SENT TO GOOGLE (Gemini). Use only synthetic / fake reports.
Run it from the project root (the folder that contains app/ and .env).
"""
import argparse
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from app.config import get_settings  # noqa: E402
from app.explanations import build_explanation  # noqa: E402
from app.files import detect_file_type  # noqa: E402
from app.ingestion.pdf_reader import read_pdf  # noqa: E402
from app.ingestion.text import arabic_share, get_pdf_text_extractor  # noqa: E402
from app.llm.client import LLMError  # noqa: E402
from app.llm.factory import get_llm_client  # noqa: E402
from app.pipeline import PipelineFailure, extract_document  # noqa: E402
from app.schemas import ExplainObservation, ExplainRequest, ReportType  # noqa: E402


class _NoOcr:
    def extract_pages(self, *args, **kwargs):
        raise RuntimeError("Tesseract is not used by this script")


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawTextHelpFormatter)
    ap.add_argument("pdf")
    ap.add_argument("--type", choices=["laboratory", "radiology"], required=True)
    ap.add_argument("--exam", help="exam_name_hint, e.g. CBC")
    ap.add_argument("--body-part", help="body_part_hint (radiology)")
    ap.add_argument("--raw-only", action="store_true", help="stage 1 only: print the raw text")
    ap.add_argument("--show-raw", action="store_true", help="also print the raw text after a full run")
    ap.add_argument("--explain", action="store_true", help="also run stage 3 (patient explanation)")
    ap.add_argument("--lang", choices=["ar", "en"], default="ar", help="explanation language")
    ap.add_argument("--synthetic-confirmed", action="store_true",
                    help="I confirm this PDF is synthetic/fake and may be sent to Gemini")
    args = ap.parse_args()

    if not args.synthetic_confirmed:
        print("Refusing to run: add --synthetic-confirmed (the PDF is sent to Gemini).", file=sys.stderr)
        return 2
    data = Path(args.pdf).read_bytes()
    if detect_file_type(data) != "pdf":
        print("This file is not a real PDF.", file=sys.stderr)
        return 2

    settings = get_settings()
    if settings.raw_text_provider.strip().lower() != "gemini":
        print("This script expects RAW_TEXT_PROVIDER=gemini in .env.", file=sys.stderr)
        return 2
    report_type = ReportType(args.type)
    try:
        llm = get_llm_client(settings)
    except LLMError as exc:
        print(f"Cannot start Gemini: {exc}\n(check GEMINI_API_KEY and GEMINI_SYNTHETIC_DEMO_ONLY=true in .env)",
              file=sys.stderr)
        return 2

    parsed = read_pdf(data, max_pages=settings.max_pdf_pages, min_text_chars=settings.ocr_min_text_chars)
    extractor = get_pdf_text_extractor(settings, llm=llm, ocr=_NoOcr())
    print(f"PDF: {parsed.pages} page(s), scanned pages (no text layer): {parsed.scanned_pages}")
    try:
        if args.raw_only:
            out = extractor.extract(pdf_bytes=data, parsed=parsed, report_type=args.type,
                                    hints={"exam_name_hint": args.exam, "body_part_hint": args.body_part})
            print(f"method: {out.method} | arabic share: {arabic_share(out.text):.0%} | chars: {len(out.text)}")
            print("=== RAW TEXT ===")
            print(out.text)
            return 0

        result = extract_document(
            data=data, request_id="local-try", report_type_hint=report_type,
            exam_name_hint=args.exam, body_part_hint=args.body_part, settings=settings,
            llm=llm, ocr=_NoOcr(), parsed_pdf=parsed, text_extractor=extractor)
    except PipelineFailure as exc:
        print(f"FAILED: {exc.code.value} (retryable={exc.retryable}) - {exc.message}")
        return 1
    finally:
        llm.close()

    doc = result.document
    print(f"status: {result.status.value} | explainable: {result.explainable}")
    print(f"method: {doc.extraction_method.value} | language: {doc.language} | "
          f"quality_score: {doc.quality_score} (threshold {settings.threshold_for(doc.extraction_method.value)})")
    print(f"warnings: {result.warnings}")
    print(f"report date: {result.report.report_date} | facility: {result.report.facility_name}")
    for obs in result.observations:
        value = obs.value_numeric if obs.value_numeric is not None else obs.value_text
        print(f"  {'OK ' if obs.grounded else 'BAD'} {obs.name_original} = {value} {obs.unit_original or ''} "
              f"| ref: {obs.ref_range_text} | flag: {obs.flag.value}")
    if result.radiology:
        r = result.radiology
        print(f"  modality={r.modality} body_part={r.body_part}\n  findings={r.findings!r}\n  impression={r.impression!r}")
    if args.show_raw:
        print("=== RAW TEXT ===")
        print(doc.raw_text)

    if args.explain and result.explainable:
        if report_type is ReportType.laboratory:
            rows = [ExplainObservation(
                observation_id=f"local-{i}", name=o.name_original,
                value=o.value_numeric if o.value_numeric is not None else o.value_text or "",
                unit=o.unit_original, ref_range_text=o.ref_range_text, flag=o.flag)
                for i, o in enumerate((o for o in result.observations if o.grounded), 1)]
            request = ExplainRequest(request_id="local-try", language=args.lang,
                                     report_type=report_type, observations=rows)
        else:
            request = ExplainRequest(request_id="local-try", language=args.lang, report_type=report_type,
                                     radiology=result.radiology.model_dump(include={"body_part", "findings", "impression"}))
        llm2 = get_llm_client(settings)
        try:
            reply = build_explanation(request, settings, llm2)
        finally:
            llm2.close()
        print("=== EXPLANATION ===")
        for item in reply.explanations:
            print(f"- {item.observation_id}: {item.text}")
        print(reply.overall_summary)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
