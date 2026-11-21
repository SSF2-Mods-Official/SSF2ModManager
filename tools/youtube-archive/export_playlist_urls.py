#!/usr/bin/env python3
"""Write character / stage / pack URL lists from archive-mods-index.json."""
from __future__ import annotations

import json
import sys
from collections import defaultdict
from pathlib import Path

from paths_util import PLAYLIST_DIR, PUBLISH, ensure_dirs

TYPES = ("character", "stage", "pack")


def main() -> int:
    ensure_dirs()
    if not PUBLISH.exists():
        print(f"[err] missing {PUBLISH} — run publish_index.py first", file=sys.stderr)
        return 1
    doc = json.loads(PUBLISH.read_text(encoding="utf-8"))
    entries = doc.get("entries") or []
    by_type: dict[str, list[dict]] = defaultdict(list)
    for e in entries:
        mt = str(e.get("modType") or "").lower().strip()
        vid = str(e.get("youtubeId") or e.get("id") or "").strip()
        if mt not in TYPES or not vid:
            continue
        by_type[mt].append(e)

    for mt in TYPES:
        rows = by_type.get(mt) or []
        rows.sort(key=lambda e: str(e.get("uploaded") or ""), reverse=True)
        urls_path = PLAYLIST_DIR / f"{mt}_urls.txt"
        ids_path = PLAYLIST_DIR / f"{mt}_ids.txt"
        urls_path.write_text(
            "\n".join(
                str(e.get("youtubeUrl") or f"https://www.youtube.com/watch?v={e.get('youtubeId') or e.get('id')}")
                for e in rows
            )
            + ("\n" if rows else ""),
            encoding="utf-8",
        )
        ids_path.write_text(
            "\n".join(str(e.get("youtubeId") or e.get("id")) for e in rows) + ("\n" if rows else ""),
            encoding="utf-8",
        )
        print(f"[ok] {mt}: {len(rows)} → {urls_path.name}, {ids_path.name}")

    print(f"[ok] wrote under {PLAYLIST_DIR}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
