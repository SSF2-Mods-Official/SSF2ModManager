#!/usr/bin/env python3
"""
Daily playlist sync: add new archive videos since the last successful check.

One-time:
  1. OAuth — work/youtube-archive/youtube_client_secret.json + python youtube_playlists.py auth
  2. python playlist_watch_bot.py seed-from-playlists   # mark videos already on the PLs
  3. python playlist_watch_bot.py install-scheduler      # Windows Task Scheduler, every 24h

Manual:
  python playlist_watch_bot.py once
  python playlist_watch_bot.py status
  python playlist_watch_bot.py set-playlists <charPL> <stagePL> <packPL>
"""
from __future__ import annotations

import argparse
import subprocess
import sys
import time
from datetime import datetime, timezone
from pathlib import Path

from paths_util import PLAYLIST_SYNC, ROOT, ensure_dirs
from youtube_playlists import (
    TYPES,
    cmd_status,
    cmd_sync,
    load_entries_by_type,
    load_sync,
    save_sync,
)


def _now_iso() -> str:
    return datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")


def cmd_set_playlists(args: argparse.Namespace) -> int:
    ensure_dirs()
    sync = load_sync()
    mapping = {"character": args.character, "stage": args.stage, "pack": args.pack}
    for mt, pid in mapping.items():
        pid = (pid or "").strip().split("&")[0]
        if not pid.startswith("PL"):
            print(f"[err] {mt} id must start with PL, got {pid!r}", file=sys.stderr)
            return 1
        prev = (sync.get("playlists") or {}).get(mt) or {}
        sync.setdefault("playlists", {})[mt] = {
            "id": pid,
            "title": prev.get("title") or mt,
            "url": f"https://www.youtube.com/playlist?list={pid}",
            "privacy": "unlisted",
        }
    sync.setdefault("watch", {})["interval_hours"] = 24
    save_sync(sync)
    print(f"[ok] wrote {PLAYLIST_SYNC}")
    for mt in TYPES:
        print(f"  {mt}: {sync['playlists'][mt]['url']}")
    return 0


def cmd_seed_from_playlists(_: argparse.Namespace) -> int:
    """Mark every video already on the three playlists as added (avoids re-insert quota)."""
    ensure_dirs()
    sync = load_sync()
    for mt in TYPES:
        pl = (sync.get("playlists") or {}).get(mt) or {}
        pid = pl.get("id")
        if not pid:
            print(f"[skip] no id for {mt}")
            continue
        url = f"https://www.youtube.com/playlist?list={pid}"
        cmd = [
            sys.executable,
            "-m",
            "yt_dlp",
            "--flat-playlist",
            "--print",
            "%(id)s",
            "--no-warnings",
            "--no-update",
            url,
        ]
        print(f"[seed] {mt} {pid}…")
        proc = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace")
        ids = [ln.strip() for ln in (proc.stdout or "").splitlines() if ln.strip()]
        sync.setdefault("added", {})[mt] = sorted(set(ids))
        print(f"  → {len(ids)} videos")
    sync.setdefault("watch", {})["last_check"] = _now_iso()
    save_sync(sync)
    print(f"[ok] seeded {PLAYLIST_SYNC}")
    return 0


def cmd_once(args: argparse.Namespace) -> int:
    ensure_dirs()
    sync = load_sync()
    missing = [mt for mt in TYPES if not (sync.get("playlists") or {}).get(mt, {}).get("id")]
    if missing:
        print(f"[err] missing playlist ids: {missing}", file=sys.stderr)
        return 1

    last = (sync.get("watch") or {}).get("last_check")
    print(f"[once] last_check={last or '(never)'}")

    # Only insert videos not yet recorded; if last_check set, also require uploadDate >= day of last_check
    # (so we don't burn quota on ancient index rows after a fresh seed).
    if last and not args.all_pending:
        by = load_entries_by_type()
        cutoff = last[:10].replace("-", "")  # YYYYMMDD
        for mt in TYPES:
            already = set(sync.setdefault("added", {}).setdefault(mt, []))
            for e in by.get(mt) or []:
                vid = str(e.get("youtubeId") or e.get("id") or "")
                if not vid or vid in already:
                    continue
                uploaded = str(e.get("uploaded") or e.get("uploadDate") or "").replace("-", "")[:8]
                if uploaded and uploaded < cutoff:
                    # Treat pre-watermark archive rows as already handled
                    already.add(vid)
            sync["added"][mt] = sorted(already)
        save_sync(sync)

    ns = argparse.Namespace(
        privacy=args.privacy,
        limit=args.limit,
        sleep=args.sleep,
        type=args.type,
    )
    rc = cmd_sync(ns)
    sync = load_sync()
    sync.setdefault("watch", {})["last_check"] = _now_iso()
    sync["watch"]["interval_hours"] = 24
    save_sync(sync)
    print(f"[once] last_check → {sync['watch']['last_check']}")
    return rc


