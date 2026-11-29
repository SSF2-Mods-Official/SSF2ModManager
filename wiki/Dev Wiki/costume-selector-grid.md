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
| Build | `CostumeSelectorDisplay.startCreatingContainers` / `fillVisibleArtInstant` / `buildStep` |
| Open | Shells + fade first (no PA wait); then stock-icon recolor in one shot |
| Tile art on open | `fillCostumeTileArt(…, stockOnly=true)` — `ph2` only; skip PA deep (was ~4 s on Pikachu) |
| Instant budget | `INSTANT_RECOLOR_MS` (48); `via=stock`; one frame; no post-open drip |
| Below-fold | Stock recolor when the shell is created (same cheap path); no `artFillStep` PA crawl |
| Tile host | `ph` (PA unused on open), `ph2` (stock) under `costume_selector_fla.container` |
| Log | `[palette_maker] grid open shells=` / `grid fade start` / `grid recolor instant … via=stock` |
| Related | [Character select portrait](character-select-portrait.md) |

Shells fade in immediately. Visible and below-fold costume differences use stock-icon recolor in one shot (`via=stock`). Full PA deep-recolor is not run on open.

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
| `CostumeSelectorOpenRules.instantRecolorOk` | `via=stock`, 1 frame, under `INSTANT_RECOLOR_MS`; PA open path fails | — |
| `startCreatingContainers` | Shell batch; fade; then `fillVisibleArtInstant` (stock); `buildStep` fills below-fold stock with shells | `[palette_maker] grid open shells=` |
| `fillVisibleArtInstant` | Stock-only `fillCostumeTileArt` for every built tile needing art (one shot after fade) | `[palette_maker] grid recolor instant … via=stock` |
| `paintCostumeBatch` / `createCostumeButton` | Shell + labels + tint; marks `pmNeedsArt` | — |
| `buildStep` | Below-fold shells + stock art in the same step (no drip) | — |
| `fillCostumeTileArt(…, stockOnly)` | `stockOnly=true`: `ph2` recolor only. Full path still has PA for non-open callers | — |
| `fadeCostumeGridIn` | Ease shells in before stock recolor | `[palette_maker] grid fade done` |
| `getTargetTileAlpha` | Full / dim / taken | — |

Player-box PA slide stays off for tiles (`cssPaUnderPlayerBox` / `ph`).

## Files

| Role | Path |
| --- | --- |
| Build + fade + art pump | `SSF2 Shell Base/shell/src/mods/palette_maker/src/com/sbxmod/paletteMaker/CostumeSelectorDisplay.as` |
| Open budget rules | `…/CostumeSelectorOpenRules.as` |
| Tile art | `…/CostumeSelectorPacks.as` |
| Tile PA source | `…/PaletteMakerUtils.getPixelArt` |
| Tile alpha | `…/CostumeSelectorNav.as` |
| AIR fixture | `…/fixture/CostumeSelectorOpenFixture.as` (via `build-mod.ps1`) |

## Rebuild

```
powershell -NoProfile -ExecutionPolicy Bypass -File "tools\build-mod.ps1" -Name palette_maker
```

Copy `shell/data/ssf2mm/palette_maker/mod.swf` into `Build/data/ssf2mm/palette_maker/`.

## Check

Open CSS → Pikachu costumes. Strip fades in immediately; log `grid recolor instant … via=stock ok=1` with `ms` under 48. No `grid art done` drip after. AIR fixture `OK`.

## Fixed

### Painted tiles snapped in

Symptom: each costume slot appeared painted one after another; waiting for the full list delayed the reveal.

Function: `paintCostumeBatch` / `fadeCostumeGridIn` — paint 14 tiles (2×7) first, fade the grid, then `buildStep` fills the rest. No per-tile fade.

Log: `[palette_maker] grid fade start n=` / `grid fade done`.

### Costumes menu Not Responding on open

Symptom: Opening the costume strip left the AIR window Not Responding while every tile sync-recolored with full PA.

Function: open uses stock-only tile art; no full-list PA sync.

Log: `[palette_maker] grid open shells=` / `grid recolor instant … via=stock`.

### Visible recolors painted one-by-one (Pikachu lag)

Symptom: Recolors crawled in after open (`artFillStep` 8 ms drip).

Function: one-shot stock fill after fade; no PA drip.

Log: `[palette_maker] grid recolor instant … via=stock`.

### Pikachu open took ~4 s then kept painting

Symptom: Live `grid recolor instant … ms=4314 ok=0` (14× PA deep) blocked fade; then `grid art done n=19` kept painting.

Function: fade shells first; `fillCostumeTileArt(…, stockOnly=true)`; below-fold stock with `buildStep`; drop open PA path.

Log: `via=stock` and `ok=1`; no multi-second `ms=` before fade.

### Expansion PA missing in palette costume tiles

Symptom: expansion character costume strip showed stock icons but empty `ph` PA.

Function: `getPixelArt` called `getExpansionPortraitMC`, which applies classicMap (`y≈-138`) for folder classic/charselect wraps. That parks the art above the tile. Tiles now use `getExpansionCharSelectMC` and `parkPixelArtForTile` (origin, scale 1).

Log: `[palette_maker] tile pa via=charselect` (or `library` / `rand`).

## References

1. [Character select portrait](character-select-portrait.md) — player-box PA slide vs tile `ph`
2. [Palette Maker studio](palette-maker-studio.md) — menu chrome around this grid
