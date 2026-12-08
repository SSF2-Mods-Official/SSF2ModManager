---
title: Mod Manager performance
summary: UI async paths, decode caches, prepare memoization, and structural splits that keep the WPF app responsive.
order: 65
group: Mods
---

# Mod Manager performance

## Info

| Mod Manager performance |
| --- |
| Wiki bridge | `WikiHost.DownloadTutorialAsync` — HTTP via `HttpClient`, no blocking on the WebView2 thread |
| FFDec | `JpexsCliService.RunFfdecAsync` + worker pool in `JpexsCliService.FfdecRunner.cs` |
| Linkage | `JpexsLinkageMapCache` — symbolClass maps keyed by SWF path + length + mtime |
| Images | `BitmapImageCache` — frozen decode cache (entry cap) for browse thumbs, 1-Click Keep, and [Manage Mods](manage-mods.md) row chips |
| Browse | `LauncherWindow` reuses one `DownloadModsPage`; `BrowseModsCache` snapshot TTL 6h |
| Prepare | `GamePrepareService.PrepareFileCache` — one `GetFiles` index per prepare pass; `LegacyExpansionMigrators` |
| Related | [Browse mods](browse-mods.md) |

Manager cleanup avoids `GetAwaiter().GetResult()` on UI-owned WebView2 bridges and shares expensive FFDec / image work across scans.

## Contents

1. [How it works](#how-it-works)
2. [Check](#check)
3. [References](#references)

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `WikiHost.DownloadTutorialAsync` | GameBanana zip download + extract on async HTTP; WebView2 `downloadTutorial` awaits the host `Task`. | — |
| `JpexsLinkageMapCache.TryGet` / `Put` | Caches `ExportLinkageMapAsync` results for unchanged SWFs (`CharacterAssetService`, `MenuSlotService`). | — |
| `BitmapImageCache.Get` / `GetFile` | URI/path decode with optional `DecodePixelWidth`; evicts oldest when over cap (~200). Manage Mods cards use this — never full-size `BitmapImage` per row on open. | — |
| `ExpansionModsService.Load` | Section lists only. One GameBanana index for page URLs. No pixel crop and no `ApplyAll` normalize on open. | `[manage_mods] load` |
| `LauncherWindow` Download Mods | Keeps `_downloadMods` for the current shell instead of `new DownloadModsPage` every navigation. | `[browse] load … cache=hit` without repeat on tab switch |
| `BrowseModsCache` | Snapshot + per-mod details TTL. A fresh snapshot does not fetch GameBanana. **Refresh** does. | `[browse] load … cache=fresh` |
| `LegacyExpansionMigrators.RunForInstall` | One pass: legacy `data/ssf2mm/packs`, `css_meta.json` merge, `displayName` → `name`. | `[migrate] packs=<n> css_meta=<n> displayName=<n>` |
| `GamePrepareService.PrepareFileCache` | Memoizes `Directory.GetFiles` during a single `PrepareAsync`. | — |

## Check

1. Open Dev Wiki → download a tutorial mod id — no UI freeze; folder appears under `Dev Wiki/Tutorials/`.
2. Launcher → Download Mods → switch News → Download Mods — log should not show repeated full GB index unless TTL expired.
3. `dotnet build` on `SSF2ModManager.csproj`.

## References

1. [Browse mods](browse-mods.md) — GameBanana cache and page behavior.
2. [Manager temp](manager-temp.md) — download temp sweeps on browse load.