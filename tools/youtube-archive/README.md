# YouTube SSF2 mods archive

Scrapes YouTube playlists (and optional searches) for SSF2 Character/Stage mods, verifies download links, checks GameBanana, and publishes the installable index the Mod Manager loads.

## Setup

```powershell
cd tools/youtube-archive
python -m pip install -r requirements.txt
```

`yt-dlp` must be on PATH or installed via pip.

## Default playlists

- `https://www.youtube.com/playlist?list=PLxVzc9cz0fk-AGhlexK1nVRGtdTnL6nQ_`
- `https://www.youtube.com/playlist?list=PLxVzc9cz0fk_kKBWh3Nl2PUyD06bEUFmI`

Beta and 0.9b content are both in scope. Mod packs and non-Character/Stage rows stay in the review CSV only.

## Commands

```powershell
# Scrape + classify + verify (resumable under work/youtube-archive/)
python build_archive_index.py

# Open the review board (serves review/ on http://127.0.0.1:8765)
python serve_review.py

# Publish installable rows → src/ArchiveMods/archive-mods-index.json
python publish_index.py
```

## Installable gate (what ships in Mod Manager)

A row is published when all of these hold:

- `modType` is `character` or `stage`
- at least one download link is `Working`
- `onGameBanana` is not `yes`
- `permission` is not `restrictive`

## Outputs

| Path | Role |
| --- | --- |
| `../../work/youtube-archive/review.csv` | Full outreach table |
| `../../work/youtube-archive/review.xlsx` | Same, Excel |
| `../../work/youtube-archive/overrides.json` | Manual review overrides |
| `../../src/ArchiveMods/archive-mods-index.json` | Manager catalog |

## Limitations

- MediaFire/Drive HTML can change; dead checks may false-negative.
- GameBanana matching is title fuzzy match — mark Uncertain in review when unsure.
- Mega links are extracted but not published as download hosts in v1.
