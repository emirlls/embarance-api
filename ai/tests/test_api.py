from fastapi.testclient import TestClient

from app.config import Settings
from app.main import create_app
from tests import samples
from tests.fakes import FakeOcrEngine


def client(engine=None, **settings):
    return TestClient(create_app(Settings(**settings), engine or FakeOcrEngine()))


def post(test_client, content: bytes, name: str = "belge.pdf"):
    return test_client.post("/v1/documents/extract", files={"file": (name, content, "application/octet-stream")})


def test_extract_returns_pages_and_engine():
    with client() as c:
        response = post(c, samples.text_pdf("POLICE NO 123"))

    assert response.status_code == 200
    body = response.json()
    assert body["pages"][0]["pageNumber"] == 1
    assert body["pages"][0]["method"] == "TextLayer"
    assert "POLICE NO 123" in body["pages"][0]["text"]
    assert body["engine"] == {"name": "fake", "version": "1.0"}


def test_unsupported_file_is_415_with_a_stable_code():
    with client() as c:
        response = post(c, b"MZ\x90\x00", "virus.pdf")

    assert response.status_code == 415
    assert response.json() == {"code": "UnsupportedFileType"}


def test_too_large_file_is_413():
    with client(max_file_bytes=10) as c:
        response = post(c, samples.text_pdf("too large"))

    assert response.status_code == 413
    assert response.json()["code"] == "FileTooLarge"


def test_live_and_ready_health():
    with client() as c:
        assert c.get("/health/live").status_code == 200
        assert c.get("/health/ready").status_code == 200


def test_not_ready_without_an_ocr_engine():
    with client(FakeOcrEngine(available=False)) as c:
        assert c.get("/health/ready").status_code == 503
