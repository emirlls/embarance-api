"""OCR behind a small interface, so the engine can be swapped (PaddleOCR, a cloud engine...) after it is measured on
real Turkish claim documents. Tesseract is the first adapter: light, CPU only, with Turkish language data."""

from __future__ import annotations

from dataclasses import dataclass
from typing import Protocol

from PIL.Image import Image


@dataclass(frozen=True)
class OcrLine:
    """One line of text; the box is normalized to the page (0..1, origin top left)."""

    text: str
    x: float
    y: float
    width: float
    height: float
    confidence: float


@dataclass(frozen=True)
class OcrResult:
    lines: list[OcrLine]

    @property
    def text(self) -> str:
        return "\n".join(line.text for line in self.lines)

    @property
    def mean_confidence(self) -> float | None:
        if not self.lines:
            return None
        return sum(line.confidence for line in self.lines) / len(self.lines)


class OcrEngine(Protocol):
    name: str
    version: str

    def is_available(self) -> bool: ...

    def read(self, picture: Image, timeout_seconds: float) -> OcrResult: ...


class OcrTimeout(Exception):
    pass


class TesseractOcrEngine:
    name = "tesseract"

    def __init__(self, languages: str) -> None:
        self._languages = languages
        self.version = self._detect_version()

    @staticmethod
    def _detect_version() -> str:
        try:
            import pytesseract

            return str(pytesseract.get_tesseract_version())
        except Exception:  # noqa: BLE001 - the binary is missing; readiness reports it
            return "unavailable"

    def is_available(self) -> bool:
        return self.version != "unavailable"

    def read(self, picture: Image, timeout_seconds: float) -> OcrResult:
        import pytesseract

        try:
            data = pytesseract.image_to_data(
                picture, lang=self._languages, output_type=pytesseract.Output.DICT, timeout=timeout_seconds)
        except RuntimeError as error:  # pytesseract raises RuntimeError on its own timeout
            raise OcrTimeout() from error
        return OcrResult(lines=_group_lines(data, *picture.size))


def _group_lines(data: dict, page_width: int, page_height: int) -> list[OcrLine]:
    """Tesseract reports words; Faz 4 cites lines, so words are joined per (block, paragraph, line)."""
    grouped: dict[tuple[int, int, int], list[int]] = {}
    for index, word in enumerate(data["text"]):
        confidence = float(data["conf"][index])
        if not word.strip() or confidence < 0:
            continue
        key = (data["block_num"][index], data["par_num"][index], data["line_num"][index])
        grouped.setdefault(key, []).append(index)

    lines = []
    for key in sorted(grouped):
        indexes = grouped[key]
        left = min(data["left"][i] for i in indexes)
        top = min(data["top"][i] for i in indexes)
        right = max(data["left"][i] + data["width"][i] for i in indexes)
        bottom = max(data["top"][i] + data["height"][i] for i in indexes)
        lines.append(OcrLine(
            text=" ".join(data["text"][i].strip() for i in indexes),
            x=round(left / page_width, 4),
            y=round(top / page_height, 4),
            width=round((right - left) / page_width, 4),
            height=round((bottom - top) / page_height, 4),
            confidence=round(sum(float(data["conf"][i]) for i in indexes) / len(indexes) / 100, 4),
        ))
    return lines
