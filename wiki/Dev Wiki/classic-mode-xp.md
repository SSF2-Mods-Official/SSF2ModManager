---
title: Classic Mode XP
summary: Expansion Classic route lives on info.json classicMode. Missing data defaults to misc series and a random teammate pool so getNextStage never 1010s.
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

Classic Mode picks each match stage from `ClassicModeData.seriesList[opponent]` → `stagesList[universe]`. Expansion ids with no row leave `universe` undefined and throw **Error #1010**. Route data is only on pack `info.json`. Packs without `classicMode` get **misc** stages and a **wide random teammate pool** (every id already in `seriesList`).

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
| `mergeClassicInfoFolder` | Reads `classicMode`; writes `seriesList` / `teammateList` / optional `stagesList`. | `via=info` |
| `fillMissingClassicDefaults` | Any expansion folder still missing a series row → `misc` + random teammate pool. | `via=misc` |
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

Omit the block for a fully random Classic route (`misc` + random teammates). `teammates` / `stages` may be arrays or comma strings. Edited in-game from the JUMP Classic map sidebar.

## Check

Boot merge → `[xp_classic] id=silverth series=misc … via=misc` (when merge runs). Classic ready-confirm with XP does not throw 1010. JUMP map → stock → dropdown pick → `route save via=map`.

## Fixed

### Error #1010 at ClassicMode.getNextStage with XP

Symptom: Classic ready-confirm crashes when an expansion id is in the opponent pool without `seriesList` / `stagesList` data.

Function: `fillMissingClassicDefaults` / `mergeClassicInfoFolder`.

Log: `[xp_classic] id=<id> series=misc … via=misc` (or `via=info` when `classicMode` is set).

## References

1. [Classic clear preview](classic-clear-preview.md) — real map-1 PA + stock + dropdown route edit.
2. [Expansion character folder](expansion-character-folder.md) — single `info.json`; `classic.json` is litter.
3. [Where things are](where-things-are.md) — expansions path under Shell Build.
