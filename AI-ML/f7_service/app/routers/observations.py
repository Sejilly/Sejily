"""POST /v1/observations/explain: patient-friendly explanation (on-demand button)."""
import logging

from fastapi import APIRouter, Depends, Header

from app.config import Settings, get_settings
from app.errors import ApiError
from app.explanations import ExplainScenario, build_explanation
from app.schemas import ErrorCode, ErrorResponse, ExplainRequest, ExplainResponse
from app.rate_limit import ExplanationRateLimiter, get_explanation_rate_limiter
from app.security import verify_api_key

logger = logging.getLogger(__name__)
router = APIRouter(prefix="/v1/observations", tags=["observations"], dependencies=[Depends(verify_api_key)])


@router.post(
    "/explain", response_model=ExplainResponse,
    responses={400: {"model": ErrorResponse}, 401: {"model": ErrorResponse},
               503: {"model": ErrorResponse,
                     "description": "EXPLAIN_UNAVAILABLE: technical failure, button stays enabled, retry allowed."},
               429: {"model": ErrorResponse, "description": "BUSY: explanation rate limit exceeded."}},
)
def explain_observations(
    payload: ExplainRequest,
    x_mock_scenario: ExplainScenario | None = Header(
        default=None, description="MOCK ONLY: success | insufficient_data | technical_failure"),
    x_api_key: str | None = Header(default=None),
    settings: Settings = Depends(get_settings),
    limiter: ExplanationRateLimiter = Depends(get_explanation_rate_limiter),
) -> ExplainResponse:
    """status=insufficient_data (HTTP 200) is final: lock the button and save the state."""
    retry_after = limiter.retry_after(x_api_key, settings.explanation_requests_per_minute)
    if retry_after is not None:
        raise ApiError(429, ErrorCode.BUSY, "Explanation rate limit exceeded",
                       payload.request_id, headers={"Retry-After": str(retry_after)})
    logger.info("explain request_id=%s type=%s", payload.request_id, payload.report_type.value)
    return build_explanation(payload, x_mock_scenario, settings)
