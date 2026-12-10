"""Run the extraction stage on an OCR text file.

Usage:
  python scripts/try_extract.py lab_1_layout_psm6.txt --llm fake
  python scripts/try_extract.py lab_1_layout_psm6.txt --llm real

--llm real reads F7_LLM_BASE_URL, F7_LLM_API_KEY, F7_LLM_MODEL from the environment.
NEVER use --llm real on text containing real patient data (use synthetic/anonymized).
"""
import argparse
import os
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from app.extraction.lab import extract_lab  # noqa: E402
from app.llm.client import FakeLLMClient, OpenAICompatibleClient  # noqa: E402

OCR_DIR = Path(__file__).resolve().parents[1] / "data" / "local_samples" / "_ocr"


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("txt")
    parser.add_argument("--llm", choices=("fake", "real"), default="fake")
    args = parser.parse_args()

    path = Path(args.txt) if Path(args.txt).exists() else OCR_DIR / args.txt
    if not path.exists():
        sys.exit(f"file not found: {args.txt}")
    raw_text = path.read_text(encoding="utf-8")

    if args.llm == "fake":
        llm = FakeLLMClient({"report_date": None, "facility_name": None, "observations": []})
    else:
        llm = OpenAICompatibleClient(
            base_url=os.environ["F7_LLM_BASE_URL"],
            api_key=os.environ["F7_LLM_API_KEY"],
            model=os.environ["F7_LLM_MODEL"],
        )
    result = extract_lab(raw_text, llm)
    print(result.model_dump_json(indent=2))


if __name__ == "__main__":
    main()
