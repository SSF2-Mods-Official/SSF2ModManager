#!/usr/bin/env python3
"""Re-check character/stage/pack rows that are not Working — pull comment download links."""
from __future__ import annotations

import argparse
import json
import sys
import time
from concurrent.futures import ThreadPoolExecutor, as_completed
from pathlib import Path

try:
    sys.stdout.reconfigure(line_buffering=True)  # type: ignore[attr-defined]
except Exception:
    pass

import pandas as pd

from build_archive_index import (
    INSTALLABLE_TYPES,
    _io_lock,
    load_json,
    process_video,
    save_json,
    write_tables,
)
from paths_util import CHECKS, COMMENTS, LIVE, OVERRIDES, REVIEW_CSV, STATE, ensure_dirs
from publish_index import is_installable


def clear_empty_comment_caches() -> int:
    n = 0
    if not COMMENTS.exists():
        return 0
    for p in COMMENTS.glob("*.json"):
        try:
            data = json.loads(p.read_text(encoding="utf-8"))
            if data == [] or data is None:
                p.unlink()
                n += 1
        except Exception:
            p.unlink(missing_ok=True)
            n += 1
    return n


def candidates(df: pd.DataFrame, *, force_all: bool) -> list[tuple[str, str]]:
    out = []
    for _, r in df.iterrows():
        vid = str(r.get("id") or "")
        if not vid or vid == "nan":
            continue
        mt = str(r.get("modType") or "").lower().strip()
        if mt not in INSTALLABLE_TYPES:
            continue
        status = str(r.get("linkStatus") or "").lower().strip()
        if force_all or status != "working":
            out.append((vid, str(r.get("title") or "")))
    return out


def main() -> int:
    ap = argparse.ArgumentParser(description="Rescan failed rows for comment download links")
    ap.add_argument("--workers", type=int, default=8)
    ap.add_argument("--limit", type=int, default=0, help="Max videos (0=all candidates)")
    ap.add_argument("--force-all", action="store_true", help="Also recheck already-Working rows")
    ap.add_argument("--refresh-comments", action="store_true", help="Delete comment caches for candidates first")
    args = ap.parse_args()

    ensure_dirs()
    cleared = clear_empty_comment_caches()
    print(f"[rescan] cleared empty comment caches={cleared}")

    if not REVIEW_CSV.exists():
        print("[err] missing review.csv", file=sys.stderr)
        return 1

    df = pd.read_csv(REVIEW_CSV)
    rows_by_id = {str(r.get("id")): r.to_dict() for _, r in df.iterrows()}
    overrides = load_json(OVERRIDES, {})
    state = load_json(STATE, {"done": []})
    done = set(state.get("done") or [])

    todo = candidates(df, force_all=args.force_all)
    if args.limit > 0:
        todo = todo[: args.limit]
    print(f"[rescan] candidates={len(todo)} workers={args.workers}")

    if args.refresh_comments:
        for vid, _ in todo:
            p = COMMENTS / f"{vid}.json"
            if p.exists():
                p.unlink()
        print("[rescan] wiped comment caches for candidates")

    # Drop prior Dead/Error host checks so Drive virus-scan / new comment URLs are retested.
    wiped_checks = 0
    for vid, _ in todo:
        for p in CHECKS.glob(f"{vid}_*.json"):
            try:
                st = json.loads(p.read_text(encoding="utf-8")).get("status") or ""
                if str(st).lower() in ("dead", "error"):
                    p.unlink()
                    wiped_checks += 1
            except Exception:
                p.unlink(missing_ok=True)
                wiped_checks += 1
    print(f"[rescan] wiped dead/error check caches={wiped_checks}")

    workers = max(1, int(args.workers))
    recovered = 0
    checked = 0
    newly_pass = 0

    def work(item: tuple[str, str]):
        vid, title = item
        # Drop stale Dead check caches so Drive virus-scan fix / new URLs are retested
        # (keep Working caches).
        return vid, title, process_video(vid, title, overrides)

    with ThreadPoolExecutor(max_workers=workers) as pool:
        futs = {pool.submit(work, item): item for item in todo}
        for fut in as_completed(futs):
            vid, title, row = fut.result()
            checked += 1
            if not row:
                print(f"[{checked}/{len(todo)}] fail {vid}")
                continue
            old = rows_by_id.get(vid) or {}
            old_ok = is_installable(old)
            new_ok = is_installable(row)
            got_comment = "[download link from comments]" in str(row.get("descriptionSummary") or "")
            if got_comment and str(row.get("linkStatus") or "").lower() == "working":
                recovered += 1
            if new_ok and not old_ok:
                newly_pass += 1
            with _io_lock:
                rows_by_id[vid] = row
                done.add(vid)
                state["done"] = sorted(done)
                save_json(STATE, state)
                save_json(
                    LIVE,
                    {
                        "phase": "rescan",
                        "status": "running",
                        "index": checked,
                        "total": len(todo),
                        "current_id": vid,
                        "current_title": row.get("title") or title,
                        "current_pass": new_ok,
                        "current_type": row.get("modType") or "",
                        "current_link": row.get("linkStatus") or "",
                        "updated": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()),
                    },
                )
                if checked % 15 == 0:
                    write_tables(list(rows_by_id.values()))
            mark = "PASS" if new_ok else str(row.get("linkStatus") or "FAIL")
            extra = " comments" if got_comment else ""
            print(f"[{checked}/{len(todo)}] {mark} {vid}{extra} {(row.get('title') or title)[:50]}")

    write_tables(list(rows_by_id.values()))
    save_json(
        LIVE,
        {
            "phase": "rescan",
            "status": "done",
            "index": checked,
            "total": len(todo),
            "current_id": "",
            "current_title": "",
            "current_pass": False,
            "updated": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()),
        },
    )
    print(f"[rescan] checked={checked} comment_working={recovered} newly_installable={newly_pass}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
