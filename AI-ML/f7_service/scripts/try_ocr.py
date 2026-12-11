"""Run local OCR for a synthetic/de-identified PDF sample only."""
import os
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from app.ingestion.ocr import TesseractOcrProvider  # noqa: E402
from app.ingestion.pdf_reader import read_pdf  # noqa: E402

SAMPLES_DIR = Path(__file__).resolve().parents[1] / "data" / "local_samples"
OUT_DIR = SAMPLES_DIR / "_ocr"


def main(name: str) -> None:
    path = Path(name) if Path(name).exists() else SAMPLES_DIR / name
    if not path.exists():
        sys.exit(f"file not found: {name}")
    data = path.read_bytes()
    scanned = read_pdf(data).scanned_pages or [0]
    provider = TesseractOcrProvider(
        languages=os.environ.get("OCR_LANGUAGE", "ara+eng"), dpi=300,
        tesseract_cmd=os.environ.get("F7_TESSERACT_CMD"),
        poppler_path=os.environ.get("POPPLER_PATH"),
    )
    result = provider.extract_pages(data, scanned)
    OUT_DIR.mkdir(exist_ok=True)
    output = OUT_DIR / f"{path.stem}_ocr.txt"
    output.write_text(result.text, encoding="utf-8")
    print(f"pages={len(scanned)} words={result.word_count} mean_confidence={result.mean_confidence:.2f}")
    print("OCR text saved locally to", output)


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("usage: python scripts/try_ocr.py <synthetic-pdf>")
    main(sys.argv[1])
