---
title: Classic clear preview
summary: JUMP on CSS edits Classic map PA on the real match-1 screen, plus All-Star / congrats / select. Route edit is stock select + character/stage dropdowns into info.json classicMode.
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

Essential pack. JUMP opens a live editor for the selected character. Classic map soft-starts real Classic Mode (`ClassicMode` + `classic_mode` SWF) and freezes on match-1 map so PA placement matches live Classic. Click a sidebar stock to select that match; **Change Character** / **Change Stage** open dropdowns that update foe PA, stage preview, and `info.json` `classicMode`. Portrait transforms land under `portraits`.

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
3. Cycle modes with JUMP / Tab: **Classic map → All-Star → Congratulations → Select chip**. Keys **1–4**. Space does **not** cycle modes.
4. Classic map: soft Classic start frozen on match 1 + route sidebar. Drag P1 PA (arrows / wheel / `+/-`). **Save** / **Reset** (S / R) write `portraits.classicMap`. Esc quits the soft mode back to CSS.
5. Click a sidebar **stock** to select that match — foe PA and stage preview update. **Change Character** / **Change Stage** open dropdowns; pick an id to write `classicMode` (series = pack id) and refresh the stock. Esc closes a dropdown first.
6. Stage preview is fixed at the corner (`x=-9 y=252 w=227 h=110`); chip cover-fits inside.
7. Other modes: All-Star / Congrats / Select chip placement as before. **P** cycles Mario ref on portrait modes.
8. Esc closes.

## How it works

