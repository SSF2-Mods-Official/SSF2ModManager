---
title: CSS select from head PA
summary: On first expansion CSS capture, the expansions mod draws linkage_head PA into the donor select.png blue plate and writes assets/select.png — no JPEXS, no engine2 patch.
order: 73
group: Characters
---

# CSS select from head PA

## Info

| CSS select from head PA |
| --- |
| Ensure | `ExpansionSelectFromHead.ensureFromResource` |
| Pack folder | Real folder via `s_packFolders` / sanitized-name scan (not only `character/<packId>`) |
| PA linkage | `select_src` / `select.png` from SWF head (mask kept). **`select.png` never uses `charselect.png`** |
| Keep charselect | If `assets/charselect.png` exists → do not overwrite (player box + [classic/allstar](win-screen-stamp.md)). If missing → normal SWF unmask write. Log: `charselect keep` |
| Beta recolor | `select.png`: `paintChipExactMap(select_src)` → plate. Classic/allstar: `paintChipExactMap(charselect)`. Disk naturals stay natural |
| 0.9b costumes | Missing `costumes.json` → ~10 AdjustColor slots (`hue` / `saturation` / `contrast`; no paletteSwap) |
| PA raster | `drawDisplay` at `PA_DRAW_SCALE` (8) → masked `select_src`; that bitmap is base-recolored into `select.png` |
| PA frame | `trimSparseEdges` drops low-density strips (swords); opaque art **cover**-fits the plate (fills sides; centered; no extra `PA_ZOOM`) |
| Nameplate | Baked into `select.png` at ensure (`paintNameplate`) — CSS loads folder PNG only |
| Nameplate font | Device **Franklin Gothic Demi**; max size **8** at donor 44px scale (`8 × chip/44` on bake), then shrink-to-fit width |
| Nameplate wrap | Long two-word names: first word / rest when overflow or letters≥12; **skip** if first word is under **4** letters. Fixed-width centered `TextField` in full **13px** bar; largest size with width safety pad (no clipped N/O) |
| Thin PA zoom | Player-box fit only: if PA height/width ≥ **1.75**, extra **×1.25** (Sakura-thin). Chip plate uses cover without `PA_ZOOM` |
| Output chip | Donor × `CHIP_SCALE` (**8 → 352×352**); nearest chrome; smooth PA into plate |
| Output | `select.png` (bust from charselect + `portraits.bounds` / `portraits.select`) + **`charselect.png`**; stamp on `info.json` (`name`, `selectFromHead`, `portraits.bounds`). No `select_src.png` |
| Select bust | Align masked `select_src` onto `charselect.png` to find the head; crop that rect from charselect (no hex corners) |
| Player box | Loads unmasked `assets/charselect.png` — see [Character select portrait](character-select-portrait.md) |
| Donor chrome | `data/ssf2mm/expansions/select.png` (not under `expansions/character/`) |
| Related | [Character import](character-import.md), [Where things are](where-things-are.md), [Character select portrait](character-select-portrait.md) |

First CSS capture rasters `<id>_head` at 8×, trims sparse weapon edges, cover-fits opaque PA into the light-blue plate (centered, fills sides), bakes the name into `select.png`. Stamped packs resolve from that folder PNG only (no live TextField, no `assets.swf`). Donor chip chrome lives at `data/ssf2mm/expansions/select.png` — there is no `_ui_tpl_donor` character folder.

## Contents

