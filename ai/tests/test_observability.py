import json
import logging

from fastapi.testclient import TestClient

from app.config import Settings
from app.main import create_app
from app.observability import JsonLogFormatter, configure_logging
from tests import samples
from tests.fakes import FakeOcrEngine


def client():
    return TestClient(create_app(Settings(), FakeOcrEngine()))


def extract(c, text="POLICE NO 123", correlation="abc-123"):
    return c.post("/v1/documents/extract", files={"file": ("belge.pdf", samples.text_pdf(text), "application/octet-stream")},
                  headers={"X-Correlation-Id": correlation})


def test_metrics_count_and_time_each_endpoint_by_status():
    with client() as c:
        extract(c)
        c.post("/v1/documents/extract", files={"file": ("virus.pdf", b"MZ\x90\x00", "application/octet-stream")})
        body = c.get("/metrics").text

    assert 'embarance_ai_request_duration_seconds_count{endpoint="/v1/documents/extract",status="200"} 1.0' in body
    assert 'embarance_ai_request_duration_seconds_count{endpoint="/v1/documents/extract",status="415"} 1.0' in body


def test_health_and_metrics_calls_are_not_counted_and_unknown_paths_share_one_label():
    with client() as c:
        c.get("/health/ready")
        c.get("/metrics")
        c.get("/no/such/path/123")
        c.get("/another/unknown")
        body = c.get("/metrics").text

    assert 'endpoint="/health' not in body
    assert 'endpoint="/metrics"' not in body
    assert 'embarance_ai_request_duration_seconds_count{endpoint="other",status="404"} 2.0' in body


def test_each_app_keeps_its_own_counts():
    with client() as c:
        extract(c)
    with client() as c:
        body = c.get("/metrics").text

    assert 'endpoint="/v1/documents/extract"' not in body


def test_request_log_is_json_with_correlation_and_duration_but_no_content(caplog):
    caplog.set_level(logging.INFO, logger="embarance.ai")
    with client() as c:
        extract(c, text="GIZLI 12345678901")

    record = next(r for r in caplog.records if getattr(r, "path", None) == "/v1/documents/extract")
    line = json.loads(JsonLogFormatter().format(record))
    assert line["level"] == "INFO"
    assert line["correlation_id"] == "abc-123"
    assert line["status"] == 200
    assert line["duration_ms"] >= 0
    assert "GIZLI" not in json.dumps(line)


def test_a_malformed_correlation_id_is_not_logged_as_is(caplog):
    caplog.set_level(logging.INFO, logger="embarance.ai")
    with client() as c:
        extract(c, correlation="bad id\nforged line")

    record = next(r for r in caplog.records if getattr(r, "path", None) == "/v1/documents/extract")
    assert record.correlation_id == "-"


def test_formatter_includes_the_exception_type():
    try:
        raise ValueError("boom")
    except ValueError:
        import sys
        record = logging.LogRecord("embarance.ai", logging.ERROR, __file__, 1, "failed", None, sys.exc_info())

    line = json.loads(JsonLogFormatter().format(record))
    assert line["message"] == "failed"
    assert "ValueError" in line["exception"]


def test_server_logs_go_through_the_json_handler():
    server_logger = logging.getLogger("uvicorn")
    server_logger.handlers[:] = [logging.StreamHandler()]
    server_logger.propagate = False

    configure_logging()

    assert server_logger.handlers == []
    assert server_logger.propagate is True
    root_handlers = logging.getLogger().handlers
    assert len(root_handlers) == 1 and isinstance(root_handlers[0].formatter, JsonLogFormatter)


def test_model_health_polls_are_not_logged_at_info():
    configure_logging()

    assert not logging.getLogger("httpx").isEnabledFor(logging.INFO)
    assert logging.getLogger("httpx").isEnabledFor(logging.WARNING)


def test_the_disabled_access_log_stays_disabled():
    access_logger = logging.getLogger("uvicorn.access")
    access_logger.handlers.clear()
    access_logger.propagate = False

    configure_logging()

    assert access_logger.propagate is False
