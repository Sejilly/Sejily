import pytest
from fastapi.testclient import TestClient

from app.config import Settings, get_settings
from app.jobs import JobStore, get_job_store
from app.main import create_app
from app.rate_limit import ExplanationRateLimiter, get_explanation_rate_limiter


@pytest.fixture
def make_client():
    """Factory: make_client(api_key="x", ...) -> isolated TestClient."""

    def _make(**overrides) -> TestClient:
        app = create_app()
        settings = Settings(_env_file=None, **{"raw_text_provider": "tesseract", **overrides})
        store = JobStore()
        app.dependency_overrides[get_settings] = lambda: settings
        app.dependency_overrides[get_job_store] = lambda: store
        limiter = ExplanationRateLimiter()
        app.dependency_overrides[get_explanation_rate_limiter] = lambda: limiter
        return TestClient(app)

    return _make
