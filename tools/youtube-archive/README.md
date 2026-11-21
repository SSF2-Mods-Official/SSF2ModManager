# YouTube SSF2 mods archive

Scrapes YouTube playlists (and optional searches) for SSF2 Character/Stage mods, verifies download links, and publishes the installable index the Mod Manager loads.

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
# Default: 40 results/query, 6 parallel workers, YoutubeDL API (no per-video subprocess).
python build_archive_index.py

# Faster / smaller queue examples
python build_archive_index.py --search-limit 30 --workers 8
python build_archive_index.py --limit 200 --workers 8

# Live progress GUI (thumbnail + title, PASS/FAIL list)
python scrape_gui.py

# Open the review board (serves review/ on http://127.0.0.1:8765)
python serve_review.py

# Publish installable rows → src/ArchiveMods/archive-mods-index.json
python publish_index.py

# Re-check Dead/Error hosts (optional recovery pass)
python reverify_dead.py

# Pull comment download links for character/stage/pack rows that are not Working
python rescan_comments.py --workers 8
python publish_index.py

# Project Sandbag playlists (character / stage / pack) from the published index
python export_playlist_urls.py

# FAST path (recommended): paste into your normal Chrome console (no API quota, no bot login)
python build_playlist_console_script.py
# Then on youtube.com (logged into Project Sandbag): F12 → Console → Paste → Enter

# Optional: Playwright bulk (Google often blocks its login screen)
# python youtube_playlists_bulk.py

# Slow official API (~200 adds/day quota):
# python youtube_playlists.py auth
# python youtube_playlists.py sync --privacy unlisted
```

`build_playlist_console_script.py` writes `work/youtube-archive/playlists/bulk_add_console.js` with all video IDs embedded. Paste it into DevTools on youtube.com while logged into Project Sandbag.


Order: the two curated playlists are scanned and fully fetched first; only then run a small set of general searches for new ids. Only character/stage rows hit MediaFire/Drive; no automatic GameBanana check; sleeps are short.

## Installable gate (what ships in Mod Manager)

A row is published when all of these hold:

- `modType` is `character`, `stage`, or `pack` (multi character/stage zip)
- at least one download link is `Working` (description first; if none, uploader/top comments)
- host is MediaFire, Google Drive, or Dropbox (not Mega)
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
- Mega links are extracted but not published as download hosts in v1.
