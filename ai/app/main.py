"""Embarance document processing service: page text extraction (PDF text layer, OCR for scans and photos), document
analysis and the claim incident summary with the local model.

Stateless and internal: it sees one file, one document's pages or one claim's facts per request, never the database,
the document store or other tenant data (spec §5.1, §5.5). Status codes are the contract with the .NET worker: 413/415/422 are permanent and not retried,
503/504 are transient. File contents and extracted text are never logged.
"""

from __future__ import annotations

import asyncio
import logging
import re
import time
from contextlib import asynccontextmanager
from typing import Annotated

from fastapi import FastAPI, File, Request, UploadFile
from fastapi.responses import JSONResponse, Response
from starlette.concurrency import run_in_threadpool

from app.analysis.ollama import ChatModel, ModelError, OllamaModel
from app.analysis.schemas import AnalysisRequest, AnalysisResponse
from app.analysis.service import DocumentAnalyzer
from app.config import Settings, get_settings
from app.errors import ExtractionError
from app.extraction import DocumentExtractor
from app.observability import RequestMetrics, configure_logging, endpoint_of
from app.ocr import OcrEngine, TesseractOcrEngine
from app.schemas import ExtractionResponse
from app.summary.schemas import SummaryRequest, SummaryResponse
from app.summary.service import ClaimSummarizer

CORRELATION_HEADER = "X-Correlation-Id"
_CORRELATION_ID = re.compile(r"^[A-Za-z0-9._:-]{1,64}$")
_READ_CHUNK = 1024 * 1024

logger = logging.getLogger("embarance.ai")


def create_app(settings: Settings | None = None, engine: OcrEngine | None = None,
               model: ChatModel | None = None) -> FastAPI:
    settings = settings or get_settings()
    engine = engine or TesseractOcrEngine(settings.ocr_languages)
    model = model or OllamaModel(
        settings.ollama_base_url, settings.model_name, num_ctx=settings.model_num_ctx,
        num_predict=settings.model_num_predict, num_thread=settings.model_num_thread or None,
        keep_alive=settings.model_keep_alive)
    extractor = DocumentExtractor(settings, engine)
    analyzer = DocumentAnalyzer(model)
    summarizer = ClaimSummarizer(model)
    slots = asyncio.Semaphore(settings.max_parallel_documents)
    metrics = RequestMetrics()

    @asynccontextmanager
    async def lifespan(_: FastAPI):
        yield
        close = getattr(model, "close", None)
        if close is not None:
            await close()

    app = FastAPI(title="Embarance AI", version="0.1.0", docs_url=None, redoc_url=None, openapi_url=None,
                  lifespan=lifespan)

    @app.middleware("http")
    async def log_request(request: Request, call_next):
        raw = request.headers.get(CORRELATION_HEADER, "")
        correlation_id = raw if _CORRELATION_ID.match(raw) else "-"
        started = time.perf_counter()
        response = await call_next(request)
        endpoint = endpoint_of(request)
        if endpoint is not None:
            elapsed = time.perf_counter() - started
            metrics.observe(endpoint, response.status_code, elapsed)
            logger.info("%s %s -> %s", request.method, endpoint, response.status_code, extra={
                "correlation_id": correlation_id, "method": request.method, "path": endpoint,
                "status": response.status_code, "duration_ms": round(elapsed * 1000)})
        return response

    @app.exception_handler(ExtractionError)
    async def extraction_error(_: Request, error: ExtractionError) -> JSONResponse:
        return JSONResponse(status_code=error.status_code, content={"code": error.code})

    @app.exception_handler(ModelError)
    async def model_error(_: Request, error: ModelError) -> JSONResponse:
        logger.warning("Model call failed: %s", error.code, extra={"code": error.code})
        return JSONResponse(status_code=error.status_code, content={"code": error.code})

    @app.get("/metrics")
    async def scrape() -> Response:
        return Response(metrics.render(), media_type=metrics.content_type)

    @app.get("/health/live")
    async def live() -> dict:
        return {"status": "ok"}

    @app.get("/health/ready")
    async def ready() -> JSONResponse:
        if not engine.is_available():
            return JSONResponse(status_code=503, content={"status": "ocr-engine-unavailable"})
        # Text extraction works without the model; analysis requests wait (503, retried) until it is pulled.
        return JSONResponse(content={"status": "ok", "engine": {"name": engine.name, "version": engine.version},
                                     "model": {"name": model.name, "ready": await model.is_ready()}})

    @app.post("/v1/documents/extract", response_model=ExtractionResponse, response_model_by_alias=True)
    async def extract(file: Annotated[UploadFile, File()]) -> ExtractionResponse:
        content = await _read_limited(file, settings.max_file_bytes)
        async with slots:
            return await run_in_threadpool(extractor.extract, content)

    @app.post("/v1/documents/analyze", response_model=AnalysisResponse, response_model_by_alias=True)
    async def analyze(request: AnalysisRequest) -> AnalysisResponse:
        if sum(len(page.text) for page in request.pages) > settings.max_analysis_characters:
            raise ExtractionError("TextTooLong", 413)
        try:
            return await asyncio.wait_for(analyzer.analyze(request), settings.analysis_timeout_seconds)
        except TimeoutError as error:
            raise ExtractionError("AnalysisTimeout", 504) from error

    @app.post("/v1/claims/summarize", response_model=SummaryResponse, response_model_by_alias=True)
    async def summarize(request: SummaryRequest) -> SummaryResponse:
        try:
            return await asyncio.wait_for(summarizer.summarize(request), settings.analysis_timeout_seconds)
        except TimeoutError as error:
            raise ExtractionError("SummaryTimeout", 504) from error

    return app


async def _read_limited(file: UploadFile, limit: int) -> bytes:
    buffer = bytearray()
    while chunk := await file.read(_READ_CHUNK):
        buffer.extend(chunk)
        if len(buffer) > limit:
            raise ExtractionError("FileTooLarge", 413)
    return bytes(buffer)


def build_app() -> FastAPI:
    """Entry point for uvicorn (``--factory``): reads the environment and finds the Tesseract binary."""
    configure_logging()
    return create_app()
