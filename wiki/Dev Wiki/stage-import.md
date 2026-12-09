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
| Import | Make Mods one **Import a stage** → [One-click install](one-click-install.md) soft-install + [Soft extract](soft-extract.md) + Keep |
| Place | `ShellStageCloneService.ImportIntoShellAsync` (via `InstallAsync`) |
| Identity | `ShellStageCloneService.ReadStageImportIdentity` |
| Taken id | `ShellCharacterCloneService.NextFreeLinkage` |
| Stage Select | `StageGridStore.placeMissingExpansionStages` |
| Preview | Soft extract writes `stagepreview.png` (listing shots stay out) |
| Related | [Character import](character-import.md), [Builder import](builder-import.md) |

Make Mods has one **Import a stage** control (files or a Beta / 0.9b / FMC / Sandbox folder). Import runs the same path as a GameBanana download: soft-install → soft extract → Keep. `ImportIntoShellAsync` prefers a linkage from the display name ([Character import](character-import.md) `PreferredLinkage` / `ImportFolderName`). The folder and SWF use the display name; `info.json` `id` is the game linkage. A taken id becomes the next free one. Download / one-click skips FLA. Stage Select placement is owned by the menu editor when Stage Select opens. Optional `info.json` `classicUniverse` joins a Classic stage pool — see [Classic Mode XP](classic-mode-xp.md) **Shared named universes**.

## Contents

