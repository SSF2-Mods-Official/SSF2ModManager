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
| Index | `src/ArchiveMods/archive-mods-index.json` (GitHub raw) |
| Sync | `ArchiveModsSyncService.SyncAsync` |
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
5. [Check](#check)
6. [References](#references)

The published index is the installable slice. The review CSV keeps Dead, Restrictive, Pack, and On-GameBanana rows for outreach.

## How to use it

On Download Mods, pick **Archive**. Cards use the YouTube thumbnail. **Page** opens the video. **Download** resolves MediaFire or Google Drive to a file URL, then runs the same 1-Click install dialog as GameBanana.

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `ArchiveModsSyncService.SyncAsync` | GET `AppInfo.ArchiveModsIndexUrl`, cache under `%AppData%\SSF2ModManager\ArchiveMods\` when `updated` changes | `[archive] sync entries=<n>` |
| `ArchiveModsCatalog.Load` | Reads the cached index (or bundled copy) | `[archive] load entries=<n>` |
| `HostUrlResolver.ResolveAsync` | MediaFire share page → CDN href; Drive file id → `uc?export=download` (+ confirm token) | `[archive] resolve host=mediafire ok=1` |
| `OneClickReceive.DownloadAsync` | Calls `HostUrlResolver` then streams bytes | `[oneclick] download total=<n>` |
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

## Check

```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter ArchiveMods
```

Archive tab → Download a MediaFire Character/Stage → confirm dialog installs into the Shell. Log: `[archive] resolve host=mediafire ok=1` then `[oneclick] download total=…`.

## References

1. [Browse mods](browse-mods.md): Download Mods GameBanana feed and filters.
2. [One-click install](one-click-install.md): classify and install after the file is on disk.
