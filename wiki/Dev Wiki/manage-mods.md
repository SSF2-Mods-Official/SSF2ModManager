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
4. [References](#references)

## How it works

| Function | What it does | Log |
| --- | --- | --- |
| `ExpansionModsService.Load` | Builds section lists from `expansions/`. Character `PreviewPath` comes from `TryGetCachedPreview`. | — |
| `CharacterSelectPreviewService.TryGetCachedPreview` | Prefers `assets/select.png` when it exists and is larger/newer than a root `select.png`. Soft extract writes the CSS chip under `assets/`. | — |
| `CharacterSelectPreviewService.NeedsExport` | True only when no usable `assets/select.png` (or root) is newer than `assets.swf`. | — |
| `ManageModsWindow.BuildCard` | Row: preview chip (character `assets/select.png` or stage `stagepreview.png`), title as `Name by Author`, Page / Share when a page URL resolves, Credits when [Expansion credits](expansion-credits.md) exist, enable/remove. Status uses the launcher bar when hosted (not a left-docked `TxtStatus`). | — |
| `ManageModsWindow` Check install folder | Scans [Expansions install folder](expansions-install.md), opens 1-Click confirm via the launcher | `[install_folder] check` |
| Choose what mods to keep | Home checkbox → `Settings.ChooseWhatModsToKeep`. On = full Keep list after import; off = only name packs that still need a display name | — |
| `ExpansionModsService.PageUrlFromInfo` | Builds GameBanana / YouTube / explicit page URL from `info.json`. | — |
| `ExpansionModsService.ResolvePageUrl` | `PageUrlFromInfo`, else `GameBananaInstalls` / `ArchiveInstalls` lookup by item id → GB mod page or `youtu.be/<archiveId>`. | — |

## Files

| What | Path |
| --- | --- |
| Window | `src/Views/ManageModsWindow.xaml(.cs)` |
| List + preview | `src/Services/ExpansionModsService.cs` (`CharacterSelectPreviewService`) |
| Chip on disk | `expansions/character/<id>/assets/select.png` |

## Check

Open Manage Mods. A soft-extracted character shows the stamped `assets/select.png` chip (not a blank/tiny icon). Rows read `Name by Author`. Page / Share appear when `info.json` has a link **or** the folder id is in the Shell’s GameBanana / Archive install record. Share copies the link without shoving status text into the list.

## References

1. [CSS select from head PA](css-select-from-head.md) — where `assets/select.png` is written.
2. [Browse mods](browse-mods.md) — GameBanana install records that stamp `gamebanana` into `info.json`.
3. [GameBanana installs](gamebanana-installs.md) — install record and `info.json` stamp.
4. [Expansion credits](expansion-credits.md) — Credits button and `credits.txt`.
5. [Expansions install folder](expansions-install.md) — drop folder + Check button.
