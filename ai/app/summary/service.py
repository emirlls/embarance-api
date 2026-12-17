"""Writes the short incident summary of a claim from facts the documents agree on (spec §4.9).

The model only rephrases the given facts and cites them; it is told not to decide anything. The .NET side checks every
sentence again (citations, numbers, decision words), so this service only drops what obviously cannot stand.
"""

from __future__ import annotations

from app.analysis.ollama import ChatModel
from app.analysis.schemas import ModelInfo
from app.analysis.structured import ask_structured
from app.summary.schemas import ModelSentences, Sentence, SummaryRequest, SummaryResponse

PROMPT_VERSION = "claim-summary-v1"
MAX_SENTENCES = 6

# Turkish labels: a small model writes better Turkish from Turkish words than from field keys.
LABELS = {
    "IncidentDate": "Olay tarihi", "IncidentTime": "Olay saati", "IncidentLocation": "Olay yeri",
    "IncidentDescription": "Olayın anlatımı", "PlateNumber": "Araç plakası", "Make": "Araç markası",
    "Model": "Araç modeli", "ModelYear": "Model yılı", "ChassisNumber": "Şasi numarası",
    "PolicyNumber": "Poliçe numarası", "ReportNumber": "Tutanak numarası",
    "EstimatedRepairCost": "Tahmini onarım tutarı", "InvoiceAmount": "Fatura tutarı", "Currency": "Para birimi",
}

_SYSTEM = """You write the incident summary of a Turkish insurance claim file for Embarance, a claim operations tool.
Write 1 to 3 short, neutral, natural Turkish sentences that tell what happened (when, where, which vehicle, how),
using only the given facts. Every sentence lists the ids of the facts it uses in factIds; never write an id
(f1, f2 ...) or a label list in the text itself. Copy dates, times, numbers and plates exactly as given.
Never add anything that is not in the facts. Never judge the claim: no fault (kusur), no payment (ödeme), no
acceptance or rejection, no fraud or suspicion, no legal outcome. Answer only with JSON.

Example facts:
f1 | Olay tarihi | 02.03.2026
f2 | Olay yeri | Çankaya, Ankara
f3 | Araç plakası | 06 XY 1234
Example answer:
{"sentences": [{"text": "Olay 02.03.2026 tarihinde Çankaya, Ankara'da meydana geldi.", "factIds": ["f1", "f2"]},
 {"text": "Olaydaki aracın plakası 06 XY 1234'tür.", "factIds": ["f3"]}]}"""


class ClaimSummarizer:
    def __init__(self, model: ChatModel) -> None:
        self._model = model

    async def summarize(self, request: SummaryRequest) -> SummaryResponse:
        lines = "\n".join(f"{fact.id} | {LABELS.get(fact.key, fact.key)} | {fact.value}" for fact in request.facts)
        prompt = f"Facts (id | key | value):\n{lines}\n\nWrite the summary."
        answer = await ask_structured(self._model, _SYSTEM, prompt, ModelSentences)

        known = {fact.id for fact in request.facts}
        sentences = []
        for sentence in answer.sentences:
            text = " ".join(sentence.text.split())
            cited = list(dict.fromkeys(i for i in sentence.fact_ids if i in known))
            if text and cited:
                sentences.append(Sentence(text=text, fact_ids=cited))

        return SummaryResponse(sentences=sentences[:MAX_SENTENCES],
                               model=ModelInfo(name=self._model.name, prompt_version=PROMPT_VERSION))
