#!/usr/bin/env python3
"""
Create/update Project Sandbag YouTube playlists from archive-mods-index.json.

One-time Google Cloud setup (use the Google account that owns Project Sandbag):
  1. https://console.cloud.google.com/ → new/select a project
  2. APIs & Services → Enable "YouTube Data API v3"
  3. APIs & Services → OAuth consent screen → External (or Internal) → add yourself as test user
  4. Credentials → Create OAuth client ID → Desktop app → Download JSON
  5. Save that file as: work/youtube-archive/youtube_client_secret.json

Then:
  python youtube_playlists.py auth          # browser login — pick the Project Sandbag channel
  python youtube_playlists.py sync          # create playlists + add videos (resumable)
  python youtube_playlists.py status        # show progress / playlist URLs

Quota note: each playlistItems.insert costs ~50 units (default 10k/day ≈ 200 videos/day).
Re-run sync on later days; progress is saved in playlist_sync.json.
"""
from __future__ import annotations

import argparse
import json
import sys
import time
from collections import defaultdict
from pathlib import Path

from paths_util import (
    PLAYLIST_SYNC,
    PUBLISH,
    YT_CLIENT_SECRET,
    YT_TOKEN,
    ensure_dirs,
)

SCOPES = ["https://www.googleapis.com/auth/youtube"]
TYPES = ("character", "stage", "pack")

DEFAULT_TITLES = {
    "character": "SSF2 Mod Manager — Characters (YouTube Archive)",
    "stage": "SSF2 Mod Manager — Stages (YouTube Archive)",
    "pack": "SSF2 Mod Manager — Packs (YouTube Archive)",
}
DEFAULT_DESCS = {
    "character": "Installable character mods from the SSF2 Mod Manager YouTube Archive. One-click download in the manager.",
    "stage": "Installable stage mods from the SSF2 Mod Manager YouTube Archive. One-click download in the manager.",
    "pack": "Installable character/stage packs from the SSF2 Mod Manager YouTube Archive. One-click download in the manager.",
}


def load_sync() -> dict:
    if PLAYLIST_SYNC.exists():
        return json.loads(PLAYLIST_SYNC.read_text(encoding="utf-8"))
    return {"playlists": {}, "added": {"character": [], "stage": [], "pack": []}}


def save_sync(data: dict) -> None:
    PLAYLIST_SYNC.parent.mkdir(parents=True, exist_ok=True)
    PLAYLIST_SYNC.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def load_entries_by_type() -> dict[str, list[dict]]:
    if not PUBLISH.exists():
        raise SystemExit(f"[err] missing {PUBLISH} — run publish_index.py first")
    doc = json.loads(PUBLISH.read_text(encoding="utf-8"))
    by: dict[str, list[dict]] = defaultdict(list)
    for e in doc.get("entries") or []:
        mt = str(e.get("modType") or "").lower().strip()
        vid = str(e.get("youtubeId") or e.get("id") or "").strip()
        if mt in TYPES and vid:
            by[mt].append(e)
    for mt in TYPES:
        by[mt].sort(key=lambda e: str(e.get("uploaded") or ""), reverse=True)
    return by


def get_youtube_service():
    try:
        from google.auth.transport.requests import Request
        from google.oauth2.credentials import Credentials
        from google_auth_oauthlib.flow import InstalledAppFlow
        from googleapiclient.discovery import build
    except ImportError as e:
        raise SystemExit(
            "[err] missing Google API packages. Run:\n"
            "  python -m pip install google-api-python-client google-auth-oauthlib google-auth-httplib2"
        ) from e

    if not YT_CLIENT_SECRET.exists():
        raise SystemExit(
            f"[err] missing {YT_CLIENT_SECRET}\n"
            "Download OAuth Desktop client JSON from Google Cloud and save it there.\n"
            "See: python youtube_playlists.py --help"
        )

    creds = None
    if YT_TOKEN.exists():
        creds = Credentials.from_authorized_user_file(str(YT_TOKEN), SCOPES)
    if not creds or not creds.valid:
        if creds and creds.expired and creds.refresh_token:
            creds.refresh(Request())
        else:
            flow = InstalledAppFlow.from_client_secrets_file(str(YT_CLIENT_SECRET), SCOPES)
            print(
                "[auth] Browser will open. Sign in with the Google account that owns "
                "Project Sandbag, and select that channel if asked."
            )
            creds = flow.run_local_server(port=0, prompt="consent")
        YT_TOKEN.write_text(creds.to_json(), encoding="utf-8")
        print(f"[ok] saved token → {YT_TOKEN}")
    return build("youtube", "v3", credentials=creds)


def cmd_auth(_: argparse.Namespace) -> int:
    ensure_dirs()
    yt = get_youtube_service()
    mine = yt.channels().list(part="snippet,contentDetails", mine=True).execute()
    items = mine.get("items") or []
    if not items:
        print("[warn] No channel on this account. If Project Sandbag is a Brand Account,")
        print("       re-run auth and choose that channel on the account picker.")
        return 1
    for ch in items:
        sn = ch.get("snippet") or {}
        print(f"[ok] channel id={ch.get('id')} title={sn.get('title')!r}")
    return 0


