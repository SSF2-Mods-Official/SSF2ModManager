---
title: Expansions install folder
summary: Drop SWF/SSF/archives into expansions/install, then Check install folder to classify and place them like Sandbox loose files.
order: 22
group: Mods
---

# Expansions install folder

## Info

| Expansions install folder |
| --- |
| Path | `expansions/install/` under the Shell build |
| Ensure | `InstallFolderService.Ensure` |
| Scan | `InstallFolderService.Scan` → [One-click identity](one-click-identity.md) classifier |
| UI | Manage Mods **Check install folder** |
| Related | [One-click install](one-click-install.md), [Soft extract](soft-extract.md) |

Sandbox-style drop folder: put loose `.swf` / `.ssf` / `.dat` / zip / rar files in `expansions/install`, then ask Mod Manager to pick up songs, stages, characters, and costumes.

## Contents

1. [How to use it](#how-to-use-it)
2. [How it works](#how-it-works)
3. [Files](#files)
4. [Check](#check)
5. [Fixed](#fixed)
6. [References](#references)

## How to use it

1. Drop files into `expansions/install/` (created on first check if missing).
2. Open Manage Mods → **Check install folder**.
3. Confirm the same 1-Click list as a download (display names from the file, alts grouped).
4. After install, soft extract bakes `select.png` / `stagepreview.png`. Pack folders use the mappings **display name** (e.g. `Chunin Exams Stage`, not `chunin`). The follow-up dialog only lists packs that still need a name; already-named packs stay. Optional Manage Mods checkbox **Choose what mods to keep** restores the full keep/uncheck list. Processed files move to `expansions/install/_done/`.

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `InstallFolderService.PathFor` | `expansions/install` under the shell | — |
| `InstallFolderService.Ensure` | Creates the drop folder | `[install_folder] ensure path=` |
| `InstallFolderService.Scan` | Classifies each loose file / archive; merges into one receipt | `[install_folder] scan files=<n> items=<n>` |
| `ClassifyArchive` / `ClassifyDirectory` | Same register() classifier as downloads | `[oneclick] kind=` |
| Manage Mods button | Opens the 1-Click confirm, then soft extract | `[install_folder] check` |
| `ExpandKeepItemsFromPlaced` | After a Sandbox/FMC pack install, build Keep rows for each placed folder | `[oneclick] keep expand chars= stages= alts=` |
| `FilterKeepNeedsNaming` | Default: keep dialog only for rows whose `info.name` is empty or the exact pack id | `[oneclick] keep naming n=` |
| `PlaceNewStage` | Folder + SWF leaf from pack display name; `info.id` stays the linkage | `[pack_install] stage id= name= … folder=` |
| Choose what mods to keep | Manage Mods checkbox → `Settings.ChooseWhatModsToKeep`; when on, Keep lists every placed pack again | — |
| Empty folder | `CheckInstallFolderAsync` shows a drop hint with the folder path. It does not use `NothingToInstallMessage` (that copy is for GameBanana downloads). | Message: `Nothing installable in:` + path |

## Files

| What | Path |
| --- | --- |
| Service | `src/Services/InstallFolderService.cs` |
| Button | `src/Views/ManageModsWindow` |
| Drop folder | `<shell>/expansions/install/` |

## Check

With an empty `expansions/install`, **Check install folder** says `Nothing installable in:` and the folder path — not “This mod can’t be installed” / temp deleted. Drop a beta character SWF into that folder. **Check install folder** lists `Character` with the file’s display name. After install, Manage Mods shows `assets/select.png` once soft extract finishes. Log: `[install_folder] scan` then `[soft_extract] start`.

Sandbox/FMC zip → Keep shows `Character:` / `Stage:` / `Alt of` rows with select/preview thumbs, not three bare `Pack: sandbox-pack` lines. Log: `[oneclick] keep expand chars=`.

## Fixed

### Keep only showed pack rows after Check install folder
Symptom: Keep imported mods listed `Pack: sandbox-pack` / `fmc-beta-pack` three times with no character or stage rows. Cause: soft-install left the receipt as pack ids only; soft extract used placed folders but Keep still bound the pack rows. Fix: `ExpandKeepItemsFromPlaced` rebuilds Keep from placed character / stage / alt folders. Log: `[oneclick] keep expand chars=`.

### Keep listed every pack and used id folders
Symptom: Keep imported mods showed dozens of already-named characters/stages with missing previews; stage folders were `chunin` instead of `Chunin Exams Stage`. Fix: `PlaceNewStage` uses the pack display name for folder/SWF; `FilterKeepNeedsNaming` shows only empty / exact-id names unless Manage Mods **Choose what mods to keep**. Log: `[oneclick] keep naming n=` / `keep skip-dialog`.

## References

1. [One-click identity](one-click-identity.md) — how each SWF is classified.
2. [One-click install](one-click-install.md) — confirm list and place.
3. [Soft extract](soft-extract.md) — bake previews after place.
4. [Manage Mods](manage-mods.md) — where the button lives.
