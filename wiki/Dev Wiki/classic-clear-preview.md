---
title: Classic clear preview
summary: JUMP on CSS edits Classic map PA plus All-Star / congrats / select. Classic map edits partner pools and shared named universes (or vanilla stage pools).
order: 45
group: Characters
---

# Classic clear preview

## Info

| Classic clear preview |
| --- |
| Pack | `data/ssf2mm/classic_clear_preview` |
| Source | `SSF2 Shell Base/shell/src/mods/classic_clear_preview` |
| Entry | `ClassicClearPreviewMod` |
| Open / cycle | **JUMP2** only (`anyJump2Down`); JUMP1 stays free for costume alts |
| Related | [Expansion character folder](expansion-character-folder.md), [Classic Mode XP](classic-mode-xp.md), [CSS select from head PA](css-select-from-head.md), [CSS sprite preview](css-sprite-preview.md) |

Essential pack. **JUMP2** opens a live editor for the selected character (JUMP1 is left for alts). Classic map soft-starts real Classic Mode and freezes on match 1 for PA placement. A **pool panel** edits partners and the stage pool — pick a vanilla universe, or **+ New…** to name a shared custom universe (see [Classic Mode XP](classic-mode-xp.md) **Shared named universes**). [CSS sprite preview](css-sprite-preview.md) is disabled by default so it does not share this input.

## Contents