1. [How it works](#how-it-works)
2. [Stage Select placement](#stage-select-placement)
3. [Files](#files)
4. [Check](#check)
5. [Fixed](#fixed)
6. [References](#references)

## How it works

Browse picks files and/or a game folder (`BuilderImportService.Detect`). A folder lists that build’s stages for a checkbox pick. Loose files go to the pending list. **Import** builds a [One-click install](one-click-install.md) receipt and calls `LauncherWindow.SoftInstallAndKeepAsync` (InstallAsync → soft extract → Keep). Unchecked Keep rows are removed. `SwfPackage.IsStage` is true when the file contains `backgrounds`. `ReadStageImportIdentity` reads the `stage_` clip.

| Function | What it does | What you see |
| --- | --- | --- |
| `SwfPackage.IsStage` | True when the file contains `backgrounds`. `statsName` or `jumpSpeed` in that file does not make it a character. | Boxing Ring imports as a stage. |
| `ReadStageImportIdentity` | The stage id is the first `stage_` clip other than `stage_effects`. A file with no stage clip uses the first plain `id` that does not start with `bgm_`, then a `_bg` name. Display name is `displayName` when that string sits between the record's `id` and `backgrounds`. Otherwise the display name is the id. | `stage_boxingring` returns linkage `boxingring`. A HUD `displayName` of `toUpperCase` stays out. |
| `PreferredLinkage` / `ImportFolderName` | Same as [Character import](character-import.md): game id from the display name; folder equals the display name when that id is free. | Display `Fountain of Dreams` → folder `Fountain of Dreams`, id `Fountain_of_Dreams`. |
| `StageFolderNormalize.Apply` | On Manage Mods load: when `info.json` has `name`, rename the folder **and** the SWF to that display name. `info.json` `id` stays the game linkage. | `[stagefolder] normalize id=` folder=`Fountain of Dreams` swf=`Fountain of Dreams.swf` |
| `NextFreeLinkage` | Returns the id when it is free. When it is taken, returns that id plus the next free number, starting at 2. | `battlefield` taken and `battlefield2` free returns `battlefield2`. |
| `PreviewBesideSwf` | Returns `stagepreview.png` in the same folder as the SWF when that file exists. | A stock stage with no png returns nothing. |
| `BtnRunImportStage_Click` | Soft-install pending stages, soft extract, Keep. | Same Keep dialog as Download Mods. |
| `ImportIntoShellAsync` | Preferred linkage from the display name; rename when the file id differs (`IsStageClone`). Folder and SWF use the display name. `info.json` `id` is the game id. One-click passes `skipFla: true`. | Last Destination → folder `Last Destination`, swf `Last Destination.swf`. |
| `CloneAsync` (stage) | Identifier rewrite only. Does **not** run `UntypeFlaInstanceSlots` (that pass is for character `*_fla` stance hosts and hung large stage downloads). | Progress skips `Untyping *_fla instance slots…`. |
| `CloneIntoShellAsync` | Folder and SWF use the display name. The checkbox copies the source stage's png. | `[progress] Keeping battlefield's preview.` |

## Stage Select placement

Live Stage Select uses `stage_editor_grid`, not mappings `stage_select_screen` rows, when that save exists. When Stage Select opens, `StageEditorMod` calls `StageGridStore.applySaved`, which runs `placeMissingExpansionStages` for every expansion id from `ResourceManager.getStageExpansions` that is not already on the grid. `stage_editor_seen_expansions` does not block a stage that was removed from the grid.

| Function | What it does | Log line |
| --- | --- | --- |
| `placeMissingExpansionStages` | Leaves page 1 as saved, packs page 2+ to capacity, hides extra and special stock stages while those toggles are off, and places every expansion id that is not already on the grid | `pages=` `counts=` `hidden extra=` `special=` / `auto-placed expansion <id>` |
| `syncMissingExpansions` | Same pack-and-place pass without reloading the save. Stage Select show in edit mode, and the Extras and Special toggles, call this | `pages=` `hidden extra=` `special=` |
| `StageSelectRules.layout` | Leaves page 1 rows in place. From page 2, fills each page to `MAX_COLS` × `MAX_ROWS` before the next page, then appends missing expansion ids | — |
| `StageSelectRules.inAddPool` | A stage on any page is out of Add. Page 1 and page 2 share one pool | — |
| `StageSelectRules.showInAddList` | The Extras toggle hides extra and special stock stages together. Installed packs and vanilla-page stages stay | — |
| `ExpansionStageResources.uniqueExpansionId` | `data/stage/<id>.swf` keeps that id. The pack takes the next free id (`finaldestination` → `finaldestination2`) and `info.json` is rewritten. Another expansion folder also bumps | `[ResourceManager] Stage folder id bump from=… to=…` |
| `ExpansionStageResources.applyStageDisplayName` | After the disk merge, a stock row whose name is still the linkage gets `info.json` `name` when that name is the same stage. A pack already parked at `finaldestination2` still matches `Final Destination` to `finaldestination`. The preview reads `mappings.stage[id].name` | `[ResourceManager] stage name id=finaldestination name=Final Destination` |
| `StageAddPopup.rebuildAddPopup` | Lists unused stages. A tile uses `stagepreview.png` when the library symbol is missing | `add popup unused=… shown=… ms=…` |
| `StageGridStore.isExtraAddStage` | A stock stage that is not on the vanilla pages and is not special. Hidden until Extras is on. Installed packs stay | — |
| `StageGridStore.isSpecialAddStage` | Target test, home-run, crystal smash, race to the finish, and the sandbag stages. Hidden until Special is on | — |
| `StagePages.cycleLivePage` | The XP button advances the page and `showLivePage` writes that page into the engine grid | `SXP page -> P` |
| `SandboxFmcPackService.FindStageFolderByLinkage` | A reinstall writes into the folder whose `info.json` id is already that linkage | `[pack_install] stage id=` |

New stages still start on page 2. Page 2 fills to capacity before page 3. Boot may run before expansion discovery; Stage Select show runs the place pass again. The check is `[stage_editor] pages=` `counts=` `hidden extra=` `special=`. Add popup check: `[stage_editor] add popup unused=… ms=…`.

## Files

| What | Path |
| --- | --- |
| `ImportIntoShellAsync`, `ReadStageImportIdentity`, `PreviewBesideSwf` | `src/Services/ShellStageCloneService.cs` |
| `IsStage`, `IsCharacter` | `src/Services/SwfPackage.cs` |
| Import button | `src/Views/MakeModsWindow.xaml` `PanelImportStage` (files + folder) |
| Soft path | `LauncherWindow.SoftInstallAndKeepAsync` |
| Stage Select auto-place | `SSF2 Shell Base/ssf2mm-src/mods/menu_editor/src/StageSelectRules.as`, `StageGridStore.as` |

## Fixed

### Pack stage replaced vanilla

Symptom: an imported Final Destination (and Battlefield) replaced the stock stage. Function: `ExpansionStageResources.isUsableExpansionId`. `data/stage/<id>.swf` is stock even when the mappings `file` already points at the pack. `uniqueExpansionId` bumps (`finaldestination2`, and `battlefield3` when `battlefield2` is also stock). `releaseStockStage` points the live resource at `data/stage/<id>.swf`. `syncStageFolders` does not copy the pack path back onto that row. `ParkStockStageId` and `RestoreStockStageFile` write the parked id and the vanilla `file` at install. Log: `Stage folder id bump from=finaldestination` and `stock restore id=finaldestination`.

The stage preview label is `mappings.stage[id].name` (`StageButton` rollover). A parked collision used to leave that set to the linkage (`finaldestination`). `applyStageDisplayName` runs after the disk merge and writes `info.json` `name` when the saved name is the linkage and that name is the same stage (`Final Destination`). A pack already parked at `finaldestination2` still matches. Log: `stage name id=finaldestination name=Final Destination`.

### Stage tile was a name card

Symptom: Gamer and POLUS showed the name instead of the stage. Function: `StageCatalog.attachStagePreview` draws `stagepreview.png` when `{id}_stage_select` is not in the library. FMC misc `{id}_stage_select` is written over an older game capture by `FmcMiscArt`.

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
