"""Client for the local Ollama runtime. Every failure becomes a ModelError whose status the .NET side knows how to
treat: 503 (down, model not pulled) and 504 (too slow) are retried, 502 (unusable answer) too, within its attempt limit."""

from __future__ import annotations

import asyncio
import re
from typing import Any, Protocol

import httpx

_THINK = re.compile(r"<think>.*?</think>", re.DOTALL | re.IGNORECASE)


class ModelError(Exception):
    status_code = 502
    code = "ModelBadResponse"


class ModelUnavailable(ModelError):
    status_code = 503
    code = "ModelUnavailable"


class ModelTimeout(ModelError):
    status_code = 504
    code = "ModelTimeout"


class ModelBadResponse(ModelError):
    pass


class ChatModel(Protocol):
    name: str

    async def is_ready(self) -> bool: ...

    async def close(self) -> None: ...

    async def chat(self, messages: list[dict[str, str]], json_schema: dict[str, Any]) -> str: ...


class OllamaModel:
    def __init__(self, base_url: str, name: str, *, num_ctx: int, num_predict: int, num_thread: int | None,
                 keep_alive: str, connect_timeout_seconds: float = 5,
                 transport: httpx.AsyncBaseTransport | None = None) -> None:
        self.name = name
        self._options: dict[str, Any] = {"temperature": 0, "num_ctx": num_ctx, "num_predict": num_predict}
        if num_thread:
            self._options["num_thread"] = num_thread
        self._keep_alive = keep_alive
        # One generation at a time: parallel generations on a CPU only slow each other down.
        self._slot = asyncio.Semaphore(1)
        # The whole request deadline is enforced by the caller; only connecting has its own limit.
        self._http = httpx.AsyncClient(base_url=base_url, transport=transport,
                                       timeout=httpx.Timeout(None, connect=connect_timeout_seconds))

    async def close(self) -> None:
        await self._http.aclose()

    async def is_ready(self) -> bool:
        try:
            response = await self._http.get("/api/tags", timeout=5)
            names = {m.get("name") for m in response.json().get("models", [])}
        except (httpx.HTTPError, ValueError, AttributeError):
            return False
        return self.name in names or f"{self.name}:latest" in names

    async def chat(self, messages: list[dict[str, str]], json_schema: dict[str, Any]) -> str:
        payload = {"model": self.name, "messages": messages, "stream": False, "think": False,
                   "format": json_schema, "keep_alive": self._keep_alive, "options": self._options}
        async with self._slot:
            try:
                response = await self._http.post("/api/chat", json=payload)
            except httpx.TimeoutException as error:
                raise ModelTimeout("model request timed out") from error
            except httpx.HTTPError as error:
                raise ModelUnavailable("model runtime unreachable") from error

        if response.status_code == 404 or response.status_code == 429 or response.status_code >= 500:
            raise ModelUnavailable(f"model runtime answered {response.status_code}")
        if response.status_code >= 400:
            raise ModelBadResponse(f"model runtime rejected the request ({response.status_code})")
        try:
            data = response.json()
        except ValueError as error:
            raise ModelBadResponse("model runtime returned invalid JSON") from error
        if data.get("done_reason") == "length":
            raise ModelBadResponse("model answer reached the output limit")
        content = (data.get("message") or {}).get("content")
        if not isinstance(content, str) or not _THINK.sub("", content).strip():
            raise ModelBadResponse("model returned an empty answer")
        return _THINK.sub("", content).strip()
