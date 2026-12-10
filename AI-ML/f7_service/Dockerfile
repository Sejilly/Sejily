# Slim image: Gemini does the PDF reading, so Tesseract/Poppler are NOT needed.
# (To use RAW_TEXT_PROVIDER=tesseract add:  apt-get install -y tesseract-ocr tesseract-ocr-ara poppler-utils)
FROM python:3.12-slim

ENV PYTHONDONTWRITEBYTECODE=1 PYTHONUNBUFFERED=1
WORKDIR /srv

COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt

COPY app ./app

EXPOSE 8001
# ONE worker on purpose: jobs live in this process's memory (see README: Limitations).
CMD ["sh", "-c", "uvicorn app.main:app --host 0.0.0.0 --port ${PORT:-8001} --workers 1"]
