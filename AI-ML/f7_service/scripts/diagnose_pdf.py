"""Explain WHY a PDF is read as scanned or digital.

Usage: python scripts/diagnose_pdf.py lab_1.pdf
"""
import sys
from pathlib import Path

from pypdf import PdfReader

SAMPLES_DIR = Path(__file__).resolve().parents[1] / "data" / "local_samples"


def main(name: str) -> None:
    path = Path(name) if Path(name).exists() else SAMPLES_DIR / name
    if not path.exists():
        sys.exit(f"file not found: {name}")
    reader = PdfReader(path, strict=True)
    print("PDF metadata is not printed to avoid exposing embedded identifiers.")
    for i, page in enumerate(reader.pages, start=1):
        text = page.extract_text() or ""
        print(f"page {i}: text_chars={len(text)}")


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("usage: python scripts/diagnose_pdf.py <file.pdf>")
    main(sys.argv[1])
