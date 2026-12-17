"""Request and response of POST /v1/documents/analyze, and the model's own answer shapes."""

from __future__ import annotations

from typing import Literal

from pydantic import Field

from app.schemas import CamelModel

FieldType = Literal["Text", "Identifier", "Date", "Time", "Money", "Currency", "PlateNumber", "Vin", "NationalId", "Year"]


class BlockInput(CamelModel):
    text: str
    x: float
    y: float
    width: float
    height: float
    confidence: float = 1.0


class PageInput(CamelModel):
    page_number: int = Field(ge=1)
    text: str
    blocks: list[BlockInput] = []


class FieldDefinition(CamelModel):
    key: str = Field(min_length=1, max_length=64)
    type: FieldType
    description: str = Field(default="", max_length=300)


class FieldSet(CamelModel):
    category: str
    fields: list[FieldDefinition]


class AnalysisRequest(CamelModel):
    pages: list[PageInput] = Field(min_length=1)
    field_sets: list[FieldSet]
    confirmed_category: str | None = None


class Classification(CamelModel):
    category: str
    confidence: float
    method: Literal["RuleAndModel", "Model", "Rule", "Confirmed", "None"]


class BoundingBox(CamelModel):
    x: float
    y: float
    width: float
    height: float


class FieldResult(CamelModel):
    key: str
    value: str
    page_number: int
    source_text: str
    confidence: float
    method: Literal["Rule", "Model"]
    bounding_box: BoundingBox | None = None


class ModelInfo(CamelModel):
    name: str
    prompt_version: str


class AnalysisResponse(CamelModel):
    classification: Classification
    fields: list[FieldResult]
    warnings: list[str]
    model: ModelInfo


# The model's answers. Kept small: a small model on a CPU writes a few tokens per second.
class ModelClassification(CamelModel):
    category: str


class ModelField(CamelModel):
    key: str
    value: str
    page: int
    evidence: str


class ModelFieldList(CamelModel):
    fields: list[ModelField]
