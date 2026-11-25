---
title: Costume selector grid
summary: Visible costume rows paint first, the grid fades in, then the rest fills in behind the fold.
order: 22
group: Characters
---

# Costume selector grid

## Info

| Costume selector grid |
| --- |
| Build | `CostumeSelectorDisplay.startCreatingContainers` / `buildStep` |
| Paint | `CostumeSelectorPacks.fillCostumeTileArt` then labels/tint |
| First paint | `VISIBLE_ROWS` × 7 cols (14) sync before reveal |
| Reveal | `fadeCostumeGridIn` after the visible batch |
| Remainder | `buildStep` with local `batchSize` 7 |
| Tile host | `ph` (PA), `ph2` (stock) under `costume_selector_fla.container` |
| Tile PA | `PaletteMakerUtils.getPixelArt` → `getExpansionCharSelectMC` then `{id}_charselect`; parks at `0,0` |
| Log | `[palette_maker] grid fade start n=` / `grid fade done` / `tile pa via=` |
| Related | [Character select portrait](character-select-portrait.md) |

The first two rows paint before the grid shows. The strip fades in with those tiles ready; lower rows keep painting on ENTER_FRAME.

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
| `startCreatingContainers` | Container alpha 0; `paintCostumeBatch` for visible rows; `fadeCostumeGridIn`; arms `buildStep` for the rest | `[palette_maker] grid fade start n=` |
| `paintCostumeBatch` | Creates up to N tiles (used for the first 14 and for remainder) | — |
| `buildStep` | Remainder only; does not fade again | — |
| `createCostumeButton` | Shell + art + labels + tint at final tile alpha | — |
| `fillCostumeTileArt` | PA into `ph`, stock into `ph2`, costume recolor | — |
| `getPixelArt` | Expansion tiles use `getExpansionCharSelectMC` (not classicMap). Parks the clip at `0,0` / scale 1 so `placeCssPa` and classicMap `y≈-138` do not hide art in `ph` | `[palette_maker] tile pa via=` |
| `fadeCostumeGridIn` | Ease container alpha 0 → 1 (~140 ms) once after the visible batch | `[palette_maker] grid fade done` |
| `getTargetTileAlpha` | Full / dim / taken | — |

Player-box PA slide stays off for tiles (`cssPaUnderPlayerBox` / `ph`).

## Files

| Role | Path |
| --- | --- |
| Build + fade | `SSF2 Shell Base/shell/src/mods/palette_maker/src/com/sbxmod/paletteMaker/CostumeSelectorDisplay.as` |
| Tile art | `…/CostumeSelectorPacks.as` |
| Tile PA source | `…/PaletteMakerUtils.getPixelArt` |
| Tile alpha | `…/CostumeSelectorNav.as` |

## Rebuild

```
powershell -NoProfile -ExecutionPolicy Bypass -File "tools\build-mod.ps1" -Name palette_maker
```

Copy `shell/data/ssf2mm/palette_maker/mod.swf` into `Build/data/ssf2mm/palette_maker/`.

## Check

Open CSS → costume strip. First two rows are painted when the fade starts; log `grid fade start n=` (≥ visible count when the list is longer).

## Fixed

### Painted tiles snapped in

Symptom: each costume slot appeared painted one after another; waiting for the full list delayed the reveal.

Function: `paintCostumeBatch` / `fadeCostumeGridIn` — paint 14 tiles (2×7) first, fade the grid, then `buildStep` fills the rest. No per-tile fade.

Log: `[palette_maker] grid fade start n=` / `grid fade done`.

### Expansion PA missing in palette costume tiles

Symptom: expansion character costume strip showed stock icons but empty `ph` PA.

Function: `getPixelArt` called `getExpansionPortraitMC`, which applies classicMap (`y≈-138`) for folder classic/charselect wraps. That parks the art above the tile. Tiles now use `getExpansionCharSelectMC` and `parkPixelArtForTile` (origin, scale 1).

Log: `[palette_maker] tile pa via=charselect` (or `library` / `rand`).

## References

1. [Character select portrait](character-select-portrait.md) — player-box PA slide vs tile `ph`
2. [Palette Maker studio](palette-maker-studio.md) — menu chrome around this grid
