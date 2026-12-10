"""Inspect the pypdf-first route and optionally test Gemini's PDF fallback.

Only send synthetic or genuinely de-identified documents to Gemini Free Tier.
The script does not save the uploaded PDF or extracted text to disk.
"""
import argparse
import sys
from dataclasses import replace
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from app.config import get_settings  # noqa: E402
from app.ingestion.pdf_reader import InvalidPdf, TooManyPages, read_pdf  # noqa: E402
from app.ingestion.text import GeminiPdfTextExtractor, is_usable_report_text  # noqa: E402
from app.llm.client import LLMError  # noqa: E402


def _args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("pdf", type=Path, help="PDF to inspect")
    parser.add_argument("--report-type", choices=("laboratory", "radiology"),
                        default="laboratory")
    parser.add_argument("--exam-name-hint")
    parser.add_argument("--body-part-hint")
    parser.add_argument("--procedure-date-hint")
    parser.add_argument("--send-to-gemini", action="store_true",
                        help="Execute the route; only for synthetic/de-identified PDFs")
    parser.add_argument("--force-gemini", action="store_true",
                        help="Send the original PDF to Gemini even if local text is usable")
    parser.add_argument("--show-local-text", action="store_true",
                        help="Print local pypdf text; may contain sensitive content")
    return parser.parse_args()


def main() -> int:
    args = _args()
    settings = get_settings()
    if not args.pdf.is_file():
        print("PDF stage failed: file not found", file=sys.stderr)
        return 2
    try:
        pdf_bytes = args.pdf.read_bytes()
        parsed = read_pdf(pdf_bytes, max_pages=settings.max_pdf_pages,
                          min_text_chars=settings.ocr_min_text_chars)
    except TooManyPages as exc:
        print(f"PDF stage failed: too many pages ({exc})", file=sys.stderr)
        return 2
    except InvalidPdf:
        print("PDF stage failed: file is invalid, unreadable, or password-protected",
              file=sys.stderr)
        return 2

    local_text = "\n\n".join(page for page in parsed.page_texts if page.strip()).strip()
    usable = (not parsed.scanned_pages and is_usable_report_text(
        local_text, args.report_type, settings.ocr_min_text_chars,
    ))
    use_gemini = args.force_gemini or not usable
    print(f"PDF stage: OK ({parsed.pages} pages)")
    print(f"pypdf extracted {len(local_text)} characters; usable={usable}")
    print("selected route: " + ("original PDF to Gemini" if use_gemini else "local pypdf text"))
    if args.show_local_text and local_text:
        print("=== Local pypdf text ===")
        print(local_text)

    if not args.send_to_gemini:
        print("Execution skipped. Add --send-to-gemini to run the selected route.")
        if use_gemini:
            print("Gemini will receive the original PDF; no local page rendering is used.")
        return 0

    if not use_gemini:
        print("No raw-text Gemini call needed; local pypdf text is being used.")
        print("=== Raw text ===")
        print(local_text)
        return 0

    if not settings.gemini_synthetic_demo_only:
        print("Gemini stage blocked: enable GEMINI_SYNTHETIC_DEMO_ONLY for a "
              "synthetic-only local instance.", file=sys.stderr)
        return 2
    if not settings.gemini_api_key:
        print("Gemini stage blocked: GEMINI_API_KEY is not configured.", file=sys.stderr)
        return 2

    from app.llm.factory import get_llm_client

    llm = get_llm_client(settings)
    extractor = GeminiPdfTextExtractor(llm, min_text_chars=settings.ocr_min_text_chars)
    try:
        parsed_for_call = (replace(parsed, scanned_pages=list(range(parsed.pages)))
                           if args.force_gemini else parsed)
        result = extractor.extract(
            pdf_bytes=pdf_bytes, parsed=parsed_for_call, report_type=args.report_type,
            hints={"exam_name_hint": args.exam_name_hint,
                   "body_part_hint": args.body_part_hint,
                   "procedure_date_hint": args.procedure_date_hint},
        )
    except LLMError as exc:
        cause = exc.__cause__
        provider_status = getattr(cause, "status", None)
        provider_message = getattr(cause, "message", None)
        print(f"Gemini PDF transcription failed ({type(cause).__name__ if cause else type(exc).__name__}, "
              f"status={provider_status or 'none'}).", file=sys.stderr)
        if provider_message:
            print(f"Provider detail: {provider_message}", file=sys.stderr)
        return 4
    finally:
        llm.close()

    print("Gemini PDF transcription: OK")
    print("=== Raw text ===")
    print(result.text)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
