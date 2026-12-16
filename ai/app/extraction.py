"""Turns one stored file into page texts. PDF pages with a usable text layer are read directly; scanned pages and
images go through OCR. Nothing in the file is executed, and limits stop a crafted file from exhausting the server."""

from __future__ import annotations

from io import BytesIO
import re

from PIL import Image, UnidentifiedImageError
import pypdfium2 as pdfium
import pypdfium2.raw as pdfium_c

from app.config import Settings
from app.errors import ExtractionError, corrupt
from app.file_types import FileKind, detect_kind
from app.ocr import OcrEngine, OcrResult, OcrTimeout
from app.schemas import EngineInfo, ExtractionResponse, PageResult, TextBlock

NO_TEXT_FOUND = "NoTextFound"
LOW_OCR_CONFIDENCE = "LowOcrConfidence"
_MEANINGFUL = re.compile(r"\w", re.UNICODE)


class DocumentExtractor:
    def __init__(self, settings: Settings, engine: OcrEngine) -> None:
        self._settings = settings
        self._engine = engine

    def extract(self, content: bytes) -> ExtractionResponse:
        if not content:
            raise ExtractionError("EmptyFile", 422)
        if len(content) > self._settings.max_file_bytes:
            raise ExtractionError("FileTooLarge", 413)

        kind = detect_kind(content)
        pages = self._read_pdf(content) if kind is FileKind.PDF else [self._ocr_page(1, self._open_image(content))]

        warnings = []
        if all(not page.text.strip() for page in pages):
            warnings.append(NO_TEXT_FOUND)
        if any(p.ocr_confidence is not None and p.ocr_confidence < self._settings.low_confidence_threshold for p in pages):
            warnings.append(LOW_OCR_CONFIDENCE)
        return ExtractionResponse(
            pages=pages, warnings=warnings, engine=EngineInfo(name=self._engine.name, version=self._engine.version))

    def _read_pdf(self, content: bytes) -> list[PageResult]:
        try:
            document = pdfium.PdfDocument(content)
        except pdfium.PdfiumError as error:
            raise corrupt() from error
        try:
            if len(document) > self._settings.max_pages:
                raise ExtractionError("TooManyPages", 413)
            return [self._read_pdf_page(document, index) for index in range(len(document))]
        finally:
            document.close()

    def _read_pdf_page(self, document: pdfium.PdfDocument, index: int) -> PageResult:
        page = document[index]
        try:
            text_page = page.get_textpage()
            text = text_page.get_text_bounded().replace("\r\n", "\n").strip()
            text_page.close()
            # A thin text layer on a page that holds images is a scan (perhaps with a stamped page number): OCR it.
            # A page without images has nothing more to read than its text layer, however short.
            thin = len(_MEANINGFUL.findall(text)) < self._settings.min_text_layer_characters
            if not (thin and _has_images(page)):
                return PageResult(page_number=index + 1, method="TextLayer", text=text)

            width, height = page.get_size()
            scale = self._settings.render_dpi / 72
            if width * height * scale * scale > self._settings.max_image_pixels:
                scale = (self._settings.max_image_pixels / (width * height)) ** 0.5
            picture = page.render(scale=scale).to_pil()
        finally:
            page.close()
        return self._ocr_page(index + 1, picture)

    def _open_image(self, content: bytes) -> Image.Image:
        try:
            picture = Image.open(BytesIO(content))
            width, height = picture.size
            if width * height > self._settings.max_image_pixels:
                raise ExtractionError("ImageTooLarge", 413)
            picture.load()
            return picture.convert("RGB")
        except ExtractionError:
            raise
        except (UnidentifiedImageError, OSError, Image.DecompressionBombError) as error:
            raise corrupt() from error

    def _ocr_page(self, page_number: int, picture: Image.Image) -> PageResult:
        try:
            result: OcrResult = self._engine.read(picture, self._settings.ocr_page_timeout_seconds)
        except OcrTimeout as error:
            raise ExtractionError("OcrTimeout", 504) from error
        return PageResult(
            page_number=page_number,
            method="Ocr",
            text=result.text,
            ocr_confidence=result.mean_confidence,
            blocks=[TextBlock(text=l.text, x=l.x, y=l.y, width=l.width, height=l.height, confidence=l.confidence)
                    for l in result.lines],
        )


def _has_images(page: pdfium.PdfPage) -> bool:
    return next(page.get_objects(filter=[pdfium_c.FPDF_PAGEOBJ_IMAGE], max_depth=2), None) is not None
