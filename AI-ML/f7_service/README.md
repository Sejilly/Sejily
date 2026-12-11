# Sejily Feature 7 AI service (MVP)

FastAPI service implementing the v0.2 Feature 7 API for PDF extraction and on-demand explanations. It uses Google Gemini through the official `google-genai` SDK, Pydantic structured output, and Python-side validation. It does not store jobs or reports outside process memory.

## Privacy and Free Tier restriction

**Do not submit real patient PDFs, patient identifiers, or identifiable medical information to Gemini Free Tier.** Google states that Free Tier submitted content may be used to improve its products. This setup is for generated synthetic or genuinely de-identified development/demo reports only; it is not approved for production patient data.

Gemini use is disabled by default. Set `GEMINI_SYNTHETIC_DEMO_ONLY=true` only on a local instance that will receive synthetic/de-identified demo data exclusively. This is an operator-controlled guard, not a detector or anonymizer; it does not make an uploaded real record safe. No automatic anonymizer is included. Do not set this option in a production deployment.

The Free Tier does not require this code to enable billing, and there is no paid fallback. Eligibility, model availability, quotas, and limits can change and may vary by project. SDK retries are disabled; a provider quota response becomes a contract error for the backend to handle. See Google's [Free Tier pricing and data-use notes](https://ai.google.dev/gemini-api/docs/pricing).

## Architecture

1. `POST /v1/documents/extract` validates the uploaded PDF (10 MB, 20 pages) and starts an in-process FastAPI background task.
2. `pypdf` first reads the PDF text layer. If that text is usable, the pipeline keeps it locally. If it is missing, too short, or the PDF contains scanned pages, `RAW_TEXT_PROVIDER=gemini` sends the original PDF to Gemini as a document. `RAW_TEXT_PROVIDER=tesseract` combines embedded text with local OCR instead.
3. `app/pipeline.py` sends raw text to a report-specific structured extraction prompt with the contract-approved hints. Report content is untrusted evidence; the model never determines `grounded`, `flag`, or `quality_score`.
4. Python checks lab grounding against the same row, checks radiology text against the source, computes quality from read method and grounded-output ratio, parses simple ranges, and calculates the contract's result flags.
5. `POST /v1/observations/explain` sends only the supplied explanation data to Gemini. Python validates the number/order of explanations, preserves the original `observation_id` values, checks the original value/unit, and adds the required Arabic disclaimer.

OCR and Gemini have separate provider boundaries. Tests use deterministic fakes; they do not need a Gemini key. There is no database, job queue, or retry loop in this service. The backend remains responsible for its agreed retry policy.

The backend owns retries: up to two ordinary retries with 5-second then 15-second backoff, and separate retry accounting for network failures, HTTP 429/503, and lost jobs. It should honor `Retry-After` within the agreed maximum, poll every two seconds, and use a 90-second request timeout. After a started job returns 404, it should treat that attempt as failed and submit a new extraction request with a new `request_id`. This AI service has no cancellation endpoint.

## Contract compatibility and known assumptions

The only available contract artifact is the extensionless `docs` file, which identifies itself as Feature 7 v0.2. The named `feature-7-contract.pdf`, `feature-7-agreements.md`, and official SRS files were not present when this implementation was prepared. The existing `/v1/...` routes and public Pydantic request/response shapes are retained; `contract_version` remains `0.2`, and flag values stay `low`/`high` as in that contract.

- Low confidence is `quality_score < LOW_CONFIDENCE_THRESHOLD`; a score exactly equal to the threshold passes. The current heuristic averages a read-method estimate (1.0 for text-layer PDFs, 0.85 for scanned PDFs) with the grounded-result ratio. It is a pipeline quality signal, not a calibrated accuracy probability.
- No approved lab dictionary is present, so `test_id` remains null and standardized values/units remain null; no unit conversions are performed.
- Provider quota failures inside an accepted extraction job map to the existing retryable `INTERNAL_ERROR`; provider timeouts map to `TIMEOUT`. Explanation provider failures map to HTTP 503 `EXPLAIN_UNAVAILABLE`. These use existing contract codes; no new public error codes are introduced.
- The contract says the explanation limit is per user but the request has no user ID. The current in-memory limit is therefore keyed by `X-API-Key` (or a single anonymous bucket with auth disabled).
- Required disclaimer, exactly (Unicode escape form): \u0647\u0630\u0627 \u0627\u0644\u0634\u0631\u062d \u0644\u0644\u062a\u0648\u0639\u064a\u0629 \u0648\u0644\u0627 \u064a\u063a\u0646\u064a \u0639\u0646 \u0627\u0633\u062a\u0634\u0627\u0631\u0629 \u0637\u0628\u064a\u0628\u0643.
- In-memory jobs are lost on service restart, consistent with the MVP agreement. A started job not found after restart returns `404 JOB_NOT_FOUND`; backend retry behavior remains its responsibility.

## Dependencies

Python dependencies are listed in `requirements.txt`. The project uses `pypdf` for PDF parsing and `pdf2image` for page rendering; PyMuPDF is no longer used by the runtime pipeline. `pdf2image` requires a local Poppler installation. The wrapper is MIT licensed; deployment packages of Poppler have their own license/redistribution terms, so verify the chosen OS package before distribution.