def cmd_watch(args: argparse.Namespace) -> int:
    hours = float(args.hours)
    print(f"[watch] every {hours}h — Ctrl+C to stop")
    while True:
        rc = cmd_once(args)
        cmd_status(args)
        if rc == 2:
            print("[watch] quota hit — will retry next interval")
        print(f"[watch] sleeping {hours}h…")
        try:
            time.sleep(max(60.0, hours * 3600))
        except KeyboardInterrupt:
            print("\n[watch] stopped")
            return 0


def cmd_install_scheduler(args: argparse.Namespace) -> int:
    """Register a Windows Scheduled Task that runs `once` every 24 hours."""
    ensure_dirs()
    py = sys.executable
    work = str((ROOT / "tools" / "youtube-archive").resolve())
    bat = PLAYLIST_SYNC.parent / "run_playlist_watch_once.bat"
    bat.write_text(
        f'@echo off\r\ncd /d "{work}"\r\n"{py}" playlist_watch_bot.py once --limit {args.limit} >> "{PLAYLIST_SYNC.parent / "watch.log"}" 2>&1\r\n',
        encoding="utf-8",
    )
    cmd = [
        "schtasks",
        "/Create",
        "/F",
        "/TN",
        "SSF2ModManager-PlaylistWatch",
        "/TR",
        str(bat),
        "/SC",
        "DAILY",
        "/ST",
        args.time,
    ]
    proc = subprocess.run(cmd, capture_output=True, text=True)
    print(proc.stdout or proc.stderr)
    if proc.returncode != 0:
        print("[err] schtasks failed — run this terminal as Admin or use: python playlist_watch_bot.py watch --hours 24", file=sys.stderr)
        return proc.returncode
    print(f"[ok] task SSF2ModManager-PlaylistWatch daily at {args.time}")
    print(f"     bat={bat}")
    print(f"     log={PLAYLIST_SYNC.parent / 'watch.log'}")
    return 0


def main() -> int:
    ap = argparse.ArgumentParser(
        description="Daily archive → YouTube playlist sync",
        formatter_class=argparse.RawDescriptionHelpFormatter,
        epilog=__doc__,
    )
    sub = ap.add_subparsers(dest="cmd", required=True)

    p_set = sub.add_parser("set-playlists", help="Save the three playlist IDs")
    p_set.add_argument("character")
    p_set.add_argument("stage")
    p_set.add_argument("pack")
    p_set.set_defaults(func=cmd_set_playlists)

    p_seed = sub.add_parser("seed-from-playlists", help="Mark current playlist videos as already added")
    p_seed.set_defaults(func=cmd_seed_from_playlists)

    def add_sync_flags(p: argparse.ArgumentParser) -> None:
        p.add_argument("--privacy", choices=("public", "unlisted", "private"), default="unlisted")
        p.add_argument("--limit", type=int, default=180)
        p.add_argument("--sleep", type=float, default=0.15)
        p.add_argument("--type", choices=TYPES, default=None)
        p.add_argument(
            "--all-pending",
            action="store_true",
            help="Ignore last_check watermark; add every index id not yet in added[]",
        )

    p_once = sub.add_parser("once", help="Single sync pass (new since last_check)")
    add_sync_flags(p_once)
    p_once.set_defaults(func=cmd_once)

    p_watch = sub.add_parser("watch", help="Loop forever (default every 24h)")
    add_sync_flags(p_watch)
    p_watch.add_argument("--hours", type=float, default=24.0)
    p_watch.set_defaults(func=cmd_watch)

    p_sched = sub.add_parser("install-scheduler", help="Windows Task Scheduler daily run")
    p_sched.add_argument("--time", default="03:15", help="Local time HH:MM (default 03:15)")
    p_sched.add_argument("--limit", type=int, default=180)
    p_sched.set_defaults(func=cmd_install_scheduler)

    p_status = sub.add_parser("status", help="Show progress")
    p_status.set_defaults(func=cmd_status)

    args = ap.parse_args()
    return args.func(args)


if __name__ == "__main__":
    raise SystemExit(main())
