"""Request metrics in Prometheus format and JSON log lines.

Labels are the route template and the status code only: never ids, file names or text, so the series stay few and the
metrics carry no personal data. The service has no published port; ``/metrics`` is reachable on the internal network.
"""

from __future__ import annotations

import json
import logging
from datetime import datetime, timezone

from prometheus_client import CollectorRegistry, Histogram, generate_latest
from prometheus_client.exposition import CONTENT_TYPE_LATEST
from starlette.requests import Request
from starlette.routing import Match

OTHER_ENDPOINT = "other"
UNTRACKED_PREFIXES = ("/health", "/metrics")

# Model calls on a CPU take tens of seconds; OCR of a page a few.
_BUCKETS = (0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 20, 30, 60, 90, 120, 180, 300)


class RequestMetrics:
    """One registry per app, so test apps (and their counts) stay apart."""

    content_type = CONTENT_TYPE_LATEST

    def __init__(self) -> None:
        self.registry = CollectorRegistry()
        self._duration = Histogram(
            "embarance_ai_request_duration_seconds", "Time to answer a processing request (OCR or model call included).",
            ["endpoint", "status"], registry=self.registry, buckets=_BUCKETS)

    def observe(self, endpoint: str, status: int, seconds: float) -> None:
        self._duration.labels(endpoint=endpoint, status=str(status)).observe(seconds)

    def render(self) -> bytes:
        return generate_latest(self.registry)


def endpoint_of(request: Request) -> str | None:
    """The route template of a tracked request, ``other`` for unknown paths, ``None`` for health and metrics."""
    path = request.url.path
    if path.startswith(UNTRACKED_PREFIXES):
        return None
    for route in request.app.router.routes:
        match, _ = route.matches(request.scope)
        if match == Match.FULL:
            return getattr(route, "path", OTHER_ENDPOINT)
    return OTHER_ENDPOINT


SERVER_LOGGERS = ("uvicorn", "uvicorn.error")


class JsonLogFormatter(logging.Formatter):
    """One JSON object per line; request fields come from the record's extras."""

    _FIELDS = ("correlation_id", "method", "path", "status", "duration_ms", "code")

    def format(self, record: logging.LogRecord) -> str:
        line = {
            "time": datetime.fromtimestamp(record.created, timezone.utc).isoformat(timespec="milliseconds"),
            "level": record.levelname,
            "logger": record.name,
            "message": record.getMessage(),
        }
        for field in self._FIELDS:
            value = getattr(record, field, None)
            if value is not None:
                line[field] = value
        if record.exc_info:
            line["exception"] = self.formatException(record.exc_info)
        return json.dumps(line, ensure_ascii=False)


def configure_logging() -> None:
    handler = logging.StreamHandler()
    handler.setFormatter(JsonLogFormatter())
    root = logging.getLogger()
    root.handlers[:] = [handler]
    root.setLevel(logging.INFO)
    # The server configures its own plain-text handlers before the app is built; route its records through ours.
    for name in SERVER_LOGGERS:
        server_logger = logging.getLogger(name)
        server_logger.handlers.clear()
        server_logger.propagate = True
    # The model client logs every health poll at INFO; keep only its warnings and errors.
    logging.getLogger("httpx").setLevel(logging.WARNING)
