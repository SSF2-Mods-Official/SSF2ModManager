---
title: Costume selector grid
summary: Show first; live PA+stock via Class cache; paint-all ≤500ms; real labels.
order: 22
group: Characters
---

# Costume selector grid

## Info

| Costume selector grid |
| --- |
| Build | `CostumeSelectorDisplay.setCharacter` / `startCreatingContainers` |
| Open | `show()` first; paint **all** live tiles under `PAINT_ALL_BUDGET_MS` (500) |
| Symbols | `beginGridSymbolCache` — one getLibraryMC → Class via loader domain/`constructor`; `new` per tile |
| Tile art | Live PA in `ph` + stock in `ph2`, both shallow palette |
| Color Vault | Class cache + shallow; PA palette via `tilePaletteFor` (combine body+PA; empty PA block does not win) |
| Labels | `tileCostumeLabel` — never `undefined` |
| Fixture | Fails on missing PA, bad stock, undefined label, bitmap-cache, or paintMs>500 |
| Log | `grid sym cache` / `grid paint profile` / `grid paint all` |
| Related | [Character select portrait](character-select-portrait.md) |

Menu shows immediately. Every tile gets a live library PA + stock with shallow recolor and a real name — not color cards only, not clipped bitmaps, not `undefined` labels.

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
| `beginGridSymbolCache` | One PA/stock/shell getLibraryMC; Class from `constructor` or `loaderInfo.applicationDomain` | `grid sym cache … paCls=1` |
| `newGridPa` / `newGridStock` / `newGridShell` | `new Cls()` per tile; no getLibraryMC×N | `grid paint profile newPaMs=0` |
| `CostumeSelectorOpenRules.tileCostumeLabel` | Real profile or default; never `undefined` | — |
| `CostumeSelectorOpenRules.tileArtOk` | Fail if PA missing or artVia is bitmap-cache | — |
| `CostumeSelectorOpenRules.paintAllBudgetOk` | paintMs ≤ 500 | — |
| `fillCostumeTileArt` | Live MC into `ph`/`ph2` + shallow recolor (PA and stock) | `grid tile via=shallow pa=1` |
| `tilePaletteFor` | PA: combine body+PA; skip empty `paletteSwapPA` objects | — |
| `ensureVaultTilePreview` | Vault: Class `new` + `applyCostumePreview` (deep PA; shallow left PA natural) | `vault pa paint via=preview-deep` |
| `buildRandomCostumePool` | Random-character costumes: stock + favorites only | — |
| `startCreatingContainers` | Paint-all live after show (local + vault) | `grid paint all … ok=1` |

## Files

| Role | Path |
| --- | --- |
| Open | `…/CostumeSelectorDisplay.as` |
| Rules / labels | `…/CostumeSelectorOpenRules.as` |
| Tile art / Class cache | `…/CostumeSelectorPacks.as` |
| PA / stock | `…/PaletteMakerUtils.getPixelArtForGrid` / `getStockIconForGrid` |
| AIR fixture | `…/fixture/CostumeSelectorOpenFixture.as` |

## Rebuild

```
powershell -NoProfile -ExecutionPolicy Bypass -File "tools\build-mod.ps1" palette_maker
```

Copy `shell/data/ssf2mm/palette_maker/mod.swf` into `Build/data/ssf2mm/palette_maker/`.

## Check

Pikachu: PAs visible, stock in place, real names, paint-all ≤500ms. Log `grid paint all n=20 pa=20 drip=0 ms=<500 ok=1` and `grid paint profile … newPaMs=0 newStockMs=0`. Fixture `OK`.

## Fixed

### BMD cache: PA missing, stock clipped, labels undefined

Symptom: color cards only; stock misplaced; most names `undefined`.

Function: drop raster-cache tiles; live library MC in `ph`/`ph2`; `tileCostumeLabel` / tag without undefined profile.

Log: `grid tile via=shallow pa=1`.

### getLibraryMC×N after lean live path still ~4.2s

Symptom: stock-natural + PA-palette-only still `paintMs≈4223`; profile `newPaMs≈2241 newStockMs≈1989 palMs≈24`; `paCls=0` when Class used current-domain `getDefinitionByName`.

Function: `movieClipClass` via `constructor` / `loaderInfo.applicationDomain`; `beginGridSymbolCache` once; `new` per tile. Budget 500ms. No BMD blank path. Stock also shallow-recolors.

Log: `grid sym cache … paCls=1` / `grid paint profile … paintMs=235` / `grid paint all … ok=1`.

### Color Vault dripped deep previews

Symptom: vault menu slow; 2 tiles/frame via `applyCostumePreview` / `replacePaletteDeep`.

Function: `paintVaultPreviewsAll` + Packs `ensureVaultTilePreview` Class cache + shallow.

Log: `vault paint all … via=shallow`.

### Color Vault PAs not recolored (stocks were)

Symptom: vault stocks recolored; PAs stayed natural after Class-cache shallow open.

Function: vault `ensureVaultTilePreview` uses `applyCostumePreview` (setColorFilter + replacePaletteDeep) for PA/stock; Class cache kept for instances. Fixture remaps PA BitmapData and requires pixel change.

Log: `vault pa paint via=preview-deep` / fixture `vault PA pixel remap ok`.

### Random costume used every catalog slot

Symptom: random character could land on non-favorited customs.

Function: `buildRandomCostumePool` = costume cycle; `GameController.setupRandomCostumes` uses `palette.randomCostumePool`.

Log: fixture `random costume pool gates ok`.

### Recolors dripped after open

Symptom: few tiles per frame.

Function: paint all in one shot after `show()`.

Log: `drip=0`.

## References

1. [Character select portrait](character-select-portrait.md) — player-box PA vs tile `ph`
2. Store doc `docs/hayven-vs-shell-costumes-menu.md` — Hayven call graph
