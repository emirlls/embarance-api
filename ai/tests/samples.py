"""Builds small sample files in memory so the tests carry no binary fixtures."""

from __future__ import annotations

from io import BytesIO

from PIL import Image, ImageDraw, ImageFont


def text_pdf(*page_texts: str) -> bytes:
    """A PDF whose pages carry a real text layer (Helvetica, ASCII text)."""
    objects: list[bytes] = []
    page_ids = [3 + 2 * i for i in range(len(page_texts))]
    font_id = 3 + 2 * len(page_texts)
    objects.append(b"<< /Type /Catalog /Pages 2 0 R >>")
    kids = " ".join(f"{pid} 0 R" for pid in page_ids)
    objects.append(f"<< /Type /Pages /Kids [{kids}] /Count {len(page_texts)} >>".encode())
    for index, text in enumerate(page_texts):
        content_id = page_ids[index] + 1
        objects.append(
            f"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 {font_id} 0 R >> >> "
            f"/Contents {content_id} 0 R >>".encode())
        stream = f"BT /F1 14 Tf 72 760 Td ({text}) Tj ET".encode()
        objects.append(b"<< /Length " + str(len(stream)).encode() + b" >>\nstream\n" + stream + b"\nendstream")
    objects.append(b"<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>")

    output = BytesIO()
    output.write(b"%PDF-1.7\n")
    offsets = []
    for number, body in enumerate(objects, start=1):
        offsets.append(output.tell())
        output.write(f"{number} 0 obj\n".encode() + body + b"\nendobj\n")
    xref = output.tell()
    output.write(f"xref\n0 {len(objects) + 1}\n0000000000 65535 f \n".encode())
    for offset in offsets:
        output.write(f"{offset:010d} 00000 n \n".encode())
    output.write(f"trailer\n<< /Size {len(objects) + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n".encode())
    return output.getvalue()


def image(text: str = "KAZA TESPIT TUTANAGI", fmt: str = "PNG", size: tuple[int, int] = (1200, 400),
          font_path: str | None = None) -> bytes:
    canvas = Image.new("RGB", size, "white")
    font = ImageFont.truetype(font_path, 64) if font_path else ImageFont.load_default(64)
    ImageDraw.Draw(canvas).text((40, 150), text, fill="black", font=font)
    output = BytesIO()
    canvas.save(output, fmt)
    return output.getvalue()


def scanned_pdf(pages: int = 1) -> bytes:
    """A PDF with images only (no text layer), like a scanned paper form."""
    frames = [Image.open(BytesIO(image(f"SAYFA {n + 1}"))).convert("RGB") for n in range(pages)]
    output = BytesIO()
    frames[0].save(output, "PDF", save_all=True, append_images=frames[1:], resolution=150)
    return output.getvalue()
