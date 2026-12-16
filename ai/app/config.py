"""Service settings, read once from the environment (EMBARANCE_AI_*). Defaults suit a CPU-only VDS."""

from __future__ import annotations

from dataclasses import dataclass, fields
from functools import lru_cache
import os

ENV_PREFIX = "EMBARANCE_AI_"


@dataclass(frozen=True)
class Settings:
    # Same limit as the API's upload limit (25 MB).
    max_file_bytes: int = 25 * 1024 * 1024
    max_pages: int = 50
    # Decompression-bomb guard: images (and rendered pages) above this many pixels are refused.
    max_image_pixels: int = 60_000_000
    # A PDF page with fewer meaningful characters than this in its text layer is treated as scanned and OCR'd.
    min_text_layer_characters: int = 40
    render_dpi: int = 300
    ocr_languages: str = "tur+eng"
    ocr_page_timeout_seconds: float = 60
    # Below this mean word confidence (0..1) a page is flagged for human review.
    low_confidence_threshold: float = 0.6
    # OCR is CPU bound: more parallel pages only slow each other down.
    max_parallel_documents: int = 1


@lru_cache
def get_settings() -> Settings:
    values = {}
    for field in fields(Settings):
        raw = os.environ.get(ENV_PREFIX + field.name.upper())
        if raw is not None:
            values[field.name] = field.type(raw) if callable(field.type) else type(field.default)(raw)
    return Settings(**values)
