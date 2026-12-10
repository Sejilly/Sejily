"""Quick manual check: python scripts/try_read_pdf.py path/to/file.pdf"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from app.ingestion.file_type import detect_file_kind  # noqa: E402
from app.ingestion.pdf_reader import read_pdf  # noqa: E402


def main(path: str) -> None:
    data = Path(path).read_bytes()
    print("real type  :", detect_file_kind(data))
    result = read_pdf(data)
    print("pages      :", result.pages)
    print("method     :", result.extraction_method)
    print("scanned pgs:", result.scanned_pages)
    print("text chars :", len(result.raw_text))
    print("Raw text is intentionally not printed. Use synthetic documents only.")


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("usage: python scripts/try_read_pdf.py <file.pdf>")
    main(sys.argv[1])
