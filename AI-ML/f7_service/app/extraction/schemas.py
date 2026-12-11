"""Internal models for the lab extraction stage (contract-shaped output)."""
from typing import Literal

from pydantic import BaseModel, ConfigDict, Field

Flag = Literal["low", "normal", "high", "undetermined"]


class RawObservation(BaseModel):
    """One row exactly as the LLM returns it."""

    model_config = ConfigDict(extra="forbid")

    name_original: str
    value_raw: str
    unit_original: str | None = None
    ref_range_text: str | None = None


class LabLLMOutput(BaseModel):
    """Whole LLM reply for a lab report."""

    model_config = ConfigDict(extra="forbid")

    report_date: str | None = None
    facility_name: str | None = None
    observations: list[RawObservation] = Field(default_factory=list)


class RadiologyLLMOutput(BaseModel):
    """Only report-grounded radiology text, before API model construction."""

    model_config = ConfigDict(extra="forbid")

    report_date: str | None = None
    facility_name: str | None = None
    modality: str | None = None
    body_part: str | None = None
    findings: str | None = None
    impression: str | None = None


class ExplanationDraft(BaseModel):
    """Model returns ordered text only; Python supplies all observation IDs."""

    model_config = ConfigDict(extra="forbid")

    explanations: list[str]
    overall_summary: str


class Observation(BaseModel):
    """One observation in the AI-service contract shape (v0.2)."""

    name_original: str
    test_id: str | None = None
    value_numeric: float | None = None
    value_text: str | None = None
    unit_original: str | None = None
    value_std: float | None = None
    unit_std: str | None = None
    ref_range_text: str | None = None
    ref_low: float | None = None
    ref_high: float | None = None
    flag: Flag = "undetermined"
    grounded: bool = False


class LabResult(BaseModel):
    report_date: str | None = None
    facility_name: str | None = None
    observations: list[Observation] = Field(default_factory=list)
    warnings: list[str] = Field(default_factory=list)
