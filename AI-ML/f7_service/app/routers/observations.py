"""POST /v1/observations/explain: patient-friendly explanation (on-demand button)."""
import logging

from fastapi import APIRouter, Depends, Header

from app.config import Settings, get_settings
from app.explanations import ExplainScenario, build_explanation
from app.schemas import ErrorResponse, ExplainRequest, ExplainResponse
from app.security import verify_api_key

logger = logging.getLogger(__name__)
router = APIRouter(prefix="/v1/observations", tags=["observations"], dependencies=[Depends(verify_api_key)])


@router.post(
    "/explain", response_model=ExplainResponse,
    responses={400: {"model": ErrorResponse}, 401: {"model": ErrorResponse},
               503: {"model": ErrorResponse,
                     "description": "EXPLAIN_UNAVAILABLE: technical failure, button stays enabled, retry allowed."}},
)
def explain_observations(
    payload: ExplainRequest,
    x_mock_scenario: ExplainScenario | None = Header(
        default=None, description="MOCK ONLY: success | insufficient_data | technical_failure"),
    settings: Settings = Depends(get_settings),
) -> ExplainResponse:
    """status=insufficient_data (HTTP 200) is final: lock the button and save the state."""
    logger.info("explain request_id=%s type=%s", payload.request_id, payload.report_type.value)
    return build_explanation(payload, x_mock_scenario, settings)