1. [How to use it](#how-to-use-it)
2. [How it works](#how-it-works)
3. [Rebuild](#rebuild)
4. [Check](#check)
5. [Fixed](#fixed)
6. [References](#references)

## How to use it

1. Full quit so the essential SWF loads.
2. Character Select → pick a character → **JUMP2** (not JUMP1).
3. Cycle modes with JUMP2 / Tab: **Classic map → All-Star → Congratulations → Select chip**. Keys **1–4**.
4. Classic map: soft Classic start frozen on match 1. Drag P1 PA (arrows / wheel / `+/-`). **Save** / **Reset** (S / R) write `portraits.classicMap`. **Reset** restores `{ x: 0, y: -138, scale: 1 }`.
5. Pool panel: **Universe** lists vanilla + named custom universes (**`*`** marks custom). **+ New…** names one and writes `expansions/classic_universes.json`. **Remove** (customs only) deletes that registry entry and retargets packs using it to `misc`. **Partners** / **Stages** — **+** opens a picker with display names and stock/stage previews; **Back** closes it. Stages editable on custom only. Saves character `classicMode.series`. Pack `info.json` `classicMode` (partners / series / stages) is what live Classic uses after merge.
6. Sidebar map stocks and stage-1 foe PA show the **picked character** (JUMP cosmetics; not live Classic rolls).
7. Other modes: All-Star / Congrats / Select chip as before. **P** cycles Mario ref on portrait modes.
8. Esc closes dropdowns / name prompt first, then the editor.

## How it works

| Function | What it does | Log |
| --- | --- | --- |
| `ClassicClearPreviewMod` | Boots; JUMP2 opens / cycles preview. | `[classic_clear_preview] boot` |
| `anyJump2Down` | True when any controller holds `_JUMP2` only (not `_JUMP`). | — |
| `softStartClassicMap` | `loadRouteFromInfo` + `applyLiveClassicMode` then `ClassicMode(..., stub=true)`. HUD / Save / pool wait until settle. | `map via=soft` / `map editor ready=1` |
| `armLiveMapPa` | Arm drag on live `{id}_classic`. | `map pa via=live` |
| `paintMapAsPickedCharacter` | Fills sidebar `stage1`…`stage15` (`MAP_SLOT_COUNT=15`, Classic match count). | `map stocks pick id= n=` |
| `addPoolPanel` / `refreshPoolRows` | Universe button + partner + stage rows (after soft settle). | `map pool ui=1` |
| `applyPoolPick` / `createNamedUniverse` | Pick vanilla or named slug; **+ New…** name → slug → registry. | `map pick universe=` / `named=1` / `universes write ok=` |
| `removeNamedUniverse` | Deletes custom slug from registry + live `stagesList`; packs on that series → `misc`. | `universes remove ok=1 slug=` |
| `persistPools` | Writes character `classicMode` + `classic_universes.json` for custom. | `pool save via=` |
| `logLivePoolCheck` | After soft settle: `ClassicMode.getNextStage` / `getRandomTeammate` for the JUMP’d id. | `pool live id= series= stage= partner=` |
| `showPoolDropdown` | Back; `*` only for named/pack customs (`STOCK_UNIVERSE` = `ClassicModeData.stagesList` keys, includes `smash`/`goldensun`/`onepiece`/`rayman`); char/stage labels from mappings; stock icons `applyBaseCostume(..., false)`; stage text `x=62`. | `map dropdown kind=` |
| `pruneStockFromUniversesFile` | Strips stock keys wrongly written into `classic_universes.json`. | `universes prune stock=1` |
| `buildAllstarStage` / `buildCongratulations` / `buildSelectChip` | Other JUMP modes. | `mode=1` / `2` / `3` |
| `saveCurrent` | Writes `portraits`. | `save view=` |
| `resetCurrent` | Classic map → `x=0` `y=-138` `scale=1`; results → `x=0` `y=-83` `scale=1.75`; other views → `0,0,1`. | `reset view=` |

## Rebuild

```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" classic_clear_preview
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" expansions
```

## Check

JUMP2 → Classic map: `map via=soft`, `map stocks pick id=<char>`, `map pool ui=1`. Universe **+ New…** → type a name → `map pick universe=<slug> named=1`; stage row shows **+**. JUMP1 must not open the editor.

## Fixed

### JUMP1 opened the clear editor (blocked alts)

Symptom: pressing JUMP1 on CSS opened Classic clear preview instead of cycling alts.

Function: `anyJump2Down` (was `anyJumpDown` checking `_JUMP` or `_JUMP2`).

Log line: `[classic_clear_preview] boot` then open only on JUMP2.



### Expansion foe blank on slots after stage 1

| Field | Value |
| --- | --- |
| Symptom | Click sidebar stock past match 1 with an expansion foe — PA empty |
| Function | `installFoePa` / `ExpansionFolderUi.preloadPack` |
| Log | `map foe miss=` then `map foe retry=` |

### JUMP showed a fake stage route

| Field | Value |
| --- | --- |
| Symptom | Per-slot Change Char/Stage implied match N uses stages[N]; live Classic ignores that |
| Function | `addPoolPanel` / `persistPools` |
| Log | `map pool ui=1` / `pool save via=` |

### No option to make a new universe

| Field | Value |
| --- | --- |
| Symptom | Universe dropdown only listed vanilla keys; stages always read-only |
| Function | `showPoolDropdown` / `createNamedUniverse` |
| Log | `map pick universe=<slug> named=1` |

### Named universe stages not editable / registry missing

| Field | Value |
| --- | --- |
| Symptom | After + New…, stage + missing; `classic_universes.json` never written |
| Function | `classicUniversesFile` / `writableFile` / `isCustomUniverse` |
| Log | `universes write ok=` / `map pool ui=1` with stage + |

### Dropdown wheel scaled PA; Save/Reset dead; Classic left running

| Field | Value |
| --- | --- |
| Symptom | Scrolling the pool dropdown changed PA scale; Save/Reset clicks no-op; Esc left Classic map live |
| Function | `onWheel` / `addActionButtons` / `tearDownSoftClassic` |
| Log | `save view=` / `map soft teardown` |

### Reset put Classic map PA at y=0

| Field | Value |
| --- | --- |
| Symptom | Reset ignored the default classicMap y=-138 |
| Function | `resetCurrent` |
| Log | `reset view=classicMap y=-138` |

### Custom universe stages sometimes read-only

| Field | Value |
| --- | --- |
| Symptom | Named/custom universe lost stage + after re-open or pick |
| Function | `isStockUniverse` / `isCustomUniverse` / `rememberNamedSlug` |
| Log | `map pool ui=1 … edit=1` / `map pick universe= … edit=1` |

### Custom universe did not stick / no asterisk / plain id dropdowns

| Field | Value |
| --- | --- |
| Symptom | `classic_universes.json` missing; re-pick treated custom as stock; dropdowns showed raw ids |
| Function | `writeUniversesFileLocal` / `isStockClassicUniverse` / `showPoolDropdown` |
| Log | `universes write ok=1 path=` |

### All universes showed asterisk / stock icons not base / stage text overlap

| Field | Value |
| --- | --- |
| Symptom | Every universe had `*`; partner stocks not base costume; stage preview text over thumbnail; partner labels used raw ids |
| Function | `isStockUniverseKey` / `pruneStockFromUniversesFile` / `applyBaseCostume` / `characterDisplayName` / `showPoolDropdown` |
| Log | `universes prune stock=1` |

### Some vanilla universes still showed asterisk

| Field | Value |
| --- | --- |
| Symptom | Stock keys like `smash` / `goldensun` / `onepiece` / `rayman` got `*` |
| Function | `STOCK_UNIVERSE` / `universeDisplayName` |
| Log | (label has no `*` for those keys) |

### Map route only filled 13 of 15 / editor chrome before map ready

| Field | Value |
| --- | --- |
| Symptom | Sidebar stopped at slot 13; Save/HUD appeared while Classic was still skipping in |
| Function | `MAP_SLOT_COUNT` / `showMapEditorChrome` / `onSoftClassicPoll` |
| Log | `map stocks pick id= n=15` / `map editor ready=1` |

### Remove custom universe

| Field | Value |
| --- | --- |
| Symptom | No way to delete a named universe from JUMP |
| Function | `removeNamedUniverse` / `deleteClassicUniverse` |
| Log | `universes remove ok=1 slug=` |

## References

1. [Classic Mode XP](classic-mode-xp.md) — shared registry; merge into `ClassicModeData`.
2. [Expansion character folder](expansion-character-folder.md) — `info.json` / portraits.
3. [CSS select from head PA](css-select-from-head.md) — select chip mode.
