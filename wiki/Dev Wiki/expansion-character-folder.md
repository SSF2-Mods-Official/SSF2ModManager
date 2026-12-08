---
title: Expansion character folder
summary: Target layout for character packs — one info.json, PNGs under assets/, no root select.png or assets.swf.
order: 40
group: Characters
---

# Expansion character folder

## Info

| Expansion character folder |
| --- |
| Normalize | `CharacterFolderNormalize.Apply` |
| Info | `info.json` — display label is **`name` only** (no `displayName` key). Pack id = game id of that name |
| Folder | `SanitizeExpansionFolderName(name)` — spaces kept (`Doctor Eggman`) |
| Fighter | `<display name>.swf` at folder root (`Riku.swf`). `info.id` stays the SWF linkage |
| UI art | `assets/` = `select.png` + `charselect.png` + `series_icon.png` + `classic.png` + `allstar.png`; optional `select_src.png` (stock temp) / `stock.png` / `trophy.png` |
| Announcer | Pack-root `announcer.mp3` (CSS callout); missing → shared [Expansion announcer](expansion-announcer.md) `narrator_expansion` |
| Template | `templates/` — same parts as a full pack (e.g. `hero`); `select.png` = empty donor plate upscaled 8× to 352×352 (bake donor stays 44×44 at `data/ssf2mm/templates/select.png`); no `select_src` when `stock.png` ships |
| Related | [Manage Mods](manage-mods.md), [CSS select from head PA](css-select-from-head.md), [0.9b characters and stages](v09b-compat.md) |

A character pack folder keeps metadata in **one** `info.json`. CSS / icon sidecars live under `assets/`. Root `select.png`, `series_icon.svg` / `series_icon.png`, and `css_meta.json` are legacy.

## Contents

