from fastapi.testclient import TestClient

from app.config import Settings
from app.analysis.ollama import ModelTimeout
from app.main import create_app
from tests.fakes import FakeOcrEngine
from tests.analysis.fakes import FakeModel, page, request


def client(model):
    return TestClient(create_app(Settings(), FakeOcrEngine(), model))


def test_analyze_returns_camel_case_results():
    with client(FakeModel({"category": "Invoice"}, {"fields": []})) as c:
        response = c.post("/v1/documents/analyze", json=request(page(1, "FATURA Genel Toplam: 1.250,00 TL")))

    assert response.status_code == 200
    body = response.json()
    assert body["classification"]["category"] == "Invoice"
    assert body["fields"][0]["pageNumber"] == 1
    assert body["model"]["promptVersion"]


def test_a_slow_model_is_504_and_a_bad_request_is_422():
    with client(FakeModel(ModelTimeout("slow"))) as c:
        assert c.post("/v1/documents/analyze", json=request(page(1, "metin"))).status_code == 504
        assert c.post("/v1/documents/analyze", json={"pages": []}).status_code == 422


def test_the_model_client_is_closed_on_shutdown():
    model = FakeModel()
    with client(model):
        pass

    assert model.closed


def test_too_much_text_is_413():
    with client(FakeModel()) as c:
        response = c.post("/v1/documents/analyze", json=request(*[page(n, "x" * 10_000) for n in range(1, 40)]))

    assert response.status_code == 413
    assert response.json() == {"code": "TextTooLong"}
