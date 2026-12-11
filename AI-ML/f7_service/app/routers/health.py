from fastapi import APIRouter, Depends

from app.config import Settings, get_settings
from app.schemas import HealthResponse

router = APIRouter(tags=["health"])


@router.get("/health", response_model=HealthResponse)
def health(settings: Settings = Depends(get_settings)) -> HealthResponse:
    """Liveness check used by the backend / deployment."""
    return HealthResponse(
        contract_version=settings.contract_version,
        model_version=settings.extractor_model or settings.gemini_model,
    )
