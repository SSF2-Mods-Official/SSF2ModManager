#!/usr/bin/env python3
"""Re-check Dead/Error downloadLink rows (no comment fetch) — fixes stale false Deads."""
from __future__ import annotations

import argparse
import json
import sys
import time
from concurrent.futures import ThreadPoolExecutor, as_completed

try:
    sys.stdout.reconfigure(line_buffering=True)  # type: ignore[attr-defined]
except Exception:
    pass

import pandas as pd
import requests

from links import clean_url, host_for
from build_archive_index import save_json
from paths_util import CHECKS, LIVE, REVIEW_CSV, REVIEW_XLSX, ensure_dirs
from publish_index import is_installable
from verify import UA, check_link

INSTALLABLE = frozenset({"character", "stage", "pack"})


def row_urls(row: dict) -> list[tuple[str, str]]:
    out: list[tuple[str, str]] = []
    seen: set[str] = set()
    primary = str(row.get("downloadLink") or "").strip()
    if primary.startswith("http"):
        host = str(row.get("host") or host_for(primary)).lower() or host_for(primary)
        out.append((primary, host))
        seen.add(primary.lower())
    try:
        for item in json.loads(str(row.get("allLinks") or "[]")):
            if not isinstance(item, dict):
                continue
            u = str(item.get("url") or "").strip()
            if not u.startswith("http") or u.lower() in seen:
                continue
            seen.add(u.lower())
            out.append((u, str(item.get("host") or host_for(u)).lower()))
    except Exception:
        pass
    return out


def recheck_one(row: dict) -> dict:
    session = requests.Session()
    session.headers.update({"User-Agent": UA})
    urls = row_urls(row)
    checked = []
    working = None
    for url, host in urls:
        if host in ("mega", "other", ""):
            continue
        page = clean_url(url) if host == "mediafire" else url
        # Drop stale dead cache for this page
        for p in CHECKS.glob(f"{row.get('id')}_*.json"):
            try:
                cached = json.loads(p.read_text(encoding="utf-8"))
                if str(cached.get("url") or "").lower() in (url.lower(), page.lower()) and str(
                    cached.get("status") or ""
                ).lower() in ("dead", "error"):
                    p.unlink(missing_ok=True)
            except Exception:
                pass
        result = check_link(page, host, session)
        checked.append(result)
        if result.get("status") == "Working" and working is None:
            working = result
    new = dict(row)
    if working:
        new["linkStatus"] = "Working"
        new["downloadLink"] = clean_url(working["url"]) if working.get("host") == "mediafire" else working["url"]
        new["host"] = working.get("host") or host_for(new["downloadLink"])
    elif checked:
        new["linkStatus"] = checked[0].get("status") or "Dead"
        new["downloadLink"] = checked[0].get("url") or new.get("downloadLink") or ""
        new["host"] = checked[0].get("host") or new.get("host") or ""
    if checked:
        new["allLinks"] = json.dumps(
            [{"url": c.get("url"), "host": c.get("host"), "status": c.get("status")} for c in checked],
            ensure_ascii=False,
        )
    return new


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--workers", type=int, default=10)
    ap.add_argument("--limit", type=int, default=0)
    args = ap.parse_args()
    ensure_dirs()
    df = pd.read_csv(REVIEW_CSV)
    todo_idx = []
    for i, r in df.iterrows():
        row = r.to_dict()
        mt = str(row.get("modType") or "").lower()
        st = str(row.get("linkStatus") or "").lower()
        if mt not in INSTALLABLE:
            continue
        if st not in ("dead", "error"):
            continue
        if not str(row.get("downloadLink") or "").startswith("http") and "http" not in str(row.get("allLinks") or ""):
            continue
        todo_idx.append(i)
    if args.limit > 0:
        todo_idx = todo_idx[: args.limit]
    print(f"[reverify] candidates={len(todo_idx)} workers={args.workers}")

    recovered = 0
    done = 0

    def work(i):
        return i, recheck_one(df.loc[i].to_dict())

    with ThreadPoolExecutor(max_workers=max(1, args.workers)) as pool:
        futs = {pool.submit(work, i): i for i in todo_idx}
        for fut in as_completed(futs):
            i, new = fut.result()
            done += 1
            old_ok = is_installable(df.loc[i].to_dict())
            new_ok = is_installable(new)
            for k, v in new.items():
                df.at[i, k] = v
            if new_ok and not old_ok:
                recovered += 1
            print(
                f"[{done}/{len(todo_idx)}] {new.get('linkStatus')} {new.get('id')} "
                f"{str(new.get('title') or '')[:50]}"
            )
            if done % 25 == 0:
                df.to_csv(REVIEW_CSV, index=False, encoding="utf-8-sig")
                try:
                    df.to_excel(REVIEW_XLSX, index=False)
                except Exception:
                    pass
            save_json(
                LIVE,
                {
                    "phase": "reverify",
                    "status": "running",
                    "index": done,
                    "total": len(todo_idx),
                    "current_id": new.get("id") or "",
                    "current_title": new.get("title") or "",
                    "current_pass": new_ok,
                    "updated": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()),
                },
            )

    df.to_csv(REVIEW_CSV, index=False, encoding="utf-8-sig")
    try:
        df.to_excel(REVIEW_XLSX, index=False)
    except Exception:
        pass
    print(f"[reverify] done recovered_installable={recovered}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
