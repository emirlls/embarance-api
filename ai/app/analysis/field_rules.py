"""Deterministic readers for formulaic fields. They run before the model and win over it.

A rule answers only when the document leaves no doubt: an identifier pattern that occurs once (plate, VIN, a T.C.
kimlik no with a valid checksum), or a value on the same line as its label (Poliçe No:, Kaza Tarihi:, Genel Toplam:).
Anything ambiguous is left to the model, whose answer is then checked against the text.
"""

from __future__ import annotations

from dataclasses import dataclass
import re

from app.analysis.grounding import clip
from app.analysis.schemas import FieldDefinition, PageInput

_LETTERS = "A-ZÇĞİÖŞÜ"
PATTERNS: dict[str, re.Pattern[str]] = {
    "PlateNumber": re.compile(rf"(?<![\w/])(0[1-9]|[1-7]\d|8[01])\s?([{_LETTERS}]{{1,3}})\s?(\d{{2,4}})(?![\w/])"),
    "Vin": re.compile(r"(?<![A-Z0-9])[A-HJ-NPR-Z0-9]{17}(?![A-Z0-9])"),
    "NationalId": re.compile(r"(?<!\d)[1-9]\d{10}(?!\d)"),
    "Date": re.compile(r"(?<!\d)(\d{1,2}[./-]\d{1,2}[./-]\d{4}|\d{4}-\d{2}-\d{2})(?!\d)"),
    "Time": re.compile(r"(?<!\d)([01]?\d|2[0-3])[:.][0-5]\d(?!\d)"),
    # Turkish (12.450,75) or plain (1250.5) amounts, matched whole: "1,250.00" is not read as "1".
    "Money": re.compile(r"(?<![\d.,])(?:\d{1,3}(?:[.\s]\d{3})+(?:,\d{1,2})?|\d+(?:[.,]\d{1,2})?)(?![.,]?\d)"),
    "Currency": re.compile(r"(?<![\w])(TL|TRY|₺|EUR|€|USD|\$)(?![\w])"),
    "Year": re.compile(r"(?<!\d)(19[5-9]\d|20[0-4]\d)(?!\d)"),
    "Identifier": re.compile(r"[A-Z0-9][A-Z0-9\-/.]{2,39}", re.IGNORECASE),
}

# Labels (folded to lower case Turkish) that introduce a field's value on the same line.
LABELS: dict[str, tuple[str, ...]] = {
    "PolicyNumber": ("poliçe no", "poliçe numarası", "police no"),
    "ReportNumber": ("tutanak no", "rapor no"),
    "ClaimNumber": ("hasar dosya no", "hasar no"),
    "IncidentDate": ("kaza tarihi", "olay tarihi", "hasar tarihi"),
    "IncidentTime": ("kaza saati", "olay saati"),
    "DriverLicenseNumber": ("ehliyet no", "sürücü belgesi no", "belge no"),
    "ModelYear": ("model yılı",),
    "InvoiceAmount": ("genel toplam", "fatura tutarı", "ödenecek tutar"),
    "EstimatedRepairCost": ("tahmini onarım", "onarım bedeli", "hasar tutarı", "toplam hasar"),
    "DeductibleAmount": ("muafiyet",),
}

# Types whose value is unambiguous when it occurs exactly once in the document.
_UNIQUE_TYPES = {"PlateNumber", "Vin", "NationalId", "Currency"}


@dataclass(frozen=True)
class RuleMatch:
    value: str
    page_number: int
    source_text: str


def is_valid_national_id(value: str) -> bool:
    """T.C. kimlik no: 11 digits, no leading zero, two check digits."""
    if not re.fullmatch(r"[1-9]\d{10}", value):
        return False
    digits = [int(c) for c in value]
    tenth = ((sum(digits[0:9:2]) * 7) - sum(digits[1:8:2])) % 10
    return tenth == digits[9] and sum(digits[:10]) % 10 == digits[10]


def find_by_rules(fields: list[FieldDefinition], pages: list[PageInput]) -> dict[str, RuleMatch]:
    found: dict[str, RuleMatch] = {}
    for field in fields:
        match = _labelled(field, pages) or (_unique(field, pages) if field.type in _UNIQUE_TYPES else None)
        if match:
            found[field.key] = match
    return found


def _labelled(field: FieldDefinition, pages: list[PageInput]) -> RuleMatch | None:
    labels = LABELS.get(field.key)
    pattern = PATTERNS.get(field.type)
    if not labels or pattern is None:
        return None
    for page in pages:
        for line in page.text.splitlines():
            lowered = _lower(line)
            for label in labels:
                start = lowered.find(label)
                if start < 0:
                    continue
                rest = line[start + len(label):].lstrip(" :.-\t")
                value = pattern.search(rest)
                # An identifier has digits: "Poliçe No: Yok" holds no number.
                if value and field.type == "Identifier" and not any(c.isdigit() for c in value.group(0)):
                    continue
                if value and rest[: value.start()].strip(" :") == "":
                    return RuleMatch(value.group(0).strip(), page.page_number, clip(line))
    return None


def _unique(field: FieldDefinition, pages: list[PageInput]) -> RuleMatch | None:
    pattern = PATTERNS[field.type]
    hits: list[tuple[str, int, str]] = []
    for page in pages:
        for line in page.text.splitlines():
            for match in pattern.finditer(line):
                value = match.group(0).strip()
                if field.type == "NationalId" and not is_valid_national_id(value):
                    continue
                hits.append((value, page.page_number, line.strip()))
    distinct = {_compact(value) for value, _, _ in hits}
    if len(distinct) != 1:
        return None
    value, page_number, line = hits[0]
    return RuleMatch(value, page_number, clip(line))


def _compact(value: str) -> str:
    return re.sub(r"[\s\-]", "", value).upper().replace("₺", "TL").replace("TRY", "TL")


def _lower(text: str) -> str:
    return text.replace("I", "ı").replace("İ", "i").lower()
