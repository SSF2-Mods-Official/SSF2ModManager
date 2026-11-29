---
title: Costume selector grid
summary: Menu shows first; all recolors in one fast shot (bitmap cache + threshold) under 400ms.
order: 22
group: Characters
---

# Costume selector grid

## Info

| Costume selector grid |
| --- |
| Build | `CostumeSelectorDisplay.setCharacter` / `startCreatingContainers` |
| Open | `show()` first; ensure+list; paint **all** tiles under `PAINT_ALL_BUDGET_MS` (500) |
| Fast path | `beginGridArtCache` rasters PA+stock once; per tile clone + `replacePaletteHelper` |
| Stock rows | `tagEngineCostume` shares palette refs |
| Deep | `needsDeepTilePaint` customs only (live MC fallback) |
| Fixture | Fails on drip, missing tiles, or paintMs over budget (rejects ~5s) |
| Log | `grid art cache` / `grid paint profile` / `grid paint all … ms=` |
| Related | [Character select portrait](character-select-portrait.md) |

Menu chrome shows immediately. All recolors appear together in one shot under a few hundred ms — not a multi-second freeze and not a drip.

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
| `CostumeSelectorOpenRules.immediateRecolorsOk` | All tiles + drip=0 + paintMs ≤ 500 | — |
| `beginGridArtCache` | Draw natural PA+stock BMD once | `[palette_maker] grid art cache` |
| `fillCostumeTileArtCached` | Clone BMD + `PaletteDeep.replacePaletteHelper` + AdjustColor | — |
| `startCreatingContainers` | `show` already done; paint-all; profile log | `[palette_maker] grid paint profile` / `grid paint all` |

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

Function: paint all tiles in one shot after `show()`; fixture requires `immediateRecolorsOk`.

Log: `grid paint all … drip=0`.

### Paint-all took ~5 s

Symptom: all tiles together but `ms=4863` (N× getLibraryMC + replacePalette walks).

Function: `beginGridArtCache` + per-tile BMD clone/threshold; budget 500ms.

Log: `grid paint profile` / `grid paint all … ms=<≤500> ok=1`.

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
