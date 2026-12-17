from app.analysis.field_rules import find_by_rules, is_valid_national_id
from app.analysis.schemas import FieldDefinition, PageInput


def fields(*specs):
    return [FieldDefinition(key=k, type=t, description="") for k, t in specs]


def pages(*texts):
    return [PageInput(page_number=i + 1, text=t) for i, t in enumerate(texts)]


def test_a_single_plate_is_read_with_its_page():
    found = find_by_rules(fields(("PlateNumber", "PlateNumber")), pages("Başlık", "Araç plakası: 34 ABC 123"))

    plate = found["PlateNumber"]
    assert (plate.value, plate.page_number) == ("34 ABC 123", 2)
    assert "34 ABC 123" in plate.source_text


def test_two_different_plates_are_left_to_the_model():
    found = find_by_rules(fields(("PlateNumber", "PlateNumber")), pages("A aracı 34 ABC 123, B aracı 06 XY 4567"))

    assert "PlateNumber" not in found


def test_a_vin_and_a_valid_national_id_are_read():
    found = find_by_rules(
        fields(("ChassisNumber", "Vin"), ("NationalIdNumber", "NationalId")),
        pages("Şasi No: WVWZZZ1JZXW000001 T.C. Kimlik No: 10000000146"))

    assert found["ChassisNumber"].value == "WVWZZZ1JZXW000001"
    assert found["NationalIdNumber"].value == "10000000146"


def test_an_eleven_digit_number_with_a_wrong_checksum_is_not_a_national_id():
    assert is_valid_national_id("10000000146")
    assert not is_valid_national_id("12345678901")
    found = find_by_rules(fields(("NationalIdNumber", "NationalId")), pages("Telefon: 12345678901"))
    assert "NationalIdNumber" not in found


def test_labelled_values_are_read_from_the_same_line():
    found = find_by_rules(
        fields(("PolicyNumber", "Identifier"), ("IncidentDate", "Date"), ("InvoiceAmount", "Money"), ("Currency", "Currency")),
        pages("Poliçe No: KSK-2026/00123\nKaza Tarihi: 14.11.2026 Saat 17:40\nGenel Toplam: 12.450,75 TL"))

    assert found["PolicyNumber"].value == "KSK-2026/00123"
    assert found["IncidentDate"].value == "14.11.2026"
    assert found["InvoiceAmount"].value == "12.450,75"
    assert found["Currency"].value == "TL"


def test_an_english_format_amount_is_not_cut_short():
    found = find_by_rules(fields(("InvoiceAmount", "Money"),), pages("Genel Toplam: 1,250.00 TL"))

    assert found.get("InvoiceAmount") is None or found["InvoiceAmount"].value != "1"


def test_an_unlabelled_date_is_not_guessed():
    found = find_by_rules(fields(("IncidentDate", "Date"),), pages("Belge 01.02.2026 tarihinde düzenlendi."))

    assert "IncidentDate" not in found
