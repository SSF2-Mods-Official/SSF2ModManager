---
title: Character assets editor
summary: Expansion CSS select chips come from assets.swf — stock size, PA in the plate, DefineText name scaled to bar bounds. Folder PNGs feed inject and other slots.
order: 72
group: Characters
---

# Character assets editor

## Info

| Character assets editor |
| --- |
| Window | `CharacterAssetsWindow` |
| Identity | `ExpansionArtIdentity.Resolve` |
| Bootstrap | `ExpansionAssetsBootstrap.ApplyAsync` |
| Assemble | `ExpansionAssetsBootstrap.AssembleFromFolderAsync` |
| Labels | `MenuSlotService.RewriteLinkageLabelsBatchAsync` |
| Pack UI | `expansions/character/<id>/assets.swf` |
| Related | [Character import](character-import.md), [Where things are](where-things-are.md) |

CSS select chips used to ship as `assets.swf` (Buu template + DefineText). Packs now keep the same slots as PNGs under `assets/` ([Expansion character folder](expansion-character-folder.md)). Shell prefers folder PNGs when [CSS select from head PA](css-select-from-head.md) has stamped `info.json` `selectFromHead` (legacy `select_from_head.ok` still counts). The chip label comes from `info.json` `name` / `displayName`, not `name.txt`.

## Contents

1. [How to use it](#how-to-use-it)
2. [How it works](#how-it-works)
3. [Files](#files)
4. [Check](#check)
5. [Fixed](#fixed)
6. [References](#references)

## How to use it

After [Character import](character-import.md), bootstrap writes `assets/select_src.png`, `cssp.png`, `charselect.png`, `icon.png`, `classic.png`, `allstar.png` (and keeps `info.json` `name`). Make Mods → Character → **Edit assets** Apply updates folder PNGs. Rename via `info.json` `name`.

## How it works

`ExpansionArtIdentity.Resolve` picks linkage / head / series icon. Bootstrap rasters PA into `assets/select_src.png` (portrait only — never pack-root chrome). `AssembleFromFolderAsync` copies the prepared donor SWF when needed, injects PNGs into bitmaps, then `RewriteLinkageLabelsBatchAsync` importTexts `select` / `event` and binary-scales DefineText into the name bar.

| Function | What it does | Log line |
| --- | --- | --- |
| `ExpansionAssetsBootstrap.ApplyAsync` | Writes source PNGs (no `name.txt`), calls assemble when a SWF still exists | `Assets bootstrap done` |
| `ExpansionAssetsBootstrap.AssembleFromFolderAsync` | Inject PNGs + DefineText fit | `Assets: select name bar binary scaleX=` |
| `MenuSlotService.RewriteLinkageLabelsBatchAsync` | importText + `RecenterDefineText` + PlaceObject scale | `Assets: select DefineText bounds advance=` |
| `RealExpansionsMod.resolveLibraryMC` | SWF select before folder PNG | `[real_expansions] getLibraryMC` / pack UI |

| Slot | Source | Must look like |
| --- | --- | --- |
| select | `assets.swf` linkage `select` | stock chip size; DefineText fits bar |
| select src | `assets/select_src.png` | PA / head only |
| cssp | bits + `cssp.png` | player-box portrait |
| charselect | bits + `charselect.png` | stock shadow |
| icon | bits + `icon.png` | series icon |
| name | `info.json` `name` / `displayName` | full single-line label |

CSS `applyCssIconScale` scales chips from a **42×42** base (`icon_size / 42`). Stock SWF select clips match that; a 74×62 folder PNG does not.

## Files

| What | Path |
| --- | --- |
| Bootstrap | `src/Services/ExpansionAssetsBootstrap.cs` |
| Labels / scale | `src/Services/MenuSlotService.cs` |
| Bounds | `src/Services/StageAssetSwap.cs` (`RecenterDefineText`) |
| Editor | `src/Views/CharacterAssetsWindow.xaml` |
| Shell | `SSF2 Shell Base/ssf2mm-src/mods/expansions/src/RealExpansionsMod.as` |

## Check

Assemble littlemac (or any pack), full quit → CSS. Chip size matches neighbors. Name is one DefineText line (e.g. `LITTLE MAC`), not a giant TextField and not a nested chip. GameLog: `Assets: select name bar binary scaleX=` at assemble; in-game pack UI loads from SWF.

## Fixed

### Oversized folder PNG chips + double names

Symptom: 74×62 composited `select.png` larger than stock cells; nested Buu chrome; blurry TextField `BU` / `LITTLE` / `AMY` over baked pixels.

Function: Prefer `assets.swf` select; DefineText + binary scale; `select_src` is PA only.

Log line: `Assets: select name bar binary scaleX=`

### Long names clipped in DefineText

Symptom: Little Mac showed `LITTLE` only.

Function: `StageAssetSwap.RecenterDefineText` expands `textBounds`; PlaceObject `scaleX` fits the bar.

Log line: `Assets: select DefineText bounds advance=`

## References

1. [Character import](character-import.md) — writes the expansion and calls bootstrap.
2. [Where things are](where-things-are.md) — shell expansions folder.
3. [Clone old assets](clone-old-assets.md) — keep source stock / PA.
