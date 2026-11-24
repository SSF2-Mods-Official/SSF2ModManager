---
title: Stage import
summary: Import reads the stage id from the file. A taken id becomes the next free one. A clone can keep the source preview.
order: 20
group: Stages
---

# Stage import

## Info

| Stage import |
| --- |
| Import | `ShellStageCloneService.ImportIntoShellAsync` |
| Identity | `ShellStageCloneService.ReadStageImportIdentity` |
| Taken id | `ShellCharacterCloneService.NextFreeLinkage` |
| Stage Select | `StageGridStore.placeMissingExpansionStages` |
| Preview | `stagepreview.png` beside the source SWF |
| Related | [Character import](character-import.md) |

`ImportIntoShellAsync` prefers a linkage from the display name ([Character import](character-import.md) `PreferredLinkage` / `ImportFolderName`). The folder and SWF use the display name; `info.json` `id` is the game linkage (`Fountain of Dreams` → folder `Fountain of Dreams`, file `Fountain of Dreams.swf`, id `Fountain_of_Dreams`). A taken id becomes the next free one. Download / one-click skips FLA. A rename clone also skips the character-only `UntypeFlaInstanceSlots` FFDec pass. Stage Select placement is owned by the menu editor when Stage Select opens. Optional `info.json` `classicUniverse` joins a Classic stage pool — see [Classic Mode XP](classic-mode-xp.md) **Shared named universes**.

## Contents

