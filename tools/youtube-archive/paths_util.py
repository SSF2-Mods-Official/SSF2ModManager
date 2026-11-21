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
    "SSF2 Google Drive mod",
    "SSF2 Mega.nz mod",
    "SSF2 stage release download",
    "SSF2 character release download",
    "SSF2 v0.9b stage",
    "SSF2 v0.9b character",
    "SSF2 beta stage mod",
    "SSF2 beta character mod",
    "Super Smash Flash 2 0.9b",
    "SSF2 custom stage MediaFire",
    "SSF2 custom character MediaFire",
    "SSF2 moveset download",
    "SSF2 stage download zip",
    "SSF2 character download zip",
    "SSF2 FMC stage",
    "SSF2 FMC character",
    # Broad creator / era coverage toward ~1000 installable rows
    "SSF2 stage",
    "SSF2 character",
    "SSF2 mod download",
    "SSF2 expansion download",
    "SSF2 custom stage",
    "SSF2 custom character",
    "SSF2 new stage",
    "SSF2 new character",
    "SSF2 stage showcase download",
    "SSF2 character showcase download",
    "SSF2 stage release",
    "SSF2 character release",
    "Super Smash Flash 2 stage mod",
    "Super Smash Flash 2 character mod",
    "Super Smash Flash 2 MediaFire",
    "Super Smash Flash 2 Google Drive",
    "SSF2 Dropbox mod",
    "SSF2 .ssf download",
    "SSF2 swf stage",
    "SSF2 swf character",
    "SSF2 0.9a mod",
    "SSF2 0.9.1 mod",
    "SSF2 demo mod download",
    "SSF2 HD stage",
    "SSF2 HD character",
    "SSF2 anime stage",
    "SSF2 anime character",
    "SSF2 movie stage",
    "SSF2 movie character",
    "SSF2 game stage mod",
    "SSF2 game character mod",
    "SSF2 pokemon stage",
    "SSF2 pokemon character",
    "SSF2 sonic stage",
    "SSF2 sonic character",
    "SSF2 zelda stage",
    "SSF2 zelda character",
    "SSF2 mario stage",
    "SSF2 mario character",
    "SSF2 kirby stage",
    "SSF2 kirby character",
    "SSF2 castlevania stage",
    "SSF2 megaman character",
    "SSF2 street fighter character",
    "SSF2 dragon ball character",
    "SSF2 naruto character",
    "SSF2 one piece character",
    "SSF2 my hero academia character",
    "SSF2 undertale character",
    "SSF2 persona character",
    "SSF2 final fantasy character",
    "SSF2 kingdom hearts character",
    "SSF2 mugen stage port",
    "SSF2 brawl stage",
    "SSF2 melee stage",
    "SSF2 ultimate stage",
    "SSF2 hazard stage",
    "SSF2 battlefield mod",
    "SSF2 final destination mod",
    "SSF2 White City stage",
    "SSF2 Hakurei",
    "SSF2 Touhou stage",
    "SSF2 Touhou character",
    "FMC SSF2 stage",
    "FMC SSF2 character",
    "McLeodGaming SSF2 mod",
    "SSF2 Workshop stage",
    "SSF2 Workshop character",
    "SSF2 beta 2007 mod",
    "SSF2 2019 mod",
    "SSF2 2020 mod",
    "SSF2 2021 mod",
    "SSF2 2022 mod",
    "SSF2 2023 mod",
    "SSF2 2024 mod",
    "SSF2 2025 mod",
    "SSF2 2026 mod",
]


def ensure_dirs() -> None:
    for p in (WORK, CACHE, VIDEOS, CHECKS):
        p.mkdir(parents=True, exist_ok=True)
