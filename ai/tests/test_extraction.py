import pytest

from app.config import Settings
from app.errors import ExtractionError
from app.extraction import DocumentExtractor
from tests import samples
from tests.fakes import FakeOcrEngine


def extractor(engine=None, **overrides):
    return DocumentExtractor(Settings(**overrides), engine or FakeOcrEngine())


def test_text_layer_pdf_is_read_without_ocr():
    engine = FakeOcrEngine()

    result = extractor(engine).extract(samples.text_pdf("KAZA TESPIT TUTANAGI 34ABC123", "Ikinci sayfa"))

    assert [p.page_number for p in result.pages] == [1, 2]
    assert result.pages[0].method == "TextLayer"
    assert "34ABC123" in result.pages[0].text
    assert result.pages[0].ocr_confidence is None
    assert engine.calls == []


def test_scanned_pdf_pages_go_through_ocr():
    engine = FakeOcrEngine(text="SAYFA METNI", confidence=0.8)

    result = extractor(engine).extract(samples.scanned_pdf(pages=2))

    assert [p.method for p in result.pages] == ["Ocr", "Ocr"]
    assert result.pages[1].text == "SAYFA METNI"
    assert result.pages[0].ocr_confidence == pytest.approx(0.8)
    block = result.pages[0].blocks[0]
    assert (block.x, block.y, block.width, block.height) == (0.1, 0.2, 0.5, 0.05)
    assert len(engine.calls) == 2


def test_image_is_read_with_ocr_as_a_single_page():
    result = extractor().extract(samples.image(fmt="JPEG"))

    assert len(result.pages) == 1
    assert result.pages[0].method == "Ocr"
    assert result.engine.name == "fake"


def test_page_without_any_text_is_reported():
    result = extractor(FakeOcrEngine(text="")).extract(samples.image())

    assert result.pages[0].text == ""
    assert "NoTextFound" in result.warnings


def test_low_ocr_confidence_is_reported():
    result = extractor(FakeOcrEngine(confidence=0.3)).extract(samples.image())

    assert "LowOcrConfidence" in result.warnings


@pytest.mark.parametrize(
    ("content", "code", "status"),
    [
        (b"", "EmptyFile", 422),
        (b"%PDF-1.7\nthis is not a pdf", "CorruptFile", 422),
        (b"\x89PNG\r\n\x1a\nbroken", "CorruptFile", 422),
    ],
)
def test_unreadable_files_are_refused(content, code, status):
    with pytest.raises(ExtractionError) as error:
        extractor().extract(content)
    assert (error.value.code, error.value.status_code) == (code, status)


def test_too_many_pages_are_refused():
    with pytest.raises(ExtractionError) as error:
        extractor(max_pages=2).extract(samples.text_pdf("1", "2", "3"))
    assert (error.value.code, error.value.status_code) == ("TooManyPages", 413)


def test_too_large_files_are_refused():
    with pytest.raises(ExtractionError) as error:
        extractor(max_file_bytes=100).extract(samples.text_pdf("x" * 200))
    assert (error.value.code, error.value.status_code) == ("FileTooLarge", 413)


def test_oversized_images_are_refused_before_decoding():
    with pytest.raises(ExtractionError) as error:
        extractor(max_image_pixels=1000).extract(samples.image(size=(200, 200)))
    assert (error.value.code, error.value.status_code) == ("ImageTooLarge", 413)