def ensure_playlist(yt, sync: dict, mod_type: str, privacy: str) -> str:
    playlists = sync.setdefault("playlists", {})
    existing = playlists.get(mod_type)
    if existing and existing.get("id"):
        return existing["id"]

    title = DEFAULT_TITLES[mod_type]
    desc = DEFAULT_DESCS[mod_type]
    body = {
        "snippet": {
            "title": title,
            "description": desc,
        },
        "status": {"privacyStatus": privacy},
    }
    resp = yt.playlists().insert(part="snippet,status", body=body).execute()
    pid = resp["id"]
    playlists[mod_type] = {
        "id": pid,
        "title": title,
        "url": f"https://www.youtube.com/playlist?list={pid}",
        "privacy": privacy,
    }
    save_sync(sync)
    print(f"[ok] created {mod_type} playlist → {playlists[mod_type]['url']}")
    return pid


def cmd_sync(args: argparse.Namespace) -> int:
    ensure_dirs()
    by = load_entries_by_type()
    sync = load_sync()
    yt = get_youtube_service()
    privacy = args.privacy
    limit = args.limit  # max inserts this run (quota-friendly)
    sleep_s = args.sleep
    inserted = 0

    types = [args.type] if args.type else list(TYPES)
    for mt in types:
        entries = by.get(mt) or []
        pl_id = ensure_playlist(yt, sync, mt, privacy)
        already = set(sync.setdefault("added", {}).setdefault(mt, []))
        pending = [e for e in entries if str(e.get("youtubeId") or e.get("id")) not in already]
        print(f"[sync] {mt}: total={len(entries)} already={len(already)} pending={len(pending)}")

        for e in pending:
            if limit > 0 and inserted >= limit:
                print(f"[sync] hit --limit {limit}; re-run later for the rest (quota).")
                save_sync(sync)
                return 0
            vid = str(e.get("youtubeId") or e.get("id"))
            try:
                yt.playlistItems().insert(
                    part="snippet",
                    body={
                        "snippet": {
                            "playlistId": pl_id,
                            "resourceId": {"kind": "youtube#video", "videoId": vid},
                        }
                    },
                ).execute()
                already.add(vid)
                sync["added"][mt] = sorted(already)
                inserted += 1
                print(f"  + {mt} {inserted} {vid} {(e.get('name') or '')[:50]}")
                if inserted % 10 == 0:
                    save_sync(sync)
                time.sleep(sleep_s)
            except Exception as err:
                msg = str(err)
                # Already in playlist / forbidden / deleted video
                if "videoNotFound" in msg or "notFound" in msg:
                    print(f"  skip missing {vid}")
                    already.add(vid)
                    sync["added"][mt] = sorted(already)
                    continue
                if "playlistContainsDuplicate" in msg or "duplicate" in msg.lower():
                    already.add(vid)
                    sync["added"][mt] = sorted(already)
                    continue
                if "quotaExceeded" in msg or "quota" in msg.lower():
                    print("[sync] YouTube API quota exceeded for today. Progress saved — run again tomorrow.")
                    save_sync(sync)
                    return 2
                print(f"  [warn] {vid}: {err}")
                save_sync(sync)
                # don't abort whole run on one failure
                continue

        save_sync(sync)

    print(f"[ok] sync finished this run inserted={inserted}")
    cmd_status(args)
    return 0


def cmd_status(_: argparse.Namespace) -> int:
    ensure_dirs()
    by = load_entries_by_type()
    sync = load_sync()
    for mt in TYPES:
        total = len(by.get(mt) or [])
        added = len(sync.get("added", {}).get(mt) or [])
        pl = (sync.get("playlists") or {}).get(mt) or {}
        url = pl.get("url") or "(not created yet)"
        print(f"{mt:10} {added}/{total}  {url}")
    return 0


def cmd_export_urls(_: argparse.Namespace) -> int:
    from export_playlist_urls import main as export_main

    return export_main()


def main() -> int:
    ap = argparse.ArgumentParser(
        description="Project Sandbag playlists from YouTube Archive index",
        formatter_class=argparse.RawDescriptionHelpFormatter,
        epilog=__doc__,
    )
    sub = ap.add_subparsers(dest="cmd", required=True)

    p_auth = sub.add_parser("auth", help="OAuth login (Project Sandbag account/channel)")
    p_auth.set_defaults(func=cmd_auth)

    p_sync = sub.add_parser("sync", help="Create playlists and add videos (resumable)")
    p_sync.add_argument("--privacy", choices=("public", "unlisted", "private"), default="unlisted")
    p_sync.add_argument("--limit", type=int, default=180, help="Max videos to add this run (default 180 ≈ daily quota)")
    p_sync.add_argument("--sleep", type=float, default=0.15, help="Seconds between inserts")
    p_sync.add_argument("--type", choices=TYPES, default=None, help="Only sync one playlist type")
    p_sync.set_defaults(func=cmd_sync)

    p_status = sub.add_parser("status", help="Show playlist URLs and add progress")
    p_status.set_defaults(func=cmd_status)

    p_export = sub.add_parser("export-urls", help="Write URL/ID text files (no API)")
    p_export.set_defaults(func=cmd_export_urls)

    args = ap.parse_args()
    return args.func(args)


if __name__ == "__main__":
    raise SystemExit(main())
