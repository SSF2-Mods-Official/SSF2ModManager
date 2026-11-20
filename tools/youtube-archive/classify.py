"""Classify mod type and permission signals from title + description."""
from __future__ import annotations

import re

PACK_RE = re.compile(
    r"\b(mod\s*pack|pack\s+of|compilation|mega\s*pack|character\s*pack|"
    r"stage\s*pack|all\s+in\s+one|collection)\b",
    re.I,
)
STAGE_RE = re.compile(
    r"\b(stage|stages|map|battlefield|final\s*destination|training\s*room|"
    r"omega\s*form)\b",
    re.I,
)
CHAR_RE = re.compile(
    r"\b(character|fighter|moveset|costume|echo\s*fighter|css)\b",
    re.I,
)
EXPLICIT_RE = re.compile(
    r"(free\s+to\s+(re)?upload|feel\s+free\s+to\s+(share|reupload|download)|"
    r"creative\s+commons|cc\s*by|permission\s+to\s+(share|reupload)|"
    r"you\s+may\s+(share|reupload|redistribute)|open\s+for\s+reupload)",
    re.I,
)
RESTRICTIVE_RE = re.compile(
    r"(do\s+not\s+reupload|don't\s+reupload|do\s+not\s+redistribute|"
    r"don't\s+redistribute|ask\s+(for\s+)?permission|no\s+reupload|"
    r"all\s+rights\s+reserved|not\s+for\s+redistribution)",
    re.I,
)


def classify_mod_type(title: str, description: str) -> str:
    text = f"{title}\n{description or ''}"
    t = title or ""
    if PACK_RE.search(text):
        return "pack"
    # Title wins when it clearly names one kind
    if re.search(r"\bstage\b", t, re.I) and not re.search(r"\bcharacter\b", t, re.I):
        return "stage"
    if re.search(r"\bcharacter\b", t, re.I):
        return "character"
    stage = bool(STAGE_RE.search(text))
    char = bool(CHAR_RE.search(text))
    if stage and not char:
        return "stage"
    if char and not stage:
        return "character"
    # "SSF2 Mods | Name Release" with no stage keyword → character (common upload style)
    if re.search(r"\b(release|released|moveset)\b", t, re.I) and not stage:
        return "character"
    if stage:
        return "stage"
    if char:
        return "character"
    return "other"


def classify_permission(description: str) -> str:
    text = description or ""
    if RESTRICTIVE_RE.search(text):
        return "restrictive"
    if EXPLICIT_RE.search(text):
        return "explicit"
    return "unclear"


def summarize_description(title: str, description: str, max_sentences: int = 3) -> str:
    raw = (description or "").strip()
    if not raw:
        return f"YouTube mod video: {title}".strip()
    # Collapse whitespace / drop pure URL lines
    lines = []
    for line in raw.splitlines():
        s = line.strip()
        if not s:
            continue
        if re.match(r"^https?://\S+$", s):
            continue
        lines.append(s)
    text = " ".join(lines)
    parts = re.split(r"(?<=[.!?])\s+", text)
    kept = [p.strip() for p in parts if p.strip()][:max_sentences]
    if not kept:
        return f"YouTube mod video: {title}".strip()
    summary = " ".join(kept)
    if len(summary) > 480:
        summary = summary[:477] + "..."
    return summary
