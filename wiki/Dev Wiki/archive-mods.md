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
| `ArchiveModsSyncService.SyncAsync` | Local-first: seed cache from the best non-empty on-disk index (`src/ArchiveMods`, `runtime/ArchiveMods`, exe sidecars). Remote GitHub refresh only when local is empty or `forceRemote` | `[archive] sync local entries=<n>`, `[archive] seed cache from=…` |
| `ArchiveModsCatalog.Load` | Picks the non-empty candidate with the most entries (skips stale empty build copies) | `[archive] load entries=<n> path=…` |
| `HostUrlResolver.OpenDownloadAsync` | One cookie jar for resolve + download. Drive uses `drive.usercontent.google.com/download?id=…&confirm=t` | `[archive] resolve host=gdrive ok=1` |
| `OneClickReceive.DownloadAsync` | GameBanana: plain GET. Archive hosts: `OpenDownloadAsync` then stream | `[oneclick] download total=<n>` |
| `DownloadModsPage` source lists | `_gbRows` and `_archiveRows` are separate; `_loadGen` drops stale GameBanana loads so they cannot paint into YouTube Archive | `[browse] archive rows=<n>` |
| `ArchiveInstalls.Record` | Writes archive id + installed item ids for the Shell | `[archive] record id=<id> items=<n>` |
| `tools/youtube-archive` | yt-dlp playlists → classify → verify links → GameBanana check → review → publish installable JSON | — |

An installable row needs `modType` `character` or `stage`, `linkStatus` Working, `onGameBanana` no, and `permission` not Restrictive. Packs and Other are dropped from the index.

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
```

Then commit `src/ArchiveMods/archive-mods-index.json`.

## Fixed

### Google Drive returned HTML instead of the file
Symptom: Hakurei Shrine (`1gyD48T7JTBLDthjPXUHtO0GToLJSiw_M`) and other Drive rows failed on Download. Function: `HostUrlResolver.OpenDownloadAsync` / `ResolveDriveAsync`. Cause: resolve and download used separate `HttpClient`s (no cookies), and Drive now serves binaries from `drive.usercontent.google.com`. Log after fix: `[archive] resolve host=gdrive ok=1` then `[oneclick] download total=6277015`.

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
