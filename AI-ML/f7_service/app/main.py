"""FastAPI entry point. Run: uvicorn app.main:app --reload --port 8001"""
import logging

from fastapi import FastAPI
from fastapi.exceptions import RequestValidationError
from fastapi.openapi.utils import get_openapi

from app.config import get_settings
from app.normalization.dictionary import load_dictionary
from app.errors import (
    ApiError, api_error_handler, unhandled_error_handler, validation_error_handler,
)
from app.routers import documents, health, observations


def create_app() -> FastAPI:
    settings = get_settings()
    logging.basicConfig(level=settings.log_level,
                        format="%(asctime)s %(levelname)s %(name)s: %(message)s")
    app = FastAPI(
        title="Sejily F7 - Medical Document Intelligence",
        version=settings.contract_version,
        description="Feature 7 PDF extraction and patient-facing result explanation. Gemini Free Tier mode is restricted to synthetic/de-identified demo data.",
    )
    app.add_exception_handler(ApiError, api_error_handler)
    app.add_exception_handler(RequestValidationError, validation_error_handler)
    app.add_exception_handler(Exception, unhandled_error_handler)
    load_dictionary(settings.dictionary_version)   # fail at start-up, not inside every job
    if not settings.api_key:
        logging.getLogger(__name__).warning(
            "F7_API_KEY is empty: authentication is DISABLED. Set it before deploying.")
    for module in (health, documents, observations):
        app.include_router(module.router)

    def contract_openapi() -> dict:
        if app.openapi_schema is not None:
            return app.openapi_schema
        schema = get_openapi(title=app.title, version=app.version,
                             description=app.description, routes=app.routes)
        # FastAPI's default 422 is not emitted by this service: validation errors
        # are normalized to the contract's 400 INVALID_REQUEST response.
        for path_item in schema.get("paths", {}).values():
            for operation in path_item.values():
                if isinstance(operation, dict):
                    operation.get("responses", {}).pop("422", None)
        schema.get("components", {}).get("schemas", {}).pop("HTTPValidationError", None)
        schema.get("components", {}).get("schemas", {}).pop("ValidationError", None)
        app.openapi_schema = schema
        return schema

    app.openapi = contract_openapi
    return app


app = create_app()
