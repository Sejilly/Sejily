"""Service-to-service auth: backend sends X-API-Key (disabled when F7_API_KEY is empty)."""
import secrets

from fastapi import Depends, Header

from app.config import Settings, get_settings
from app.errors import ApiError
from app.schemas import ErrorCode


def verify_api_key(
    x_api_key: str | None = Header(default=None),
    settings: Settings = Depends(get_settings),
) -> None:
    if not settings.api_key:
        return
    if x_api_key is None or not secrets.compare_digest(x_api_key, settings.api_key):
        raise ApiError(401, ErrorCode.UNAUTHORIZED, "Missing or invalid API key")