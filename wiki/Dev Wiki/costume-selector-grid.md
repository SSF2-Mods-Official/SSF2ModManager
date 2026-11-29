---
title: Costume selector grid
summary: Menu shows first; tiles paint ~3 per frame with library PA + stock and shallow depth-2 recolor (Hayven-shaped).
order: 22
group: Characters
---

# Costume selector grid

## Info

| Costume selector grid |
| --- |
| Build | `CostumeSelectorDisplay.startCreatingContainers` / `buildStep` |
| Open | `show()` first; list+ensure on first ENTER_FRAME; then `batchSize` 3 shallow tiles/frame |
| Tile art | `fillCostumeTileArt` — PA in `ph` + stock in `ph2`; shallow `replacePalette` depth 2 |
| Stock rows | `tagEngineCostume` shares palette refs (no `cloneObject` on open) |
| PA source | `getPixelArtForGrid` — library `_charselect` for stock; folder charselect for expansions |
| Deep | `needsDeepTilePaint` customs only — not on open tiles |
| Fixture | External AIR: show-first, batch 3, PA, no deep crawl, depth-2≪depth-12, share-ref tag |
| Log | `grid open hayven` / `grid list ready` / `grid tile via=shallow` / `grid build done` |
| Related | [Character select portrait](character-select-portrait.md) |

Menu chrome/grid fades in immediately. Each frame adds ~3 fully painted tiles (PA visible). No sync deep crawl; no stock-only open.

## Contents

1. [How it works](#how-it-works)
2. [Files](#files)
3. [Rebuild](#rebuild)
4. [Check](#check)
5. [Fixed](#fixed)
6. [References](#references)

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `CostumeSelectorOpenRules.openPlanOk` | External gate: show-first, batch 3, preReveal, PA, no deep | — |
| `CostumeSelectorOpenRules.tagEngineCostume` | Stock row shares palette refs (no deep clone) | — |
| `setCharacter` | `show()` then arm grid; ensure+list deferred | — |
| `startCreatingContainers` | Empty container; fade; `listPending` | `[palette_maker] grid open hayven batch=3 showFirst=1` |
| `resolvePendingCostumeList` | First frame: ensure file + browse list | `[palette_maker] grid list ready` |
| `buildStep` | List once, then `paintCostumeBatch(3)` | `[palette_maker] grid build done n=` |
| `createCostumeButton` | Shell + labels + tint + `fillCostumeTileArt` (PA+stock shallow) | `[palette_maker] grid tile via=shallow` |
| `fillCostumeTileArt` | Library/folder PA + stock; shallow depth-2 recolor unless deep needed | — |
| `paintTileShallow` | `setColorFilter` + `replacePalette(..., 2)` — not `PaletteDeep` depth 12 | — |
| `getPixelArtForGrid` | Stock: library `_charselect`. Expansion: folder charselect parked at origin | `[palette_maker] tile pa via=` |
| `fadeCostumeGridIn` | Reveal grid while tiles fill | `[palette_maker] grid fade start` |

## Files

| Role | Path |
| --- | --- |
| Open + build | `…/CostumeSelectorDisplay.as` |
| Rules | `…/CostumeSelectorOpenRules.as` |
| Tile art | `…/CostumeSelectorPacks.as` |
| PA source | `…/PaletteMakerUtils.getPixelArtForGrid` |
| AIR fixture | `…/fixture/CostumeSelectorOpenFixture.as` (via `build-mod.ps1`) |

## Rebuild

```
powershell -NoProfile -ExecutionPolicy Bypass -File "tools\build-mod.ps1" palette_maker
```

Copy `shell/data/ssf2mm/palette_maker/mod.swf` into `Build/data/ssf2mm/palette_maker/`.

## Check

Pikachu and an expansion: costumes open snappy; PAs visible in `ph`. Log `grid open hayven batch=3`, `grid tile via=shallow`, `grid build done`. AIR fixture `OK`.

## Fixed

### Painted tiles snapped in

Symptom: waiting for the full list delayed the reveal.

Function: fade grid; fill on ENTER_FRAME.

Log: `grid fade start` / `grid build done`.

### Pikachu open ~4 s / PAs invisible

Symptom: `ms=4314` PA deep before fade; then `stockOnly` hid PAs.

Function: Hayven-shaped open — fade first, batch 3, shallow PA+stock, no stockOnly.

Log: `grid open hayven` / `grid tile via=shallow`.

### Expansion PA missing in palette costume tiles

Symptom: empty `ph` from classicMap park.

Function: `getPixelArtForGrid` / `getExpansionCharSelectMC` + park at origin.

Log: `tile pa via=charselect`.

## References

1. [Character select portrait](character-select-portrait.md) — player-box PA vs tile `ph`
2. Store doc `docs/hayven-vs-shell-costumes-menu.md` — Hayven call graph
