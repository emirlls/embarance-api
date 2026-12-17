from __future__ import annotations

import json
from typing import Any

from app.analysis.ollama import ModelBadResponse


class FakeModel:
    """Answers chat calls from a queue (JSON objects or raw strings) and records the messages it was sent."""

    name = "fake-model"

    def __init__(self, *answers: Any, ready: bool = True) -> None:
        self.answers = list(answers)
        self.calls: list[list[dict[str, str]]] = []
        self.ready = ready
        self.closed = False

    async def close(self) -> None:
        self.closed = True

    async def is_ready(self) -> bool:
        return self.ready

    async def chat(self, messages: list[dict[str, str]], json_schema: dict[str, Any]) -> str:
        self.calls.append(messages)
        if not self.answers:
            raise ModelBadResponse("no answer queued")
        answer = self.answers.pop(0)
        if isinstance(answer, Exception):
            raise answer
        return answer if isinstance(answer, str) else json.dumps(answer, ensure_ascii=False)


def page(number: int, text: str, blocks: list[dict] | None = None) -> dict:
    return {"pageNumber": number, "text": text, "blocks": blocks or []}


ACCIDENT_FIELDS = [
    {"key": "PlateNumber", "type": "PlateNumber", "description": "Araç plakası"},
    {"key": "PolicyNumber", "type": "Identifier", "description": "Poliçe numarası"},
    {"key": "IncidentDate", "type": "Date", "description": "Kazanın olduğu tarih"},
    {"key": "IncidentLocation", "type": "Text", "description": "Kazanın olduğu yer"},
]

FIELD_SETS = [
    {"category": "AccidentReport", "fields": ACCIDENT_FIELDS},
    {"category": "VehicleRegistration", "fields": [
        {"key": "PlateNumber", "type": "PlateNumber", "description": "Araç plakası"},
        {"key": "ChassisNumber", "type": "Vin", "description": "Şasi numarası"},
        {"key": "NationalIdNumber", "type": "NationalId", "description": "Ruhsat sahibinin T.C. kimlik numarası"},
    ]},
    {"category": "Invoice", "fields": [
        {"key": "InvoiceAmount", "type": "Money", "description": "Fatura genel toplamı"},
        {"key": "Currency", "type": "Currency", "description": "Para birimi"},
    ]},
]


def request(*pages: dict, confirmed: str | None = None) -> dict:
    body = {"pages": list(pages), "fieldSets": FIELD_SETS}
    if confirmed:
        body["confirmedCategory"] = confirmed
    return body