1. [How it works](#how-it-works)
2. [Files](#files)
3. [Rebuild](#rebuild)
4. [Check](#check)
5. [Fixed](#fixed)
6. [References](#references)

## How it works

`hydrateAndExtractExpansionCss` force-loads packs missing the stamp. `ensureFromResource` resolves the real pack folder, rasters the head, frames it, writes PNGs + stamp. CSS uses `ExpansionFolderUi.tryFolderAssetMC` for stamped select/event.

| Function | What it does | Log line |
| --- | --- | --- |
| `hydrateAndExtractExpansionCss` | Queue packs missing the stamp; under [Soft extract](soft-extract.md) only the job character ids | `[real_expansions] select_from_head queue id=<id>` / `via=extract` |
| `loadExtractCharsOneByOne` | Load one resolved resource, stamp, unload. A later job id that resolves to a resource already loaded this pass does not call `ensureResourcesLoaded` again | `select_from_head skip reload id=` |
| `ExpansionSelectFromHead.packFolder` | `s_packFolders` path or scan sanitized folder name | — |
| `ExpansionSelectFromHead.drawDisplayChip` | Masked head raster for `select_src` (hex crop). clipDepth → `rasterWithoutClipDepth`. | `via=chip` / `via=chip-noclip` |
| `ExpansionSelectFromHead.cropBustFromCharselect` | Template-match `select_src` onto `charselect` and crop that unmasked rect for `select.png`. Reject `scale < 0.5` or crop area &lt; 35% of chip (false local hit → huge pixels) → fall back to chip PA | `bust via=charselect …` / `bust via=fail …` |
| `ExpansionSelectFromHead.bustFromFolder` | Same match from disk PNGs; [0.9b FS cutin](v09b-compat.md) frames that bust in the triangle | `bust via=charselect …` / `fs cutin … via=bust` |
| `ExpansionSelectBake.paintChipExactMap` | Clone natural bust → exact-RGB `paletteSwapPA` → `Utils.setColorFilter` hue/sat bake. Used for `select.png` (`ExpansionSelectFromHead`) and for `classic.png` / `allstar.png` (`ExpansionWinStamp`). | `pa_recolor … via=map-hs` / `via=chip-map-hs` / `[win_stamp] … via=png+base` |
| `ExpansionSelectFromHead.drawDisplayCharselect` | Try layer-delete raster first (usual winner). Only if that fails the size/art check, run masked + flat fallbacks. Same pixels when layer wins; fewer 8× draws when it does. | `layer-delete …` / `via=charselect-unmask-layer` / `via=charselect-unmask-flat` / `via=charselect-fast-layer` |
| `ExpansionSelectFromHead.trimSparseEdges` | Shrink low-density edge strips (weapon tips) | — |
| `ExpansionSelectFromHead.resolveDisplayName` | Label for chip + `Stats.DisplayName`: `info.json` `name` when it is not just the pack id; else SWF `cData.displayName` (URL-decoded); else Stats; else id. Upgrades placeholder `info.json` `name` and `Stats.writeStats`. | `select_from_head … label=` |
| `ExpansionSelectFromHead.ensureDisplayName` | Same resolve on every CSS hydrate load (not only hue backfill) so stamped packs get `Gohan` without rebaking select. | — |
| `CharacterFolderNormalize.UpgradePlaceholderNameFromSwf` | Manage Mods / import normalize: disk `info.json` `name` from SWF when it was the linkage id. | `[charfolder] name id= via=swf` |
| `ExpansionSelectFromHead.isPlaceholderDisplayName` | Same string as pack id (incl. case) is a placeholder. Alnum-equal with only casing change keeps (`Gohan` vs `gohan`). Space or hyphen keeps (`Spider-Man`). Underscored same letters drop (`Spider_Man`) | — |
| `ExpansionSelectFromHead.paintNameplate` | Uppercase; `_` → space; wrap long two-word names | — |
| `ExpansionSelectFromHead.compositeChip` | Cover opaque PA bounds in plate, centered (fills sides; no `PA_ZOOM`) | `frame cover plate=… art=…` |
| `ExpansionPortraitResources.bitmapDataToFittedMC` | Fit PNG to target; thin PA ×1.25 | — |
| `ExpansionSelectFromHead.readThumbnailLinkage` | Beta: `Main` / Resource `getProp("characters")`; 0.9b: `getChar1()` | `[real_expansions] select_from_head thumbnail … via=getProp\|getChar1\|main` |
| `ExpansionSelectFromHead.resolvePortraitClip` | Prefer that thumbnail linkage, then `_head` fallbacks; skip names already empty | `[real_expansions] select_from_head pa_src … via=thumbnail` |
| `ExpansionSelectFromHead.needsHueCostumes` / `ensureHueCostumesBackfill` | Write AdjustColor slots only when no usable list in memory **and** no on-disk `costumes.json` / `.as`; **keep** on-disk palette `costumes.json` (Sandbox workshop). [Soft extract](soft-extract.md) writes the same AdjustColor JSON when Flash bake was skipped | `costumes id= keep=palette` / `via=adjust` / `[soft_extract] hue costumes` |
| `queueHueCostumeMissingFromDisk` | Hydrate queues those packs even when select stamp exists | `[real_expansions] select_from_head queue id=… via=hue` |
| `ExpansionSelectFromHead.hasStamp` | True only when `info.json` `selectFromHead` (or legacy `assets/select_from_head.ok`) **and** `assets/select.png` is exactly 352×352 (the 44×8 plate). FMC `{id}_select` sprites are not the chip — Frieza 715×959 and Knuckles 134×205 both rebake. | — |
| Boot hydrate queue | Queue only packs **missing** the select stamp (or missing hue `costumes.json`). Stamped packs are **not** force-loaded only to capture `series_icon.png`. Queue id prefers the ModHost-registered name (folder sanitize / soft-extract job), not a mismatched SWF linkage in `info.id` (e.g. `Dio_Brando` not `diojx`). | `select_from_head queue empty` / `via=scan` / `via=hue` |
| `ExpansionCostumeResources.ensureLoadedForPack` | Load pack `costumes.json` under `info.id` + folder alias **before** select bake so `getCostume` has palettes | `[ResourceManager] Loaded costumes (N) for <id>` |
| `SandboxRenderPa.InstallFromWorkshop` | Workshop `render.png` → trimmed `assets/charselect.png` only | `[render_pa] id= files=` |
| `ExpansionSelectFromHead.writeCharselectPng` | Skip write when file exists | `charselect keep` |
| `ExpansionSelectFromHead.ensureFromResource` | SWF → `select_src` + `paintChipExactMap` → `select.png`; charselect write only if missing | `select_from_head id=` / `charselect keep` |

## Files

| What | Path |
| --- | --- |
| Ensure / stamp | `ExpansionSelectFromHead.as`, bake helpers `ExpansionSelectBake.as` |
| Donor select PNG | `shell/data/ssf2mm/expansions/select.png` → Build `data/ssf2mm/expansions/select.png` |
| Pack folder map | `RealExpansionsMod.packFolderPath` (`s_packFolders`) |
| Capture hook | `ExpansionCssSidecars.captureAndDisposeExpansionCss` |
| Prefer folder | `RealExpansionsMod.resolveLibraryMC` |
| Folder cache | `ExpansionFolderUi` |

## Rebuild

```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" expansions
```

Full quit the game so `Build/data/ssf2mm/expansions/mod.swf` reloads. Delete `assets/select.png` (or clear `selectFromHead` / legacy `assets/select_from_head.ok`) to rebake. Deleting the whole `assets/` folder alone used to leave only `series_icon.png` because the stamp string stayed in `info.json`.

## Check

Delete `assets/select_from_head.ok` under Amy / hero / fox4 / Mordecai. Full quit → Character Select. Log: `select_from_head id=Amy pa=` with pa side ≫ 54. Mordecai gets `expansions/character/Mordecai & Rigby/assets/`. Hero face fills the plate without the sword dominating.

## Fixed

### megamanx reloaded after its own drop

Symptom: Soft extract reached `progress phase=characters 42/113 id=megamanx` and sat there for more than 90s. `Mega_Man` and `Megaman_X` both queue, both resolve to `megamanx` (folders Mega Man, Megaman X, and X). The first `select_from_head id=megamanx` finished, then `drop settled` (`flashBefore=618 flashSettled=602`) and the next job id called `ensureResourcesLoaded` on that same id again.

Cause: `loadExtractCharsOneByOne` resolves every folder to `info.json` `id` and loads the SWF even when this pass already stamped that resource. The second load runs after `unloadResource`, while most classes are still in the player.

Fix: remember the resolved id for this pass and skip `ensureResourcesLoaded` when it comes up again. Log: `select_from_head skip reload id=megamanx`. The next character’s `ensure batch` follows.

### FMC full-body `{id}_select` stamped as the CSS chip

Symptom: Frieza `assets/select.png` is the full-body render (715×959). Knuckles is the same FMC sprite at 134×205, so a “≤ 400” check still called it done. Cause: `FmcMiscArt` wrote `{id}_select` and set `selectFromHead`, so soft extract skipped the plate bake. Fix: a chip is exactly 352×352. Anything else is dropped; `hasStamp` / `NeedsCharacterSelectBake` stay false until the plate exists. Log: `[pack_install] fmc_art select skip portrait id=`.

### FMC / install select.png rebaked every boot

Symptom: Check install left `assets/select.png`, but Play still ran `select_from_head ensure n=60` and series_png loads. Cause: no `selectFromHead` on `info.json`; hydrate also force-loaded stamped packs missing `series_icon.png`. Fix: manager writes `selectFromHead` with the PNG; hydrate queues only missing select stamps (not series-only). Soft extract also writes missing AdjustColor `costumes.json` so Play does not queue `via=hue`.

Log: `[pack_install] fmc_art char id=` / `[soft_extract] hue costumes n=` then boot `select_from_head queue empty`.

### Keep existing charselect; select never uses it

Symptom: Rebake overwrote install `charselect.png`; select paths also mixed charselect into the chip. Fix: if `charselect.png` exists, skip overwrite. `select.png` = base-recolor of masked `select_src` only. Classic/allstar use charselect.

Log: `charselect keep` / `pa_recolor … via=map-hs` / `[win_stamp] … via=png+base`.

### select.png natural when costumes arrived after stamp

Symptom: Gohan `assets/select.png` stayed natural after FMC `costumes.json` landed. Cause: stamp ran before base palette existed; `hasStamp` skipped rebake. Fix: clear `selectFromHead` and delete `assets/select.png` so `ensureFromResource` runs `paintChipExactMap` with `getCostume(id, null, -1)`. Classic/allstar use the same helper in [Win screen stamp](win-screen-stamp.md).

Log: `pa_recolor id=gohan pairs=… hits=… via=map-hs`.

### Soft extract baked select before costumes.json loaded

Symptom: Metal Sonic / Dio / Zero `pa_recolor … chose=none err=no-pal` during soft extract even with a palette `costumes.json` on disk; `select.png` stayed natural. Cause: `ensureFromResource` ran before the boot costume scan finished for that pack. Fix: `ensureLoadedForPack` immediately before select bake. Clear stamp + `select.png` to rebake.

Log: `Loaded costumes (N) for metalsonic` then `pa_recolor id=metalsonic … via=map-hs`.

### Workshop PA.png seeded bad select / fs_bust / trophy

Symptom: Zero / X select chips and busts looked wrong; `assets/select_src.png` matched workshop `PA.png` instead of the SWF head. Cause: pack install copied PA into `select_src` and soft extract stamped from that. Fix: `InstallUsableCharacterSidecars` no longer seeds `select_src` from PA; ensure always rasters the fighter SWF head. Clear `selectFromHead` + `assets/` to rebake. Log: `select_from_head id=… pa=` / `pa_draw … via=chip`.

### Hue backfill wiped workshop palette costumes.json

Symptom: Zero / X / Black Len `costumes.json` shrank to ~1.5KB empty-palette AdjustColor slots after CSS hydrate. Cause: `writeAdjustColorCostumes` ran when `costumesFileHasPalettes` missed (large color arrays). Fix: write guard skips when the file has palettes or size &gt; 2048. Log: `costumes id= keep=palette via=write-guard`.

### Hex corners on select.png (Buu / Little Mac)

Symptom: light-blue PA hex mask cut plate corners black; clearing `.mask` still left hex transparency.

Function: `cropBustFromCharselect` — match `select_src` on `charselect.png`, crop that bust, cover-fit into plate.

Log line: `bust via=charselect …` / `frame cover …`

### Select chip framing (forehead / chopped heads / side gaps)

Symptom: cover+`PA_ZOOM` chopped faces; bottom-snap helped some; contain kept heads but left blue side gaps.

Function: `compositeChip` — cover opaque PA in the plate, centered, **without** `PA_ZOOM` (fills sides, mild crop only).

Log line: `frame cover plate=… art=…`

### Nameplate wrong font and clipped on the right

Symptom: Eggman showed a thin non-stock face with left gap and `DR. EGGMA` cut off.

Function: bake name into chip at ensure; folder PNG only on CSS

Log line: `[real_expansions] select_from_head id=<id> label=`

### Expansion nameplate bigger than stock short names

Symptom: Amy / Sakura baked larger than stock SORA / Goku on the CSS chip.

Function: `paintNameplate` — start at size **8** × (`chipWidth/44`); wrap top-aligned in the bar.

Log line: rebake after deleting `assets/select_from_head.ok`; chip name matches stock scale.

### Nameplate font changes windowed vs fullscreen

Symptom: Windowed cut off / wrong face; fullscreen tiny text in a large black bar.

Function: bake name pixels into `select.png` (device TextField does not follow stage scale)

Log line: `[real_expansions] select_from_head id=<id>`

### Expansion CSS showed pack id instead of SWF display name

| Field | Value |
| --- | --- |
| Symptom | Chip / player box said `cristiano` while SWF `cData.displayName` was `Captain cristiano` |
| Function | `resolveDisplayName` / `readLabel` / `writeInfoStamp` |
| Log | `select_from_head mc id=cristiano label="Captain cristiano"` |

### Player box showed `gohan` while SWF said `Gohan`

Symptom: CSS playerTxt under the PA was lowercase linkage `gohan`; roster chip already said `GOHAN`. Cause: `isPlaceholderDisplayName` treated case-only differences as placeholders, so `readSwfDisplayName` dropped `Gohan` and `syncDisplayName` never wrote Stats.

Function: `isPlaceholderDisplayName` — same letters with different casing is a real label; only the exact pack-id string is a placeholder.

Log: `select_from_head … label="Gohan"` / playerTxt `Gohan`.

### Blank Eggman chip after nameplate bake

Symptom: fox4 select slot empty on CSS.

Function: stamped packs use folder PNG only (no blank `assets.swf`)

Log line: `[real_expansions] folder UI HIT fox4_select`

### Mordecai no assets folder

Symptom: `Mordecai & Rigby` never got `assets/` — off-CSS (not in pool), and the SWF has no `*_head` (only `damageIcon` / root).

Function: disk scan queues stamp-missing packs; `readThumbnailLinkage` uses Beta `Main.getProp("characters")` (SSF2Asset register map — not `.characters`) or 0.9b `getChar1().cData.thumbnail` (e.g. `Mordecai___Rigby_damageIcon`), then `_head` fallbacks

Log line: `[real_expansions] select_from_head thumbnail id=… via=getProp|getChar1|main` / `pa_src … via=thumbnail`

### Soft select_src / sword eats the plate

Symptom: Amy `select_src` ~54×52; Luminary face tiny beside sword.

Function: `drawDisplay` ×8; `trimSparseEdges`; cover ×1.25

Log line: `[real_expansions] select_from_head id=<id> pa=`

### Soft extract replaced workshop palette costumes with hue

Symptom: Sandbox Dio `costumes.json` became 10 empty-palette AdjustColor slots (`via=adjust-beta`); real `costumes.as` palettes were gone.

Function: `ensureHueCostumesBackfill` — if on-disk JSON already has `paletteSwap.colors`, keep it and load under info `id` alias; do not write hue.

Log line: `costumes id= keep=palette`

### Buu select.png bake recolor looked like a hue shift / stayed unrecolored

Symptom: palette-only bake looked peach/wrong. Base costume also has `hue:-40` `saturation:-50`; OG head is blue and needs map + AdjustColor.

Function: `paintChipExactMap` — exact-RGB `paletteSwapPA`, then bake `Utils.setColorFilter` into the chip BD.

Log line: `pa_recolor id=buu … hits=<n> hs=1 via=map-hs` / `pa_draw … via=chip-map-hs`

### Buu / Lady Dimitrescu no assets folder (empty thumbnail)

Symptom: pack never gets `assets/` — log `pa_draw empty … kids=` then `skip … reason=empty-pa`, or later `via=chip-noclip` with no `files=select+…` (charselect `#1065` aborted the write). Head has bounds but clipDepth blanks `BitmapData.draw`; layer-delete `removeChild` can throw on timeline kids.

Function: `drawDisplayChip` uses `rasterWithoutClipDepth` (`via=chip-noclip`). `drawDisplayCharselect` skips `opaqueBounds(null)` but still runs layer-delete so charselect can grow past the chip crop (flat alone looked like `select.png` in the player box). `ensureFromResource` catches leftover unmask errors and writes chip PA.

Log line: `pa_draw layer-delete src=<id>_head` / `via=charselect-unmask-layer size=` with charselect ≫ src_pa, then `id=<id> … files=select+select_src+charselect`

### fox4 charselect stayed masked after layer-delete

Symptom: JPEXS delete of the mask layer shows full PA; bake still wrote 307×248. `layer-delete` logged 621×589 art=1756, then `pickBetterArtCanvas` preferred flat’s denser 307×248 (artM 2349) and the 0.85 art gate would reject the large canvas.

Function: `drawDisplayCharselect` — prefer `rasterHideTopmostLayer` when area grows and art≥64; do not let flat win on density

Log line: `[real_expansions] select_from_head pa_draw layer-delete src=fox4_head` / `via=charselect-unmask-layer`

### Captain Eleven charselect stayed 308 after root layer-delete

Symptom: JPEXS remove of the mask layer shows full PA; bake logged `kids=3 delIdx=2 size=308x308`. Deleting root kid 0 already expands to ~848×946, but art-density pick kept kid 2’s tight 308 crop (art 2513 > 1123).

Function: `rasterHideTopmostLayer` — pick by larger area when art≥64 (also tries nested clips)

Log line: `[real_expansions] select_from_head pa_draw layer-delete src=Captain_20Eleven_head nest=root#0 size=848x946`

### Luminary charselect stayed chest-cropped (multiple mask layers)

Symptom: `hero` timeline masks are layers **1 and 3**; one-at-a-time delete left a head bust (`removed=0`).

Function: `rasterHideTopmostLayer` — detect mask layers by `getBounds` growth when removed (alone or together), then strip every detected layer in one pass.

Log line: `pa_draw layer-delete … masks=1+3`; `via=charselect-unmask-layer`; rebake after deleting `assets/select_from_head.ok`.

### Delete assets/ → only series_icon.png comes back

Symptom: Wipe a pack’s `assets/` and boot. Hydrate writes `series_icon.png` (`via=scan-series` / `series_png`) but `select.png` / `charselect.png` never return.

Cause: `hasStamp` treated `info.json` `selectFromHead` as enough. Series capture still runs when the PNG is missing; `ensureFromResource` returned early with no log.

Fix: `hasStamp` also requires `assets/select.png`.

Log: `[real_expansions] select_from_head id=<id> pa=… files=select+…` after a wipe; not only `series_icon capture` / `Wrote …/series_icon.png`.

### Spider-Man select.png / fs_bust zoomed into torso webbing

Symptom: After rebake, `select_src` is a fine head bust but `select.png` / `fs_bust.png` show a blurry red/blue torso patch. Nameplate said `SPIDER_MAN` not `SPIDER-MAN` / `SPIDER MAN`.

Cause: (1) Webbing / local hits at low scale or tiny crop (`Metal Sonic` `size=82x82` from `307x308` chip → chunky select.png). (2) `Spider-Man` name treated as pack id.

Fix: Align `select_src` → `charselect` (unmasked crop). Reject `bestScale < 0.5` **or** crop area &lt; 35% of chip area → use chip PA on the plate. Placeholder keeps hyphen/space names.

Log: `bust via=fail …` then chip-based select when crop is tiny; good packs keep `bust via=charselect`.

## References

1. [Character assets editor](character-assets-editor.md) — donor select chrome and folder UI sizes.
2. [Character import](character-import.md) — install skips Mod Manager assets bootstrap.
3. [Where things are](where-things-are.md) — `build-mod.ps1 expansions`.
4. [0.9b characters and stages](v09b-compat.md) — FS cutin uses `bustFromFolder` for face framing.
