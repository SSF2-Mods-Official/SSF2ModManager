---
title: Manage Mods
summary: Lists expansion packs in the Shell build. Character rows show assets/select.png, author, page, and share.
order: 15
group: Mods
---

# Manage Mods

## Info

| Manage Mods |
| --- |
| Window | `Views/ManageModsWindow` |
| List | `ExpansionModsService.Load` |
| Character preview | `CharacterSelectPreviewService.TryGetCachedPreview` → prefer `assets/select.png` |
| Stage preview | `stagepreview.png` beside the stage SWF |
| Related | [Browse mods](browse-mods.md), [CSS select from head PA](css-select-from-head.md), [GameBanana installs](gamebanana-installs.md), [Expansions install folder](expansions-install.md) |

Manage Mods lists characters, stages, and other expansion folders for the loaded Shell. Character thumbnails use the stamped CSS chip, not a tiny root leftover PNG. The home tiles include **Check install folder** for loose drops under `expansions/install`.

## Contents

1. [How it works](#how-it-works)
2. [Files](#files)
3. [Check](#check)
4. [Fixed](#fixed)
5. [References](#references)

## How it works

| Function | What it does | Log |
| --- | --- | --- |
| `ExpansionModsService.Load` | One pass over `expansions/`. Install records are indexed once. A character folder with `info.json` is not scanned for SWFs, and preview files are not statted. Does not write `info.json` or run folder normalize. `CreditsService.Update` runs after the list returns. | `[manage_mods] load chars= stages=` |
| `BuildCard` preview | Thumbs via `BitmapImageCache.GetFile` with `DecodePixelWidth` (not a fresh full-size decode per row). | — |
| `CharacterSelectPreviewService.TryGetCachedPreview` | Returns `assets/select.png` or the root chip path. It does not read pixels. Cropping stays on the stamp path. | — |
| `CharacterSelectPreviewService.NeedsExport` | True only when no usable `assets/select.png` (or root) is newer than `assets.swf`. | — |
| `ManageModsRowList` | Section submenu. Virtualized. `RowsForFirstPaint` is at most 24, so a thousand mods do not build a card each before the first paint. | — |
| `ManageModsWindow.BuildCard` | Row: preview chip (character `assets/select.png` or stage `stagepreview.png`), title as `Name by Author`, Page / Share when a page URL resolves, Credits when [Expansion credits](expansion-credits.md) exist, enable/remove. A character row also has **Open folder** and **Alt**. The parent dropdown fills when it opens. Status uses the launcher bar when hosted (not a left-docked `TxtStatus`). | `[manage_mods] open folder=` |
| `ManageModsWindow` Check install folder | Scans [Expansions install folder](expansions-install.md), opens 1-Click confirm via the launcher | `[install_folder] check` |
| Choose what mods to keep | Home checkbox → `Settings.ChooseWhatModsToKeep`. On = full Keep list after import; off = only name packs that still need a display name | — |
| `ExpansionModsService.PageUrlFromInfo` | Builds GameBanana / YouTube / explicit page URL from `info.json`. | — |
| `ExpansionModsService.ResolvePageUrl` | `PageUrlFromInfo`, else the install index built for this `Load`. It does not re-read the install files per row. | — |

## Files

| What | Path |
| --- | --- |
| Window | `src/Views/ManageModsWindow.xaml(.cs)` |
| List + preview | `src/Services/ExpansionModsService.cs` (`CharacterSelectPreviewService`) |
| Chip on disk | `expansions/character/<id>/assets/select.png` |

## Check

Open Manage Mods. A soft-extracted character shows the stamped `assets/select.png` chip (not a blank/tiny icon). Rows read `Name by Author`. Page / Share appear when `info.json` has a link **or** the folder id is in the Shell’s GameBanana / Archive install record. Share copies the link without shoving status text into the list.

With ~60+ characters and stages installed, opening Manage Mods stays responsive (no multi-second freeze / “soft crash”). Log has `[manage_mods] load` and must **not** flood `[charfolder] normalize` / `[stagefolder] normalize` for every pack on open.

## Fixed

### Soft crash opening Manage Mods with many packs
Symptom: After a large FMC/Sandbox install, Manage Mods froze or soft-crashed on open. Cause: `ExpansionModsService.Load` called `CharacterFolderNormalize.ApplyAll` + `StageFolderNormalize.ApplyAll` on the UI thread (SWF reads/renames per folder). Fix: list-only Load; normalize stays on import/prepare. Thumbs use `BitmapImageCache`. Log: `[manage_mods] load chars=` without a normalize flood.

## References

1. [CSS select from head PA](css-select-from-head.md) — where `assets/select.png` is written.
2. [Browse mods](browse-mods.md) — GameBanana install records that stamp `gamebanana` into `info.json`.
3. [GameBanana installs](gamebanana-installs.md) — install record and `info.json` stamp.
4. [Expansion credits](expansion-credits.md) — Credits button and `credits.txt`.
5. [Expansions install folder](expansions-install.md) — drop folder + Check button.
