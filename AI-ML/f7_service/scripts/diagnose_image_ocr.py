"""Compatibility entry point; use diagnose_pdf_fallback.py for new runs."""
from diagnose_pdf_fallback import main


if __name__ == "__main__":
    raise SystemExit(main())
