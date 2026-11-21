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

# Keep this tight — each query × search-limit multiplies the queue.
DEFAULT_SEARCHES = [
    "SSF2 0.9b mod",
    "SSF2 v0.9b download",
    "SSF2 beta mod",
    "Super Smash Flash 2 mod download",
    "SSF2 9b mod",
    "SSF2 mods MediaFire",
    "SSF2 character mod download",
    "SSF2 stage mod download",
    "SSF2 Google Drive mod",
    "SSF2 stage release download",
    "SSF2 character release download",
    "SSF2 v0.9b stage",
    "SSF2 v0.9b character",
    "SSF2 beta stage mod",
    "SSF2 beta character mod",
    "Super Smash Flash 2 0.9b",
    "SSF2 custom stage MediaFire",
    "SSF2 custom character MediaFire",
    "SSF2 FMC stage",
    "SSF2 FMC character",
    "SSF2 Dropbox mod",
    "FMC SSF2 stage",
    "FMC SSF2 character",
    "SSF2 Touhou stage",
    "SSF2 Touhou character",
]


def ensure_dirs() -> None:
    for p in (WORK, CACHE, VIDEOS, CHECKS):
        p.mkdir(parents=True, exist_ok=True)
