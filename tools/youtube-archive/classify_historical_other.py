#!/usr/bin/env python3
"""
Reclassify historical byType.other rows that have Working links.

  python classify_historical_other.py --dry-run
  python classify_historical_other.py --apply
"""
from __future__ import annotations

import argparse
import json
import re
import sys
from datetime import datetime, timezone

from paths_util import HISTORICAL_RESULTS, ensure_dirs

PACK_RE = re.compile(
    r"\b(mod\s*packs?|modpacks?|packs?\s+of|compilation|mega\s*packs?|"
    r"character\s*packs?|stage\s*packs?|all\s+in\s+one|"
    r"\d{2,}\s*(chars?|characters|stages|mods))\b",
    re.I,
)
STAGE_RE = re.compile(
    r"\b(stage|stages|battlefield|final\s*destination|temple|dreamland|"
    r"hall|plains|passage|omega\s*form|map\s*mod|stage\s*mod|"
    r"over\s+(dream\s*land|jungle|battlefield|fd)\b)",
    re.I,
)
TOOLS_RE = re.compile(
    r"\b("
    r"css|menu|announcer|sfx|audio|voice|voices|voiced|voz|music|ost|theme|"
    r"sandbox|training|trainer|slot\s*editor|hud|ui\s*mod|"
    r"settings?|helper|tool|tools|loader|launcher|patcher|"
    r"framerate|fps|green\s*screen|blue\s*screen|camera|replay|"
    r"netplay|balance\s*mod|gameplay\s*mod|physics|hitbox|"
    r"como\s+(descargar|instalar)|how\s+to\s+(download|install)|"
    r"tutorial|install\s+guide|custom\s+menu|ambiance|fxs?"
    r")\b",
    re.I,
)
# Gameplay / not a release
OTHER_RE = re.compile(
    r"\b("
    r"online\s+match|gameplay|batalla\s+completa|best\s+of|"
    r"comparison|montage|montaje|session\s+with|challenges?|"
    r"rage!!!|vs\.?\s+\w+\s*$"
    r")\b",
    re.I,
)
# Strong character release signals
CHAR_RE = re.compile(
    r"("
    r"\bmod\s*(de|del|da|di|:|-)\s*\w|"
    r"\bmods?\s*[:\-]\s*\w|"
    r"\bover\s+\w+\s+mod\b|"
    r"\bover\s+(fox|ness|mario|link|zelda|pikachu|samus|falcon|"
    r"donkey\s*kong|megaman|bomberman|chibi|naruto)\b|"
    r"\b(moveset|recolor|costume|fighter|character)\b|"
    r"\b(release|released|completo|completado|descarga|download)\b|"
    r"\bmod\s*/\s*ssf2\b|"
    r"\bssf2\s+mod\b|"
    r"\bmod\s+ssf2\b"
    r")",
    re.I,
)


def _now() -> str:
    return datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")


def suggest_type(title: str, summary: str) -> str:
    t = title or ""
    text = f"{t}\n{summary or ''}"

    # Audio / menu / install guides first (often titled "SSF2 Mod - … Music")
    if re.search(
        r"\b(music|ost|theme|announcer|sfx|audio|voice|voices|voz|ambiance|fxs?|"
        r"custom\s+menu|main\s+menu|css)\b",
        t,
        re.I,
    ):
        return "tools"
    if re.search(r"\b(como\s+(descargar|instalar)|how\s+to\s+(download|install)|tutorial)\b", t, re.I):
        return "tools"
    if PACK_RE.search(t):
        return "pack"
    if TOOLS_RE.search(t):
        return "tools"
    if STAGE_RE.search(t):
        return "stage"
    if OTHER_RE.search(t) and not re.search(r"\b(download|descarga|link|mediafire|drive)\b", t, re.I):
        # pure gameplay title
        if re.search(r"\b(online\s+match|gameplay|batalla\s+completa|comparison|montage|montaje)\b", t, re.I):
            return "other"
    if CHAR_RE.search(t) or CHAR_RE.search(text[:300]):
        return "character"
    # Default Working SSF2+mod with a host: usually a character release
    if re.search(r"\bmods?\b", t, re.I) and re.search(r"\b(ssf2|smash\s+flash)\b", t, re.I):
        return "character"
    return "other"


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--apply", action="store_true")
    ap.add_argument("--include-unchecked", action="store_true")
    args = ap.parse_args()
    ensure_dirs()
    if not HISTORICAL_RESULTS.exists():
        print(f"[err] missing {HISTORICAL_RESULTS}", file=sys.stderr)
        return 1

    doc = json.loads(HISTORICAL_RESULTS.read_text(encoding="utf-8"))
    by = doc.setdefault("byType", {})
    for k in ("character", "stage", "pack", "tools", "other"):
        by.setdefault(k, [])

    other = list(by["other"])
    moved = {k: 0 for k in ("character", "stage", "pack", "tools", "other")}
    keep_other: list[dict] = []
    samples: dict[str, list[str]] = {k: [] for k in moved}
    new_buckets: dict[str, list] = {k: [] for k in ("character", "stage", "pack", "tools")}

    for row in other:
        st = str(row.get("linkStatus") or "").lower()
        host = str(row.get("host") or "").strip()
        url = str(row.get("downloadLink") or "").strip()
        ok = st == "working" or (args.include_unchecked and st == "unchecked" and bool(host))
        if not ok or not url.startswith("http") or host.lower() == "mega":
            keep_other.append(row)
            continue
        sug = suggest_type(str(row.get("title") or ""), str(row.get("descriptionSummary") or ""))
        row = dict(row)
        row["modType"] = sug
        moved[sug] += 1
        if len(samples[sug]) < 10:
            samples[sug].append(str(row.get("title") or "")[:75])
        if sug == "other":
            keep_other.append(row)
        else:
            new_buckets[sug].append(row)

    print("[suggest] Working other →")
    for k, n in moved.items():
        print(f"  {k}: {n}")
        for t in samples[k]:
            print(f"    · {t}")

    if not args.apply:
        print("\n[dry-run] pass --apply to write")
        return 0

    for k, lst in new_buckets.items():
        by[k].extend(lst)
    by["other"] = keep_other
    doc["byType"] = by
    doc["counts"] = {k: len(by.get(k) or []) for k in ("character", "stage", "pack", "tools", "other")}
    doc["updatedAt"] = _now()
    HISTORICAL_RESULTS.write_text(
        json.dumps(doc, indent=2, ensure_ascii=False) + "\n", encoding="utf-8"
    )
    print(f"[ok] wrote counts={doc['counts']}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
