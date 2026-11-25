---
title: Performance
summary: What runs every frame in a match, the hook fast path, and the rules that keep engine patches and built-in mods cheap.
order: 60
group: Build
---

# Performance

## Info

| Performance |
| --- |
| Engine | `modhost/ModHost.as`, `engine/Character.as`, `engine/StageData.as`, `util/Vcam.as`, `engine/AI.as`, `platforms/Platform.as`, `enemies/Enemy.as`, `engine/HitBoxSprite.as` (decompiled `engine2/changed`) |
| Mods | `palette_maker`, `manager_bridge`, `controller_profiles` |
| Frame budget | 60 fps, about 16 ms for the whole frame |
| Related | [Built-in mods](built-in-mods.md) |

The engine calls into the mod host from code that runs every frame for every fighter, so a call with no mod attached must cost nothing.

## Contents

1. [Rules](#rules)
2. [How it works](#how-it-works)
3. [Hot paths](#hot-paths)
4. [Fixed](#fixed)
5. [Check](#check)
6. [References](#references)

## Rules

- A per-frame call site checks `ModHost.hasHook(id)` before it builds a context object, and `ModHost.hasPatch(id)` before it builds an args array for `door` or `applyPatch`.
- No `GameLog.write` in a per-frame path. Every line opens, appends and closes the log file.
- No `new Point`, `new Dictionary`, `JSON.stringify` or filter array inside an `ENTER_FRAME` handler; keep them in fields.
- No file `exists` or `modificationDate` check more than twice a second.
- Menu-only listeners attach on the menu's show hook and detach on hide or at `MATCH_START`.

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `ExpansionCostumeResources.getMergedCostumeList` | Returns cached merged costume array per stats name; builds once until `clearMergedCostumeCache`. | none |
| `ModHost.folderInfoEnabled` | Reads `info.json` once per folder path into `s_folderInfoEnabledCache`; `clearFolderInfoEnabledCache` resets. | none |
| `RealExpansionsMod.loadRealExpansionUi` | Loads only SWF UI ids; does not `preloadPack` every folder pack. | `real_expansions ui … preload=0` |
| `ExpansionFolderUi.warmCssRoster` | Async kick for cold select/charselect (cap 120). | `[real_expansions] css warm n=<cold>` |
| `ExpansionFolderUi.warmCssRosterAwait` | Load bar: await cold `select` + `charselect` COMPLETE (cap 120); timeout 12s. | `[real_expansions] css warm await n=` `kicked=` `ms=` |
| `ExpansionFolderUi.warmCssRosterSync` | Kick-only fallback on MENU_SHOW; returns cache hits only (`got=`). | `[real_expansions] css warm sync n=` `got=` |
| `CssEditorMod` `css.prepareLoadRoster` | Load bar: `applySaved` so mapping rows match the saved page before warm. | `[css_editor] css load prepare savedIds=` `liveIds=` |
| `CssEditorMod` `css.awaitLoadBake` | After `CSS_LOAD_BAKE`, refresh parked menus until `hash >= need` (or ~1s) before 100%. | `[css_editor] css load await hash=` `need=` |
| `RealExpansionsMod` `css.loadFinish` | Door before 100%: prepare → warm select+PA → bake → await hash → continue. | `css load prepare` / `css warm await` / `load bake` / `css load await` |
| `ExpansionFolderUi.loadSlot` | Marks `s_loading`, `openAsync` + `loadBytes`; in-flight callers queue on COMPLETE (not fire early). | none |
| `ExpansionPortraitResources.refreshCssSelectIcon` | After `select.png` COMPLETE: in-place replace only; missing ids debounce `updateIcons` (never raw `addChild` at 0,0). Deferred while `css.loadFinish` warms. | `[real_expansions] css select fill menus=` |
| `CssEditorMod.armRosterRetry` / `retryIncompleteRoster` | Own EXIT_FRAME while `hash < need` — survives compact detach. | `[css_editor] roster retry hash=` |
| `CssEditorMod.compactFrame` | Off-screen watch always; `layoutLiveCss` only when `m_editing`; also drives roster retry. | `[css_editor] compact detach` |
| `CssEditorMod.onCssLoadBake` | After `MenuController.init`, before preloader 100%: apply save, bake fit, construct VS+Training CSS. | `[css_editor] load bake ms=` |
| `CharacterSelectMenu.updateIcons` | Rebuilds `DisplayObjectTable` from live `icon_size`/`position` (not the constructor’s stock 42×42), then `spaceObjects` + `applyCssIconScale`. | none |
| `ModHost.hasHook` | `HookGate.listening` on the listener list: true when one or more mods listen. | none |
| `ModHost.door` | Returns the default straight away when no patch is set, so no closure is made. | none |
| `ModHost.runHook` | One dictionary lookup when nobody listens. The caller's object literal is the cost, which is why call sites check `hasHook` first. | `[ModHost] hook <id> #<i> error: ...` |
| `Character.updatePaletteSwap` | `BEFORE_STANCE_PAINT` and `AFTER_STANCE_PAINT` objects are only built when a mod listens; `PALETTE_SHOULD_COMBINE_FORM_PALETTE` only runs when patched. | none |
| `Character.jumpIsPressed`, `jumpIsHeld` | `RESERVE_JUMP2_AS_SWITCH` only runs when patched. | none |
| `StageData.nextFrameAllEffects` | Calls `Utils.advanceEffectFrame` directly unless `advanceEffectFrame` is patched. | none |
| `ResourceManager.getMergedCostumeList` | Costume lookup from projectiles, filters, and Palette Maker | In-memory cache keyed by resolved stats name; one log line per character: `[ResourceManager] costumeCache hit=0\|1 char=<name>`. |
| `LinkedFormPaint` / `PaletteMakerMod` stance audit (2026-11) | `updatePaletteSwap` hooks | No per-frame `Dictionary` walks found beyond static portrait caches; `paintStockPortrait` already skips unchanged corner pixels. |
| `Vcam` update, `AI` decide, `Platform.PERFORMALL`, `Enemy.PERFORMALL`, `HitBoxSprite` constructor | `CAMERA_UPDATE`, `AI_DECIDE`, `PLATFORM_STEP`, `ENEMY_AI_STEP`, `HITBOX_CREATE` only build their object when a mod listens. | none |

## Hot paths

| Where | How often | State |
| --- | --- | --- |
| `paintStockPortrait` (`palette_maker`) | Every `Character.updatePaletteSwap` while Palette Maker listens | A Bowser or Giga portrait whose corner pixel still matches the last paint is not redrawn. Replaced pixels are recolored. The paint block keeps the portrait pair and any body-only source. The form hud log is once per character when either block changes. `costume apply` logs once per character. |
| `CostumeFxPaletteRuntime.tickLive` (`palette_maker`) | Every frame while any player has an effect-recolor costume | `buildProjectileFxAliasMap` is cached per stats name and cleared by `resetMatchState` or a costume change. `uidOwnersChanged` rebuilds the owner map only when a player or costume differs. A stage layer is walked only when it gained children, a hook forces it, or the 30-frame safety pass runs. |
| `StreamCursor.onCursorEnterFrame` (`manager_bridge`) | Every third frame | Off during matches; one `Point`; `pointer.json` checked at most every 500 ms. |
| `ProfileCssHooks.onStagePencil` (`controller_profiles`) | Every click | `MOUSE_DOWN` only, so the name list opens once per click. |
| `ControllerProfilesMod.onFrame` | Every frame | Attached only while Character Select or Controls is shown. |
| `StreamCmdChannel.onCmdTimer` (`manager_bridge`) | Every 500 ms | The song id is compared before any label or JSON is built. |
| `ResourceManager.getCostume` | Each projectile spawn and color filter update | `getMergedCostumeList` caches by resolved stats name; second lookup in the same call is a cache hit. `invalidateMergedCostumeListCache` on `appendExpansionCostumes`, `registerExpansionCostumeData`, and Palette Maker `invalidateCharacterCaches`. |
| `Character` / `HitBoxManager` V9B diag | Was every charge tick / label bake | `[v09b] item charge` / `forceAttack` / per-label `[hitbox] skip|create|seek` are `if(false)` gated. Keep one `[hitbox] getOrCreate … frames=` summary. |
| `ClassicClearPreviewMod` soft poll | ENTER_FRAME while map soft | Removed per-poll `map soft wait paint` log. |
| Boot discovery (~1000 packs) | Once at boot | `folderInfoEnabled` caches `info.json` per folder. `UI_LINK_DEBUG` is false. Per-resource Added/Queued/Loaded GameLog is gated. |
| `hydrateAndExtractExpansionCss` | Boot / CSS UI load | Stamped packs with `series_icon.png` never force-load the fighter SWF. Only missing stamps or missing series icons enter `needSwf`. Log: `select_from_head ensure n=` |
| CSS enter/exit | Load (before 100%) + each open/leave | Door `css.loadFinish` holds the bar at ~99 until roster `select.png` COMPLETE, then `CSS_LOAD_BAKE` (fit + VS/Training), then 100%. Leave via `backMain` must not `disposeAllMenus(true)`-null those menus — only `removeSelf`. Log: `css warm await` / `load bake ms=` / `show … via=park` |
| CSS first open incomplete | `CssEditorMod.onCssLoadBake` + `timeCssShowWork` | Bake can run while mappings still have stock-only rows (`liveIds≈49`). Park refresh must call `updateIcons` on the **shown** menu (Classic/All-Star/Online), not only parked VS/Training — otherwise Classic stays `hash=49` with a stray portrait at the origin. Log: first Classic `show … hash=` equals `need=`. |
| `CssEditorMod.compactFrame` | Every `EXIT_FRAME` while CSS armed | Not editing: on-screen check; detach immediately when off. Editing: `layoutLiveCss` + chrome/hands. |

## Fixed

### CSS enter/exit lag vs vanilla

Symptom: Shell CSS open/close felt multi-second while stock SSF2 was immediate. Function: `CssEditorMod.compactFrame` + `ExpansionFolderUi` / series thumb / `css select refresh` `GameLog.write`. Cause: `layoutLiveCss` (fit + place every icon) ran every `EXIT_FRAME` even when not editing, and each chip/series paint wrote a sync `game.log` line (~180 lines per enter). Fix: layout only while `m_editing`; gate folder UI HIT / css thumb / series thumb / css select refresh behind `shouldTraceUiLink`; `ensureLoading` / warm skip already-cached slots. Log after: at most one `css warm n=` with cold count; `[css_editor] show` / `applySaved` / `fit` / `grid` only — no per-chip `[real_expansions]` lines on a normal enter.

Measured (VSMenu): first open `apply≈95 layoutDeferred≈76`; exit was `off=30` (~500 ms). Second open after cache: `branch=skip` / `apply=0`. Cause: save/layout/chip spawn ran on first CSS; leave nulled `m_vsMenu` so the next open rebuilt. Fix: `CSS_LOAD_BAKE` during load (before preloader 100%) applies save, writes fit into mappings, and constructs VS/Training menus once; `disposeAllMenus` no longer nulls those menus. Log: `load bake ms=` with `hash=` / `via=park` on later shows.

### CSS icon gaps after load bake

Symptom: Every select chip showed empty space around it (nameplate pulled away from the blue plate / large gutters between icons) after load-time fit wrote `icon_size` below 42. Function: `CharacterSelectMenu.updateIcons` + `applyCssIconScale`. Cause: `DisplayObjectTable` kept the constructor’s stock 42×42 pitch while `applyCssIconScale` scaled clips to `icon_size/42`, so shrunk art sat on a stock grid. Fix: recreate the table from live `position`/`icon_size` before `spaceObjects`, and always `scaleAll` (including `1` when size is 42). Log: `load bake … cell=` matches on-screen pitch.

### ~2s enter and leave CSS every time

Symptom: Versus/Training CSS took about two seconds to open and two seconds to leave, every visit. Function: `CharacterSelectMenu.backMain_CLICK` → `MenuController.disposeAllMenus(true)` and `CharacterSelectMenu.show` → `updateIcons`. Cause: leave passed `true`, which nulled `m_vsMenu`/`m_trainingMenu` after `removeSelf`, so the next open reconstructed `CharMCHash` for the full roster; load bake on the active `0f13237a` patch set also never ran `CSS_LOAD_BAKE` before preloader 100% (`ModHooks.CSS_LOAD_BAKE` was missing from that variant). Fix: keep character-select menus parked (do not null them in `disposeAllMenus`); add `CSS_LOAD_BAKE` to the variant `ModHooks`; run `appendExpansionCostumes` + bake before 100%; build select icons when `getLibraryMC(id+"_select")` exists. Log: `load bake … hash=`; leave then open `via=park` with `apply=0`.

### CSS grid split into player boxes

Symptom: Stock rows looked fine on top; expansion rows sat inside the four player boxes. Function: `bakeFitIntoMappings` wrote `icon_size` ~23 while `DisplayObjectTable` still spaced at 42, and park skipped `layoutLiveCss`. Cause: seven rows × 42px pitch landed on the HUD/player-box band; shrunk art made them look like four box clusters. Fix: recreate `DisplayObjectTable` from live `icon_size`/`position` in `updateIcons`; always run `layoutLiveCss` on show so place matches the fitted cell. Log: `grid … cell=` matches icon pitch; lower rows stay above `hud=`.

### CSS empty / buggy until second visit

Symptom: First Classic (or Versus) CSS looks wrong — often one expansion portrait stuck in the upper-left; second open is fine. Log: `load bake … hash=49 live=0`, Classic `park refresh hash=49 need=80`, first `show … hash=49`, second `show … hash=80`. Cause: bake ran before expansion rows were live; refresh only called `updateIcons` on parked VS/Training, not on `ClassicModeMenu`. Fix: `m_loadBaked` only when roster live; show calls `updateIcons` on the active menu until `hash >= need`. Check: first Classic `show … hash=` equals `need=`.

### Classic first open stays stock (hash≪need) after “sync” warm

Symptom: Cold boot → Classic once: `show … ClassicModeMenu` with `hash=49 need=80`; no (or `got=0`) `css warm sync` line; stray chip at origin. Function: `warmCssRosterSync` / `loadSlotSync` / `refreshCssSelectIcon` / `retryIncompleteRoster`. Cause: `loadSlotSync` only kicks async `loadBytes` — stamped `select` is null until COMPLETE, so first `updateIcons` never adds expansion chips; Classic is not constructed at load bake; `refreshCssSelectIcon` used one onscreen menu that required `changePic`. Fix: always log warm kick; on COMPLETE replace or debounce `updateIcons`; own `armRosterRetry` while `hash < need`. Check: `roster retry hash=` reaches `need=`, or `show … hash=` ≈ `need=`.

### Versus piled chips / freeze after refresh-all

Symptom: Versus CSS frozen; icons piled in the center; one chip (e.g. Luminary) stuck at the BACK button. Log: `show … VSMenu … hash=49 need=80` then `compact detach` with no `roster retry`. Function: `refreshCssSelectIcon` / `armRosterRetry`. Cause: COMPLETE `addChild` without `spaceObjects` parked chips at 0,0; compact detach cancelled the retry listener. Fix: replace-only + debounced `updateIcons`; roster retry on its own EXIT_FRAME. Check: Versus grid spaced; `css select fill` / `roster retry` without a stray origin chip.

### First CSS open ~10s while chips fill

Symptom: First Versus/Classic CSS stays incomplete for about ten seconds before the full roster appears. Log: `css warm sync n=79 got=0` then `show … hash=49 need=80` with no second ensure for menu BG. Function: `ExpansionFolderUi.loadSlot` / `warmCssRosterSync` (MENU_SHOW + CSS_LOAD_BAKE). Cause: each cold `select.png` used sync `FileStream.open`+`readBytes` before `loadBytes`, so warming ~80 packs blocked the frame on first open. Fix: `openAsync` then `loadBytes`; roster retry / `css select fill` still add chips as COMPLETE fires. Check: first `show` returns quickly (`show ms` low); `got=` may stay 0 on that line; `roster retry` / `css select fill` reach `need=` without a multi-second hitch.

### Load hits 100% before CSS select warm finishes

Symptom: Preloader reaches 100% / Disclaimer while roster `select.png` is still decoding; first CSS opens incomplete (`hash`≪`need`) until COMPLETE + roster retry. Function: `Main.initGame` / `css.loadFinish` / `warmCssRosterAwait`. Cause: `CSS_LOAD_BAKE` ran a kick-only warm (`got=0`) then set 100% immediately. Fix: door `css.loadFinish` awaits select COMPLETE (charselect kick-only), defers select-fill storms, runs `CSS_LOAD_BAKE`, then continues to 100%. Check: `css warm await … ms=` then `load bake … hash=` before Disclaimer; first VS/Classic `show … hash=` ≈ `need=`.

### Load finish warm runs before saved CSS rows exist

Symptom: Door holds the bar, but first Versus still waits for chips (`show … hash=49 need=80`). Log: `css warm await n=48 kicked=0` then `applySaved … savedIds=80 liveIds=49` then `load bake … hash=49 live=0`. Function: `onCssLoadFinish` / `warmCssRosterAwait` / `CssRosterStore.applySaved`. Cause: await used mapping-row pack ids **before** `applySaved` wrote the saved page (80 ids); `kicked=0` so nothing decoded; bake `updateIcons` built stock-only hash. Fix: `css.prepareLoadRoster` (applySaved) first, then await select for the live mapping packs, then `CSS_LOAD_BAKE`. Check: `css load prepare liveIds=` ≥ `savedIds=`; `css warm await … kicked>`0; `load bake … hash=` ≈ `need=`.

### Disclaimer hitch after load finish

Symptom: Preloader reaches 100%, then Disclaimer stutters while expansion chips/PA still decode. Log: `css warm await … kicked=31` then `load bake … hash=49` then dozens of `park refresh hash=49` then `DisclaimerMenu`; probe `miss id=Amy mc=1` (clip exists, hash unchanged). Function: `CharacterSelectMenu.updateIcons` / `ensureMappedSelectIcons`. Cause: re-parent `addChild` on parked menus throws before `ensureMappedSelectIcons`, so warm PNGs never enter `CharMCHash` until a later successful show. Fix: call `ensureMappedSelectIcons` before the re-parent loop; quiet load-await retries. Check: `css load await hash=` ≈ `need=` before `DisclaimerMenu`.

## Check

1. Play a match with no optional mods on. `game.log` has no `[ModHost] hook` errors.
2. `shellbase.py verify` prints `verify OK` after the engine change.

## References

1. [Built-in mods](built-in-mods.md): the mods named here and how to rebuild them.
