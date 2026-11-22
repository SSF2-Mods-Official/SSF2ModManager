---
title: Classic clear preview
summary: JUMP on CSS edits Classic map PA plus All-Star / congrats / select. Classic map also edits partner and stage pools (vanilla universe or custom pack pool).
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
| Related | [Expansion character folder](expansion-character-folder.md), [Classic Mode XP](classic-mode-xp.md), [CSS select from head PA](css-select-from-head.md) |

Essential pack. JUMP opens a live editor for the selected character. Classic map soft-starts real Classic Mode and freezes on match 1 for PA placement. A **pool panel** edits this pack’s partner list and stage pool — pick a vanilla universe, or **+ New (custom)** for an editable pack-id pool. Live Classic still rolls stages from pools — see [Classic Mode XP](classic-mode-xp.md) **Pools vs JUMP slots**.

## Contents

1. [How to use it](#how-to-use-it)
2. [How it works](#how-it-works)
3. [Rebuild](#rebuild)
4. [Check](#check)
5. [Fixed](#fixed)
6. [References](#references)

## How to use it

1. Full quit so the essential SWF loads.
2. Character Select → pick a character → **JUMP**.
3. Cycle modes with JUMP / Tab: **Classic map → All-Star → Congratulations → Select chip**. Keys **1–4**.
4. Classic map: soft Classic start frozen on match 1. Drag P1 PA (arrows / wheel / `+/-`). **Save** / **Reset** (S / R) write `portraits.classicMap`.
5. Pool panel: **Universe** picks a shared vanilla stage pool, or **+ New (custom)** for a pack-owned pool. **Partners** row (~2) — click to remove, **+** to add. **Stages** are read-only on a vanilla universe; on custom, click to remove and **+** to add. Saves `info.json` `classicMode` (`series` = vanilla key, or pack id when custom).
6. Sidebar map stocks and stage-1 foe PA show the **picked character** (JUMP cosmetics; not live Classic rolls).
7. Other modes: All-Star / Congrats / Select chip as before. **P** cycles Mario ref on portrait modes.
8. Esc closes dropdowns first, then the editor.

## How it works

| Function | What it does | Log |
| --- | --- | --- |
| `ClassicClearPreviewMod` | Boots; JUMP opens preview. | `[classic_clear_preview] boot` |
| `softStartClassicMap` | `loadRouteFromInfo` + `applyLiveClassicMode` then `ClassicMode(..., stub=true)`. Settled-frame hold — do not assign onto typed `modeInstance` (#1034). | `map via=soft` |
| `armLiveMapPa` | Arm drag on live `{id}_classic`. Save writes absolute transform. | `map pa via=live` |
| `addPoolPanel` / `refreshPoolRows` | Universe button + partner stock row + stage chip row. | `map pool ui=1` |
| `applyPoolPick` | Universe copy / **custom** / partner-add / stage-add; custom sets `series` = pack id. | `map pick universe=` / `universe=custom` / `partner-add=` / `stage-add=` |
| `persistPools` | `writeClassicModeLocal` + `applyLiveClassicMode` (writes `stagesList[packId]` when custom). | `pool save via=` |
| `paintMapAsPickedCharacter` | After settle, every sidebar stock + stage-1 foe PA = JUMP’d character. | `map stocks pick id= n=` |
| `buildAllstarStage` | Restarea stage + PA; view `allstar`. | `mode=1` |
| `buildCongratulations` | Trophy slot; view `results`. | `mode=2` |
| `buildSelectChip` | 74×62 select mask; view `select`. | `mode=3` |
| `saveCurrent` | Writes `portraits`. | `save view=` |

## Rebuild

```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" classic_clear_preview
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" expansions
```

## Check

JUMP → Classic map: `map via=soft`, `map stocks pick id=<char>`, `map pool ui=1`. Universe dropdown top row **+ New (custom)** → stages get **+**; `pool save via=universe-custom` and `pool live … series=custom`.

## Fixed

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

Pool UI replaces slot pairing. Live semantics: [Classic Mode XP](classic-mode-xp.md).

### No option to make a new universe

| Field | Value |
| --- | --- |
| Symptom | Universe dropdown only listed vanilla keys; stages always read-only |
| Function | `showPoolDropdown` / `applyPoolPick` / `applyLiveClassicMode` |
| Log | `map pick universe=custom` / `pool save via=universe-custom` |

## References

1. [Classic Mode XP](classic-mode-xp.md) — pools vs JUMP; merge into `ClassicModeData`.
2. [Expansion character folder](expansion-character-folder.md) — `info.json` / portraits.
3. [CSS select from head PA](css-select-from-head.md) — select chip mode.
