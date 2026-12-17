"""Errors the API sees as stable codes. 413/415/422 are permanent (the API does not retry); 503/504 are transient."""

from __future__ import annotations


class ExtractionError(Exception):
    def __init__(self, code: str, status_code: int) -> None:
        super().__init__(code)
        self.code = code
        self.status_code = status_code


def unsupported() -> ExtractionError:
    return ExtractionError("UnsupportedFileType", 415)


def corrupt() -> ExtractionError:
    return ExtractionError("CorruptFile", 422)
