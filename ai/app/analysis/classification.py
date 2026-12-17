"""Document category from keywords, combined with the model's answer.

The model's own confidence is not a reliability measure (spec §5.3), so it is not asked for. Confidence comes from
agreement instead: rule and model agree → 0.9; only the model → 0.7; only the rule → 0.65; they disagree → the rule's
category at 0.5, which always goes to human review.
"""

from __future__ import annotations

from app.analysis.grounding import fold
from app.analysis.schemas import PageInput

CATEGORIES: dict[str, str] = {
    "AccidentReport": "Kaza tespit tutanağı (trafik kazası tutanağı, sürücü beyanları, kroki)",
    "VehicleRegistration": "Araç ruhsatı / tescil belgesi",
    "DriverLicense": "Sürücü belgesi (ehliyet)",
    "PolicyDocument": "Sigorta poliçesi (trafik veya kasko)",
    "DamagePhoto": "Hasarlı aracın fotoğrafı",
    "ExpertReport": "Eksper raporu",
    "RepairEstimate": "Onarım teklifi / servis ön keşif",
    "Invoice": "Fatura",
    "IdentityDocument": "Kimlik kartı / nüfus cüzdanı",
    "Other": "Yukarıdakilerden hiçbiri olmayan belge",
}

KEYWORDS: dict[str, tuple[str, ...]] = {
    "AccidentReport": ("kaza tespit tutanağı", "sürücü beyanı", "kazanın olduğu yer", "kroki", "kaza tarihi"),
    "VehicleRegistration": ("araç tescil belgesi", "ruhsat", "şasi no", "motor no", "tescil tarihi"),
    "DriverLicense": ("sürücü belgesi", "driving licence", "ehliyet", "belge sınıfı"),
    "PolicyDocument": ("poliçe", "sigorta ettiren", "teminat", "prim", "sigortalı"),
    "ExpertReport": ("eksper raporu", "ekspertiz", "eksper", "hasar tespit"),
    "RepairEstimate": ("onarım teklifi", "ön keşif", "işçilik", "yedek parça", "teklif"),
    "Invoice": ("fatura", "genel toplam", "kdv", "vergi dairesi", "ettn"),
    "IdentityDocument": ("türkiye cumhuriyeti kimlik kartı", "nüfus cüzdanı", "kimlik kartı", "seri no", "doğum yeri"),
}
MIN_KEYWORD_HITS = 2


def rule_category(pages: list[PageInput]) -> tuple[str | None, int]:
    text = f" {fold(' '.join(page.text for page in pages))} "
    scores = {category: sum(1 for word in words if f" {fold(word)} " in text) for category, words in KEYWORDS.items()}
    best = max(scores, key=scores.get)
    ranked = sorted(scores.values(), reverse=True)
    if ranked[0] < MIN_KEYWORD_HITS or ranked[0] == ranked[1]:
        return None, 0
    return best, scores[best]


def combine(rule: str | None, model: str | None) -> tuple[str, float, str]:
    if rule and model:
        return (rule, 0.9, "RuleAndModel") if rule == model else (rule, 0.5, "Rule")
    if model:
        return model, 0.7, "Model"
    if rule:
        return rule, 0.65, "Rule"
    return "Unknown", 0.0, "None"
