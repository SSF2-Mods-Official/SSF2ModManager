---
title: Classic Mode XP
summary: Expansion classicMode merges into ClassicModeData pools. JUMP shows parallel slot lists; live Classic picks stages at random from the opponent universe pool.
order: 46
group: Characters
---

# Classic Mode XP

## Info

| Classic Mode XP |
| --- |
| Crash | `ClassicMode.getNextStage` → `stagesList[seriesList[id]].split` |
| Mode SWF | `Build/data/modes/classic_mode.ssf` (`ClassicModeData` / `setMatchListData` live here, not engine2) |
| Data | Pack `info.json` → `classicMode` only (no `classic.json`) |
| Merge | `ExpansionCharacterPacks.applyClassicJsonPacks` |
| Editor | [Classic clear preview](classic-clear-preview.md) JUMP map stock + char/stage dropdowns |
| Related | [Expansion character folder](expansion-character-folder.md) |

Live Classic treats `ClassicModeData` CSVs as **pools**. JUMP treats pack `classicMode.teammates` / `stages` as **parallel slot lists**. Same tables, two meanings — that is why the stage next to a map stock often is not the stage Classic will roll for that foe.

## Contents

1. [How it works](#how-it-works)
2. [Pools vs JUMP slots](#pools-vs-jump-slots)
3. [info.json schema](#infojson-schema)
4. [Check](#check)
5. [Fixed](#fixed)
6. [References](#references)

## How it works

| Function | What it does | Log |
| --- | --- | --- |
| `applyClassicJsonPacks` | Runs when `classic_mode` is ready. Merges every pack `info.json` `classicMode` into `ClassicModeData`. | `[xp_classic] id= series= teammates= stages= via=` / `skip via=not-loaded` |
| `mergeClassicInfoFolder` | Reads `classicMode`; writes `seriesList[id]`, `teammateList[id]`, `stagesList[series]`. Empty lists use name-based fill. | `via=info` |
| `fillMissingClassicDefaults` | Any expansion folder still missing a series row → pack-id series + name-based lists. Writes `info.json` when missing so JUMP has a route. | `via=name` / `via=name-write` |
| `buildNameClassicRoute` | Match display name to a vanilla id when possible; else **hash the name** into a stable subset (same pack → same list every boot). Always **13** teammates and **13** stages (`CLASSIC_MAP_ROUTE_LEN` = JUMP `MAP_SLOT_COUNT`). | used by `via=name` |
| `fillEmptyClassicStagesOnDisk` | Rewrites short/empty `classicMode` on disk to 13/13. | `[xp_classic] … via=info-pad` |
| `ensureClassicMapPaDefaults` | Packs without `portraits.classicMap` get `y:-138` `scale:1` (x:0) on disk and at read time. | `via=map-pa-default` |
| JUMP Classic map stock pick | Click sidebar stock → Change Character / Stage → write `classicMode` (series = pack id). | `[classic_clear_preview] route save via=map` |
| Live `getNextStage(opponent)` | `universe = seriesList[opponent]` → **random** entry from `stagesList[universe]` (skip locked). Not slot index. | classic_mode SWF |
| Live `getNextOpponent` | Random cast id. Does **not** walk `teammateList` as an ordered map route. | classic_mode SWF |
| Live `getRandomTeammate(id)` | Random partner from `teammateList[id]` pool (2v2 allies). | classic_mode SWF |

Expansion ids with no `seriesList` / `stagesList` row leave `universe` undefined and throw **Error #1010**. Series should be the **pack id** so `stagesList[series]` does not overwrite a shared vanilla universe (e.g. `sonic`).

## Pools vs JUMP slots

| Field | Live Classic | JUMP map editor |
| --- | --- | --- |
| `seriesList[char]` | Universe key for that character | Pack’s `classicMode.series` (prefer pack id) |
| `stagesList[universe]` | Comma **pool**; `getNextStage` picks at random | Written from full `classicMode.stages` CSV |
| `teammateList[char]` | Partner **pool** for `getRandomTeammate` | JUMP also stores ordered sidebar foes here |
| Slot N stage chip | Not used — stage follows that match’s opponent universe | `classicMode.stages[N]` next to `teammates[N]` |

Example: JUMP slot 0 shows `ichigo` @ `palaceoftwilight`. Live fight vs Ichigo uses `seriesList[ichigo]` → bleach pool (e.g. `huecomundo`), not index 0 of the pack’s stages array. The pack’s stage CSV is only the pool when the opponent’s series key points at that series (typically when the foe is the expansion id itself). Soft-start can already have rolled match 1 before JUMP overpaints stocks from the saved route — preview and stub match list can disagree until aligned in code.

Sidebar map nodes show **foe stock** icons (`matchData.icon` = `{id}_stock`), not stage chips. Franchise art on the preview pane is `seriesIcon` (separate). “Map theme” means the JUMP map screen layout plus BGM `classic_maptheme_music` — not which stage id is rolled.

## info.json schema

```json
"classicMode": {
  "series": "Amy",
  "teammates": ["ichigo", "isaac", "jigglypuff"],
  "stages": ["palaceoftwilight", "casinonightzone", "pacmaze"],
  "addToSeriesCharacters": true
}
```

Omit the block only until first Classic merge — then `fillMissingClassicDefaults` writes name-based lists. `teammates` / `stages` may be arrays or comma strings. JUMP edits them as parallel slots (length 13). Merge still shoves the full CSV into pool-shaped `ClassicModeData` fields. Prefer `"series": "<packId>"` so stages do not clobber a vanilla universe pool.

Default map PA when `portraits.classicMap` is missing: `{ "x": 0, "y": -138, "scale": 1 }`.

## Check

Boot merge → `[xp_classic] id=silverth series=silverth … via=name` (when merge runs). Classic ready-confirm with XP does not throw 1010. JUMP map → stock → dropdown pick → `route save via=map`. Expect JUMP `map slot=N char= stage=` to show saved parallel arrays; do not expect live Classic match N to use `stages[N]`.

## Fixed

### Error #1010 at ClassicMode.getNextStage with XP

Symptom: Classic ready-confirm crashes when an expansion id is in the opponent pool without `seriesList` / `stagesList` data.

Function: `fillMissingClassicDefaults` / `mergeClassicInfoFolder`.

Log: `[xp_classic] id=<id> series=<id> … via=name` (or `via=info` when `classicMode` is set).

### Random misc pool for every expansion

Symptom: Packs without `classicMode` shared `misc` and a giant random teammate CSV.

Function: `buildNameClassicRoute` / `fillMissingClassicDefaults`.

Log: `[xp_classic] id=<id> series=<id> teammates=N stages=N via=name`.

### JUMP map empty route / PA too low without classicMap

Symptom: Expansion foes had no saved teammate/stage list on disk; Classic map PA sat at y=0 until hand-tuned.

Function: `fillMissingClassicDefaults` persists `classicMode`; `ExpansionPortraitLayout.readView` / `ensureClassicMapPaDefaults` use y=-138 scale=1.

Log: `[xp_classic] id=<id> … via=name-write`; `[xp_classic] id=<id> via=map-pa-default`.

### Short classicMode lists (missing last map slots)

Symptom: Pack `info.json` `classicMode` had ~8 teammates / ~6 stages (vanilla match length), so JUMP map slots past that were fillers or unselectable (map has 13 stage nodes).

Function: `buildNameClassicRoute` + `padClassicCsv` + `fillEmptyClassicStagesOnDisk`.

Log: `[xp_classic] id=<id> teammates=13 stages=13 via=info-pad`.

## References

1. [Classic clear preview](classic-clear-preview.md) — JUMP slot UI; parallel teammates/stages; soft map overpaint.
2. [Expansion character folder](expansion-character-folder.md) — single `info.json`; `classic.json` is litter.
3. [Where things are](where-things-are.md) — expansions path under Shell Build.
