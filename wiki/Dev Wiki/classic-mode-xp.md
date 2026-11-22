---
title: Classic Mode XP
summary: Expansion Classic route lives on info.json classicMode. Missing data gets a vanilla teammate + stage list derived from the pack display name (no random pool).
order: 46
group: Characters
---

# Classic Mode XP

## Info

| Classic Mode XP |
| --- |
| Crash | `ClassicMode.getNextStage` → `stagesList[seriesList[id]].split` |
| Data | Pack `info.json` → `classicMode` only (no `classic.json`) |
| Merge | `ExpansionCharacterPacks.applyClassicJsonPacks` |
| Editor | [Classic clear preview](classic-clear-preview.md) JUMP map stock + char/stage dropdowns |
| Related | [Expansion character folder](expansion-character-folder.md) |

Classic Mode picks each match stage from `ClassicModeData.seriesList[opponent]` → `stagesList[universe]`. Expansion ids with no row leave `universe` undefined and throw **Error #1010**. Route data is only on pack `info.json`. Packs without `classicMode` get a **fixed vanilla cast list** for teammates and stages, generated from the pack `info.json` `name` (folder id as fallback). Series is the pack id so stages do not share `misc`.

## Contents

1. [How it works](#how-it-works)
2. [info.json schema](#infojson-schema)
3. [Check](#check)
4. [Fixed](#fixed)
5. [References](#references)

## How it works

| Function | What it does | Log |
| --- | --- | --- |
| `applyClassicJsonPacks` | Runs when `classic_mode` is ready. Merges every pack `info.json` `classicMode` into `ClassicModeData`. | `[xp_classic] id= series= teammates= stages= via=` / `skip via=not-loaded` |
| `mergeClassicInfoFolder` | Reads `classicMode`; writes `seriesList` / `teammateList` / optional `stagesList`. Empty lists use name-based vanilla cast. | `via=info` |
| `fillMissingClassicDefaults` | Any expansion folder still missing a series row → pack-id series + name-based vanilla teammates/stages. Also writes `info.json` `classicMode` when missing so JUMP map sees the route. | `via=name` / `via=name-write` |
| `buildNameClassicRoute` | Match display name to a vanilla id when possible; else **hash the name** into a stable subset of vanilla chars/stages (same pack → same list every boot; not re-rolled). Always **12** teammates and **12** stages (`CLASSIC_MAP_ROUTE_LEN` = JUMP `MAP_SLOT_COUNT`); short vanilla copies are padded. | used by `via=name` |
| `fillEmptyClassicStagesOnDisk` | Rewrites short/empty `classicMode` on disk to 12/12 (`via=info-pad`). | `[xp_classic] … via=info-pad` |
| `ensureClassicMapPaDefaults` | Packs without `portraits.classicMap` get `y:-138` `scale:1` (x:0) on disk and at read time. | `via=map-pa-default` |
| JUMP Classic map stock pick | Click sidebar stock → Change Character / Stage dropdowns → write `classicMode` (series = pack id). | `[classic_clear_preview] route save via=map` |

## info.json schema

```json
"classicMode": {
  "series": "sonic",
  "teammates": ["tails", "sonic", "knuckles"],
  "stages": ["greenhillzone", "casinonightzone"],
  "addToSeriesCharacters": true
}
```

Omit the block only until first Classic merge — then `fillMissingClassicDefaults` writes a name-based `classicMode` (teammates + stages). `teammates` / `stages` may be arrays or comma strings. Edited in-game from the JUMP Classic map sidebar.

Default map PA when `portraits.classicMap` is missing: `{ "x": 0, "y": -138, "scale": 1 }`.

## Check

Boot merge → `[xp_classic] id=silverth series=silverth … via=name` (when merge runs). Classic ready-confirm with XP does not throw 1010. JUMP map → stock → dropdown pick → `route save via=map`.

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

Symptom: Pack `info.json` `classicMode` had ~8 teammates / ~6 stages (vanilla match length), so JUMP map slots past that were fillers or unselectable (slot 12 needs length 12).

Function: `buildNameClassicRoute` + `padClassicCsv` + `fillEmptyClassicStagesOnDisk`.

Log: `[xp_classic] id=<id> teammates=12 stages=12 via=info-pad`.

## References

1. [Classic clear preview](classic-clear-preview.md) — real map-1 PA + stock + dropdown route edit.
2. [Expansion character folder](expansion-character-folder.md) — single `info.json`; `classic.json` is litter.
3. [Where things are](where-things-are.md) — expansions path under Shell Build.
