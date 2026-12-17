"""Asks the model for an answer of a given pydantic shape, with one repair round when the answer does not fit."""

from __future__ import annotations

from typing import TypeVar

from pydantic import BaseModel, ValidationError

from app.analysis.ollama import ChatModel, ModelBadResponse

T = TypeVar("T", bound=BaseModel)

_REPAIR = "Your previous answer was not valid for the required JSON schema ({error}). Answer again with only the corrected JSON."


async def ask_structured(model: ChatModel, system: str, prompt: str, answer_type: type[T]) -> T:
    messages = [{"role": "system", "content": system}, {"role": "user", "content": prompt}]
    schema = answer_type.model_json_schema(by_alias=True)
    answer = await model.chat(messages, schema)
    try:
        return answer_type.model_validate_json(answer)
    except ValidationError as error:
        detail = str(error).replace("\n", " ")[:300]
        repair = messages + [{"role": "assistant", "content": answer[:2000]},
                             {"role": "user", "content": _REPAIR.format(error=detail)}]
        repaired = await model.chat(repair, schema)
        try:
            return answer_type.model_validate_json(repaired)
        except ValidationError as repeated:
            raise ModelBadResponse("model answer does not match the schema") from repeated
