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

# Merge historical Working character/stage/pack into that index (keeps existing):
python publish_historical_merge.py --dry-run
python publish_historical_merge.py

# Re-check Dead/Error hosts (optional recovery pass)
python reverify_dead.py

# Pull comment download links for character/stage/pack rows that are not Working
python rescan_comments.py --workers 8
python publish_index.py

# Playlists (main account UNLISTED — ids in playlist_sync.json)
python export_playlist_urls.py
python build_playlist_console_script.py   # one-shot Chrome console fill

# Daily bot (Data API) — new archive rows since last_check, every 24h:
#   drop OAuth JSON → work/youtube-archive/youtube_client_secret.json
python youtube_playlists.py auth
python playlist_watch_bot.py seed-from-playlists
python playlist_watch_bot.py install-scheduler   # Task Scheduler @ 03:15
#   or: python playlist_watch_bot.py watch --hours 24

# Historical search (2014→now, month-by-month):
python historical_search_gui.py

# Review results (Electron — recommended):
cd review-app
npm install
npm start
# Hotkeys: 1–5 type · P/F result · A auto · column filters · hide empty host on

# Legacy Tk review GUI (DPI pain on high-scale displays):
python historical_review_gui.py

# Re-check Unchecked links on type=other, then reclassify Working:
python reverify_historical_other.py --workers 12
python classify_historical_other.py --dry-run
python classify_historical_other.py --apply

# Mark later videos that reuse an earlier downloadLink as type=re-upload
# (earliest uploadDate wins; Google Drive folders are skipped):
python scrub_reuploads.py --dry-run
python scrub_reuploads.py

# Character/stage rows with 2+ download links → pack:
python scrub_multi_link_packs.py --dry-run
python scrub_multi_link_packs.py

# Re-review Working stage rows by title name (Eggman/Broly/… → character):
python scrub_stage_misfiles.py --dry-run
python scrub_stage_misfiles.py
```




`playlist_watch_bot.py` only inserts ids newer than `watch.last_check` (after seed).  
`historical_search_gui.py` walks month-by-month; Export builds `historical_add_console.js` for a manual paste.  
`historical_review_gui.py` is the post-search review surface.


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
