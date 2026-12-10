"""In-memory job store (mock only). The real service will also be stateless: no DB."""
import threading
import time
import uuid
from dataclasses import dataclass, field
from functools import lru_cache

from app.schemas import ReportType


@dataclass(frozen=True)
class Job:
    job_id: str
    request_id: str
    scenario: str
    report_type_hint: ReportType
    body_part_hint: str | None
    created_at: float = field(default_factory=time.monotonic)


class JobStore:
    """Thread-safe dict. The same request_id always maps to the same job (idempotent)."""

    def __init__(self) -> None:
        self._jobs: dict[str, Job] = {}
        self._by_request: dict[str, str] = {}
        self._lock = threading.Lock()

    def create(
        self, request_id: str, scenario: str, report_type_hint: ReportType,
        body_part_hint: str | None, max_active: int = 2, active_seconds: float = 4.0,
    ) -> Job | None:
        with self._lock:
            existing = self._by_request.get(request_id)
            if existing:
                return self._jobs[existing]
            now = time.monotonic()
            active = sum(now - job.created_at < active_seconds for job in self._jobs.values())
            if active >= max_active:
                return None
            job = Job(uuid.uuid4().hex, request_id, scenario, report_type_hint, body_part_hint)
            self._jobs[job.job_id] = job
            self._by_request[request_id] = job.job_id
            return job

    def get(self, job_id: str) -> Job | None:
        with self._lock:
            return self._jobs.get(job_id)


@lru_cache
def get_job_store() -> JobStore:
    return JobStore()