1. [How it works](#how-it-works)
2. [Stage Select placement](#stage-select-placement)
3. [Files](#files)
4. [Check](#check)
5. [References](#references)

## How it works

The stage browse dialog selects one or more SWF files. `BtnRunImportStage_Click` calls `ImportIntoShellAsync` once per path, in order. `SwfPackage.IsStage` is true when the file contains `backgrounds`. `ReadStageImportIdentity` reads the `stage_` clip. A file with no stage clip uses the first plain `id` that does not start with `bgm_`. The preferred linkage comes from the display name; `NextFreeLinkage` compares that to stage ids already on disk. When the file's linkage differs, `CloneAsync` renames before the folder is written.

Clone stage has the checkbox **Keep using clone's assets**. Import stage asks once, in one list, when a chosen file is a clone of a playable stage. A checked row copies that stage's `stagepreview.png`. An unchecked row uses a preview beside the imported file, or a generated label when the file has none.

| Function | What it does | What you see |
| --- | --- | --- |
| `SwfPackage.IsStage` | True when the file contains `backgrounds`. `statsName` or `jumpSpeed` in that file does not make it a character. | Boxing Ring imports as a stage. |
| `ReadStageImportIdentity` | The stage id is the first `stage_` clip other than `stage_effects`. A file with no stage clip uses the first plain `id` that does not start with `bgm_`, then a `_bg` name. Display name is `displayName` when that string sits between the record's `id` and `backgrounds`. Otherwise the display name is the id. | `stage_boxingring` returns linkage `boxingring`. A HUD `displayName` of `toUpperCase` stays out. |
| `PreferredLinkage` / `ImportFolderName` | Same as [Character import](character-import.md): game id from the display name; folder equals the display name when that id is free. | Display `Fountain of Dreams` → folder `Fountain of Dreams`, id `Fountain_of_Dreams`. |
| `StageFolderNormalize.Apply` | On Manage Mods load: when `info.json` has `name`, rename the folder **and** the SWF to that display name. `info.json` `id` stays the game linkage. | `[stagefolder] normalize id=` folder=`Fountain of Dreams` swf=`Fountain of Dreams.swf` |
| `NextFreeLinkage` | Returns the id when it is free. When it is taken, returns that id plus the next free number, starting at 2. | `battlefield` taken and `battlefield2` free returns `battlefield2`. |
| `PreviewBesideSwf` | Returns `stagepreview.png` in the same folder as the SWF when that file exists. | A stock stage with no png returns nothing. |
| `BtnRunImportStage_Click` | Opens one list of the clones in the batch. Each checked row is passed to `ImportIntoShellAsync` with the source preview. Cancel imports nothing. | Two Battlefield files can be checked separately. |
| `ImportIntoShellAsync` | Preferred linkage from the display name; rename when the file id differs (`IsStageClone`). Folder and SWF use the display name. `info.json` `id` is the game id. One-click passes `skipFla: true`. | Last Destination → folder `Last Destination`, swf `Last Destination.swf`. |
| `CloneAsync` (stage) | Identifier rewrite only. Does **not** run `UntypeFlaInstanceSlots` (that pass is for character `*_fla` stance hosts and hung large stage downloads). | Progress skips `Untyping *_fla instance slots…`. |
| `CloneIntoShellAsync` | Folder and SWF use the display name. The checkbox copies the source stage's png. | `[progress] Keeping battlefield's preview.` |

## Stage Select placement

Live Stage Select uses `stage_editor_grid`, not mappings `stage_select_screen` rows, when that save exists. When Stage Select opens, `StageEditorMod` calls `StageGridStore.applySaved`, which runs `placeMissingExpansionStages` for every expansion id from `ResourceManager.getStageExpansions` that is not already on the grid and not in `stage_editor_seen_expansions`.

| Function | What it does | Log line |
| --- | --- | --- |
| `placeMissingExpansionStages` | Places each expansion that is not already on the grid (page 2+), then persists `stage_editor_seen_expansions` | `auto-placed expansion <id>` / `auto-place full id=` |
| `syncMissingExpansions` | Same place pass without reloading the save; Stage Select show in edit mode calls this after expansions have registered | `auto-placed expansion <id>` |
| `GridRows.placeOnFirstOpenPage` | Puts the id on the first page with room from `startPage` (expansions use `1` = page 2). Full pages open a new page up to `MAX_PAGES` | — |
| `ExpansionStageResources.uniqueExpansionId` | Skips stock ids and ids already claimed by another expansion folder; bumps `emeraldcave2` → `emeraldcave3` | `[ResourceManager] Stage folder id bump from=… to=…` |
| `StageAddPopup.rebuildAddPopup` | Lists unused stages; does not call `getLibraryMC` for every candidate (that would sync-decode expansion `stagepreview.png`) | `add popup unused=… shown=… ms=…` |

Expansions skip page 1 so they do not fill holes among stock stages. Boot may run before expansion discovery; Stage Select show runs the place pass again. The check is `[stage_editor] auto-placed expansion <id>`. Add popup check: `[stage_editor] add popup unused=… ms=…`.

## Files

| What | Path |
| --- | --- |
| `ImportIntoShellAsync`, `ReadStageImportIdentity`, `PreviewBesideSwf` | `src/Services/ShellStageCloneService.cs` |
| `IsStage`, `IsCharacter` | `src/Services/SwfPackage.cs` |
| Import button | `src/Views/MakeModsWindow.xaml.cs` `BtnBrowseStageFile_Click` and `BtnRunImportStage_Click` |
| Clone checkbox | `src/Views/MakeModsWindow.xaml` `ChkStageKeepOldAssets` |
| Import list | `src/Views/KeepCloneAssetsWindow.xaml` |
| Stage Select auto-place | `SSF2 Shell Base/shell/src/mods/menu_editor/src/StageGridStore.as`, `GridRows.as` |

## Check

```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter "ReadStageImportIdentity|PreviewBesideSwf|SwfPackage_TellsACharacterFromAStage"
```

`ReadStageImportIdentity` says `boxingring` for a file whose first `id` is `bG` and whose clip is `stage_boxingring`. A HUD `displayName` of `toUpperCase` stays out. It still says `LastDestination` when the file has no stage clip and its `id` is `LastDestination`. `PreviewBesideSwf` returns `stagepreview.png` beside the SWF and returns nothing when that png is absent. `SwfPackage.IsStage` is true for `statsName` plus `backgrounds`, and for `jumpSpeed` plus `backgrounds`.

Boot shows `[stage_editor] boot` then `applySaved …`. Opening Stage Select shows `Stage Select shown …`. A new expansion adds `auto-placed expansion <id>`.

## Fixed

### Stage editor lines never reached game.log

Symptom: `[css_editor] boot` appeared but no `[stage_editor]` lines. Function: `StageEditorMod.log`. Cause: it called `EngineRefs.GameLog.write`, which does not append to `game.log`. Fix: same path as CSS — `m_host.appendGameLog` then `EngineRefs.gameLog`. Log after fix: `[stage_editor] boot`.

### Pack stage never on Stage Select / skipped at discover

Symptom: after a multi-stage pack, some folders never appear on SSS; log `Skipped stage folder (id already claimed)` (e.g. Luigi's Mansion with `info.json` id `emeraldcave2` while soft-install already owns that id). Function: `uniqueExpansionId` / `placeMissingExpansionStages`. Cause: a second expansion folder kept the colliding id and was dropped; `seen` also blocked re-place when the id was not on the grid. Fix: bump to the next free id (`id bump from=… to=…`); auto-place any expansion missing from the grid.

### Stage Select Add button freezes the UI

Symptom: clicking Add on Stage Select stalls the whole menu for a long time. Function: `isAllowedStageId` / `makeAddHold`. Cause: building the unused list called `getLibraryMC(id_stage_select)` for every mapped stage, and expansion ids sync-read `stagepreview.png` through `makeStageSelectClip`. Fix: trust mappings/registry/file for allow; Add tiles only call `getLibraryMC` for stock registry stages (expansions use a text label). Log: `add popup unused=… ms=…`.

## References

1. [Character import](character-import.md) — the same next-free id and the one list for a batch of clones.
2. [Where things are](where-things-are.md) — the shell folder the import writes into.
3. [Uncaught errors](uncaught-errors.md) — sealed stage backgrounds and `Utils.advanceFrame`.
