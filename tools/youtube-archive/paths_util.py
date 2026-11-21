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


def ensure_dirs() -> None:
    for p in (WORK, CACHE, VIDEOS, COMMENTS, CHECKS):
        p.mkdir(parents=True, exist_ok=True)
