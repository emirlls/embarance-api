import pytest

from app.errors import ExtractionError
from app.file_types import FileKind, detect_kind
from tests import samples


def test_detects_pdf_png_and_jpeg_by_content():
    assert detect_kind(samples.text_pdf("A")) is FileKind.PDF
    assert detect_kind(samples.image(fmt="PNG")) is FileKind.PNG
    assert detect_kind(samples.image(fmt="JPEG")) is FileKind.JPEG


@pytest.mark.parametrize("content", [b"MZ\x90\x00binary", b"<html></html>", b"PK\x03\x04zip"])
def test_rejects_anything_else(content):
    with pytest.raises(ExtractionError) as error:
        detect_kind(content)
    assert error.value.code == "UnsupportedFileType"
    assert error.value.status_code == 415
