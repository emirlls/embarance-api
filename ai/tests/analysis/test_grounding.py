from app.analysis.grounding import contains, find_quote, fold


def test_fold_ignores_case_punctuation_spacing_and_turkish_i():
    assert fold("  KADIKÖY,  İstanbul ") == fold("kadiköy istanbul")


def test_an_exact_quote_is_found():
    assert find_quote("34 ABC 123", "Plaka: 34 ABC 123 olan araç") == ("34 ABC 123", True)


def test_a_loose_quote_is_replaced_by_the_sentence_that_holds_it():
    quote, exact = find_quote("kaza kadıköy oldu", "Kaza Kadıköy'de oldu. Hava yağmurluydu.")

    assert (quote, exact) == ("Kaza Kadıköy'de oldu.", False)


def test_a_currency_symbol_is_found_as_written():
    assert contains("Genel Toplam: 1.250 ₺", "₺")
    assert not contains("Genel Toplam: 1.250 TL", "€")


def test_a_long_sentence_is_cut_at_a_word():
    sentence = "Kaza Kadıköy'de oldu " + "uzun " * 100 + "."
    quote, _ = find_quote("kaza kadıköy oldu", sentence)

    assert len(quote) <= 300 and sentence.startswith(quote) and sentence[len(quote)] == " "


def test_a_quote_that_is_not_in_the_text_is_rejected():
    assert find_quote("06 XYZ 999", "Plaka: 34 ABC 123") is None
    assert find_quote("", "Plaka: 34 ABC 123") is None
