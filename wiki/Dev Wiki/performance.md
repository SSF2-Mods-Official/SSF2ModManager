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
| `ExpansionFolderUi.warmCssRoster` | Kicks decode only for cold select/charselect among mapping-row ids (cap 120). | `[real_expansions] css warm n=<cold>` |
| `CssEditorMod.compactFrame` | Off-screen watch always; `layoutLiveCss` only when `m_editing`. | `[css_editor] compact detach` |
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
| CSS enter/exit | Each CSS open | `applySaved` keeps `m_pages` after first load. Play-mode `layoutLiveCss` is deferred one frame. `warmCssRoster` only cold mapping-row ids. Compact: edit-only per-frame layout; play-mode detach on first off-screen frame. Chip GameLog gated. Log: `show ms apply=` / `layoutDeferred=` / `compact detach off=1` |
| `CssEditorMod.compactFrame` | Every `EXIT_FRAME` while CSS armed | Not editing: on-screen check; detach immediately when off. Editing: `layoutLiveCss` + chrome/hands. |

## Fixed

### CSS enter/exit lag vs vanilla

Symptom: Shell CSS open/close felt multi-second while stock SSF2 was immediate. Function: `CssEditorMod.compactFrame` + `ExpansionFolderUi` / series thumb / `css select refresh` `GameLog.write`. Cause: `layoutLiveCss` (fit + place every icon) ran every `EXIT_FRAME` even when not editing, and each chip/series paint wrote a sync `game.log` line (~180 lines per enter). Fix: layout only while `m_editing`; gate folder UI HIT / css thumb / series thumb / css select refresh behind `shouldTraceUiLink`; `ensureLoading` / warm skip already-cached slots. Log after: at most one `css warm n=` with cold count; `[css_editor] show` / `applySaved` / `fit` / `grid` only — no per-chip `[real_expansions]` lines on a normal enter.

Measured (VSMenu): first open `apply≈95 layoutDeferred≈76`; exit was `off=30` (~500 ms). Second open after fix: `branch=skip` / `apply=0` / `layoutDeferred=3` / `compact detach off=1`. Cause: `applySaved` re-applied every show; layout blocked `MENU_SHOW`; compact waited 30 frames. Fix: cache `m_pages`; `m_rosterLive` skips re-apply once `savedIds <= liveIds`; defer play layout one frame; detach on first off-screen frame when not editing.

## Check

1. Play a match with no optional mods on. `game.log` has no `[ModHost] hook` errors.
2. `shellbase.py verify` prints `verify OK` after the engine change.

## References

1. [Built-in mods](built-in-mods.md): the mods named here and how to rebuild them.
