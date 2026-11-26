---
title: Costume recolor
summary: The base costume is getCostume with num -1. A recolor is a palette pair whose source and replacement differ.
order: 30
group: Characters
---

# Costume recolor

## Info

| Costume recolor |
| --- |
| Base costume | `getCostume(name, null, -1)` |
| Palette block | `paletteSwap`, `paletteSwapPA` |
| Applied by | `updateColorFilter` → `setPaletteSwap` |
| Source | `ResourceManager.as`, `InteractiveSprite.as` |
| Related | [Character select portrait](character-select-portrait.md) |
| Optional pack | `leftover_base_recolor` |

The base costume is the palette used when no alternate is selected. An active costume replaces only the colors listed in its own code.

## Contents

1. [How it works](#how-it-works)
2. [Palette block](#palette-block)
3. [Import select recolor](#import-select-recolor)
4. [Beta select_from_head recolor](#beta-select_from_head-recolor)
5. [Generated costumes (beta and 0.9b)](#generated-costumes-beta-and-09b)
6. [Preview log](#preview-log)
7. [Leftover colors](#leftover-colors)
8. [Bowser cuff colors](#bowser-cuff-colors)
9. [Files](#files)
10. [Check](#check)
11. [Fixed](#fixed)
12. [References](#references)

## How it works

`ResourceManager.getCostume(charName, teamColor, num)` returns a clone of one costume. `num` of `-1` is the entry flagged `base`.

| Function | What it does | Log |
| --- | --- | --- |
| `getCostume(name, null, -1)` | Returns the costume flagged `base`. | None yet. |
| `ExpansionCostumeResources` boot scan | Loads each pack `costumes.json` under `info.id` (and folder-sanitize alias). Folder `Black Len` with `id=len` keys costumes as `len` so `getCostume("len")` hits. | `[ResourceManager] Loaded costumes (N) for len from costumes.json` |
| `WriteUsableCostumesJson` | Merges workshop `costumes.as` + `metal.as`; strips `info`/`profile`/`author` so alts stay on the CSS strip | — |
| `PaletteDeep.setColorFilterCharacter` | Applies hue/sat filter then deep palette remap | `[palette] apply stats= costume= hue= pal=` |
| `updateColorFilter` | Loads that costume and calls `setPaletteSwap(paletteSwap, paletteSwapPA)`. | None yet. |
| `leftoverBaseRecolor` | After the clone, `getCostume` asks this patch to fill the costume. With the pack off, the costume is unchanged. | `[leftover_base] name= swap= pa=` |
| `applyPalette` | Copies `m_sprite.filters` onto the clip. | None yet. |
| `setPaletteSwap` | Stores the two blocks and paints the health box and the stance. | None yet. |
| Trophy Stand (stock) | On capture: `foe.getPaletteSwapData()` + `foe.getMC().filters` onto `stance.stand` | — |
| `ExpansionTrophyStand.recolorForCaptive` | Expansion Bitmap pose: same palette + filters baked into pixels next tick | `[real_expansions] trophy costume id= hits= filt=` |

## Palette block

A block is `{ colors, replacements }` paired by index. A pair counts as a recolor when the source and the replacement differ.

If `paletteSwapPA` is missing and `paletteSwap` is set, `getCostume` copies `paletteSwap` onto `paletteSwapPA`.

`PaletteDeep.replacePaletteHelper` skips a pair whose two values are equal, and skips a pair whose RGB matches when the replacement alpha is 0. A later pair still runs.

## Import select recolor

[Character import](character-import.md) shows `ImportCostumeWindow` after the keep-old-assets step. Continue with a Misc.as / costume JSON (or empty) runs `CostumePaletteRecolor` on the CSS select PNG before inject. Skip (or close the dialog) leaves select unrecolored. Bootstrap prefers the chosen file’s base `paletteSwapPA`, then scans the fighter SWF; Amy-style packs often need the sidecar because the SWF has no pool. Log: `Assets: no base paletteSwapPA — select left unrecolored.` or a successful bitmap inject for `select`.

| Function | What it does | Log |
| --- | --- | --- |
| `CostumePaletteRecolor.LoadFromFile` / `ParseBasePalettePa` | Reads base `paletteSwapPA` pairs from Misc.as or JSON | Status line in the dialog |
| `CostumePaletteRecolor.ApplyToBgra` | Maps select pixels by RGB | Used inside bootstrap |
| `ExpansionAssetsBootstrap.TryRecolorPng` | Optional step before select inject | `no base paletteSwapPA` when empty |

## Beta select_from_head recolor

[CSS select from head PA](css-select-from-head.md) and [Win screen stamp](win-screen-stamp.md) bake base costume into `select.png`, `classic.png`, and `allstar.png`: clone the natural chip `BitmapData`, prefer `paletteSwapPA` from `getCostume(id, null, -1)` (body if PA empty), exact-RGB remap (same rules as [Import select recolor](#import-select-recolor) `CostumePaletteRecolor.ApplyToBgra`), then bake costume `hue` / `saturation` / `brightness` / `contrast` with `Utils.setColorFilter` into the pixels. Disk `select_src` / `charselect` stay natural. Log: `pa_recolor … via=map-hs` / `[win_stamp] … via=png+base`.

## Generated costumes (beta and 0.9b)

When an expansion has no SWF `costume_data`, no `costumes.json`, and no `costumes.as`, `ensureHueCostumesBackfill` writes `costumes.json`: identity base plus about nine alts using AdjustColor fields only — `hue`, `saturation`, `contrast` (engine `Utils` / `fl.motion.AdjustColor`). Empty `paletteSwap` / `paletteSwapPA` arrays are included so CSS / Ext code that reads `replacements[i]` does not hit #1009. Log: `costumes id=<id> n=10 via=adjust` (0.9b) or `via=adjust-beta` (beta). Do not set `profile` / `author` / `info` — Palette Maker `isCustomCostume` treats those as customs and drops them from the stock strip. After write, `loadExpansionCostumesJson` then `appendExpansionCostumes` merges into `misc.costume_data`. A legacy `costumes.hue.skip` file is ignored for this check. Already-stamped packs are queued with `via=hue` so existing installs get the file without deleting `select_from_head.ok`.

## Preview log

`applyCostumePreview` logs the frame and the art counts. It does not call `PaletteDeep.paintSample`. `paintSample` calls `countRgbHits`, which copies the portrait with `getVector` and walks every pixel for a `hits=` string. The live recolor is `PaletteDeep.replacePaletteDeep` (via ModHost). Engine `Utils.replacePaletteDeep`, `combinePaletteBlocks`, `restoreDeepPaletteOriginals`, and `safeGotoAndStop` are empty stubs so ModHost can own those doors — do not implement them in the engine patch.

## Leftover colors

The pack **Leftover colors get recolored to base** lives in `expansions/mods/leftover_base_recolor`. Packs in that folder are not essential, so F1 can turn this one off. `enabledByDefault` is false. `info.json` has no `enabled` field, so that default is what the toggle starts from.

`LeftoverBase.mergeBlock` copies the active pairs, then appends a base pair when that source is a recolor on the base and not a recolor on the active block. An active pair wins. `LeftoverBase.fillFromBase` runs that merge on `paletteSwap` and `paletteSwapPA`. A costume flagged `base` is left as it is.

On boot the pack calls `LeftoverBase.scan`. That reads `costume_data` and every `Documents/SSF2 Custom Colors/<name>.json`, runs `fixLists`, and writes `leftover_base_recolor/<name>.json` in application storage for each character that gained pairs. The stock half of that JSON replaces `costume_data[name]` for the session. The files in Documents stay as they are. `COSTUME_LIST_MERGE` calls `applyList`, which puts the custom half onto the merged list `getCostume` clones. With the pack off, `onBoot` does not run, so the game keeps the original `costume_data` and the original custom JSON. The log is `[leftover_base] scan chars= fixed=` and `[leftover_base] apply name= customs=`.

`getCostume` still calls the `leftoverBaseRecolor` patch after the clone. That line is in the engine source until **Compile folder** rebuilds `engine2.swf`. The scan does not wait on that swf. Portraits still pass through `CSS_APPLY_COSTUME`.

## Bowser cuff colors

The current Bowser sheet lists nine source colors the older costumes do not. `PaletteDeep.replacePaletteHelper` only replaces a listed pair, so a cuff pixel in one of those colors stays the source color.

| Source | Replacement used for a missing pair |
| --- | --- |
| `6D4811` | Blend of `A36717` and `4F340C` by source brightness |
| `352207` | `4F340C` darkened by the source brightness ratio |
| `605A59`, `3B3635` | `282322` lightened toward white by the source brightness gap |
| `7FFFC5`, `59B88B`, `397D5D`, `193327` | The gray results above, then `282322`, then `000000` |
| `4D97FF` | `006AFF` lightened toward white by the source brightness gap |

A pair that already replaces one of the nine stays. A blank slot, where the replacement still equals the source, is filled when the neighbor was recolored. A block whose pairs are all equal to their sources stays as it is. The fighter block copies `420060`, `A99963`, and `DB00BE` from that costume's portrait block when the fighter is missing them, and takes `180101` from `000000`.

That fill was applied once to `Documents/SSF2 Custom Colors/bowser.json`. The same pairs were written into Color Vault `bowser.as` for each catalog entry whose old palette matched that file. The catalog order stays put. A launch leaves the local file alone when [Online sync](online-sync.md) sees the same vault file size in `localVaultIndexMatches`. Opening the online menu runs `ColorVaultSync.refreshForOnline`.

## Files

| What | Path |
| --- | --- |
| `getCostume` | `SSF2 Shell/data/engine/decompiled/changed/com/mcleodgaming/ssf2/util/ResourceManager.as` |
| `updateColorFilter`, `applyPalette`, `setPaletteSwap` | `SSF2 Shell/data/engine/decompiled/changed/com/mcleodgaming/ssf2/engine/InteractiveSprite.as` |
| `replacePaletteHelper` | `SSF2 Shell Base/shell/src/mods/palette_maker/src/com/mcleodgaming/ssf2/util/PaletteDeep.as` |
| Leftover pack | `SSF2 Shell/expansions/mods/leftover_base_recolor/` |
| Merge | `LeftoverBase.mergeBlock` in that pack's `src/LeftoverBase.as` |
| Fixture | `leftover_base_recolor/fixture` (`LeftoverBaseFixture`) |

`PaletteMakerMod` patches `palette.getCostume` (`ModPatches.PALETTE_GET_COSTUME`). Optional packs live in `expansions/mods`. Essential packs live in `data/ssf2mm`, with source in `src/mods`. Compile from [Where things are](where-things-are.md).

## Check

From `leftover_base_recolor/fixture`, compile with `mxmlc -load-config+=air-config.xml -source-path=. -source-path=../src -output LeftoverBaseFixture.swf LeftoverBaseFixture.as`, then `adl -nodebug LeftoverBaseFixture-app.xml .`. `%APPDATA%\LeftoverBaseFixture\Local Store\leftover-base-fixture.txt` says `OK`. The fixture calls `fixLists` and `applyList`. Those are the functions the boot scan and `COSTUME_LIST_MERGE` call. The original costume object stays unchanged, which is the disabled path.

In the game, turn the pack on from F1. It is off until then. A full quit loads `leftover_base_recolor/mod.swf` and `data/ssf2mm/expansions/mod.swf`. `getMergedCostumeList` runs `COSTUME_LIST_MERGE`. The log `[leftover_base] scan chars= fixed=` has `fixed` above 0 when any costume gained a pair. Pick an alternate whose code skips a base recolor. The portrait and the fighter both use that JSON. A custom color also logs `[leftover_base] apply name= customs=` with a count above 0.

For a beta pack with no SWF `costume_data` and no `costumes.json` (even with a legacy `costumes.hue.skip`), boot writes the list. Log: `costumes id=<id> n=10 via=adjust-beta`. In match, Ext calls that read `getPaletteSwapData().paletteSwapPA.replacements[i]` must not throw #1009.

## Fixed

### Shadow isMephiles #1009 with no costumes

Shadow's SWF registers characters only (no `costume_data`). Backfill used to write `costumes.hue.skip` `not-9b` and skip the list. `getCostume` then left `paletteSwapPA` null, so `shadowExt/isMephiles()` died on `replacements[1]` during dsmash / uair / side-B. Function: `ensureHueCostumesBackfill`. Log: `costumes id=shadow n=10 via=adjust-beta`.

### Workshop `info` labels hid alts on the CSS strip

Symptom: Zero (and other Sandbox) palette alts never showed next to the chip; only base/team. Cause: `costumes.as` sets `info` ("og costume", …); Palette Maker `isCustomCostume` treats `info`/`profile`/`author` as vault customs and drops them from the stock strip. Fix: `WriteUsableCostumesJson` strips those keys from non-metal slots. Log: still `Loaded costumes (N) for mmzero`; strip shows alts without opening customs.

### Zero costumes on the wrong fighter SWF

Symptom: Zero alts picked but body/PA did not recolor. Cause: palette `costumes.json` came from workshop `Zero/data.ssf` while the pack kept a different `mmzero.swf` (other SHA). Exact-RGB remap hit 0 pixels. Fix: install the workshop fighter that matches the costumes (`data.ssf` → `mmzero.swf`). Log: `pa_recolor … hits=` &gt; 0 on a non-base costume.

## References

1. [Where things are](where-things-are.md) — mod folders and the compile command.
2. [Character select portrait](character-select-portrait.md) — how a palette pick paints the portrait the player sees.
3. [Character import](character-import.md) — optional costume dialog before expansion write.
4. [Character assets editor](character-assets-editor.md) — select inject and contain-fit.
5. [CSS select from head PA](css-select-from-head.md) — beta base recolor and 0.9b hue costumes at ensure.
6. [Online sync](online-sync.md) — which costume index other players see online.
