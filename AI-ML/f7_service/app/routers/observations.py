"""POST /v1/observations/explain: on-demand patient explanation."""
import logging

from fastapi import APIRouter, Depends, Header

from app.config import Settings, get_settings
from app.errors import ApiError
from app.explanations import build_explanation, has_usable_data
from app.llm.client import LLMError, LLMQuotaError
from app.llm.factory import get_llm_client
from app.rate_limit import ExplanationRateLimiter, get_explanation_rate_limiter
from app.schemas import ErrorCode, ErrorResponse, ExplainRequest, ExplainResponse
from app.security import verify_api_key

logger = logging.getLogger(__name__)
router = APIRouter(prefix="/v1/observations", tags=["observations"], dependencies=[Depends(verify_api_key)])


@router.post(
    "/explain", response_model=ExplainResponse,
    responses={400: {"model": ErrorResponse}, 401: {"model": ErrorResponse},
               429: {"model": ErrorResponse}, 503: {"model": ErrorResponse}},
)
def explain_observations(
    payload: ExplainRequest,
    x_api_key: str | None = Header(default=None),
    settings: Settings = Depends(get_settings),
    limiter: ExplanationRateLimiter = Depends(get_explanation_rate_limiter),
) -> ExplainResponse:
    retry_after = limiter.retry_after(x_api_key, settings.explanation_requests_per_minute)
    if retry_after is not None:
        raise ApiError(429, ErrorCode.BUSY, "Explanation rate limit exceeded",
                       payload.request_id, headers={"Retry-After": str(retry_after)})
    logger.info("explanation requested request_id=%s type=%s",
                payload.request_id, payload.report_type.value)
    if not has_usable_data(payload):
        return build_explanation(payload, settings, None)
    try:
        llm = get_llm_client(settings)
    except LLMError as exc:
        raise ApiError(503, ErrorCode.EXPLAIN_UNAVAILABLE,
                       "Explanation service is temporarily unavailable", payload.request_id,
                       headers={"Retry-After": "5"}) from exc
    try:
        return build_explanation(payload, settings, llm)
    except LLMQuotaError as exc:
        raise ApiError(503, ErrorCode.EXPLAIN_UNAVAILABLE,
                       "Explanation provider quota is temporarily exhausted", payload.request_id,
                       headers={"Retry-After": "5"}) from exc
    except LLMError as exc:
        logger.warning("explanation failed request_id=%s error=%s",
                       payload.request_id, type(exc).__name__)
        raise ApiError(503, ErrorCode.EXPLAIN_UNAVAILABLE,
                       "Explanation service is temporarily unavailable", payload.request_id,
                       headers={"Retry-After": "5"}) from exc
    finally:
        close = getattr(llm, "close", None)
        if close:
            close()
