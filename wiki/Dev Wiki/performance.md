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
| `ExpansionFolderUi.warmCssRosterSync` | Sync select PNG decode on CSS `MENU_SHOW` (before menu_editor `updateIcons`) so Classic/VS first open is not stock-only. | `[real_expansions] css warm sync n=` |
| `CssEditorMod.compactFrame` | Off-screen watch always; `layoutLiveCss` only when `m_editing`. | `[css_editor] compact detach` |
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
| CSS enter/exit | Load (before 100%) + each open/leave | Hook `CSS_LOAD_BAKE` **before** preloader 100%: append costumes, sync-warm PNGs, bake fit, touch `vsMenu`+`trainingMenu`. Leave via `backMain` must not `disposeAllMenus(true)`-null those menus — only `removeSelf`. `updateIcons` on show must not rebuild a full hash that already exists. Log: `load bake ms=` / `show ms … via=park` / `compact detach off=1` |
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

## Check

1. Play a match with no optional mods on. `game.log` has no `[ModHost] hook` errors.
2. `shellbase.py verify` prints `verify OK` after the engine change.

## References

1. [Built-in mods](built-in-mods.md): the mods named here and how to rebuild them.
