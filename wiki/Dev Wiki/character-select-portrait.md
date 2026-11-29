---
title: Character select portrait
summary: The player-box portrait is the uncropped PA (_charselect / select_src), not the CSS chip select.png. A palette costume recolors that clip in place.
order: 20
group: Characters
---

# Character select portrait

## Info

| Character select portrait |
| --- |
| Portrait clip | `mc` under `pic` (engine); palette preview also uses `mc_pa` |
| Grid chip | `{id}_select` → `assets/select.png` (cropped plate) |
| Player-box PA | `{id}_charselect` → `assets/charselect.png` (**unmasked** head; not `select_src` / not chip) |
| PA top max | `CSS_PA_TOP_MAX` = **−88** — charselect PNG **top snaps** to this Y (Flash Y down) |
| Thin PA | If `charselect` PNG height/width ≥ **1.75**, fit scale × **1.25** (Sakura-thin) |
| Slide | `ExpansionPortraitResources.armCssPaSlide` on ADDED_TO_STAGE |
| Clear | `CharacterSelectMenu.removePic` |
| Confirm | `CostumeSelectorDisplay.applyCssCostumePick` |
| Menu | `cssMenuForPick` |
| PA X | Opaque art mid-X → local **0** (`centerCssPaOpaqueX`) |
| Log | `[palette_maker] costume apply game=` / `[real_expansions] folder UI HIT …_charselect` / `[real_expansions] css pa y=` `x=` |
| Related | [Costume recolor](costume-recolor.md), [CSS select from head PA](css-select-from-head.md) |

`changePic` loads `{stats}_charselect` into the player box. The roster chip uses `{stats}_select`. Those are different files.

## Contents

