#!/usr/bin/env python3
"""Re-check Dead/Error download links in review.csv (false negatives recover)."""
from __future__ import annotations

import sys

import pandas as pd
import requests

from links import host_for
from paths_util import REVIEW_CSV, REVIEW_XLSX, ensure_dirs
from verify import check_link

UA = (
    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) "
    "AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36"
)


def main() -> int:
    ensure_dirs()
    if not REVIEW_CSV.exists():
        print(f"[err] missing {REVIEW_CSV}", file=sys.stderr)
        return 1
    df = pd.read_csv(REVIEW_CSV)
    session = requests.Session()
    session.headers.update({"User-Agent": UA})
    recovered = 0
    checked = 0
    for i, row in df.iterrows():
        status = str(row.get("linkStatus") or "").lower()
        if status not in ("dead", "error"):
            continue
        url = str(row.get("downloadLink") or "").strip()
        if not url.startswith("http"):
            all_links = str(row.get("allLinks") or "")
            parts = [
                p.strip()
                for p in all_links.replace("|", " ").split()
                if p.strip().startswith("http")
            ]
            url = parts[0] if parts else ""
        if not url.startswith("http"):
            continue
        host = str(row.get("host") or host_for(url)).lower()
        if host in ("mega", "other", ""):
            continue
        checked += 1
        result = check_link(url, host, session)
        new_status = str(result.get("status") or "")
        print(f"[{checked}] {row.get('id')} {status} -> {new_status}")
        if new_status.lower() == "working":
            df.at[i, "linkStatus"] = "Working"
            resolved = result.get("resolved")
            if resolved:
                df.at[i, "downloadLink"] = resolved
            elif not str(df.at[i, "downloadLink"] or "").startswith("http"):
                df.at[i, "downloadLink"] = url
            df.at[i, "host"] = host_for(str(df.at[i, "downloadLink"]))
            recovered += 1
        if checked % 25 == 0:
            df.to_csv(REVIEW_CSV, index=False, encoding="utf-8-sig")
            try:
                df.to_excel(REVIEW_XLSX, index=False)
            except Exception:
                pass
    df.to_csv(REVIEW_CSV, index=False, encoding="utf-8-sig")
    try:
        df.to_excel(REVIEW_XLSX, index=False)
    except Exception:
        pass
    print(f"[ok] checked={checked} recovered={recovered}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
