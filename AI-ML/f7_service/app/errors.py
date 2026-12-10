"""One error format for the whole API: {"error": {code, message, request_id, retryable}}."""
import logging

from fastapi import Request
from fastapi.exceptions import RequestValidationError
from fastapi.responses import JSONResponse

from app.schemas import ErrorCode

_RETRYABLE_CODES = frozenset(
    {ErrorCode.BUSY, ErrorCode.UNAVAILABLE, ErrorCode.EXPLAIN_UNAVAILABLE}
)
_HTTP_BAD_REQUEST = 400


class ApiError(Exception):
    """Raise this anywhere; the handler below turns it into a JSON response."""

    def __init__(
        self, status_code: int, code: ErrorCode, message: str, request_id: str | None = None,
        headers: dict[str, str] | None = None,
    ) -> None:
        super().__init__(message)
        self.status_code = status_code
        self.code = code
        self.message = message
        self.request_id = request_id
        self.retryable = code in _RETRYABLE_CODES
        self.headers = headers or {}


def _body(code: ErrorCode, message: str, request_id: str | None, retryable: bool) -> dict:
    return {"error": {"code": code.value, "message": message,
                      "request_id": request_id, "retryable": retryable}}


async def api_error_handler(_: Request, exc: ApiError) -> JSONResponse:
    return JSONResponse(status_code=exc.status_code,
                        content=_body(exc.code, exc.message, exc.request_id, exc.retryable),
                        headers=exc.headers)


async def unhandled_error_handler(_: Request, exc: Exception) -> JSONResponse:
    """Any bug we did not foresee still answers in the contract's error shape (HTTP 500)."""
    logging.getLogger(__name__).error("unhandled error (%s)", type(exc).__name__)
    return JSONResponse(
        status_code=500,
        content=_body(ErrorCode.INTERNAL_ERROR, "Unexpected internal error", None, True))


async def validation_error_handler(_: Request, exc: RequestValidationError) -> JSONResponse:
    """The contract uses 400 INVALID_REQUEST (not FastAPI's default 422)."""
    parts = [
        f"{'.'.join(str(p) for p in e['loc'] if p != 'body')}: {e['msg']}" for e in exc.errors()
    ]
    body = exc.body
    body_get = getattr(body, "get", None)
    request_id = body_get("request_id") if callable(body_get) else None
    if not isinstance(request_id, str):
        request_id = None
    return JSONResponse(status_code=_HTTP_BAD_REQUEST,
                        content=_body(ErrorCode.INVALID_REQUEST, "; ".join(parts), request_id, False))
