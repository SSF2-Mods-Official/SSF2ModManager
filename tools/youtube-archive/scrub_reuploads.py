#!/usr/bin/env python3
"""Mark later videos that reuse an earlier downloadLink as modType=re-upload.

Earliest uploadDate (then id) keeps its type. Drive *folders* are skipped —
creators often reuse one library URL for many distinct mods.
"""
from __future__ import annotations

import argparse
import json
import re
from collections import defaultdict
from pathlib import Path

from links import host_for

RESULTS = Path(__file__).resolve().parents[2] / "work" / "youtube-archive" / "historical_search" / "results.json"

TYPE_KEYS = ["character", "stage", "pack", "tools", "other", "re-upload"]


def norm_url(url: str) -> str:
    u = (url or "").strip().lower()
    if not u.startswith("http"):
        return ""
    u = u.rstrip("/")
    # Drop common tracking params while keeping file ids
    u = re.sub(r"[?&](usp|resourcekey)=[^&]*", "", u)
    u = u.replace("?&", "?").rstrip("?&")
    return u


def scrub_key(url: str) -> str | None:
    """Return grouping key, or None if this URL should not define re-uploads."""
    key = norm_url(url)
    if not key:
        return None
    host = host_for(key)
    # Shared Drive folders are libraries, not a single mod file
    if host == "gdrive" and "/folders/" in key:
        return None
    return key


def flatten(doc: dict) -> list[dict]:
    rows: list[dict] = []
    by = doc.get("byType") or {}
    for mt, lst in by.items():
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


def upload_sort_key(row: dict) -> tuple:
    d = str(row.get("uploadDate") or row.get("upload_date") or "9999-99-99")
    return (d, str(row.get("id") or ""))


def apply_scrub(rows: list[dict]) -> tuple[list[dict], dict]:
    groups: dict[str, list[dict]] = defaultdict(list)
    for r in rows:
        key = scrub_key(str(r.get("downloadLink") or ""))
        if key:
            groups[key].append(r)

    marked = 0
    restored = 0
    groups_hit = 0
    for key, members in groups.items():
        if len(members) < 2:
            continue
        groups_hit += 1
        ordered = sorted(members, key=upload_sort_key)
        keeper = ordered[0]
        # Undo accidental re-upload on the earliest if we stored the prior type
        if str(keeper.get("modType") or "").lower() == "re-upload":
            prev = str(keeper.get("originalModType") or "").strip()
            if prev and prev != "re-upload":
                keeper["modType"] = prev
                restored += 1
            keeper.pop("reuploadOf", None)

        for later in ordered[1:]:
            cur = str(later.get("modType") or "other").lower().strip()
            if cur != "re-upload":
                later["originalModType"] = cur
                marked += 1
            later["modType"] = "re-upload"
            later["reuploadOf"] = keeper.get("id")
            note = str(later.get("notes") or "")
            tag = f"re-upload of {keeper.get('id')}"
            if tag not in note:
                later["notes"] = (note + (" · " if note else "") + tag).strip(" ·")

    stats = {
        "rows": len(rows),
        "url_groups_multi": groups_hit,
        "marked_reupload": marked,
        "restored_keepers": restored,
        "reupload_total": sum(1 for r in rows if str(r.get("modType") or "").lower() == "re-upload"),
    }
    return rows, stats


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--results", type=Path, default=RESULTS)
    ap.add_argument("--dry-run", action="store_true")
    args = ap.parse_args()

    if not args.results.exists():
        print(f"[err] missing {args.results}")
        return 1

    doc = json.loads(args.results.read_text(encoding="utf-8"))
    rows = flatten(doc)
    rows, stats = apply_scrub(rows)
    print(json.dumps(stats, indent=2))

    if args.dry_run:
        print("[dry-run] no write")
        return 0

    doc["byType"] = rebuild(rows)
    doc["counts"] = {k: len(doc["byType"].get(k) or []) for k in TYPE_KEYS}
    from datetime import datetime, timezone

    doc["updatedAt"] = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    args.results.write_text(json.dumps(doc, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"[ok] wrote {args.results}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
