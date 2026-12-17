"""Runs only where the Tesseract binary is installed (the service image); proves the real adapter reads Turkish."""

import os

import pytest

from app.config import Settings
from app.extraction import DocumentExtractor
from app.ocr import TesseractOcrEngine
from tests import samples

engine = TesseractOcrEngine("tur+eng")
pytestmark = pytest.mark.skipif(not engine.is_available(), reason="Tesseract is not installed here")


def test_reads_a_scanned_page_with_line_boxes():
    result = DocumentExtractor(Settings(), engine).extract(samples.scanned_pdf(pages=1))

    page = result.pages[0]
    assert page.method == "Ocr"
    assert "SAYFA 1" in page.text.upper()
    assert page.ocr_confidence is not None and page.ocr_confidence > 0.5
    block = page.blocks[0]
    assert 0 <= block.x < 1 and 0 <= block.y < 1 and 0 < block.width <= 1


# Pillow's built-in font has no Turkish letters; the sample needs a real one (fonts-dejavu-core).
TURKISH_FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"


@pytest.mark.skipif(not os.path.exists(TURKISH_FONT), reason="DejaVu font is not installed here")
def test_reads_turkish_characters():
    picture = samples.image("ŞİŞLİ ÇAĞLAYAN ÖĞÜT", size=(1600, 400), font_path=TURKISH_FONT)

    result = DocumentExtractor(Settings(), engine).extract(picture)

    assert "ŞİŞLİ" in result.pages[0].text
