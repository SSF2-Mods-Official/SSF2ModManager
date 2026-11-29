---
title: Costume selector grid
summary: Menu shows first; all shallow PA+stock recolors paint in one shot (Hayven — no drip).
order: 22
group: Characters
---

# Costume selector grid

## Info

| Costume selector grid |
| --- |
| Build | `CostumeSelectorDisplay.setCharacter` / `startCreatingContainers` |
| Open | `show()` first; then ensure+list+**all** shallow tiles in one shot |
| Tile art | `fillCostumeTileArt` — PA in `ph` + stock in `ph2`; shallow `replacePalette` depth 2 |
| Stock rows | `tagEngineCostume` shares palette refs (no `cloneObject` on open) |
| PA source | `getPixelArtForGrid` — library `_charselect` for stock; folder charselect for expansions |
| Deep | `needsDeepTilePaint` customs only — never the open drip/crawl path |
| Fixture | Fails if recolors are not all present immediately after open (dripFrames>0) |
| Log | `grid open hayven` / `grid paint all` / `grid build done` |
| Related | [Character select portrait](character-select-portrait.md) |

Menu chrome shows immediately. Every costume tile gets shallow PA+stock recolor before open finishes — no 3-per-frame crawl.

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
| `CostumeSelectorOpenRules.immediateRecolorsOk` | Fail unless all tiles painted at open, dripFrames=0, PA on, no deep crawl | — |
| `CostumeSelectorOpenRules.openPlanOk` | show-first + immediate all shallow recolors | — |
| `CostumeSelectorOpenRules.tagEngineCostume` | Stock row shares palette refs | — |
| `setCharacter` | `show()` then `startCreatingContainers` | — |
| `startCreatingContainers` | Ensure+list; `paintCostumeBatch(n)` all tiles; fade | `[palette_maker] grid open hayven` / `grid paint all` |
| `createCostumeButton` | Shell + labels + `fillCostumeTileArt` (shallow unless deep custom) | `[palette_maker] grid tile via=shallow` |
| `fillCostumeTileArt` / `paintTileShallow` | Library/folder PA + stock; depth-2 `replacePalette` | — |
| `getPixelArtForGrid` | Stock library; expansion folder charselect | `[palette_maker] tile pa via=` |

## Files

| Role | Path |
| --- | --- |
| Open + paint-all | `…/CostumeSelectorDisplay.as` |
| Rules / fixture gates | `…/CostumeSelectorOpenRules.as` |
| Tile art | `…/CostumeSelectorPacks.as` |
| PA source | `…/PaletteMakerUtils.getPixelArtForGrid` |
| AIR fixture | `…/fixture/CostumeSelectorOpenFixture.as` |

## Rebuild

```
powershell -NoProfile -ExecutionPolicy Bypass -File "tools\build-mod.ps1" palette_maker
```

Copy `shell/data/ssf2mm/palette_maker/mod.swf` into `Build/data/ssf2mm/palette_maker/`.

## Check

Pikachu + expansion: menu up immediately; **all** recolors visible at once (no drip). Log `grid paint all n=… drip=0`, `grid build done … pa=n`. Fixture `OK`.

## Fixed

### Recolors dripped in after open

Symptom: menu opened fast but tiles recolored one-by-one / a few per frame (not Hayven).

Function: paint all shallow tiles in one shot after `show()`; fixture requires `immediateRecolorsOk`.

Log: `grid paint all … drip=0`.

### Pikachu open ~4 s / PAs invisible

Symptom: `ms=4314` PA deep before fade; then `stockOnly` hid PAs.

Function: show first; shallow PA+stock; deep only for `needsDeepTilePaint` customs.

Log: `grid tile via=shallow`.

### Expansion PA missing in palette costume tiles

Symptom: empty `ph` from classicMap park.

Function: `getPixelArtForGrid` / park at origin.

Log: `tile pa via=charselect`.

## References

1. [Character select portrait](character-select-portrait.md) — player-box PA vs tile `ph`
2. Store doc `docs/hayven-vs-shell-costumes-menu.md` — Hayven call graph
