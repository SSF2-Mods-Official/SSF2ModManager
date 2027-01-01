#!/usr/bin/env python3
"""Merge installable historical character/stage/pack rows into archive-mods-index.json.

Keeps every existing published entry. Adds historical rows that pass is_installable
(Working link, MF/Drive/Dropbox/direct, not restrictive). On id collision, the
existing catalog entry wins.
"""
from __future__ import annotations

import argparse
import json
import sys
from datetime import datetime, timezone
from pathlib import Path

for _stream in (sys.stdout, sys.stderr):
    if _stream is not None and hasattr(_stream, "reconfigure"):
        try:
            _stream.reconfigure(encoding="utf-8", errors="replace")
        except Exception:
            pass

from links import host_for
from paths_util import HISTORICAL_RESULTS, PUBLISH, ensure_dirs
from publish_index import is_installable

TYPES = ("character", "stage", "pack")


def row_to_entry(row: dict) -> dict:
    vid = str(row.get("id") or "").strip()
    url = str(row.get("downloadLink") or "").strip()
    host = str(row.get("host") or host_for(url)).lower()
    return {
        "id": vid,
        "name": str(row.get("title") or vid).strip(),
        "creator": str(row.get("creator") or "").strip(),
        "modType": str(row.get("modType") or "other").lower().strip(),
        "summary": str(row.get("descriptionSummary") or "").strip(),
        "downloadUrl": url,
        "host": host,
        "youtubeId": vid,
        "youtubeUrl": str(row.get("youtubeUrl") or f"https://www.youtube.com/watch?v={vid}"),
        "uploaded": str(row.get("uploadDate") or row.get("upload_date") or ""),
        "permission": str(row.get("permission") or "unclear").lower(),
    }


def historical_candidates(doc: dict) -> list[dict]:
    out: list[dict] = []
    by = doc.get("byType") or {}
    for mt in TYPES:
        for e in by.get(mt) or []:
            if not e or not e.get("id"):
                continue
            row = dict(e)
            row["modType"] = mt
            if is_installable(row):
                out.append(row)
    return out


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--output", type=Path, default=None, help="Override target archive-mods-index.json path")
    args = ap.parse_args()
    target = args.output if args.output is not None else PUBLISH
    ensure_dirs()

    if not HISTORICAL_RESULTS.exists():
        print(f"[err] missing {HISTORICAL_RESULTS}")
        return 1
    if not target.exists():
        print(f"[err] missing {target}")
        return 1

    hist = json.loads(HISTORICAL_RESULTS.read_text(encoding="utf-8-sig"))
    pub = json.loads(target.read_text(encoding="utf-8-sig"))
    existing = list(pub.get("entries") or [])
    by_id = {str(e.get("id") or e.get("youtubeId") or ""): e for e in existing if e}
    by_id.pop("", None)

    before = len(by_id)
    added = 0
    skipped_dup = 0
    for row in historical_candidates(hist):
        entry = row_to_entry(row)
        vid = entry["id"]
        if not vid:
            continue
        if vid in by_id:
            skipped_dup += 1
            continue
        by_id[vid] = entry
        added += 1

    entries = sorted(by_id.values(), key=lambda e: e.get("uploaded") or "", reverse=True)
    stats = {
        "existing": before,
        "historical_installable": added + skipped_dup,
        "added": added,
        "already_present": skipped_dup,
        "total_after": len(entries),
    }
    print(json.dumps(stats, indent=2))

    if args.dry_run:
        print("[dry-run] no write")
        return 0

    out = {
        "version": int(pub.get("version") or 1),
        "updated": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "entries": entries,
    }
    target.write_text(json.dumps(out, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"[ok] wrote {len(entries)} entries → {target}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
