"""Fuzzy check whether a similar SSF2 mod already exists on GameBanana."""
from __future__ import annotations

import re
import time
from typing import Any

import requests

GB_SEARCH = "https://gamebanana.com/apiv11/Util/Search/Results"
GAME_ID = 5789
UA = "SSF2ModManager-ArchiveIndex/0.1"


def _tokens(name: str) -> set[str]:
    words = re.findall(r"[a-z0-9]+", (name or "").lower())
    stop = {"ssf2", "ssf", "mod", "mods", "the", "a", "an", "for", "and", "of", "v", "0", "9b", "beta"}
    return {w for w in words if len(w) > 2 and w not in stop}


def _score(a: set[str], b: set[str]) -> float:
    if not a or not b:
        return 0.0
    inter = len(a & b)
    return inter / max(len(a), 1)


def search_gamebanana(title: str, session: requests.Session | None = None) -> dict[str, Any]:
    s = session or requests.Session()
    s.headers.update({"User-Agent": UA})
    q = re.sub(r"\b(ssf2|super smash flash 2|0\.9b|v0\.9b|9b|beta)\b", " ", title or "", flags=re.I)
    q = re.sub(r"\s+", " ", q).strip()[:80]
    if len(q) < 3:
        return {"onGameBanana": "uncertain", "gameBananaUrl": "", "matchName": ""}
    try:
        time.sleep(0.35)
        r = s.get(
            GB_SEARCH,
            params={
                "_sSearchString": q,
                "_nPerpage": 10,
                "_aFilters[Generic_Game]": GAME_ID,
            },
            timeout=25,
        )
        r.raise_for_status()
        data = r.json()
        records = data.get("_aRecords") or data.get("_aMetadata", {}).get("_aRecords") or []
        if isinstance(data, list):
            records = data
        # Some GB responses nest under _aRecords differently
        if not records and isinstance(data, dict):
            for v in data.values():
                if isinstance(v, list) and v and isinstance(v[0], dict) and "_sName" in v[0]:
                    records = v
                    break
        best = None
        best_score = 0.0
        src = _tokens(title)
        for rec in records:
            name = rec.get("_sName") or rec.get("name") or ""
            sc = _score(src, _tokens(name))
            if sc > best_score:
                best_score = sc
                best = rec
        if best and best_score >= 0.6:
            mid = best.get("_idRow") or best.get("id")
            url = best.get("_sProfileUrl") or (
                f"https://gamebanana.com/mods/{mid}" if mid else ""
            )
            return {
                "onGameBanana": "yes",
                "gameBananaUrl": url,
                "matchName": best.get("_sName") or "",
            }
        if best and best_score >= 0.35:
            mid = best.get("_idRow") or best.get("id")
            url = best.get("_sProfileUrl") or (
                f"https://gamebanana.com/mods/{mid}" if mid else ""
            )
            return {
                "onGameBanana": "uncertain",
                "gameBananaUrl": url,
                "matchName": best.get("_sName") or "",
            }
        return {"onGameBanana": "no", "gameBananaUrl": "", "matchName": ""}
    except Exception:
        return {"onGameBanana": "uncertain", "gameBananaUrl": "", "matchName": ""}
