"""Work directory layout for the YouTube archive pipeline."""
from __future__ import annotations

from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]  # SSF2ModManager
WORK = ROOT / "work" / "youtube-archive"
CACHE = WORK / "cache"
VIDEOS = CACHE / "videos"
CHECKS = CACHE / "checks"
REVIEW_CSV = WORK / "review.csv"
REVIEW_XLSX = WORK / "review.xlsx"
OVERRIDES = WORK / "overrides.json"
STATE = WORK / "state.json"
PUBLISH = ROOT / "src" / "ArchiveMods" / "archive-mods-index.json"

DEFAULT_PLAYLISTS = [
    "https://www.youtube.com/playlist?list=PLxVzc9cz0fk-AGhlexK1nVRGtdTnL6nQ_",
    "https://www.youtube.com/playlist?list=PLxVzc9cz0fk_kKBWh3Nl2PUyD06bEUFmI",
]

DEFAULT_SEARCHES = [
    "SSF2 0.9b mod",
    "SSF2 v0.9b download",
    "SSF2 beta mod",
    "Super Smash Flash 2 mod download",
    "SSF2 9b mod",
    "SSF2 mods MediaFire",
    "SSF2 character mod download",
    "SSF2 stage mod download",
]


def ensure_dirs() -> None:
    for p in (WORK, CACHE, VIDEOS, CHECKS):
        p.mkdir(parents=True, exist_ok=True)
