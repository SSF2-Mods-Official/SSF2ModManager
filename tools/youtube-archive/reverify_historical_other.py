#!/usr/bin/env python3
"""
Re-check download links on historical results with modType=other (and optional all Unchecked).

  python reverify_historical_other.py
  python reverify_historical_other.py --workers 12

Updates linkStatus/host in historical_search/results.json. Skips mega (always Error).
"""
from __future__ import annotations

import argparse
import json
import sys
import threading
from concurrent.futures import ThreadPoolExecutor, as_completed
from datetime import datetime, timezone
from pathlib import Path

import requests

from links import host_for
from paths_util import HISTORICAL_RESULTS, ensure_dirs
from verify import check_link

UA = "SSF2ModManager-HistoricalReverify/0.1"


def _now() -> str:
    return datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--workers", type=int, default=10)
    ap.add_argument(
        "--only-other",
        action="store_true",
        default=True,
        help="Only reverify rows currently in byType.other (default)",
    )
    ap.add_argument("--all-unchecked", action="store_true", help="Also reverify Unchecked in any type")
    args = ap.parse_args()
    ensure_dirs()
    if not HISTORICAL_RESULTS.exists():
        print(f"[err] missing {HISTORICAL_RESULTS}", file=sys.stderr)
        return 1

    doc = json.loads(HISTORICAL_RESULTS.read_text(encoding="utf-8"))
    by = doc.setdefault("byType", {})
    other = by.setdefault("other", [])

    jobs: list[tuple[str, int, dict]] = []  # bucket, index, row
    for i, row in enumerate(other):
        url = str(row.get("downloadLink") or "").strip()
        if not url.startswith("http"):
            continue
        host = str(row.get("host") or host_for(url)).lower()
        if host == "mega":
            row["host"] = "mega"
            row["linkStatus"] = "Error"
            continue
        st = str(row.get("linkStatus") or "").lower()
        if st == "working":
            continue
        jobs.append(("other", i, row))

    if args.all_unchecked:
        for mt, lst in by.items():
            if mt == "other":
                continue
            for i, row in enumerate(lst or []):
                if str(row.get("linkStatus") or "").lower() != "unchecked":
                    continue
                url = str(row.get("downloadLink") or "").strip()
                if not url.startswith("http"):
                    continue
                jobs.append((mt, i, row))

    print(f"[reverify] jobs={len(jobs)} workers={args.workers}")
    if not jobs:
        save(doc)
        return 0

    lock = threading.Lock()
    done = 0
    working = 0
    session_local = threading.local()

    def session() -> requests.Session:
        s = getattr(session_local, "s", None)
        if s is None:
            s = requests.Session()
            s.headers.update({"User-Agent": UA})
            session_local.s = s
        return s

    def one(item: tuple[str, int, dict]):
        bucket, idx, row = item
        url = str(row.get("downloadLink") or "").strip()
        host = str(row.get("host") or host_for(url)).lower() or host_for(url)
        result = check_link(url, host, session())
        return bucket, idx, result

    with ThreadPoolExecutor(max_workers=max(1, args.workers)) as pool:
        futs = [pool.submit(one, j) for j in jobs]
        for fut in as_completed(futs):
            bucket, idx, result = fut.result()
            with lock:
                row = by[bucket][idx]
                row["linkStatus"] = result.get("status") or "Error"
                row["host"] = result.get("host") or row.get("host") or ""
                if result.get("status") == "Working":
                    working += 1
                    # keep page URL as downloadLink (installable); resolved is CDN
                    row["downloadLink"] = result.get("url") or row.get("downloadLink")
                done += 1
                if done % 50 == 0 or done == len(jobs):
                    print(f"  {done}/{len(jobs)}  working={working}", flush=True)
                    doc["updatedAt"] = _now()
                    HISTORICAL_RESULTS.write_text(
                        json.dumps(doc, indent=2, ensure_ascii=False) + "\n", encoding="utf-8"
                    )

    doc["updatedAt"] = _now()
    counts = {k: len(by.get(k) or []) for k in by}
    doc["counts"] = counts
    HISTORICAL_RESULTS.write_text(
        json.dumps(doc, indent=2, ensure_ascii=False) + "\n", encoding="utf-8"
    )
    print(f"[ok] done={done} working={working} → {HISTORICAL_RESULTS}")
    return 0


def save(doc: dict) -> None:
    doc["updatedAt"] = _now()
    HISTORICAL_RESULTS.write_text(
        json.dumps(doc, indent=2, ensure_ascii=False) + "\n", encoding="utf-8"
    )


if __name__ == "__main__":
    raise SystemExit(main())
