#!/usr/bin/env python3
"""Publish installable Archive rows from review.csv + overrides → archive-mods-index.json."""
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

import pandas as pd

from links import host_for
from paths_util import OVERRIDES, PUBLISH, REVIEW_CSV, ensure_dirs


def load_overrides() -> dict:
    if OVERRIDES.exists():
        return json.loads(OVERRIDES.read_text(encoding="utf-8-sig"))
    return {}


def is_installable(row: dict) -> bool:
    mod_type = str(row.get("modType") or "").lower().strip()
    if mod_type not in ("character", "stage", "pack"):
        return False
    status = str(row.get("linkStatus") or "").lower()
    if status != "working":
        return False
    url = str(row.get("downloadLink") or "").strip()
    if not url.startswith("http"):
        return False
    host = str(row.get("host") or host_for(url)).lower()
    if host in ("mega", "other", ""):
        return False
    perm = str(row.get("permission") or "").lower()
    if perm == "restrictive":
        return False
    return True


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--output", type=Path, default=None, help="Override output archive-mods-index.json path")
    args = ap.parse_args()
    target = args.output if args.output is not None else PUBLISH

    ensure_dirs()
    if not REVIEW_CSV.exists():
        print(f"[err] missing {REVIEW_CSV} — run build_archive_index.py first", file=sys.stderr)
        return 1
    df = pd.read_csv(REVIEW_CSV)
    overrides = load_overrides()
    entries = []
    for _, r in df.iterrows():
        row = r.to_dict()
        vid = str(row.get("id") or "")
        if vid in overrides:
            for k, v in overrides[vid].items():
                if v is not None and v != "":
                    row[k] = v
        if not is_installable(row):
            continue
        url = str(row["downloadLink"]).strip()
        host = str(row.get("host") or host_for(url)).lower()
        entries.append(
            {
                "id": vid,
                "name": str(row.get("title") or vid).strip(),
                "creator": str(row.get("creator") or "").strip(),
                "modType": str(row["modType"]).lower().strip(),
                "summary": str(row.get("descriptionSummary") or "").strip(),
                "downloadUrl": url,
                "host": host,
                "youtubeId": vid,
                "youtubeUrl": str(row.get("youtubeUrl") or f"https://www.youtube.com/watch?v={vid}"),
                "uploaded": str(row.get("uploadDate") or ""),
                "permission": str(row.get("permission") or "unclear").lower(),
            }
        )

    # Dedupe by id
    by_id = {e["id"]: e for e in entries}
    entries = sorted(by_id.values(), key=lambda e: e.get("uploaded") or "", reverse=True)
    doc = {
        "version": 1,
        "updated": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "entries": entries,
    }
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_text(json.dumps(doc, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"[ok] published {len(entries)} installable entries → {target}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
