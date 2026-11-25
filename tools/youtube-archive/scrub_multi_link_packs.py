#!/usr/bin/env python3
"""Retype character/stage rows that list 2+ download links as pack.

Multiple hosts/files in allLinks usually means a multi-file release (pack),
not a single character/stage zip.
"""
from __future__ import annotations

import argparse
import json
from datetime import datetime, timezone
from pathlib import Path

RESULTS = Path(__file__).resolve().parents[2] / "work" / "youtube-archive" / "historical_search" / "results.json"
TYPE_KEYS = ["character", "stage", "pack", "tools", "other", "re-upload"]
SRC_TYPES = frozenset({"character", "stage"})


def link_count(row: dict) -> int:
    raw = row.get("allLinks") or "[]"
    try:
        links = json.loads(raw) if isinstance(raw, str) else list(raw or [])
    except Exception:
        links = []
    urls = {str(x.get("url") or "").strip().lower() for x in links if isinstance(x, dict)}
    urls.discard("")
    if len(urls) >= 2:
        return len(urls)
    # Fallback: primary only — not multi
    return 1 if str(row.get("downloadLink") or "").startswith("http") else 0


def flatten(doc: dict) -> list[dict]:
    rows: list[dict] = []
    for mt, lst in (doc.get("byType") or {}).items():
        for e in lst or []:
            if not e or not e.get("id"):
                continue
            row = dict(e)
            if not row.get("modType"):
                row["modType"] = mt
            rows.append(row)
    return rows


def rebuild(rows: list[dict]) -> dict[str, list]:
    by: dict[str, list] = {k: [] for k in TYPE_KEYS}
    for r in rows:
        mt = str(r.get("modType") or "other").lower().strip()
        if mt not in by:
            mt = "other"
        clean = dict(r)
        clean["modType"] = mt
        by[mt].append(clean)
    return by


def apply(rows: list[dict]) -> tuple[list[dict], dict]:
    moved = 0
    by_from = {"character": 0, "stage": 0}
    for r in rows:
        mt = str(r.get("modType") or "").lower().strip()
        if mt not in SRC_TYPES:
            continue
        if link_count(r) < 2:
            continue
        r["originalModType"] = r.get("originalModType") or mt
        r["modType"] = "pack"
        note = str(r.get("notes") or "")
        tag = "multi-link → pack"
        if tag not in note:
            r["notes"] = (note + (" · " if note else "") + tag).strip(" ·")
        by_from[mt] += 1
        moved += 1
    return rows, {"moved_to_pack": moved, "from_character": by_from["character"], "from_stage": by_from["stage"]}


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--results", type=Path, default=RESULTS)
    ap.add_argument("--dry-run", action="store_true")
    args = ap.parse_args()
    if not args.results.exists():
        print(f"[err] missing {args.results}")
        return 1
    doc = json.loads(args.results.read_text(encoding="utf-8"))
    rows, stats = apply(flatten(doc))
    print(json.dumps(stats, indent=2))
    if args.dry_run:
        print("[dry-run] no write")
        return 0
    doc["byType"] = rebuild(rows)
    doc["counts"] = {k: len(doc["byType"].get(k) or []) for k in TYPE_KEYS}
    doc["updatedAt"] = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    args.results.write_text(json.dumps(doc, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"[ok] wrote {args.results}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
