"""Compare psm modes with layout-preserving text.
Usage: python scripts/try_layout.py lab_1.pdf   (page 1 only)
"""
import os
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from app.ingestion.layout import ocr_layout_text  # noqa: E402
from app.ingestion.ocr import render_page  # noqa: E402

SAMPLES_DIR = Path(__file__).resolve().parents[1] / "data" / "local_samples"
OUT_DIR = SAMPLES_DIR / "_ocr"
PSM_MODES = (4, 6, 11)  # check meanings with: tesseract --help-psm


def main(name: str) -> None:
    path = Path(name) if Path(name).exists() else SAMPLES_DIR / name
    data = path.read_bytes()
    cmd = os.environ.get("F7_TESSERACT_CMD")
    OUT_DIR.mkdir(exist_ok=True)
    image = render_page(data, 0, dpi=200)
    for psm in PSM_MODES:
        text = ocr_layout_text(image, psm=psm, tesseract_cmd=cmd)
        out = OUT_DIR / f"{path.stem}_layout_psm{psm}.txt"
        out.write_text(text, encoding="utf-8")
        print("saved", out)


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("usage: python scripts/try_layout.py <file.pdf>")
    main(sys.argv[1])