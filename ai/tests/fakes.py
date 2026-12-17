from __future__ import annotations

from PIL.Image import Image

from app.ocr import OcrLine, OcrResult


class FakeOcrEngine:
    """Returns one fixed line per image and records what it was asked to read."""

    name = "fake"
    version = "1.0"

    def __init__(self, text: str = "OCR METNI", confidence: float = 0.9, available: bool = True) -> None:
        self.text = text
        self.confidence = confidence
        self.available = available
        self.calls: list[tuple[int, int]] = []

    def is_available(self) -> bool:
        return self.available

    def read(self, picture: Image, timeout_seconds: float) -> OcrResult:
        self.calls.append(picture.size)
        if not self.text:
            return OcrResult(lines=[])
        return OcrResult(lines=[OcrLine(text=self.text, x=0.1, y=0.2, width=0.5, height=0.05, confidence=self.confidence)])
