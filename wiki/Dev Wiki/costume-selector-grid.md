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
| Build | `CostumeSelectorDisplay.startCreatingContainers` / `buildStep` / `artFillStep` |
| Open budget | Shells sync under `OPEN_SHELL_BUDGET_MS` (16); PA art deferred under `OPEN_BUDGET_MS` (8) |
| Paint | Shells + labels/tint sync; `fillCostumeTileArt` on ENTER_FRAME under budget |
| First paint | `VISIBLE_ROWS` × 7 shell tiles (14) before reveal — no sync PA recolor |
| Reveal | `fadeCostumeGridIn` after the shell batch |
| Remainder | `buildStep` shells then `artFillStep` (budget 8 ms) |
| Tile host | `ph` (PA), `ph2` (stock) under `costume_selector_fla.container` |
| Tile PA | `PaletteMakerUtils.getPixelArt` → `getExpansionCharSelectMC` then `{id}_charselect`; parks at `0,0` |
| Log | `[palette_maker] grid open shells=` / `grid fade start n=` / `grid art done` / `tile pa via=` |
| Related | [Character select portrait](character-select-portrait.md) |

Shell tiles for the first two rows show immediately. PA art fills on later frames under an 8 ms budget so opening costumes stays Responding.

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
| `CostumeSelectorOpenRules.shouldDeferTileArt` | Local (non-vault) opens defer PA art so the open tick stays under `OPEN_BUDGET_MS` | — |
| `startCreatingContainers` | Container alpha 0; shell batch for visible rows; `fadeCostumeGridIn`; arms `buildStep` / `artFillStep` | `[palette_maker] grid open shells=` |
| `paintCostumeBatch` | Creates up to N shell tiles (labels/tint; PA deferred) | — |
| `buildStep` | Remainder shells only; does not fade again | — |
| `artFillStep` | `fillCostumeTileArt` under 8 ms per frame until every tile has PA | `[palette_maker] grid art done n=` |
| `createCostumeButton` | Shell + labels + tint; marks `pmNeedsArt` when art is deferred | — |
| `fillCostumeTileArt` | PA into `ph`, stock into `ph2`, costume recolor | — |
| `getPixelArt` | Expansion tiles use `getExpansionCharSelectMC` (not classicMap). Parks the clip at `0,0` / scale 1 so `placeCssPa` and classicMap `y≈-138` do not hide art in `ph` | `[palette_maker] tile pa via=` |
| `fadeCostumeGridIn` | Ease container alpha 0 → 1 (~140 ms) once after the shell batch | `[palette_maker] grid fade done` |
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

Open CSS → costume strip. First two rows of shells are up when the fade starts (`grid open shells=` / `grid fade start n=`). Window stays Responding; `grid art done` follows as PA fills. AIR `CostumeSelectorOpenFixture` last line `OK`.

## Fixed

### Painted tiles snapped in

Symptom: each costume slot appeared painted one after another; waiting for the full list delayed the reveal.

Function: `paintCostumeBatch` / `fadeCostumeGridIn` — paint 14 tiles (2×7) first, fade the grid, then `buildStep` fills the rest. No per-tile fade.

Log: `[palette_maker] grid fade start n=` / `grid fade done`.

### Costumes menu Not Responding on open

Symptom: Opening the costume strip (especially expansions with large charselect PA) left the AIR window Not Responding while 14 tiles sync-recolored.

Function: `CostumeSelectorOpenRules` + `startCreatingContainers` / `artFillStep` — shells + labels sync; `fillCostumeTileArt` deferred under `OPEN_BUDGET_MS` (8).

Log: `[palette_maker] grid open shells=` / `grid art done n=`.

### Expansion PA missing in palette costume tiles

Symptom: expansion character costume strip showed stock icons but empty `ph` PA.

Function: `getPixelArt` called `getExpansionPortraitMC`, which applies classicMap (`y≈-138`) for folder classic/charselect wraps. That parks the art above the tile. Tiles now use `getExpansionCharSelectMC` and `parkPixelArtForTile` (origin, scale 1).

Log: `[palette_maker] tile pa via=charselect` (or `library` / `rand`).

## References

1. [Character select portrait](character-select-portrait.md) — player-box PA slide vs tile `ph`
2. [Palette Maker studio](palette-maker-studio.md) — menu chrome around this grid
