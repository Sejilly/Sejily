"""FastAPI entry point. Run: uvicorn app.main:app --reload --port 8001"""
import logging

from fastapi import FastAPI
from fastapi.exceptions import RequestValidationError

from app.config import get_settings
from app.errors import ApiError, api_error_handler, validation_error_handler
from app.routers import documents, health, observations


def create_app() -> FastAPI:
    settings = get_settings()
    logging.basicConfig(level=settings.log_level,
                        format="%(asctime)s %(levelname)s %(name)s: %(message)s")
    app = FastAPI(
        title="Sejily F7 - Medical Document Intelligence (MOCK)",
        version=settings.contract_version,
        description="Mock of the AI service. Same contract as the real one, synthetic data only.",
    )
    app.add_exception_handler(ApiError, api_error_handler)
    app.add_exception_handler(RequestValidationError, validation_error_handler)
    for module in (health, documents, observations):
        app.include_router(module.router)
    return app


app = create_app()