"""Work directory layout for the YouTube archive pipeline."""
from __future__ import annotations

from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]  # SSF2ModManager
WORK = ROOT / "work" / "youtube-archive"
CACHE = WORK / "cache"
VIDEOS = CACHE / "videos"
COMMENTS = CACHE / "comments"
CHECKS = CACHE / "checks"
REVIEW_CSV = WORK / "review.csv"
REVIEW_XLSX = WORK / "review.xlsx"
OVERRIDES = WORK / "overrides.json"
STATE = WORK / "state.json"
LIVE = WORK / "live.json"
PUBLISH = ROOT / "src" / "ArchiveMods" / "archive-mods-index.json"
PLAYLIST_DIR = WORK / "playlists"
PLAYLIST_SYNC = WORK / "playlist_sync.json"
HISTORICAL_DIR = WORK / "historical_search"
HISTORICAL_STATE = HISTORICAL_DIR / "state.json"
HISTORICAL_RESULTS = HISTORICAL_DIR / "results.json"
HISTORICAL_LIVE = HISTORICAL_DIR / "live.json"
KNOWN_CHANNELS = WORK / "known_channels.json"
# YouTube OAuth (Project Sandbag) — keep out of git
YT_CLIENT_SECRET = WORK / "youtube_client_secret.json"
YT_TOKEN = WORK / "youtube_token.json"

DEFAULT_PLAYLISTS = [
    "https://www.youtube.com/playlist?list=PLxVzc9cz0fk-AGhlexK1nVRGtdTnL6nQ_",
    "https://www.youtube.com/playlist?list=PLxVzc9cz0fk_kKBWh3Nl2PUyD06bEUFmI",
]

# General searches run AFTER the curated playlists are fully processed.
# Keep this small — each query × search-limit multiplies the queue.
DEFAULT_SEARCHES = [
    "SSF2 0.9b mod download",
    "SSF2 character mod download",
    "SSF2 stage mod download",
    "SSF2 mods MediaFire",
    "SSF2 Google Drive mod",
    "Super Smash Flash 2 mod download",
]

# Upload-date sorted searches (YouTube sp=CAI%253D) catch brand-new low-view mods
# that relevance-only ytsearch misses.
DEFAULT_RECENT_SEARCHES = [
    "SSF2 mods",
    "SSF2 stage",
    "SSF2 character",
    "SSF2 modpack",
    "Super Smash Flash 2 mod",
    "SSF2 beta mod",
    "SSF2 0.9b mod",
]


def ensure_dirs() -> None:
    for p in (WORK, CACHE, VIDEOS, COMMENTS, CHECKS, PLAYLIST_DIR, HISTORICAL_DIR):
        p.mkdir(parents=True, exist_ok=True)