Install Tesseract and its trained language data only when using `RAW_TEXT_PROVIDER=tesseract`. The default `OCR_LANGUAGE=ara+eng` then requires both Arabic and English packs. Gemini's PDF fallback does not need Tesseract or Poppler.

### Windows setup

1. Install Python 3.12 or newer.
2. If using `RAW_TEXT_PROVIDER=tesseract`, install Tesseract and add `eng.traineddata` and `ara.traineddata`; set `F7_TESSERACT_CMD` if `tesseract.exe` is not on `PATH`.
3. Install Poppler for Windows and add its `Library\bin` directory to `PATH`, or set `POPPLER_PATH` to that directory when using the Tesseract provider.
4. Install Python dependencies:

```powershell
python -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install -r requirements.txt
```

### Configure Gemini

Create a local `.env` from `.env.example`. Obtain a Gemini API key in [Google AI Studio](https://aistudio.google.com/apikey). Keep it only in `.env`; `.gitignore` excludes that file.

| Setting | Default | Purpose |
|---|---|---|
| `LLM_PROVIDER` | `gemini` | Provider factory selection; Gemini is the current hosted implementation |
| `GEMINI_API_KEY` | empty | Gemini Developer API key |
| `GEMINI_MODEL` | `gemini-3.1-flash-lite` | Fallback model ID when stage-specific models are empty |
| `RAW_TEXT_PROVIDER` | `gemini` | `gemini` PDF transcription or local `tesseract`/PDF text |
| `RAW_TEXT_MODEL` | empty | Optional raw-text model override |
| `EXTRACTOR_MODEL` | empty | Optional lab/radiology JSON model override |
| `EXPLAINER_MODEL` | empty | Optional on-demand explanation model override |
| `GEMINI_TIMEOUT_SECONDS` | `60` | Single provider-call timeout; no SDK retry loop |
| `GEMINI_SYNTHETIC_DEMO_ONLY` | `false` | Explicit opt-in for a local synthetic-only demo instance |
| `LOW_CONFIDENCE_THRESHOLD` | `0.80` | Configurable low-confidence boundary |
| `OCR_LANGUAGE` | `ara+eng` | Tesseract language codes; requested packs must be installed |
| `OCR_DPI` | `300` | PDF rendering resolution for OCR |
| `OCR_MIN_TEXT_CHARS` | `30` | Minimum text-layer threshold used to mark image pages for OCR |
| `POPPLER_PATH` | empty | Optional Poppler binary directory |
| `F7_TESSERACT_CMD` | empty | Optional path to `tesseract.exe` / Tesseract binary |

The runtime uses local text-layer extraction where usable and sends the original PDF to Gemini when it needs document transcription. Structured extraction and explanations use JSON Schema outputs. Choose a separate model per stage without changing pipeline logic. Check current model availability and data-handling terms in the provider project. References: [Gemini document processing](https://ai.google.dev/gemini-api/docs/document-processing), [structured output](https://ai.google.dev/gemini-api/docs/structured-output), [Python SDK](https://googleapis.github.io/python-genai/).

## Run the API

```powershell
uvicorn app.main:app --reload --port 8001
```

Swagger UI is at `http://localhost:8001/docs`.

- `POST /v1/documents/extract`: multipart upload (`file` should be named `document.pdf`), `request_id` UUID, `report_type_hint`, and optional contract hints. Returns `202` plus `job_id`.
- `GET /v1/documents/extract/{job_id}`: poll every two seconds; returns `processing` or the final v0.2 extraction result.
- `POST /v1/observations/explain`: contract JSON; up to 100 observations. The backend must send only grounded observations and preserve their IDs.
- `GET /health`: service/contract version.

Set `F7_API_KEY` to require the backend's `X-API-Key`; empty disables this check for local development. The explanation route has the agreed in-memory five-request-per-minute limit, currently keyed by API key because no user identifier is part of the contract.

## Tests and Gemini smoke test

```powershell
pytest
```

Unit and integration tests mock the provider and use generated synthetic PDFs. A real network smoke test is separate and sends only a fixed synthetic report:

```powershell
python scripts/gemini_smoke_test.py
```

The smoke test exits without making a request unless `GEMINI_API_KEY` is configured and `GEMINI_SYNTHETIC_DEMO_ONLY=true`. Never point it at a real PDF or paste patient data into it.

To diagnose PDF text extraction without starting FastAPI, run `python scripts/diagnose_pdf_fallback.py path\to\synthetic.pdf`. This shows whether usable pypdf text will be used or the original PDF will go to Gemini. Add `--send-to-gemini` to execute the selected route and print the raw text; only use synthetic or genuinely de-identified files. Add `--force-gemini` to test Gemini's PDF input even when pypdf text is usable.

## Limitations

- This graduation-project MVP is not clinically validated and is not a replacement for a qualified healthcare professional. Do not claim production readiness.
- Free Tier access may be unavailable for a specific account/project, and limits/data handling can change.
- OCR quality varies with scan quality, layout, font, and installed language data. The heuristic score is not a calibrated confidence probability.
- Grounding means only that a result is associated with supporting text in the report; it does not establish clinical correctness.
- Arabic OCR requires Arabic Tesseract trained data. A report that fails grounding is marked ungrounded and cannot enable explanation by itself.
- Jobs and rate limits are process-local; restarting or running multiple workers does not share them.