| Function | What it does | Log |
| --- | --- | --- |
| `ClassicClearPreviewMod` | Boots; JUMP opens preview. | `[classic_clear_preview] boot` |
| `softStartClassicMap` | `loadRouteFromInfo` + `applyLiveClassicMode` then `ClassicMode(..., stub=true)`. After paint: settled-frame hold — do **not** assign onto typed `modeInstance` (#1034). | `map via=soft` / `map soft stub skip typed=1` |
| `armLiveMapPa` | Arm drag on the live `{id}_classic` already painted by `updateCharPA`. Does **not** rewrite `x/y/scale`. Save writes absolute transform for [ExpansionPortraitLayout](expansion-character-folder.md). | `map pa via=live` |
| `armExistingMapStocks` | Click handlers on live sidebar stage icons. | `map sidebar arm=` |
| `selectMapSlot` | Stock click selects match N; resolves char from route or live stock linkage; paints foe + stage. Pads stages to teammate length. | `map slot=N char= stage=` |
| `paintSlotPreview` | `installFoePa` (base) on foe PA; foe tag; stage preview panel. | `map stage preview id= via=` / `map foe base=` |
| `installFoePa` | `{id}_classic` via `getLibraryMC` (folder `charselect`). On miss, `ExpansionFolderUi.preloadPack` then retry so expansion PA shows on later slots. | `map foe base=` / `map foe miss=` / `map foe retry=` |
| `showStagePreview` | Fixed panel `x=-9 y=252 w=227 h=110`; icon cover-fits (opaque trim + mask). Icon `mouseEnabled=false` so it cannot steal HUD clicks. | `map stage preview` |
| `addRouteButtons` | Soft settle: overlay on top; **Change Char** / **Change Stage** (strong click listeners). | `map route ui=1` |
| `showRouteDropdown` | Scrollable list; row id in `name`. | `map dropdown kind=` |
| `applyRoutePick` | Write teammate/stage for selected slot; `series` = pack id; refresh stock + preview. | `map pick char=` / `map pick stage=` / `route save via=map` |
| `refreshMapStockSlot` | Replace edited stock with base-costume `{id}_stock` + re-arm. | `map stock refresh slot=N char=` |
| `recolorAllMapStocksToBase` | After settle, re-place every sidebar stock with base costume. | `map stocks base n=` |
| `buildAllstarStage` | Restarea stage + PA; view `allstar`. | `mode=1` |
| `buildCongratulations` | Trophy slot; view `results`. | `mode=2` |
| `buildSelectChip` | 74×62 select mask; view `select`. | `mode=3` |
| `saveCurrent` | Writes `portraits` (or classicMode via map pick). | `save view=` |
| `toggleMarioRef` | **P** — front → behind → off. | `mario ref=0\|1\|2` |

`resolveLibraryMC` wraps `{id}_classic` / trophy and applies `portraits.classicMap` on the inner `PA` child so `updateCharPA` can park the root at `placeholder` without wiping the offset. Log `inner=1` on soft settle means that wrap is present.

## Rebuild

```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" classic_clear_preview
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" expansions
```

## Check

JUMP → Classic map looks like live match 1. Log `map via=soft`, `map route ui=1`, and `map pa via=live`. **Change Char** / **Change Stage** visible at top. Stock click → `map slot=N` with base foe PA. Dropdown → `map pick` + `route save via=map`. Reopen JUMP → same slot 0.

## Fixed

### Expansion foe blank on slots after stage 1

| Field | Value |
| --- | --- |
| Symptom | Click sidebar stock past match 1 with an expansion foe — PA empty or placeholder; vanilla foes OK |
| Function | `installFoePa` / `ExpansionFolderUi.preloadPack` |
| Log | `map foe miss=` then `map foe retry=` / `folder UI HIT <id>_classic` |

`charselect.png` decode is async. First `getLibraryMC` for a cold pack returned null and fell through to `placeholder_classic`. Preload then retry when the pick is still that char.

### Auto classicMode looks “random” each pack

| Field | Value |
| --- | --- |
| Symptom | Different packs show different teammate/stage lists; wondered if JUMP re-rolls |
| Function | `buildNameClassicRoute` |
| Log | `[xp_classic] … via=name-write` |

Hash of pack `name` / id — **stable** for that pack after write. Not re-rolled on each JUMP. Stage CSV length matches teammates (`MAP_SLOT_COUNT` = 13) so late slots keep a stage id. Live Classic still treats that CSV as a **universe pool** (random pick by opponent series), not `stages[slot]` — see [Classic Mode XP](classic-mode-xp.md) **Pools vs JUMP slots**.

### Stage preview layout locked; cover-fit stole HUD clicks

| Field | Value |
| --- | --- |
| Symptom | Cover-fit stage chip left Change Char / Stage dead; size tools no longer needed |
| Function | `showStagePreview` / `addRouteButtons` |
| Log | `map route ui=1` / `map dropdown kind=` |

Baked panel `x=-9 y=252 w=227 h=110`. Cover-scaled `_stage_select` kept receiving hits outside the mask — set icon `mouseEnabled=false`. Drag / resize / Copy dims removed.

### Dropdown #1056 / stage preview on route / stock click no preview

| Field | Value |
| --- | --- |
| Symptom | Change Char throws `#1056` on `__pickId`; stage chip tiny over the map; other stocks do not update foe/stage |
| Function | `showRouteDropdown` / `showStagePreview` / `selectMapSlot` + `charIdFromStockSlot` |
| Log | `map dropdown kind=` / `map stage preview` / `map slot=N char=` |

`Sprite` is sealed — store the pick id in `row.name`. Stage preview sits bottom-left at a larger scale. Slot click reads char from the live stock when `classicMode` has no row yet.

### Change Char / Stage buttons hidden under Classic menu

| Field | Value |
| --- | --- |
| Symptom | Soft map settled but no Change Char / Change Stage / dropdown UI |
| Function | `addRouteButtons` (re-`addChild` overlay after settle) |
| Log | `map route ui=1` |

`ClassicMode` adds `menu_classic_mode` above the preview overlay, covering HUD buttons. Soft settle brings the overlay to the front; empty hit areas stay `mouseEnabled=false` so sidebar stocks still click.

### Route stocks / foe PA kept costume recolors

| Field | Value |
| --- | --- |
| Symptom | Sidebar stocks and foe PA showed alts; tag could disagree with PA |
| Function | `applyBaseCostume` from `placeStockOnIcon` / `installFoePa` |
| Log | `map foe base=` / `map stock refresh` |

Editor route uses base costume (`getCostume(id, null, -1)` + `setColorFilters` / `replacePalette`). Foe tag updates with the picked id.

### Route edit via CSS/SSS did not stick / preview did not update

| Field | Value |
| --- | --- |
| Symptom | Stock → CSS → SSS; foe PA stayed old; reopen JUMP showed a random route again |
| Function | `selectMapSlot` / `applyRoutePick` / `applyLiveClassicMode` before soft start |
| Log | `map slot=` / `map pick` / `route save via=map` |

CSS/SSS left the soft map and never painted foe/stage for the slot. Soft settle only armed stocks and did not reapply `classicMode`. Edits now stay on-map with dropdowns; `series` is the pack id; settle refreshes stocks from the saved route.

### Stock icon stayed old after char + stage pick

| Field | Value |
| --- | --- |
| Symptom | After stock → CSS → SSS, sidebar stock still showed the previous character |
| Function | `refreshMapStockSlot` (from `applyRoutePick`) |
| Log | `map stock refresh slot=N char=` |

`finishPickAndShowMap` only re-armed clicks (`armExistingMapStocks`) and never replaced the live stock art. Refresh only the edited slot so other costume-painted stocks stay.

### Black screen from timeline seek

| Field | Value |
| --- | --- |
| Symptom | JUMP Classic map black; `#1009` at `classic_normal_2/frame150` |
| Function | `softStartClassicMap` (was `buildClassicMap` seek 180) |
| Log | `map via=soft` |

Fake `getLibraryMc("menu_classic_mode")` + `gotoAndStop(180)` never runs SWF `showCountDown` / `updateCharPA`, so the timeline stays empty. Soft-start the real `ClassicMode` instead and freeze `nextMatch`.

### Preview PA / stocks / CSS pick broke soft map

| Field | Value |
| --- | --- |
| Symptom | Preview PA ≠ live Classic; all stocks Mario; stock click → black CSS |
| Function | `armLiveMapPa` / `armExistingMapStocks` / `selectMapSlot` |
| Log | `map pa via=live` / `map sidebar arm=` / `map slot=` |

`installCharPa` replaced live `{id}_classic` with a charselect bitmap. `fillClassicSidebar` wiped costume-recolored stocks. Stock pick hid the soft menu without `show()` on the CSS removed at soft start.

### Preview PA moved after soft settle

| Field | Value |
| --- | --- |
| Symptom | JUMP map PA position ≠ real Classic match-1 |
| Function | `armLiveMapPa` |
| Log | `map pa via=live` |

Re-applying `portraits.classicMap` after `updateCharPA` moved the clip off the live layout (old saves were offset/fitScale). Soft settle now leaves the live transform alone and only arms drag.

### classicMap save did not stick

| Field | Value |
| --- | --- |
| Symptom | Save `ok=1` but next JUMP / live Classic back at placeholder (`map pa via=live inner=0`) |
| Function | `RealExpansionsMod.resolveLibraryMC` → `wrapClassicPortraitMC` + `applyClassicLayout` |
| Log | `map pa via=live inner=1` |

Folder `{id}_classic` returned an unwrapped clip. `updateCharPA` sets that root to `placeholder`, so saved `x/y/scale` on the root never survive. Wrap puts the editable transform on inner `PA`; live and JUMP both apply `portraits.classicMap` there.

### Soft stub #1034 flood / stage pick #1009

| Field | Value |
| --- | --- |
| Symptom | Every soft-map frame: `map soft stub fail` Object→`ClassicMode`; stage click `#1009` at `StageButton/button_CLICK` |
| Function | `onSoftClassicPoll` / `holdSoftMapFrame` |
| Log | `map soft stub skip typed=1` |

`modeInstance` is a typed `ClassicMode` slot — assigning a stub Object always throws, and the catch never set `m_softStubbed`, so it retried every frame. Freeze with settled-frame hold only. Route edit no longer opens SSS.

## References

1. [Expansion character folder](expansion-character-folder.md) — three-file `assets/` + `portraits` schema.
2. [Classic Mode XP](classic-mode-xp.md) — `classicMode` merge and misc default.
3. [CSS select from head PA](css-select-from-head.md) — initial bounds stamp.
4. [Where things are](where-things-are.md) — `data/ssf2mm`.
