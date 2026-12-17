from app.analysis.classification import combine, rule_category
from app.analysis.schemas import PageInput


def test_keywords_choose_a_category():
    category, score = rule_category([PageInput(page_number=1, text="KAZA TESPİT TUTANAĞI - Kazanın olduğu yer, sürücü beyanı")])

    assert category == "AccidentReport"
    assert score >= 2


def test_without_enough_keywords_there_is_no_rule_category():
    assert rule_category([PageInput(page_number=1, text="Merhaba dünya")]) == (None, 0)


def test_confidence_comes_from_agreement_not_from_the_model():
    assert combine("Invoice", "Invoice") == ("Invoice", 0.9, "RuleAndModel")
    assert combine(None, "Invoice") == ("Invoice", 0.7, "Model")
    assert combine("Invoice", None) == ("Invoice", 0.65, "Rule")
    assert combine("Invoice", "ExpertReport") == ("Invoice", 0.5, "Rule")
    assert combine(None, None) == ("Unknown", 0.0, "None")
