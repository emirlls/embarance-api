"""Request and response of POST /v1/claims/summarize, and the model's answer shape."""

from __future__ import annotations

from pydantic import Field

from app.analysis.schemas import ModelInfo
from app.schemas import CamelModel


class Fact(CamelModel):
    id: str = Field(min_length=1, max_length=16)
    key: str = Field(min_length=1, max_length=64)
    value: str = Field(min_length=1, max_length=500)


class SummaryRequest(CamelModel):
    facts: list[Fact] = Field(min_length=1, max_length=40)


class Sentence(CamelModel):
    text: str
    fact_ids: list[str]


class SummaryResponse(CamelModel):
    sentences: list[Sentence]
    model: ModelInfo


class ModelSentences(CamelModel):
    """What the model must answer."""

    sentences: list[Sentence] = Field(max_length=8)
