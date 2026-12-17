"""The file type comes from the content, never from the name or the declared content type."""

from __future__ import annotations

from enum import Enum

from app.errors import unsupported


class FileKind(str, Enum):
    PDF = "pdf"
    PNG = "png"
    JPEG = "jpeg"


_SIGNATURES: tuple[tuple[bytes, FileKind], ...] = (
    (b"%PDF-", FileKind.PDF),
    (b"\x89PNG\r\n\x1a\n", FileKind.PNG),
    (b"\xff\xd8\xff", FileKind.JPEG),
)


def detect_kind(content: bytes) -> FileKind:
    for signature, kind in _SIGNATURES:
        if content.startswith(signature):
            return kind
    raise unsupported()
