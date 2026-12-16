from __future__ import annotations

from typing import Literal

from pydantic import BaseModel, ConfigDict
from pydantic.alias_generators import to_camel


class CamelModel(BaseModel):
    model_config = ConfigDict(alias_generator=to_camel, populate_by_name=True, frozen=True)


class TextBlock(CamelModel):
    text: str
    x: float
    y: float
    width: float
    height: float
    confidence: float


class PageResult(CamelModel):
    page_number: int
    method: Literal["TextLayer", "Ocr"]
    text: str
    ocr_confidence: float | None = None
    blocks: list[TextBlock] = []


class EngineInfo(CamelModel):
    name: str
    version: str


class ExtractionResponse(CamelModel):
    pages: list[PageResult]
    warnings: list[str]
    engine: EngineInfo
