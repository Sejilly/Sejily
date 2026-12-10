"""Process-local explanation rate limiter. Identity is hashed and never logged."""
import hashlib
import math
import threading
import time
from collections import deque
from functools import lru_cache


class ExplanationRateLimiter:
    def __init__(self) -> None:
        self._requests: dict[str, deque[float]] = {}
        self._lock = threading.Lock()

    def retry_after(self, credential: str | None, limit: int) -> int | None:
        """Return seconds to wait when limited; otherwise record and return None."""
        key = hashlib.sha256((credential or "anonymous").encode()).hexdigest()
        now = time.monotonic()
        with self._lock:
            requests = self._requests.setdefault(key, deque())
            while requests and now - requests[0] >= 60:
                requests.popleft()
            if len(requests) >= limit:
                return max(1, math.ceil(60 - (now - requests[0])))
            requests.append(now)
            return None


@lru_cache
def get_explanation_rate_limiter() -> ExplanationRateLimiter:
    return ExplanationRateLimiter()
