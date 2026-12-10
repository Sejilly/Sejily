"""Try Tesseract segmentation modes while keeping line and column grouping."""
import os
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from app.ingestion.ocr import TesseractOcrProvider  # noqa: E402
from app.ingestion.pdf_reader import read_pdf  # noqa: E402

SAMPLES_DIR = Path(__file__).resolve().parents[1] / "data" / "local_samples"
OUT_DIR = SAMPLES_DIR / "_ocr"
PSM_MODES = (4, 6, 11)


def main(name: str) -> None:
    path = Path(name) if Path(name).exists() else SAMPLES_DIR / name
    if not path.exists():
        sys.exit(f"file not found: {name}")
    data = path.read_bytes()
    page = (read_pdf(data).scanned_pages or [0])[0]
    OUT_DIR.mkdir(exist_ok=True)
    for psm in PSM_MODES:
        provider = TesseractOcrProvider(
            languages=os.environ.get("OCR_LANGUAGE", "ara+eng"), dpi=300, psm=psm,
            tesseract_cmd=os.environ.get("F7_TESSERACT_CMD"),
            poppler_path=os.environ.get("POPPLER_PATH"),
        )
        result = provider.extract_pages(data, [page])
        output = OUT_DIR / f"{path.stem}_layout_psm{psm}.txt"
        output.write_text(result.text, encoding="utf-8")
        print("saved", output)


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("usage: python scripts/try_layout.py <synthetic-pdf>")
    main(sys.argv[1])
