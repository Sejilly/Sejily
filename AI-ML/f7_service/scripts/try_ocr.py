"""Compare OCR variants on one PDF (all output stays local).

Usage: python scripts/try_ocr.py lab_1.pdf
If tesseract is not on PATH:  $env:F7_TESSERACT_CMD="<full path to tesseract.exe>"
"""
import os
import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from app.ingestion.ocr import ocr_pdf  # noqa: E402
from app.ingestion.pdf_reader import read_pdf  # noqa: E402

SAMPLES_DIR = Path(__file__).resolve().parents[1] / "data" / "local_samples"
OUT_DIR = SAMPLES_DIR / "_ocr"
VARIANTS = {
    "raw": {"denoise": False, "binarize": False},
    "binarize": {"denoise": False, "binarize": True},
    "denoise_binarize": {"denoise": True, "binarize": True},
}


def main(name: str) -> None:
    path = Path(name) if Path(name).exists() else SAMPLES_DIR / name
    if not path.exists():
        sys.exit(f"file not found: {name}")
    data = path.read_bytes()
    pages = read_pdf(data).scanned_pages or [0]
    cmd = os.environ.get("F7_TESSERACT_CMD")
    OUT_DIR.mkdir(exist_ok=True)

    print(f"{'variant':<18}{'seconds':>8}{'words':>8}{'conf':>8}")
    for label, options in VARIANTS.items():
        start = time.perf_counter()
        result = ocr_pdf(data, pages, tesseract_cmd=cmd, **options)
        seconds = time.perf_counter() - start
        print(f"{label:<18}{seconds:>8.1f}{result.word_count:>8}{result.mean_confidence:>8.2f}")
        (OUT_DIR / f"{path.stem}_{label}.txt").write_text(result.text, encoding="utf-8")
    print("texts saved in", OUT_DIR)


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("usage: python scripts/try_ocr.py <file.pdf>")
    main(sys.argv[1])
