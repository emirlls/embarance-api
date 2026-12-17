import pytest
from fastapi.testclient import TestClient

from app.analysis.ollama import ModelBadResponse
from app.config import Settings
from app.main import create_app
from app.summary.schemas import SummaryRequest
from app.summary.service import PROMPT_VERSION, ClaimSummarizer
from tests.analysis.fakes import FakeModel
from tests.fakes import FakeOcrEngine

FACTS = {"facts": [
    {"id": "f1", "key": "IncidentDate", "value": "14.11.2026"},
    {"id": "f2", "key": "IncidentLocation", "value": "Kadıköy Moda Caddesi"},
]}


async def test_sentences_keep_only_the_given_facts():
    model = FakeModel({"sentences": [
        {"text": "  Kaza 14.11.2026 tarihinde Kadıköy Moda Caddesi'nde oldu. ", "factIds": ["f1", "f2", "f9"]},
        {"text": "Araç kırmızıydı.", "factIds": ["f9"]},
        {"text": "", "factIds": ["f1"]},
    ]})

    response = await ClaimSummarizer(model).summarize(SummaryRequest.model_validate(FACTS))

    assert [(s.text, s.fact_ids) for s in response.sentences] == [
        ("Kaza 14.11.2026 tarihinde Kadıköy Moda Caddesi'nde oldu.", ["f1", "f2"])]
    assert (response.model.name, response.model.prompt_version) == ("fake-model", PROMPT_VERSION)
    prompt = model.calls[0][-1]["content"]
    assert "f1 | Olay tarihi | 14.11.2026" in prompt
    assert "f2 | Olay yeri | Kadıköy Moda Caddesi" in prompt


async def test_an_answer_that_never_fits_is_a_bad_response():
    model = FakeModel("not json", "still not json")

    with pytest.raises(ModelBadResponse):
        await ClaimSummarizer(model).summarize(SummaryRequest.model_validate(FACTS))


def test_the_endpoint_answers_in_camel_case_and_needs_facts():
    model = FakeModel({"sentences": [{"text": "Kaza 14.11.2026 tarihinde oldu.", "factIds": ["f1"]}]}, "bad", "bad")
    with TestClient(create_app(Settings(), FakeOcrEngine(), model)) as client:
        body = client.post("/v1/claims/summarize", json=FACTS).json()
        assert body["sentences"][0]["factIds"] == ["f1"]
        assert body["model"]["promptVersion"] == PROMPT_VERSION
        assert client.post("/v1/claims/summarize", json={"facts": []}).status_code == 422
        assert client.post("/v1/claims/summarize", json=FACTS).status_code == 502
