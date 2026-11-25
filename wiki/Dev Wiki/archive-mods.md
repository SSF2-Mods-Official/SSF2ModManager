---
title: Archive mods
summary: YouTube-sourced Character and Stage mods with working off-site download links, listed next to GameBanana on Download Mods.
order: 15
group: Mods
---

# Archive mods

## Info

| Archive mods |
| --- |
| Index | `src/ArchiveMods/archive-mods-index.json` (local first; GitHub raw when pushed) |
| Sync | `ArchiveModsSyncService.SyncAsync` (local-first; seeds `%AppData%\…\ArchiveMods\`) |
| Resolve | `HostUrlResolver.ResolveAsync` |
| Install | `LauncherWindow.ReceiveOneClick` → `OneClickReceive.DownloadAsync` |
| Installed | `ArchiveInstalls` (`expansions/user/archive-installs.json`) |
| Paste hosts | MediaFire, Google Drive, Dropbox, Internet Archive (item or deep file URL) |
| Related | [Browse mods](browse-mods.md), [One-click install](one-click-install.md) |

Download Mods can show an **Archive** source: Character and Stage mods scraped from YouTube (0.9b and Beta), kept only when a download link is Working, the mod is not on GameBanana, and the description is not Restrictive.

## Contents

1. [How to use it](#how-to-use-it)
2. [How it works](#how-it-works)
3. [Files](#files)
4. [Rebuild](#rebuild)
5. [Fixed](#fixed)
6. [Check](#check)
7. [References](#references)

The published index is the installable slice. The review CSV keeps Dead, Restrictive, Pack, and On-GameBanana rows for outreach.

## How to use it

On Download Mods, pick **YouTube Archive**. Character and stage cards both use the YouTube `hqdefault` thumbnail (`ArchiveModEntry.PreviewUrl`). **Page** opens the video. **Download** resolves MediaFire or Google Drive to a file URL, then runs the same 1-Click install dialog as GameBanana.

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `ArchiveModsSyncService.SyncAsync` | Seed AppData cache only when it is missing or empty. Always soft-check GitHub raw; rewrite when `updated` differs or remote entry count is higher. `forceRemote` always rewrites. | `[archive] sync local entries=<n>`, `[archive] sync remote entries=<n> updated=…`, `[archive] sync remote unchanged` |
| `ArchiveModsCatalog.Load` | Picks the non-empty candidate with the most entries (skips stale empty build copies) | `[archive] load entries=<n> path=…` |
| `HostUrlResolver.OpenDownloadAsync` | One cookie jar; Referer on GET; MediaFire HTML → re-resolve once; Drive HTML → `confirm=t` usercontent URL; archive.org item or deep file URL as direct GET | `[archive] resolve host=…` |
| `HostUrlResolver.IsPasteDownloadUrl` | True for MediaFire / Drive / Dropbox / archive.org so Download Mods search can 1-Click a pasted link | — |
| `OneClickReceive.DownloadAsync` | GameBanana: plain GET. Archive hosts: `OpenDownloadAsync` then stream | `[oneclick] download total=<n>` |
| `OneClickReceive.ClassifyArchive` | After zip/rar extract, also unwrap nested archives so every SWF is classified | `[oneclick] nested archive=` |
| `DownloadModsPage` source lists | `_gbRows` and `_archiveRows` are separate; `_loadGen` drops stale GameBanana loads so they cannot paint into YouTube Archive | `[browse] archive rows=<n>` |
| `ArchiveInstalls.Record` | Writes archive id + installed item ids for the Shell | `[archive] record id=<id> items=<n>` |
| `tools/youtube-archive` | yt-dlp playlists → classify → verify links → GameBanana check → review → publish installable JSON | — |

An installable row needs `modType` `character`, `stage`, or `pack`, `linkStatus` Working, host MediaFire/Drive/Dropbox/direct (not Mega), and `permission` not Restrictive. Historical Working rows merge in via `tools/youtube-archive/publish_historical_merge.py` (existing ids win).

## Files

| What | Path |
| --- | --- |
| Published index | `src/ArchiveMods/archive-mods-index.json` |
| Sync / catalog | `src/Services/ArchiveModsSyncService.cs`, `ArchiveModsCatalog.cs` |
| Host resolve | `src/Services/HostUrlResolver.cs` |
| Installs | `src/Services/ArchiveInstalls.cs` |
| UI | `src/Views/DownloadModsPage.xaml(.cs)` |
| Scrape / review | `tools/youtube-archive/` |

## Rebuild

```
cd tools/youtube-archive
python -m pip install -r requirements.txt
python build_archive_index.py --playlists default
python publish_index.py
python publish_historical_merge.py
```

Then commit `src/ArchiveMods/archive-mods-index.json`. Seed `%AppData%\SSF2ModManager\ArchiveMods\` from that file so Download Mods picks up the larger local index.

## Fixed

### Google Drive returned HTML instead of the file
Symptom: Hakurei Shrine (`1gyD48T7JTBLDthjPXUHtO0GToLJSiw_M`) and other Drive rows failed on Download. Function: `HostUrlResolver.OpenDownloadAsync` / `ResolveDriveAsync`. Cause: resolve and download used separate `HttpClient`s (no cookies), and Drive now serves binaries from `drive.usercontent.google.com`. Log after fix: `[archive] resolve host=gdrive ok=1` then `[oneclick] download total=6277015`.

### MediaFire / host returned a web page instead of the file
Symptom: Queue or Archive Download failed with “Download host returned a web page instead of the file.” Function: `HostUrlResolver.OpenDownloadAsync`. Cause: CDN GET without Referer / stale landing HTML after resolve. Fix: set Referer to the share URL (Drive → `drive.google.com`); on MediaFire HTML, re-run `ResolveMediaFireAsync` once and retry.

### YouTube Archive showed GameBanana or stayed empty
Symptom: switching Source mixed lists or Archive never filled. Function: `DownloadModsPage.Source_Changed` / `LoadMoreAsync`. Cause: one shared `_rows` list and `_loading` blocked Archive while a GameBanana page was in flight. Fix: separate `_gbRows` / `_archiveRows` and `_loadGen`.

### Cannot determine stream type after Drive download
Symptom: Hakurei Shrine downloaded then failed with SharpCompress "Cannot determine stream type". Function: `OneClickReceive.ClassifyArchive`. Cause: the Drive file is a lone `CWS` SWF (~6MB), not a zip/rar. Fix: `IsSwfOrSsfFile` + bare-SWF branch before `ArchiveFactory`. Log: `[oneclick] classify bare-swf name=mod.swf`.

## Check

```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter "ArchiveMods|HostUrlResolver"
```

YouTube Archive → Hakurei Shrine Download → install dialog. Switch Source GameBanana ↔ YouTube Archive without mixed rows.

## References

1. [Browse mods](browse-mods.md): Download Mods GameBanana feed and filters.
2. [One-click install](one-click-install.md): classify and install after the file is on disk.
