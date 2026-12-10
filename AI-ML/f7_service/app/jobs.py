"""Process-local job store for the current stateless MVP; no database is used.

Memory hygiene: finished jobs (they hold raw_text) are purged after `ttl_seconds`
(default 24 h, as the contract says). Run ONE worker process only: jobs are not shared.
"""
import threading
import time
import uuid
from dataclasses import dataclass, field, replace
from datetime import date
from functools import lru_cache

from app.schemas import ExtractResult, ReportType


@dataclass(frozen=True)
class Job:
    job_id: str
    request_id: str
    report_type_hint: ReportType
    body_part_hint: str | None
    exam_name_hint: str | None
    procedure_date_hint: date | None
    result: ExtractResult | None = None
    created_at: float = field(default_factory=time.monotonic)
    finished_at: float | None = None


class JobStore:
    """Thread-safe process-local store. Same request_id reuses the existing job."""

    def __init__(self) -> None:
        self._jobs: dict[str, Job] = {}
        self._by_request: dict[str, str] = {}
        self._lock = threading.Lock()

    def _purge(self, ttl_seconds: float, now: float) -> None:
        expired = [job for job in self._jobs.values()
                   if job.finished_at is not None and now - job.finished_at > ttl_seconds]
        for job in expired:
            del self._jobs[job.job_id]
            if self._by_request.get(job.request_id) == job.job_id:
                del self._by_request[job.request_id]

    def create(
        self, request_id: str, report_type_hint: ReportType,
        body_part_hint: str | None, exam_name_hint: str | None = None,
        procedure_date_hint: date | None = None, max_active: int = 2,
        ttl_seconds: float = 24 * 3600,
    ) -> tuple[Job | None, bool]:
        with self._lock:
            self._purge(ttl_seconds, time.monotonic())
            existing = self._by_request.get(request_id)
            if existing:
                return self._jobs[existing], False
            active = sum(job.result is None for job in self._jobs.values())
            if active >= max_active:
                return None, False
            job = Job(uuid.uuid4().hex, request_id, report_type_hint, body_part_hint,
                      exam_name_hint, procedure_date_hint)
            self._jobs[job.job_id] = job
            self._by_request[request_id] = job.job_id
            return job, True

    def get(self, job_id: str) -> Job | None:
        with self._lock:
            return self._jobs.get(job_id)

    def finish(self, job_id: str, result: ExtractResult) -> None:
        with self._lock:
            job = self._jobs.get(job_id)
            if job is not None:
                self._jobs[job_id] = replace(job, result=result, finished_at=time.monotonic())

    def purge_expired(self, ttl_seconds: float) -> None:
        with self._lock:
            self._purge(ttl_seconds, time.monotonic())


@lru_cache
def get_job_store() -> JobStore:
    return JobStore()
