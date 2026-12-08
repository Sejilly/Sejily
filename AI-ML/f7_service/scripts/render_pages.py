"""Render each PDF page to a PNG so you can see what OCR will see.

Usage: python scripts/render_pages.py lab_1.pdf
Output: data/local_samples/_pages/<name>_p1.png, _p2.png ...
"""
import sys
from pathlib import Path

import pymupdf

SAMPLES_DIR = Path(__file__).resolve().parents[1] / "data" / "local_samples"
OUT_DIR = SAMPLES_DIR / "_pages"
DPI = 200  # 200-300 is the usual range for OCR


def main(name: str) -> None:
    path = Path(name) if Path(name).exists() else SAMPLES_DIR / name
    if not path.exists():
        sys.exit(f"file not found: {name}")
    OUT_DIR.mkdir(exist_ok=True)
    with pymupdf.open(path) as doc:
        for index, page in enumerate(doc, start=1):
            out = OUT_DIR / f"{path.stem}_p{index}.png"
            page.get_pixmap(dpi=DPI).save(out)
            print("saved", out)


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("usage: python scripts/render_pages.py <file.pdf>")
    main(sys.argv[1])