1. [How a pick paints](#how-a-pick-paints)
2. [Expansion player-box PA](#expansion-player-box-pa)
3. [Functions](#functions)
4. [Files](#files)
5. [Rebuild](#rebuild)
6. [Check](#check)
7. [Fixed](#fixed)
8. [References](#references)

## How a pick paints

`CharacterSelectMenu.removePic` removes the child named `mc_pa`, and the child named `mc`, when a port is cleared.

A tile click logs `[palette_maker] costume confirm idx=`. When `m_cssPick` is set, that click calls `applyCssCostumePick` and does not call `onClickContainer`. `cssMenuForPick` uses `CurrentCharacterSelectMenu` when that menu has `changePic` and a match, and otherwise uses the menu stored by `noteCssMenu`.

`applyCssCostumePick` writes `[palette_maker] costume apply game=` with `live=1` when the chosen menu is the stored menu and not the current one. It sets `settings.costume`, logs `[palette_maker] costume replay enter`, and calls `changePic`. A throw while reading the menu logs `[palette_maker] costume gate fail`.

## Expansion player-box PA

[CSS select from head PA](css-select-from-head.md) writes masked `select.png` + `select_src.png`, and `assets/charselect.png` for the player box. The player box prefers `charselect.png`; `select_src` is only used when that file is missing. `placeCssPa` centers opaque art on **X**, then folder Y nudge (engine −12 plus **−16**), then `clampCssPaTop` snaps the top to **−88**. Runs for folder PNGs and for `assets.swf` / donor `_charselect` clips. Log: `css pa y=` `x=` / `folder UI HIT …_charselect via=assets/charselect.png`.

## Functions

| Function | What it does | Log |
| --- | --- | --- |
| `CharacterSelectMenu.removePic` | Removes `mc_pa` and `mc` when a port is cleared. | None |
| `CharacterSelectMenu.changePic` | Loads `_charselect` into `pic` as `mc`. | None |
| `ExpansionFolderUi.tryFolderAssetMC(…, "charselect")` | Loads `assets/charselect.png` first; `select_src.png` only if that file is absent. First pick may miss while `loadBytes` runs. | `[real_expansions] folder UI HIT …_charselect via=assets/charselect.png` |
| `ExpansionFolderUi.warmCssRoster` | After UI load / CSS show: kick `select`+`charselect` decode for mapping-row pack ids (cap 120). | `[real_expansions] css warm n=` |
| `ExpansionFolderUi.loadSlot` COMPLETE | After `charselect` (or `select_src` filling it) lands in cache, calls `refreshCssPortraitIfSelected`. After `select`, calls `refreshCssSelectIcon`. | `[real_expansions] css pa refresh id=` / `css select refresh id=` |
| `ExpansionPortraitResources.refreshCssPortraitIfSelected` | Re-`changePic` for each port on the **on-screen** CSS menu whose `character` matches the pack (not only `CurrentCharacterSelectMenu`). | `[real_expansions] css pa refresh id=` |
| `ExpansionPortraitResources.placeCssPa` | Centers opaque X, folder Y nudge, snaps top to −88, arms the slide. | `[real_expansions] css pa y=<y> top=<top> x=<x> id=` |
| `ExpansionPortraitResources.centerCssPaOpaqueX` | Bitmap / bounds mid-X → local 0 so uneven PNG padding does not sit off-center. | Same `css pa` line (`x=`) |
| `ExpansionPortraitResources.clampCssPaTop` | Snaps the PA top to −88 (up or down). | Same `css pa y=` line (`top=` ≈ −88) |
| `ExpansionPortraitResources.armCssPaSlide` | On ADDED_TO_STAGE, slides only when under CSS player-box `pic` (not costume-selector `ph`). | `[real_expansions] css pa slide start masks=` / `css pa slide skip via=not-pic` |
| `cssMenuForPick` | Uses the current menu when it has a match, otherwise the menu from `noteCssMenu`. | None |
| `applyCssCostumePick` | Sets the slot costume and calls `changePic` on that menu. | `[palette_maker] costume apply game=` |

## Files

| What | Path |
| --- | --- |
| Clear / changePic | `SSF2 Shell Base/patches/engine2/patches/com/mcleodgaming/ssf2/menus/CharacterSelectMenu.as.patch` |
| Folder PNG slots | `SSF2 Shell Base/shell/src/mods/expansions/src/com/mcleodgaming/ssf2/util/ExpansionFolderUi.as` |
| Charselect + slide | `SSF2 Shell Base/shell/src/mods/expansions/src/com/mcleodgaming/ssf2/util/ExpansionPortraitResources.as` |
| Ensure putBd | `SSF2 Shell Base/shell/src/mods/expansions/src/com/mcleodgaming/ssf2/util/ExpansionSelectFromHead.as` |
| Confirm | `SSF2 Shell Base/shell/src/mods/palette_maker/src/com/sbxmod/paletteMaker/CostumeSelectorDisplay.as` |

## Rebuild

```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" expansions
```

Full quit so `Build/data/ssf2mm/expansions/mod.swf` reloads. Already-stamped packs need no rebake — `select_src.png` is enough.

## Check

Full quit, relaunch, pick Eggman / Mordecai on CSS. Player box shows the full head (not the blue plate chip). Log: `folder UI HIT fox4_charselect via=assets/select_src.png` and `css pa slide`. Roster chips still use `select.png`.

## Fixed

### Player box showed select.png chip

Symptom: picking an expansion put the small plated CSS chip in the large player port.

Function: `ExpansionFolderUi.tryFolderAssetMC` fell back to `select` when `charselect` was missing.

Log line: `[real_expansions] folder UI HIT …_select` on a player-box pick (wrong). After fix: `…_charselect via=assets/select_src.png`.

### Expansion PA stuck out above the player box

Symptom: unmasked folder charselect heads sat above the CSS player port after masks were cleared.

Function: `placeCssPa` / `clampCssPaTop` — nudge still −28, then top clamped to −88. `cssPaTop` is `mc.y + getBounds(mc).y` (unparented). Donor clips call `placeCssPa` only when folder PNG is missing.

Log: `[real_expansions] css pa y=` with `top=` at or below −88 when the clamp ran.

### Player box used select_src / assets.swf instead of charselect.png

Symptom: packs with `assets/charselect.png` still showed the plated `select_src` crop or the `assets.swf` clip; clamp then pushed every PA too low.

Function: `tryFolderAssetMC` / `loadSlot` — do not alias `select_src` into the charselect cache when `charselect.png` exists; do not fall through to `assets.swf` while that PNG is decoding.

Log: `folder UI HIT …_charselect via=assets/charselect.png`.

### Palette menu slid in once per expansion costume

Symptom: opening the costume strip for an expansion replayed the player-box PA slide on every tile. Vanilla tiles do not slide.

Function: `onCssPaAdded` / `cssPaUnderPlayerBox` — `placeCssPa` still arms ADDED_TO_STAGE for every folder `_charselect`, but the tween runs only when an ancestor is named `pic`. Costume-selector `ph` (and other hosts) log skip.

Log: `[real_expansions] css pa slide skip via=not-pic` while building the strip; one `css pa slide start` when the player box changes.

### Expansion thumbnail sat off-center in the player box

Symptom: folder charselect faces looked left or right of the port when the PNG had uneven transparent padding.

Function: `centerCssPaOpaqueX` inside `placeCssPa` — opaque `getColorBoundsRect` mid-X at local 0 (bitmap child), else wrap bounds.

Log: `[real_expansions] css pa … x=` near 0 after the shift (bitmap `x` carries the offset when the wrap stays at 0).

### Thumbnail still wrong after opaque-X (debug)

Symptom: user still sees expansion CSS thumbnail in the wrong spot after `centerCssPaOpaqueX`.

Logs: grid `select` was already `box=-21,-21,42,42`. The miss was the **series badge** — see [Series icon](series-icon.md) (`blit=0,0` → center).

### Disposed folder cache BD → Mario / rand_mc

Symptom: Gohan CSS PA showed Mario after win-stamp base paint. Cause: stamp disposed the cached `charselect` BD. Fix: [Win screen stamp](win-screen-stamp.md) keeps the cache; `tryFolderAssetMC` reloads when `bd.width` throws `#2015`.

Log: `tile pa via=charselect id=gohan` (not `via=rand`).

### Expansion PA empty until second pick

Symptom: first CSS click on an expansion left the player box blank or wrong; second click showed `charselect.png`.

Function: `loadBytes` is async; without boot `preloadPack`, the first `tryFolderAssetMC` misses cache. `loadSlot` COMPLETE now calls `refreshCssPortraitIfSelected` so `changePic` runs again when the PNG is ready.

Log: `[real_expansions] css pa refresh id=<pack>` after the first pick (then `folder UI HIT …_charselect`).

### Training CSS PA empty until second pick (versus already fine)

Symptom: same blank first pick on **Training** CSS for expansion packs; Versus already refreshed.

Function: `refreshCssPortraitIfSelected` only used `MenuController.CurrentCharacterSelectMenu`. That field is set when a CSS menu is **first created**, so after Versus then Training it can still point at the off-screen VS menu — refresh no-ops. It now uses `noteLiveCssMenu` from MENU_SHOW (never `trainingMenu`/`classicMenu` getters — those construct and Not Respond at roster scale).

Log: `[real_expansions] css pa refresh id=<pack> ports=` on the first Training pick when decode finishes.

### Roster-scale: announcer OK, PA stuck on Mario

Symptom: After index light-register, first expansion pick played the callout but the player box stayed Mario.

Function: PA refresh had been narrowed to `CurrentCharacterSelectMenu` only (to avoid heavy getters), so COMPLETE never re-painted the live VS ports. `noteLiveCssMenu` + `ExpansionPickReady.whenSlotReady` restore refresh without those getters.

Log: `[real_expansions] css pa refresh id=<pack> ports=` after first pick.

## References

1. [Where things are](where-things-are.md) — the compile command, and that a running game keeps the old swf.
2. [Costume recolor](costume-recolor.md) — `paletteSwap` and the base costume.
3. [CSS select from head PA](css-select-from-head.md) — `select_src` vs `select` bake.
