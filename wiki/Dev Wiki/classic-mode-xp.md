---
title: Classic Mode XP
summary: Expansion classicMode merges into ClassicModeData pools. JUMP edits partner + stage pools (universe template copy); live Classic picks stages at random from the opponent universe pool.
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

Live Classic treats `ClassicModeData` CSVs as **pools**. JUMP edits those pools (universe template → stage list, partner stock row) and always saves `series` as the pack id.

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
| `buildNameClassicRoute` | Hash-stable default: copy one vanilla **universe** stage CSV + ~6 partners (or matched vanilla partner list). Not a 13-slot route. | used by `via=name` |
| `fillEmptyClassicStagesOnDisk` | Fills empty partners/stages only. | `[xp_classic] … via=info-fill-pools` |
| `ensureClassicMapPaDefaults` | Packs without `portraits.classicMap` get `y:-138` `scale:1` (x:0) on disk and at read time. | `via=map-pa-default` |
| JUMP pool panel | Universe dropdown (copy template) + partner/stage rows. | `[classic_clear_preview] map pool ui=1` / `pool save via=` |
| Live `getNextStage(opponent)` | `universe = seriesList[opponent]` → **random** entry from `stagesList[universe]` (skip locked). Not slot index. | classic_mode SWF |
| Live `getNextOpponent` | Random cast id. Does **not** walk `teammateList` as an ordered map route. | classic_mode SWF |
| Live `getRandomTeammate(id)` | Random partner from `teammateList[id]` pool (2v2 allies). | classic_mode SWF |

Expansion ids with no `seriesList` / `stagesList` row leave `universe` undefined and throw **Error #1010**. Series should be the **pack id** so `stagesList[series]` does not overwrite a shared vanilla universe (e.g. `sonic`).

## Pools vs JUMP slots

| Field | Live Classic | JUMP pool editor |
| --- | --- | --- |
| `seriesList[char]` | Universe key for that character | Pack id (`classicMode.series`) |
| `stagesList[universe]` | Comma **pool**; `getNextStage` picks at random | Pack’s stage pool (copy from a vanilla universe template, or custom) |
| `teammateList[char]` | Partner **pool** for `getRandomTeammate` | Partner stock row |

Picking universe **sonic** copies sonic’s stage CSV into `stagesList[packId]` — it does not edit vanilla sonic. Sidebar map nodes stay live-rolled foe stocks. “Map theme” = map layout + BGM `classic_maptheme_music`, not stage pick.

## info.json schema

```json
"classicMode": {
  "series": "Amy",
  "teammates": ["ichigo", "isaac", "jigglypuff"],
  "stages": ["palaceoftwilight", "casinonightzone", "pacmaze"],
  "addToSeriesCharacters": true
}
```

Omit until first Classic merge — then name-based pools are written. JUMP edits partners/stages as pools; `"series"` is always the pack id on save.

Default map PA when `portraits.classicMap` is missing: `{ "x": 0, "y": -138, "scale": 1 }`.

## Check

Boot merge → `[xp_classic] id=… via=name|info`. JUMP → `map pool ui=1` → universe/partner/stage edits → `pool save via=`.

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

### Short classicMode lists / fake route UI

Symptom: JUMP treated teammates/stages as a 13-match route; live Classic uses pools.

Function: JUMP `addPoolPanel`; defaults via `buildNameClassicRoute` (universe template copy).

Log: `map pool ui=1` / `pool save via=`.

## References

1. [Classic clear preview](classic-clear-preview.md) — JUMP pool panel + PA.
2. [Expansion character folder](expansion-character-folder.md) — single `info.json`; `classic.json` is litter.
3. [Where things are](where-things-are.md) — expansions path under Shell Build.
