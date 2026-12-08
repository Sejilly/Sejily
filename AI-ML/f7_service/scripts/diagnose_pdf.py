"""Explain WHY a PDF is read as scanned or digital.

Usage: python scripts/diagnose_pdf.py lab_1.pdf
"""
import sys
from pathlib import Path

import pymupdf

SAMPLES_DIR = Path(__file__).resolve().parents[1] / "data" / "local_samples"


def main(name: str) -> None:
    path = Path(name) if Path(name).exists() else SAMPLES_DIR / name
    if not path.exists():
        sys.exit(f"file not found: {name}")
    with pymupdf.open(path) as doc:
        print("producer/creator:", doc.metadata.get("producer"), "|", doc.metadata.get("creator"))
        for i, page in enumerate(doc, start=1):
            text = page.get_text("text").strip()
            print(f"--- page {i} ---")
            print("text chars    :", len(text))
            print("text blocks   :", len(page.get_text("blocks")))
            print("images        :", len(page.get_images(full=True)))
            print("vector drawings:", len(page.get_drawings()))
            print("fonts         :", [f[3] for f in page.get_fonts()])


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("usage: python scripts/diagnose_pdf.py <file.pdf>")
    main(sys.argv[1])