1. [Target layout](#target-layout)
2. [Assets table](#assets-table)
3. [How it works](#how-it-works)
4. [Not yet](#not-yet)
5. [Check](#check)
6. [Fixed](#fixed)
7. [References](#references)

## Target layout

```
expansions/character/<Folder>/
  <id>.swf
  announcer.mp3      # optional CSS callout
  info.json          # name, creator, …, id (= game id of name), selectFromHead, …
  costumes.json
  assets/            # see Assets table
  FLA/               # only when the user asks for FLA
```

`info.json` `name` is the chip label and the source for folder + pack id + fighter SWF basename. Folder keeps spaces; id/SWF replace non-alnum with `_`. Do **not** keep `name.txt`, `select_from_head.ok`, `costumes.hue.skip`, `css_meta.json`, `displayName` on `info.json`, or `assets.swf(.ssf2mm.bak)`. Select-from-head stamp is `info.json` `selectFromHead`. Engine `Stats` still has a `displayName` field in memory — that value is loaded from `info.json` `name`. SymbolClass exports (e.g. `Silver` inside `silverth.swf`) are not the pack id.

## Litter

| File | Why it appeared | Keep? |
| --- | --- | --- |
| `css_meta.json` | Old CSS sidecar; writers must use `info.json` | No — normalize deletes |
| `classic.json` | Legacy Classic route; migrate into `info.json` `classicMode` | No — normalize migrates then deletes |
| `*.swf.bak-pre-ssf2event` | Backup written by an older merge | No — `DeleteMergeFiles` removes it |
| `.ssf2event-merged` | Marker from an older merge | No — `DeleteMergeFiles` removes it. A second merge sees `StubMain` in the SWF |

## Assets table

Portrait slots (`cssp`, `classic`, `allstar`, trophy, …) all load `charselect.png` and place it with `info.json` `portraits.*`. Stock icons use `stock.png` when present; otherwise `select_src.png` is the **stock temp** (never plated `select.png`).

| File | Role | Required |
| --- | --- | --- |
| `select.png` | CSS chip (`select` / `event`) — baked nameplate + PA in mask | yes |
| `charselect.png` | Full player-box PA; source for map / All-Star / results / chip crop | yes |
| `classic.png` | Classic win-screen stamp (PA on PA-sampled gradient) | stamp fills |
| `allstar.png` | All-Star win-screen stamp (same layout, warmer bias) | stamp fills |
| `series_icon.png` | Series badge ([Series icon](series-icon.md)) — 8× raster of the fighter symbol | yes when known |
| `select_src.png` | Natural PA source; also **stock temp** when `stock.png` is absent | keep |
| `stock.png` | Real stock icon | optional |
| `trophy.png` | In-match [Trophy Stand](https://mcleodgaming.fandom.com/wiki/Trophy) figure when this fighter is captured | optional — if missing, first capture bakes a mid-taunt frame into this file |
| `announcer.mp3` | Pack-root CSS callout | optional |
| `cssp.png` | Legacy twin of charselect — same PA | no — delete |

`info.json` `portraits` (placement; edited by [Classic clear preview](classic-clear-preview.md)):

| Key | Used by |
| --- | --- |
| `bounds` | Bust crop in charselect space → chip bake |
| `select` | PA x/y/scale inside the select mask |
| `classicMap` | Classic map countdown PA — default `{x:0,y:-138,scale:1}` when missing |
| `allstar` | All-Star rest-area PA |
| `results` | Shared Classic/All-Star results / trophy PA — default `{x:0,y:-83,scale:1.75}` when missing |

`info.json` `classicMode` (optional Classic route; edited by JUMP Classic route — see [Classic Mode XP](classic-mode-xp.md)). Omit for a name-based vanilla cast route.

Chip label and select-from-head stamp stay on `info.json` `name` / `selectFromHead`. Keep `classic.png` / `allstar.png` as [win-screen PA stamps](win-screen-stamp.md). Do **not** keep `cssp.png` or `icon.png` once charselect+select exist — `cssp` is a leftover duplicate of the same PA. Keep `select_src.png` and optional `stock.png`.

## How it works

| Function | What it does | Log |
| --- | --- | --- |
| `CharacterFolderNormalize.PlaceDownloaded` | Download install. Folder and fighter SWF are the display name. Copies the mod's `assets/` into the pack. Deletes `.ssf2event-merged` and `*.bak-pre-ssf2event`. | `[charfolder] download folder=` |
| `CharacterFolderNormalize.Apply` | Merges `css_meta` / `displayName` into `info.json` `name`, migrates `classic.json` → `classicMode`, parks root art, fills missing PNGs, deletes litter, drops `assets.swf` when select exists. **UpgradePlaceholderNameFromSwf**: when `name` is missing or exactly the pack id (`gohan`), set `name` from fighter SWF `displayName` (`Gohan`). Then **AlignFromDisplayName**: folder and fighter SWF from `name`; `info.id` stays SWF `register("id")` when that linkage is real (not `data`). Never invent `Black_Len` while the SWF still says `len`. | `[charfolder] normalize id=` / `[charfolder] name id= via=swf` / `[charfolder] align id=` `via=swf\|name` |
| `ExpansionFolderUi.tryFolderAssetMC` (`stock`) | `stock.png` wins; else `select_src.png` as stock temp (cached as `stock_temp`, never as `stock`). Never plated `select.png`. `select`/`charselect` decode also warms `select_src` so match HUD does not miss. | `via=stock.png` / `via=select_src.png (stock temp)` |
| `ExpansionFolderUi.tryFolderAssetMC` (`classic` / PA slots) | Map / All-Star / results / cssp / trophy reuse `charselect`; if that file is still decoding, warm `select_src` interim. Never plated `select.png`. | `via=charselect.png` / `via=select_src.png (classic warm)` |
| `ExpansionPortraitResources.refreshClassicMapPa` | After `charselect`/`select_src` COMPLETE, re-`updateCharPA` on live `menu_classic_mode` slots for that id (clears sad `placeholder_classic`). | `[real_expansions] map pa refresh id=` |
| `ExpansionPortraitResources.refreshMatchStockIcons` | After `select_src` lands, re-`updateCharacterStats({seriesIcon})` so `redrawHealthBox` / `updateLivesDisplay` fetch `_stock` again. | `stock refresh id=` |
| `wrapStockBitmapData` / `bitmapDataToStockTempMC` | Target box is `FALLBACK_STOCK_SIZE` (60 ≈ 2.5× old 24). Do not take `random_stock` getBounds (~empty 80 or tiny 24). Real `stock.png` and stock temp copy into a transparent `BitmapData` (alpha stays clear, not black). Large `select_src` stock temp: opaque-trim, head square, cover-fit. | `stock temp via=select_src size=60x60` |
| `ExpansionInfo.FillMissing` | Writes empty fields only — shipped `info.json` wins. Keys: `name`, `creator`, `description`, `download`, `hash`, `gamebanana`, `youtube`, `id`, `seriesIcon`, `credits`, `selectFromHead`. Never writes `displayName`. | `[expinfo] fill id=` |
| `ExpansionCssSidecars.writeExpansionCssSidecars` | Merges `name` / `seriesIcon` / `id` into `info.json`. Does **not** create `css_meta.json`. | `[ResourceManager] Wrote …/info.json` |
| `ExpansionInfo.ContentHash` | SHA-256 of the primary fighter/stage SWF (hex). Used for online identity. | — |
| `InstallExpansionFromTemplate` | Copies the template, drops template fighter SWFs, installs `<id>.swf`, writes `info.json`. Does **not** copy or create `assets.swf` / `assets_<id>.swf`. | — |
| Game readers | Prefer `info.json` for name / `selectFromHead` / former css_meta keys. Folder PNGs under `assets/` win when stamped. | — |
| `Item.forceAttack` (trophystand `attack_*`) | After stock Trophy Stand plays a pose frame, door `expansions.trophyStandPose` paints pack art onto `stance.stand` | `[real_expansions] trophy stand id=<id> via=trophy.png\|taunt\|charselect` |
| `ExpansionFolderUi` slot `trophy` | Loads `assets/trophy.png` into the folder PNG cache | — |
| `ExpansionTrophyStand.pose` / `paintStand` / `rasterClip` | Live foe mid-taunt first; else `trophy.png`; else library/domain mid-taunt; else `charselect.png`. `fighterClip`: pack id / CapCase; Beta `get{id}` / `characters` or 0.9b `getChar1` linkage; domain `new` if needed. `trimOpaque` after draw. Paint: scale 1.35, Y 41. | `trophy stand id= via=` |
| `ExpansionTrophyStand.recolorForCaptive` | Next tick after stock `setPaletteSwapData` / `stand.filters`: exact-RGB map from `foe.getPaletteSwapData()` (body), then bake `foe.getMC().filters` (hue/sat AdjustColor) into the Bitmap — same treatment stock gives vanilla poses ([Costume recolor](costume-recolor.md)). Does not rewrite `trophy.png`. | `trophy costume id= hits= filt=` |
| `ExpansionTrophyStand.bakeIfMissing` | During CSS capture, before dispose: if `assets/trophy.png` is missing, mid-taunt (else charselect) while the fighter SWF is still loaded | `[real_expansions] trophy bake write id=` |
| `ExpansionTrophyStand.bakeAllMissing` | After CSS hydrate: packs still missing `trophy.png` → load SWF, mid-taunt via linkage clip; `charselect` only if taunt miss | `[real_expansions] trophy bake n=…` / `trophy bake write id=` |

A download that already includes `info.json` keeps its values. Install only fills blanks (creator / description from GameBanana or Archive, `download` URL, `hash`).

Stock Trophy Stand looks up `attack_<statsName>` on the item SWF; expansion ids miss and use `attack_default`. The door replaces that generic figure with the pack sprite. Stock then copies the captive’s `getPaletteSwapData()` and `getMC().filters` onto `stance.stand`; expansion paint does the same into the Bitmap next tick (palette pairs and/or hue filters). Boot `bakeAllMissing` fills natural `trophy.png` only. Classic/All-Star menu `classic_trophy` still uses `charselect.png` + `portraits.*` — different from this in-match item.

## Not yet

- Live `ExpansionPortraitLayout` on every map/rest/results path (previewer save lands first)
- Character assets editor / template stub that authors `trophy.png`

`cssp.png` is a leftover twin of the player-box PA. Stock SSF2 had separate cssp vs charselect linkages; expansions bake the same PA into both. Once `charselect.png` exists, normalize deletes `cssp.png` — the game loads `charselect.png` for that slot.

## Check

After normalize, `assets/` has `select.png`, `charselect.png`, `series_icon.png`, plus kept `select_src.png` / optional `stock.png`. After Shell boot, packs should also have `trophy.png` (`trophy bake n=`). Capture → `[real_expansions] trophy stand id=<id> via=trophy.png`.

## Fixed

### Location doubled `expansions/character/`

- Symptom: Expansion fighters failed to load (`ensureResourcesLoaded failed`); cylinders in match. Stages still worked.
- Function: `Resource.Location` / `oneMappedFileExists` prepended `expansions/character/` onto paths that already started with `expansions/character/…`, so the loader hit `expansions/character/character/…`.
- Log: `Loaded:  <id>` for the fighter SWF (not only `Started loading` / `Removed`).

### CSS preload skipped `validateResource` / `v09b.characters`

- Symptom: Pick a 9b on CSS (sprite preview / ensure), then start a match — `Started loading` then `Removed` with no `Loaded:` / no `[v09b] characters id=`; cylinders or broken spawn. A cold match without CSS preload still logged `[v09b] characters`.
- Function: `ExpansionCharacterPacks.registerLoadedResource` (from `ModHost.ensureResourcesLoaded`) parked the SWF in `resourcesHash` without `ResourceManager.validateResource`. Match multimode `Resource.load` no-ops when already loaded, so the old handleLoaded → validate → `v09b.characters` path never ran.
- Log: After CSS pick, `[v09b] characters id=<id>` (and `expansion stats id=<id> via=patch`) before the match `Started loading` line.

### Stock temp sized to empty random_stock bounds

- Symptom: Match HUD stock icons huge / wrong; log `stock temp via=select_src size=84x86` then `via=assets/stock.png` with no `stock.png` on disk.
- Function: `wrapStockBitmapData` used `random_stock.width` (~empty 84×86). `preloadPack` / `ensureLoading` put `select_src` into the `stock` cache and labeled it `stock.png`.
- Log: `stock temp via=select_src size=` matching `FALLBACK_STOCK_SIZE` and `via=select_src.png (stock temp)` when no `stock.png`.

### Stock icons too small / real stock.png alpha black

- Symptom: Expansion HUD stocks looked tiny after the 24px fit; packs with real `stock.png` showed black where PNG alpha should be clear.
- Function: `wrapStockBitmapData` kept `random_stock`’s ~24px box instead of `STOCK_BOX_SIZE` 60 (expansions inlines old `ResourceManager` consts). Loader `bitmapData` for PNG was used without copying into a `transparent` buffer before fit.
- Log: `stock temp via=select_src size=60x60`; real stock `via=stock.png` with no black fringe in the HUD.

### Classic map showed select.png chip for expansions

- Symptom: Live Classic map / JUMP map PA for expansion chars used the plated CSS chip instead of the full PA.
- Function: `tryFolderAssetMC` — when the `classic` slot cache was cold it fell back to warm `select.png`.
- Log: `folder UI HIT <id>_classic via=assets/charselect.png` (not `via=assets/select.png`).

### Classic map sad face for expansion foes not yet warmed

- Symptom: Map theme PA for expansion characters that have not been on CSS yet shows `placeholder_classic` (sad face).
- Function: `resolveLibraryMC` waited on cold `charselect` and returned null; `updateCharPA` caught that and parked the placeholder; COMPLETE never refilled the slot.
- Fix: interim `select_src` while `charselect` decodes; `refreshClassicMapPa` on COMPLETE re-runs `updateCharPA`.
- Log: `map pa refresh id=<id> n=` / `via=select_src.png (classic warm)` then `via=charselect.png`.

### Classic map question marks (`Variable flash is not defined`)

- Symptom: Classic map foes showed `?` stock; log `stock.png decode failed … Error #1065: Variable flash is not defined`.
- Function: Alpha copy used `new flash.geom.Point` inside the expansions SWF; runtime looks up package `flash` as a timeline variable. Use imported `Point`.
- Log: `Loaded expansion stock.png for <id>` / `folder UI HIT <id>_stock via=` — no `Variable flash`.

### Assets wipe recreates select but not trophy.png

- Symptom: Delete `assets/`, boot recreates select/charselect/classic/allstar/series_icon; `trophy.png` stays missing.
- Function: `captureAndDisposeExpansionCss` stamped select then disposed the SWF; boot `bakeAllMissing` re-ensure often never finished a write after that dispose. Bake trophy in capture via `bakeIfMissing` before dispose.
- Log: `[real_expansions] trophy bake write id=<id> via=taunt|charselect` on the same hydrate as select stamp.

### Match HUD skipped select_src stock temp

- Symptom: Packs with `assets/select_src.png` and no `stock.png` (e.g. Doctor Eggman) showed lives text / smash symbol instead of a face stock.
- Function: Without boot `preloadPack`, `select_src` was never decoded until a stock request; that request missed (`loadBytes` async) and `updateLivesDisplay` returned early. `tryRealExpansionFolderStockMC` also looked under `expansions/character/<id>` with underscores (`Doctor_Eggman`) instead of the spaced folder. Warm `select_src` when select/charselect decode; on COMPLETE call `refreshMatchStockIcons`; folder stock goes through `tryFolderAssetMC`.
- Log: `folder UI HIT <id>_stock via=assets/select_src.png (stock temp)` then `stock refresh id=<id>` when a match was already up.

### Align invented id away from SWF register (Black Len)

- Symptom: Folder rename / `info.id=Black_Len` / `Black_Len.swf` but CSS never listed Len; GUID sync requires `register("id") == mapped.ID` (`len`).
- Function: `AlignFromDisplayName` — pack id from SWF linkage when non-generic; folder still follows display `name`.
- Log: `[charfolder] align id=len via=swf` / `[real_expansions] auto-register len`.

## References

1. [Manage Mods](manage-mods.md) — preview uses `assets/select.png`.
2. [Classic Mode XP](classic-mode-xp.md) — `classicMode` on `info.json`.
3. [CSS select from head PA](css-select-from-head.md) — stamp + `portraits.bounds`.
4. [Classic clear preview](classic-clear-preview.md) — JUMP edit/save of `portraits` / `classicMode`.
5. [GameBanana installs](gamebanana-installs.md) — `gamebanana` on info.json.
6. [CSS sprite preview](css-sprite-preview.md) — fighter sprite / TAUNT playground.
7. [0.9b characters and stages](v09b-compat.md) — 0.9b Ext capture helpers for Trophy Stand.
