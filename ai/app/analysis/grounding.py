"""Checks that a quote really is in the page it names.

A small model quotes loosely (spacing, case, punctuation, a dropped word). A quote is accepted when it is in the page
after folding; otherwise the page sentence that shares most of its words stands in for it, when the overlap is high
enough. Anything else is unsupported: a value without a real source is never returned.
"""

from __future__ import annotations

import re

_WORD = re.compile(r"[^\W_]+", re.UNICODE)
_SENTENCE = re.compile(r"(?<=[.!?;])\s+|\n+")
MIN_OVERLAP = 0.6
MAX_SOURCE_LENGTH = 300


def fold(text: str) -> str:
    """Case-, punctuation- and space-insensitive form; Turkish dotted and dotless i fold to the same letter."""
    text = text.replace("İ", "i").replace("I", "i").replace("ı", "i").lower()
    return " ".join(_WORD.findall(text))


def clip(text: str) -> str:
    """At most MAX_SOURCE_LENGTH characters, cut at a word: a cut word would not be found on the page again."""
    text = text.strip()
    if len(text) <= MAX_SOURCE_LENGTH:
        return text
    cut = text[:MAX_SOURCE_LENGTH]
    space = cut.rfind(" ")
    return cut[:space].rstrip() if space > 0 else cut


def contains(text: str, part: str) -> bool:
    folded = fold(part)
    if not folded:
        # Symbols (₺, €, $) have no letters to fold: they must stand in the text as written.
        return bool(part.strip()) and part.strip() in text
    return f" {folded} " in f" {fold(text)} "


def find_quote(quote: str | None, page_text: str) -> tuple[str, bool] | None:
    """The quote as it stands in the page and whether it matched exactly; None when the page does not hold it."""
    if not quote or not quote.strip():
        return None
    if contains(page_text, quote):
        return clip(quote), True

    wanted = set(fold(quote).split())
    best, best_overlap = None, 0.0
    for sentence in _SENTENCE.split(page_text):
        if not sentence.strip():
            continue
        overlap = len(wanted & set(fold(sentence).split())) / len(wanted)
        if overlap > best_overlap:
            best, best_overlap = sentence.strip(), overlap
    if best is None or best_overlap < MIN_OVERLAP:
        return None
    return clip(best), False
