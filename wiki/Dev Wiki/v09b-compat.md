---
title: 0.9b characters and stages
summary: How a 0.9b character or stage SWF is loaded in SSF2 Beta, and which engine calls the v09b mod answers.
order: 31
group: Build
---

# 0.9b characters and stages

## Info

| 0.9b characters and stages |
| --- |
| Mod | `v09b` in `SSF2 Shell Base/shell/src/mods/v09b` |
| Entry | `V09bMod` |
| Lifetime | boot, on by default |
| Characters | `ResourceManager` asks `v09b.characters` when an expansion has no `characters` array |
| Stages | `ExpansionStageResources.ensureStageClip` asks `v09b.prepareStage`, then builds `stage_` plus the file's `getID()` |
| Clank | `v09b.clankDamage` |
| Log | `[v09b] characters id=<id> n=<count>`, `[v09b] stage props id=<id>`, `[v09b] stage clip id=<id> linkage=<name>` |
| Related | [Built-in mods](built-in-mods.md), [Where things are](where-things-are.md) |

A 0.9b character or stage is a Flash timeline SWF. Beta expansions are a different file shape. This mod reads the timeline file and answers the beta loader.

## Contents

1. [How to use it](#how-to-use-it)
2. [How it works](#how-it-works)
3. [Files](#files)
4. [Rebuild](#rebuild)
5. [Check](#check)
6. [Fixed](#fixed)
7. [Still open](#still-open)
8. [References](#references)

## How to use it

Import the `.ssf` the way any other character or stage is imported. One-click install keeps a download that is only 0.9b. When the same download also has a Sandbox folder, the Sandbox files are the ones that install and the 0.9b files count as left out. The Mod Menu can turn `v09b` off. A match started with it off does not read 0.9b stats or the 0.9b clank rule.

## How it works

`V09bLoad.characters` runs when the expansion has `getChar1`. It passes `V09bApi` to `initAPI` when that function exists, reads each `getCharN(null)`, and `V09bStats.transform` sets `cData.v9b`, `classAPI` to `V09bActor`, `groundToAirMultiplier` to `0.9`, copies `roll_delay` onto `climb_roll_delay`, and sets the same actor class on each projectile and item. For **getChar1 only**, `cData.statsName` is set to the resource id (folder id such as `peach9b` / `knux_sora`). Forms from `getChar2+` keep the SWF `statsName` (Hyper/Super). A projectile with no `limitOverwrite` gets `false`. Before scrub, item remaps write beta fields from deleted 0.9b keys (`throwSpeed`→`tossSpeed`, `ricochet`→`bounce` when bounce is empty, `midairPickup`/`autopickup`→`canPickup`, `ability:attack`→`canAttackWith`). Then item, projectile, and attack records drop keys sealed `importData` does not declare so Error #1069 does not fire. Dropped ability modes that have no beta field are gone on purpose — Ext scripts own that behavior in beta. `tech_roll_delay` / `getup_roll_delay` stay at engine defaults when the SWF never set them. Real expansions under `expansions/character/<id>/` register as `CHARACTER_EXPANSION` so that door runs; a miss logs `[v09b] characters miss`. CSS / sprite preview loads the same SWF through `ensureResourcesLoaded` → `registerLoadedResource`, which must call `validateResource` so this door still runs before a match.

FMC and Sandbox keep the timeline file and add an engine-side load/transform plus Ext/API layer; they do not ship a full character converter. FMC Beta also gives authors `SSF2API update for 9b.txt` so the embedded stub null-splits listeners/timers onto the owner (beta `m_api` has no owner arg and no `createTimer`). Shell matches the load-time transform in the `v09b` mod, and [Character import](character-import.md) applies that stub rewrite (`SwfNineBApiStub`) when the SWF still has the old forward or is missing `getCamera` (Falcon timelines call `SSF2API.getCamera().shake`). Inventory of vanilla vs FMC vs Sandbox `SSF2.swf` strings is in `work/9b-swf-diff/INVENTORY.md`.

The beta loader builds `new classAPI(SSF2Character wrapper)`. `V09bActor` is that Ext. Names the wrapper already has are forwarded through Proxy. Declared methods cover FMC `SSF2Character9B` aliases (`isStandBy`, `killAllSpeeds`, `flipX`, Extra helpers). `inFreeState` with booleans builds a `CFreeState` bitmask (first eleven flags) and calls the wrapper. A single numeric argument stays a bitmask. `callProperty` logs each miss once; on Error #1063 it retries with the declared argument count. Construction logs `[v09b] actor wrap=`.

`CharacterData.m_v9b` is what makes `getCharacterStat("v9b")` and `V9B` true. Shell `CharacterData` also declares `m_weight2` (FMC field). `importData` uses FMC’s try/catch soft-fail for unknown keys (plus a null-guard on `sounds`), so a 9b `cData` key that is not declared does not throw Error #1069.

Engine V9B gameplay prefers ModHost hooks over `Character.as` forks. `AFTER_CHARACTER_SPAWN` logs `[v09b] spawn`. `BEFORE_HEALTHBOX_PAINT` sets `firstTime` and scales the 0.9b health-box head; `HudMenu.spaceHealthBoxes` then applies FMC’s v9b child offset so the PA stays inside the portrait mask. Clank still uses the existing `v09b.clankDamage` door. New Character.as V9B branches are last resort.

`V09bClank.damage` returns `8 + 5 * priority` when the fighter is 0.9b and the priority is 0 through 7. Otherwise it returns the charged damage the engine already calculated. `Character.reactionClank` and `Projectile.reactionClank` call `ModHost.door("v09b.clankDamage", ...)`. On a projectile, a 0.9b side does not need `HasEffect` for the clank to count.

`V09bLoad.prepareStage` adds `getProp` on a timeline stage that has `cameraParameters` or `stageMusic` and does not already have `getProp`. `V09bStage.bindStageData` sets `stageData.playSpecificSound` on that document and on the display-list root. The ring calls `MovieClip(root)`, and once the stage is showing, `root` is the game document. The Sound class still comes from the stage file. `V09bStage.prop` answers `camera`, `musicLoop`, and `stage`. `stage` is `V09bStageScript`. `GameController.actuallyStartMatch` reads `getProp("stage")` before `MetaData.BASE_CLASSES`, and a 0.9b file has no `MetaData`. `SSF2API.getStage()` returns that script instance (`SSF2Stage.instance`). Stock stage scripts expose `getMidground` and the other layer getters; `V09bStageScript` forwards those to the `SSF2Stage` wrapper passed into its constructor. `V09bStage.settle` fills `cameraParameters` when it is still empty. fourside2 assigns that object in `MainTimeline.frame1`, after `Security.allowDomain`. Re-entering the frame throws Error #3207 in AIR, and the assignment never runs, so `loopLoc` stays `NaN`. `V09bFrame.read` reads `cameraParameters`, `stageMusic`, and `loopLoc` from that frame script's bytecode. `V09bStage.camera` copies the record, leaves `width_override` and `height_override` off the camera window, and maps `bg`, `bg2` through `bg5`, and `fg` to `backgrounds`. Each layer's `xPanMultiplier_<name>` and `yPanMultiplier_<name>` become `xPanMultiplier` and `yPanMultiplier` on that layer. `fg` is `foreground`. `Vcam.makeBG` builds those linkages with `getLibraryMC`. `V09bStage.dress` binds `stageData` on the live clip, then runs `settle`. `ExpansionStageResources.ensureStageClip` calls `v09b.dressStage` before it returns the clip. `loopLoc` is `musicLoop`. `getProp("music")` stays empty, because that value is a list of music resource ids and the song is a class inside the stage file. [Music player](music-player.md) `onPatchedPlayMusic` asks `v09b.stageMusic` when the engine passes an empty song name. `V09bStage.captureSong` stores that class on the clip as `v09b_stage_music`. A `stageMusic` string selects the Sound whose name contains that string. Otherwise the Sound whose name contains `bgm` is stored, then one whose name contains the stage id, then any other Sound in the file. The integer pool is variable-length `s32`, not a 4-byte int. Debug opcodes and branches do not stop the read before the `cameraParameters` object. A short read is caught, so Error #2030 cannot leave the match. `currentMusic` logs `missing` once when a stage with `cameraParameters` has no song. `nineBStageClip` instantiates `stage_` plus `getID()` from that SWF's application domain when `stage_<folder id>` was not found.

| Function | What it does | Log line |
| --- | --- | --- |
| `V09bLoad.characters` | Reads `getCharN(null)` and returns the beta character list; remaps `statsName` to the folder id only for `getChar1` | `[v09b] characters id=<id> n=<count>` |
| `V09bStats.transform` | Sets `v9b`, `classAPI`, optional `statsName`, `groundToAirMultiplier` `0.9`, `climb_roll_delay`, default `finalSmashCutin` → `<statsName>_fs_cutin` (face bust from charselect, scale 1.0, x −80) when missing, projectile and item `classAPI`; remaps deleted item keys then scrubs unknown `iData` / `pData` / `aData` keys | `[v09b] item scrub id=<name> remap=… drop=…`, `[v09b] proj scrub`, `[v09b] atk scrub` |
| Stub `SSF2Event` aliases | `HIT_SHIELD` → `charShieldHit`, `CHAR_REVERSE` / `CHAR_REFLECT` → `reverse`, plus beta names (`CHAR_LAND`, `ITEM_PICKUP`, …) kept with 0.9b `GROUND_LAND` / `ATTACK4_*` | Timeline `SSF2Event.HIT_SHIELD` matches engine dispatch |
| `ExpansionSelectFromHead.bustFromFolder` | Memory / `assets/fs_bust.png` only — **no** runtime template match (that froze CSS) | Silent cache hit |
| `ExpansionSelectFromHead.warmFsBust` | Stamp-time only: match + write `fs_bust.png` | `fs bust via=write` / `bust via=charselect` during select_from_head |
| `ExpansionLibraryResources.makeFsCutinMC` | `fs_bust` → else **`select_src`** (face chip, no hitch) → charselect; scale **1.0**, x **−80** | `[real_expansions] fs cutin id=<id> via=bust\|select_src scale=1 x=-80` |
| `Character.SpecialAttack` FS cutin | Engine shows `finalsmash_cutin` triangle; content is named cutin, else `<id>_fs_cutin` PA, else template | Triangle with PA on FS for 0.9b |
| `V09bApi` / `V09bApiHost` | `initAPI` gets a `V09bApiHost` instance (not the Class). Stubs call `m_api.addEventListener(owner,…)` with 4 args; a cross-SWF Class static never entered and threw `#1063`. Host null-splits like FMC’s Adapt update: null → stage bus, else `owner.addEventListener`. `getCharacter` / `getProjectile` / `getItem` / `getEnemy` return the engine sprite (`.owner`). Also forwards match API used by 0.9b (`hitTestGround`, `generateItem` / `makeItem`, list getters, music, `hitboxTest`, `getCharacterStats`, `getMCByLinkageName`, `setCamStageFocus`, …). Default-package stub `SSF2API` forwards the same names into the engine class | `[v09b] host listen owner= type=` |
| `V09bLoad.rebind` | `RESOURCE_LOADED` (match reload via `handleLoaded`) re-runs `initAPI` + SSF2Event ensure on the new `resource.MC` when the SWF has `getChar1`/`initAPI` | `[v09b] rebind id=<id>` |
| `V09bActor` | Ext for 0.9b scripts. Boolean `inFreeState` → bitmask. FMC Extra helpers. Declares `extraHitTests` → `false` so the engine Ext hook does not Proxy-recurse into the wrapper. `destroyTimer` accepts owner-first 3-arg calls | `[v09b] actor wrap=`; fixture `free bool` / `free multi` |
| `HitBoxManager.getOrCreate` | FMC 9b: for each frame, register `linkageID + "_" + label.name` when `label.frame == i + 1` via `currentLabels`. Do not strip root ActionScript before the scan (stance only). Logs which labels registered and create/skip failures | `[hitbox] getOrCreate id=<linkage> … fall=0|1 got=…`; `[hitbox] create fail` / `skip … no-stance` |
| `Character.CurrentAnimation` | Looks up `LinkageID + "_" + m_currentAnimationID` | `[hitbox] currNull key=… hasFall=` when id/label disagree |
| `Character.playFrame` | V9B: set `m_currentAnimationID` only when `Utils.hasLabel(m_sprite, n)` (FMC). Missing `item_*` labels use `v9bItemFrameAlias` (prefer `item`). Beta chars without `heavyland` stay on `fall` id instead of a missing key | `[v09b] item frame from=<item_*> to=<alias>`; no `currNull key=…_heavyland` with `label=fall` |
| `Character.v9bItemFrameAlias` | `playFrame` only: missing `item_*` labels prefer `item` (hold boxes). Visual goto uses the alias; `m_currentAnimationID` stays the requested `item_*` so item scripts still see `item_shoot` / `item_smash` | `[v09b] item frame from=<item_*> to=<alias>` once |
| `Character.CurrentAnimation` (V9B) | If `item_*` hitbox anim is missing, fall back to `item` then `a` | Hold boxes while id stays `item_shoot` |
| `V09bStats.ensureItemAttacks` | Fills missing `item_*` `aData` with Mario-shaped templates (`item_smash` gets `chargetime_max` / `chargeClick`; not a clone of `a_forwardsmash` / `b`) | `[v09b] item atk id=<stats> add=<names>` |
| `Character.Attack` (V9B `item_*`) | Skip `checkItemInterrupt`; skip `stancePlayFrame(1)` when `m_previousAnimation === m_currentAnimationID` (hold `item` `done` was ending the attack every tick) | Charge/forceAttack diag lines are `if(false)` gated (see [Performance](performance.md)) |
| `Character.v9bTickHeldItemAttack` | Called each tick from `m_charAttack` while V9B is holding and `ATTACKING`. 0.9b has no `item_*` timelines, so frame scripts never call `activateItem`. Charges `item_smash` / `item_homerun` without a `charging` stance; on release or for shoot/jab/raise calls `getItemAPI().activateItem()` | Activate/charge GameLog gated off |
| `Character.forceAttack` (V9B) | If already `ATTACKING` with the same `m_attack.Frame`, return true without restarting | `same=1` path still returns true; log gated |
| `Character.toIdle` (V9B charge `item_*`) | Hold `item` `done` calls `toIdle`; skip only while `ATTACKING` on `item_smash` / `item_homerun` so charge stays up. Jab/tilt/raise end normally | `[v09b] item toIdle skipped frame=item_smash` |
| `Character.forceEndAttack` (V9B charge `item_*`) | Ignore script/`done` `endAttack` only for `item_smash` / `item_homerun` unless `m_v9bItemAllowEnd`. Jab pummel is not gated | `[v09b] item endAttack skipped frame=item_smash`; jab logs `item endAttack frame=item_jab` without skipped |
| `Character` stand/fall / airborne auto-end | Skip those `forceEndAttack` paths when V9B `m_attack.Frame` is `item_*` | — |
| `Character.flipX` / `getGrabbedOpponent` / `isStandBy` | FMC helpers on sealed `Character` so `getCharacter` timelines do not `#1069`. `isStandBy` aliases `isStandby` | no `#1069` for `flipX` / `getGrabbedOpponent` / `isStandBy` on `Character` |
| `Character.playFrame` (V9B `item_*`) | Always keep `m_currentAnimationID` as the requested `item_*` even when the visual is already `item` | Item scripts see `item_shoot` / `item_smash` |
| `Character.CurrentFrame` (V9B `item_*`) | Prefer `m_currentAnimationID` over hold `xframe` (`item`). `getCurrentAnimation` reads this | Energy tank / shoot scripts see `item_raise` / `item_shoot` |
| `V09bActor.$ext` | `{ getAPI → SSF2Character wrapper }` so `setOwner` / `spawnAssist` resolve `.owner` | Monitor aura / assist spawn on 9b |
| `V09bActor.forceAttack` | Declared 1–3 arg forward to the wrapper | `[v09b] forceAttack value= ok=` |
| `V09bActor.getType` | `"SSF2Character"` / `"SSF2Item"` / `"SSF2Projectile"` (FMC `slice(4)` → Character/Item/…) | No `call name=getType … absent` |
| `V09bActor` owner helpers | Declares `getStanceMC` / `stancePlayFrame` / `getDamage` / `recover` / `getCurrentAnimation` / `dropItem` / `inState` so item scripts (energy tank) do not #1069 on Ext getOwner | `[v09b] item activate frame=item_raise` |
| `Character.stancePlayFrame` | V9B: assign `stance.xframe` then `tryToGotoAndStop` (FMC) | — |
| `itemPickupAnimationCheck` | After `setState(ITEM_PICKUP)`, call `pickupItem()` (FMC). Vanilla returned false and waited on `item_pickup` stance scripts | Item attaches on grab |
| `Character` / `InteractiveSprite.setYSpeed` | FMC `(amount, absolute = true)` so sealed engine sprite accepts 2-arg timeline calls | no `#1063` on `setYSpeed` |
| `V09bActor.setYSpeed` | Same optional second arg when Ext is the receiver | — |
| `Character.Attack` (V9B + `m_itemJustPickedUp`) | Pickup uses `BUTTON2` (A). Same press would `Attack("a")` → item interrupt → `item_jab`. Skip A-attacks that frame | Pickup attaches with no jab |
| `m_controlFrames` ITEM_PICKUP | Prefer `item_pickup`, else `item`, else `land` (FMC land fallback). 0.9b usually has `item` only | No freeze stuck in ITEM_PICKUP |
| `m_controlFrames` ITEM_TOSS | Skip auto `toss` / `toss_air` when `V9B` (FMC). Old `toss` helper also skipped for V9B | — |
| `Character.toToss` (V9B / no toss) | Facing-relative angle into `tossItem` (not `tossItemOld`). `tossItemOld` faces from absolute angle then mirrors again, so a left-facing throw always became right | Throw follows facing / stick |
| `m_controlFrames` / fat land | `HEAVY_LAND` only `playFrame("heavyland")` when `Utils.hasLabel(…, "heavyland")`; else `land` (FMC). Upspecial → DISABLED → ground sets `HEAVY_LAND` | Land finishes without needing a hit |
| `V09bActor.callProperty` | Forwards a wrapper method. On Error #1063, calls it again with the declared argument count | `[v09b] call name=<name> argc=<n> need=<m> branch=<argc or absent>` |
| `V09bHooks.onHealthBoxPaint` | Sets `healthBox.v9b` and `firstTime` (Shell never set `firstTime` on `DamageCounter`). Scales `charHead` to 0.95 / y −9.65 like FMC. Clears `cacheAsBitmap` on the box so 0.9b `_head` timeline masks still clip (parent cache broke nesting) | `[v09b] healthbox pa id=<stats> first=1 cache=0` |
| `HudMenu.spaceHealthBoxes` | When `healthBox.v9b` and `firstTime`, shifts children by (6, 10) and the box by (−6, −10), then clears `firstTime` — same as FMC, so the PA stays inside the HUD mask | same line once per box |
| `V09bHooks.onCharacterSpawn` | `AFTER_CHARACTER_SPAWN` notes a 0.9b fighter | `[v09b] spawn id=<stats> player=<n>` |
| `V09bSsf2EventInject.install` | Deferred `loadBytes` of stub SWF into engine domain; default-package `SSF2Event` + `SSF2API` + `InteractiveSprite` | `[v09b] SSF2Event inject ok=1 via=engine` / `via=already` |
| `V09bSsf2EventInject.ensureInDomain` | From `V09bLoad.characters` (and spawn when event, api, or sprite bare=0): `loadBytes` stub into that character domain | `[v09b] SSF2Event char id=<id> bare=… api=… sprite=… via=need\|have`; inject `ok=1 via=char:<id>` |
| `SwfNineBSsf2Event.MergeStubIntoFile` | Merges stub DoABC2 into the fighter SWF with lazy flag cleared so default-package `SSF2Event` registers in the character domain | Match: no `#1065 Variable SSF2Event` |
| `V09bClank.damage` | `8 + 5 * priority` for priority 0 through 7 | No log. The fixture checks the number |
| `V09bLoad.prepareStage` | Installs `getProp` and calls `captureSong`. `stage` is `V09bStageScript` | `[v09b] stage props id=<id>` |
| `V09bStageScript.getMidground` | Forwards to the `SSF2Stage` owner. Character Ext `pushEffectBehind` calls this through `SSF2API.getStage()` | Fixture: `midground forward` |
| `V09bStage.bindStageData` | Sets `stageData.playSpecificSound` on the loaded document and on its display-list root. The function plays the Sound class from the stage file | `[v09b] stage root same=0` then `[v09b] stage sound name=<name>` |
| `V09bStage.settle` | `V09bFrame.read` copies `cameraParameters`, `stageMusic`, and `loopLoc` from the frame script. The integer pool is variable-length. A branch or debug opcode does not stop the read before the camera object. The file is scanned in place and only the DoABC block is copied. A failed read is remembered on the clip so `getProp` does not read it again. A short read returns false | `[v09b] frame read err=` |
| `V09bStage.prop` | `camera`, `musicLoop`, and `stage`. `camera` runs `settle` first. The camera window stays the screen size | `[v09b] stage camera id=<id> layers=<n> settled=<0 or 1> box=screen` once |
| `V09bStage.captureSong` | Stores the Sound whose name contains the `stageMusic` string, or else `bgm`, the stage id, or any other Sound, as `v09b_stage_music` | `[v09b] stage music class=<qualified name>` |
| `V09bStage.musicName` | Plays the stored class as `v09b_stage_music:<stage id>`. The document has no `getID`, so the id is `LevelData.stage`. A `stageMusic` string is that string | `[v09b] stage music id=<id> name=<name> loop=<n>` or `missing` |
| `V09bStage.artLinkages` | `bg` and `bg2` through `bg5` when each value is a string | No log. The fixture checks the list |
| `V09bFrame.arm` | Copies each clip's `frame1` assignments onto it. `type` and `movement1` are still empty until then | `[v09b] stage markers id=<id> children=<n> typed=<n> platforms=<n> move=<n> fg=<n>` |
| `V09bStage.dress` | Binds `stageData` on the live clip, then runs `settle` and `arm` | `[v09b] stage root same=0` when the clip is already showing |
| `V09bMod.registerPlatform` | Maps `DynamicPlatform` to `MovingPlatform` so `findObjects` ticks the clip | `[v09b] platform slide x=<n> y=<n>` |
| `V09bStageScript.update` | Plays each hazard clip while `SSF2API.isHazardsOn` is true. A missing flag stays on. The watcher uses the stage movie `V09bStage.dress` stored, plus `terrain`, the three layers, and `StageParentRef`. A clip counts when its class or instance name contains `hazard`, or when it has more than one frame and the name is a stage prop (`leaf`, `leave`, `pikmin`, `onion`, `pellet`, `eggrobo`, `islandtilt`, `lantern`, `lanturn`, `whispy`). Platforms, spawns, bounds, and terrain do not count. Zero clips logs the class names on that movie | `[v09b] hazard on=<0 or 1> clips=<n>`, `[v09b] hazard names n=<n> sample=<classes>`, `[v09b] hazard tick n=<n> frame=<n> total=<n>`, `[v09b] hazard play name=<class> frames=<n>` |
| `V09bStage.camera` | Maps `bg` through `bg5` and `fg`, with each layer's pan multipliers. `width_override` stays off `width`. A locked `backgroundStage` or `stage_background.path` leaves those layers off | `[v09b] stage camera id=<id> ... bg=locked` or `bg=stage` |
| `V09bStage.backgroundClips` | Builds MovieClips for each `backgrounds` linkage from the stage SWF domain. [Camera background](stage-background.md) `placeNineBBackground` asks `v09b.backgroundClips` and parents those clips instead of booting the whole stage stub | `[v09b] stage bg clips id=<id> n=<n>`, `[camera_background] 9b bg id=<id> n=<n>` |
| `ExpansionStageResources.nineBStageClip` | Builds `stage_` plus `getID()` | `[v09b] stage clip id=<id> linkage=<name>` |
| `ExpansionStageResources.uniqueExpansionId` | A folder whose id is already a Beta stage **UrlOverride**s that Resource to the expansion SWF and keeps the id (so `stage_<id>` still matches). Only another expansion claim bumps | `[ResourceManager] override stock id=` / `Discovered stage expansion: <id>` |
| `OneClickReceive` folder skip | A Sandbox folder in the same download leaves the 0.9b files out. A 0.9b-only download is kept | The install window counts the left-out files |
| `SwfBitmapSmoothing.Disable` | In the SWF, smoothed bitmap fills (`0x40` / `0x41`) become non-smoothed (`0x42` / `0x43`). Import and `DisableUnder` call it | Fixture: fill `0x41` → `0x43` |

## Files

| File | Role |
| --- | --- |
| `shell/src/mods/v09b/src/V09bMod.as` | Registers `v09b.*` doors plus `AFTER_CHARACTER_SPAWN` / `BEFORE_HEALTHBOX_PAINT` hooks; calls `V09bSsf2EventInject.install` |
| `shell/src/mods/v09b/src/V09bSsf2EventInject.as` | Embeds `assets/ssf2event_stub.swf` and injects into engine domain |
| `shell/src/mods/v09b/stub/` | Sources for the stub SWF (`SSF2Event`, `SSF2API`, `InteractiveSprite` default-package) |
| `src/Services/SwfNineBSsf2Event.cs` | Merges stub DoABC2 into the fighter SWF with lazy flag cleared |
| `src/Services/SwfBitmapSmoothing.cs` | Rewrites smoothed bitmap fills in expansion SWFs |
| `shell/src/mods/v09b/src/V09bLoad.as` | Character list and stage `getProp` |
| `shell/src/mods/v09b/src/V09bStats.as` | Stat record |
| `shell/src/mods/v09b/src/V09bApi.as` | `initAPI` class |
| `shell/src/mods/v09b/src/V09bActor.as` | Ext Proxy + 0.9b aliases |
| `shell/src/mods/v09b/src/V09bHooks.as` | Spawn + health-box hooks |
| `shell/src/mods/v09b/src/V09bClank.as` | Clank damage |
| `shell/src/mods/v09b/src/V09bStage.as` | Camera record and embedded song |
| `shell/src/mods/v09b/src/V09bFrame.as` | Reads the frame-script assignment from the stage file |
| `shell/data/ssf2mm/v09b/mod.json` | Mod listing |
| `patches/engine2` and each `patches/vanilla/<sha>` | `ResourceManager.as`, `Character.as`, `CharacterData.as`, `Projectile.as` |
| `expansions/.../ExpansionStageResources.as` | `prepareStage` and `nineBStageClip` |
| `src/Services/OneClickReceive.cs` | Keeps a 0.9b-only download |

## Rebuild

From `SSF2 Shell Base`: compile the stub first (`python …/n2f.py asconfig --project shell/src/mods/v09b/stub/asconfig.json`), then `tools/build-mod.ps1 v09b` and `tools/build-mod.ps1 expansions`. The engine patches apply on the next `python tools/shellbase.py build`. The played `engine2.swf` stays the previous build until that command runs. `v09b/fixture/run-fixture.ps1` checks the stat, clank, and camera functions without the engine.

## Check

1. `run-fixture.ps1` ends with `OK`.
2. `tools/build-mod.ps1 v09b` and `tools/build-mod.ps1 expansions` succeed.
3. One-click tests: a `V.9B` folder alone is listed; a download that also has Sandbox still leaves the 0.9b file out.
4. After an engine rebuild, a match with an imported 0.9b character logs `[v09b] characters`. A 0.9b stage logs `[v09b] stage props` and `[v09b] stage clip`.
5. Boot logs `[v09b] SSF2Event inject ok=1 via=domain` (or `via=already`). A fox4/Eggman match must not log `Variable SSF2Event is not defined`.

## Fixed

### Versus health HUD PA not masked for 0.9b

Symptom: In a versus match, a 0.9b fighter’s portrait (`charHead`) spilled past the health-box mask. Beta cast PAs stayed clipped.

Function: FMC sets `m_healthBoxMC.firstTime = true` before scaling `charHead` and before `HudMenu.spaceHealthBoxes` realigns v9b children into the mask. Shell’s `DamageCounter` path never set `firstTime`, so `V09bHooks.onHealthBoxPaint` skipped the scale and HudMenu had no v9b offset. `DamageCounter` also sets `cacheAsBitmap`, which stops nested 0.9b `_head` timeline masks from clipping. Fix: the hook sets `v9b` + `firstTime`, clears `cacheAsBitmap`, and scales the head; `spaceHealthBoxes` applies the FMC (6, 10) child / (−6, −10) box offset once.

Log: `[v09b] healthbox pa id=<stats> first=1 cache=0`

### No Final Smash triangle / PA on 0.9b

Symptom: Activating Final Smash on a 0.9b fighter skipped the HUD triangle, or showed an empty template.

Function: `SpecialAttack` only opened the triangle when `FinalSmashCutin` was set; most 0.9b SWFs leave it empty. `V09bStats.transform` defaults `finalSmashCutin` to `<statsName>_fs_cutin`. `makeFsCutinMC` uses stamp-time `fs_bust.png` when present, else **`select_src`** (already a face chip — no template match), else charselect; scale **1.0**, **x = −80**. Matching only runs in `warmFsBust` during select_from_head. A CSS-path warm that rematched on every pick froze expansion CSS and blanked palette PAs — that path is removed.

Log / check: CSS pick stays snappy (no `bust via=charselect` on select). Fire FS — `fs cutin id=… via=bust|select_src scale=1 x=-80`, face left in the wedge.

### Marth #1069 on a 0.9b stage (`pushEffectBehind`)

`MarthExt.pushEffectBehind` calls `SSF2API.getStage().getMidground().swapChildren(...)`. `getStage()` returns `V09bStageScript`, which had no `getMidground`, so Error #1069 fired on every sword effect (and the same pattern hits other Ext scripts). The script now forwards layer getters to the `SSF2Stage` wrapper. Check: fixture `midground forward`; a Marth match on `saturnvalley2` must not log `MarthExt/pushEffectBehind` #1069.

### Bitmap fills look blurry (Allow smoothing left on)

Many 0.9b SWFs ship shape bitmap fills as type `0x40` / `0x41` (smoothed). `SwfBitmapSmoothing.Disable` rewrites those to `0x42` / `0x43` (not smoothed) in the file. Import of a character or stage runs that pass. `DisableUnder` walks every `.swf` / `.ssf` under `expansions`. Check: a fixture shape with fill `0x41` becomes `0x43`.

### Set Stage BG does not show a 0.9b picture

Picking a 0.9b stage as the camera background waited for beta overlay sprites. Those linkages live in the stage file, so the wait ended with no picture. `V09bStage.backgroundClips` builds the clips from that file, and the camera background mod puts them in place of the match scenery. The lines are `[v09b] stage bg clips id=<id> n=<n>` and `[camera_background] 9b bg id=<id> n=<n>`. When that door was missing, `placeNineBBackground` fell through to `MenuBgStageStub`, which boots the whole stage timeline and can throw Error #1010 on an unrelated match. An Array from the door (even empty) now stops that stub.

### Set Stage BG is covered by the 0.9b scenery

Set Stage BG stores `stage_background.path`. A locked camera stage stores `backgroundStage`. `V09bStage.camera` was still copying `bg` through `fg`, and `Vcam.makeBG` drew those on top of the locked picture. While either flag is set, the layers stay off. The line is `[v09b] stage camera id=<id> ... bg=locked`.

### Match start on a 0.9b stage

Kwik-E-Mart (`fourside2`) logged `[v09b] stage props id=fourside2` and then Error #1010 in `GameController.actuallyStartMatch`. That line is `getProp("stage") || MetaData.BASE_CLASSES.SSF2Stage`. The file has no `MetaData`. `getProp("stage")` now returns `V09bStageScript`.

### No music on a 0.9b stage

Kwik-E-Mart's song is the class `fourside2_bgm` on the stage file. `getProp("music")` is a list of separate music resource ids, so returning that class name made the loader look for a resource that does not exist. `onPatchedPlayMusic` asks `v09b.stageMusic` when the song name is empty. The first play still logged no `[v09b] stage music` line, because `stageMusic` on the document was empty. `captureSong` stores the Sound class whose name contains `bgm`.

### No background on a 0.9b stage

Kwik-E-Mart's art is the class `fourside2_bg`, and `cameraParameters.bg` is the string `"fourside2_bg"`. `bg2` through `bg5` are `building6`, `building4`, `building2`, and `building3`. Those fields are assigned in `MainTimeline.frame1`, after `Security.allowDomain`. A live match logged `loop=NaN`, then Error #3207 when the frame was entered again. `V09bFrame.read` copies the assignment from the bytecode. The next fourside2 match logged `[v09b] stage camera id=fourside2 layers=5` and the Kwik-E-Mart picture is on screen. `Vcam.makeBG` draws `backgrounds[].linkage_id`. Each layer keeps its `xPanMultiplier_<name>` value. Hazard clips that live in that background are drawn with it and stepped by `Vcam.nextFrameBG`.

### Battlefield squishes the fighters

`battlefield4` sets `width_override` to 896 and `height_override` to 650. The same two keys are on other 0.9b stages. Those numbers are the stage plate. `V09bStage.camera` used to copy them onto `width` and `height`. `Vcam.camControl` then scales the stage parent by `640 / 896` on X and `360 / 650` on Y, so the fighters squash. The camera window now stays the screen size. The line is `[v09b] stage camera id=battlefield4 box=screen`.

### Meteo Voyage throws Error #1010

`arwingTakeoffRing_34.frame1` calls `MovieClip(root).stageData.playSpecificSound("meteo_arwing_boost")` whenever that clip enters frame 1. Once the stage is on screen, `root` is the game document, not the loaded file. The first bind only set the loaded file, so the call still threw every loop and the match lagged out. `bindStageData` now sets the same function on the live clip's display-list root. The sound is still looked up on the stage file. The log is `[v09b] stage root same=0` and then `[v09b] stage sound name=meteo_arwing_boost`.

### Meteo Voyage runs out of memory

`meteovoyage3.swf` is an uncompressed file of about 143 MB. `V09bFrame.read` copied that whole file, then copied it again while looking for the script block. The player logged `[v09b] frame read err=Error: Error #1000` and then Error #1000 again from `V09bStage.loggedCamera`, and the match died. `abcBlocks` now walks the file where it sits and copies only the DoABC block. A failed read sets `v09b_frame_failed` so the camera lookup does not scan it a second time. The line that shows the stage got past the read is `[v09b] stage camera id=meteovoyage3`.

### Pokemon Stadium 3 returns to the title

`pokemonstadium3` logged `[v09b] stage props id=pokemonstadium3` and then Error #2030 in `V09bFrame.skipNamespaces`. The integer pool was read as 4-byte values. That file's integer is a 3-byte `s32`, so the namespace pool started too early and the read ran off the end of the ABC. `getProp("camera")` called `settle` again outside the dress catch, and the match returned to the title. `intPool` now reads `s32`, `uintPool` reads `u30`, and `readBytes` catches a short read and logs `[v09b] frame read err=`. A failed settle sets `v09b_frame_failed` so dress and `stageMusic` do not throw again.

### Mushroom Kingdom 3 dress throws Error #2030

`mushroomkingdom32` logged `Resource could not be found: bgm_v09b_mushroomkingdom32`, then `[ModHost] patch v09b.dressStage` Error #2030 at `V09bFrame.intPool`, then the same from `v09b.stageMusic`. Its ABC integer pool is 62 entries (70 variable-length bytes). A fixed `readInt` walk consumed 244 bytes and left the rest of the ABC misaligned. `intPool` uses `s32`. Check: fixture `mk32 int pool`; a match must not log `v09b.dressStage` / `v09b.stageMusic` Error #2030.

### Saturn Valley has no picture and no song

`saturnvalley2` logged `[v09b] stage camera id=saturnvalley2 layers=0 settled=0` and `[v09b] stage music id=saturnvalley2 missing`. `MainTimeline.frame1` picks a song with `randomSort` and then assigns `cameraParameters`. That script contains debug opcodes and branches, so the straight-line reader returned before `newobject`. The camera object at the end of the script has `bg` `saturnvalley2_bg`. The Sound classes are `rockinsaturn` and `FinalShowdownBossmusic`. Neither name contains `bgm`. The same shape is `pokemonstadium3_bg` with loop `13042`.

### Chaos Shrine 2 is black and song titles are class names

`chaosshrine2` builds a music array, `randomSort`s it, then a switch sets `loopLoc` / `songName` before `cameraParameters` (`bg` `chaosshrine2_bg`). `V09bFrame.run` stopped before that object: the frame uses `constructprop Array`, `MultinameL` index gets, and `kill` before `lookupswitch` — not plain `newarray`. Jump offsets are ignored so every switch case is visited; `kill` / runtime multinames are handled; `cameraParameters` applies; each `songName` is stored on `v09b_song_titles`. Check: `[v09b] stage camera id=chaosshrine2 layers=` ≥ 1 and `settled=1`; song HUD shows `Kingdom Hearts…`.

### A 0.9b hazard stays on its first frame

The match log was `[v09b] hazard on=1 clips=0` on Distant Planet (`children=25`), Hidden Leaf Village, and Sky Sanctuary. Those files do not export a class whose name contains `hazard`. Distant Planet's props are `foregroundLeaf` and `pikminLeaf`. Sky Sanctuary's are `eggroboclip` and `IslandTilt`. Dream Land's Whispy is still `whispywoodshazard_4`. `initialize` watches the movie `dress` counted. `update` calls `play` on each clip that matches. Zero clips logs `[v09b] hazard names n=<n> sample=<classes>`.

### A 0.9b platform does not move

Smashville's moving platform logged `[v09b] stage markers id=smashville2 children=23 typed=0 platforms=0 move=0`. `smashvillePlatformBack_17.frame1` sets `type` to `platform` and `movement1` with `xSpeed` `2.4`, and that script has not run when the match reads the clip. The stage clip built with `new` has no `loaderInfo` bytes. `V09bFrame.arm` reads the loaded document and copies `frame1` onto each clip. `StageData.findObjects` only calls `PERFORMALL` for a platform whose `className` resolves. `DynamicPlatform` is not in the beta class list, so the clip was built and never ticked. `registerClassAlias` maps that name to `MovingPlatform`. A live Smashville match showed the town sliding. The log is `[v09b] platform slide x=-95.2 y=62.8` and `fg=4`.

### The first 0.9b song stays on the next stage

Every 0.9b stage played as the id `v09b_stage_music`. `SoundQueue.playMusicStock` returns when that id is already `m_currentSongID`. `ResourceManager.getLibraryClass` also stops at the first loaded stage whose document has `v09b_stage_music`. The stage document has no `getID`, so the log stayed `name=v09b_stage_music` and the song HUD never ran. `playName` uses `LevelData.stage`. The log line is `[v09b] stage music id=<id> name=v09b_stage_music:<id>`.

### Tails argument errors

A tails2 match logged Error #1063 and Error #1006 with an empty stack after `Lucario initialized`. `callProperty` logs the method name and argument count. On #1063 it calls the wrapper method again with that method's declared argument count.

### peach9b match: ModHost AFTER_CHARACTER_SPAWN #1069, no `[v09b] characters`

A peach9b VS match logged `hook AFTER_CHARACTER_SPAWN #0 error: ReferenceError: Error #1069` and never `[v09b] characters` / `actor wrap`. Two causes: `V09bHooks.onCharacterSpawn` read sealed `m_characterStats` (use `getCharacterStat("v9b")` / `CharacterStats`), and `RealExpansionsMod` registered the fighter as `Resource.CHARACTER` at `expansions/<id>/` so `validateResource` never called `v09b.characters`. Registration is now `expansions/character/<id>/` with `expansion:true` → `CHARACTER_EXPANSION`. `transform` sets `statsName` to the resource id so CSS `peach9b` does not keep the SWF's internal name (`beach`). Check: `[v09b] characters id=peach9b n=1`, `[v09b] actor wrap=`, `[v09b] spawn id=peach9b`, no spawn `#1069`.

### peach9b: Started loading, no Loaded, #1010 in `m_charRun`

Match queued `peach9b` then removed it from the load queue with no `Loaded:` line and no `[v09b] characters`. SoftFail hid the miss. `Resource.Location` rewrote `expansions/character/peach9b/peach9b.swf` into `expansions/character/character/peach9b/peach9b.swf`, so the URLLoader failed. Location now keeps an already-full `expansions/character/` path. Soft-fail unload logs `loc=`. Check: `Loaded: peach9b`, `[v09b] characters id=peach9b`, no soft-fail unload for that id.

### peach9b: `ItemData.importData` Error #1069 before spawn

After the SWF loaded, `Stats.createCharacterDataFrom` → `addItems` threw Error #1069 on sealed `ItemData.importData`. Peach turnip items carry 0.9b-only keys (`ability`, `throwSpeed`, `useInAir`, `ricochet`). Bracket read of a missing `m_<key>` throws before the soft “doesn't exist” branch. `V09bStats` remaps `throwSpeed` → `tossSpeed` when `tossSpeed` is missing, then deletes the rest and logs `[v09b] item scrub`. Check: scrub lines with `remap=` when present, then `[v09b] actor wrap=` and `[v09b] spawn id=peach9b` with no ItemData `#1069`.

### Toon Link down-B: held pointer but no throw feel

Symptom: `char generateItem … hold=1 ok=1 held=1 data=1` after down-B, but the bomb is not visibly held and grab does not toss.

Cause: (1) scrub deleted `throwSpeed` without writing `tossSpeed` — remapped. (2) Second return after remap: Shell `generateItem` hold path only assigned `m_item` and skipped vanilla `PickedUp = true`, `SetPlayer`, `inheritPalette`, and `updateItemHolding`, so grab/toss never sees a held item.

Fix: remap `throwSpeed`→`tossSpeed`; restore the four hold-attach lines on `generateItem`. Log: `picked=` `toss=` `speed=` `frame=` on generateItem; `[v09b] toss …` when `toToss` runs. Check: scrub `remap=throwSpeed:tossSpeed`; generateItem `picked=1 toss=1`; down-B hold visible and grab tosses.

### Beta API gaps (host, events, scrub)

Symptom: 0.9b packs that call SSF2API methods beyond the thin host, listen on renamed event constants, or ship unknown `pData`/`aData` keys hit `#1006` / silent misses / `#1069`.

Fix: Host + default-package stub forward the common match API; stub `SSF2Event` aliases old names to beta dispatch strings; `V09bStats` remaps recoverable item keys then scrubs item, projectile, and attack objects. Check: fixture `OK`; match logs scrub remaps without ItemData/ProjectileAttack `#1069`; no `#1006` on `hitTestGround` / `generateItem`.

### knux_sora: `CharacterData.importData` Error #1069 (`weight2`)

`knux_sora` Hyper form `cData` includes `weight2:250`. FMC `CharacterData` declares `m_weight2`; Shell did not, and sealed `importData` used `this["m_"+obj] !== undefined`, which throws Error #1069 on a missing field. Shell now declares `m_weight2` and uses FMC’s try/catch import (with the existing `sounds` null-guard). `V09bLoad` remaps folder `statsName` only on `getChar1` so Hyper keeps `knux_supersora`. Check: `[v09b] characters id=knux_sora n=2`, then spawn with no CharacterData `#1069`.

### knux_sora: hitbox preload `knuxbomb/frame1` Error #1009 soft-teardown

The same SWF works in FMC Beta. `HitBoxManager.getOrCreate` builds a `knuxbomb` clip; `frame1` does `self = SSF2API.getProjectile(this)` then `self.setYSpeed(12)` even when `self` is null (no live projectile during hitbox scan). Flash reports that as uncaught `#1009` without aborting `Character` construction. Shell’s stream treated it as fatal because `GameController.stageData` is still null inside the `StageData` constructor (`stageData = new StageData(...)` assigns only after). `isLiveMatchContext` now also trusts `GameController.isStarted`, so match-load `#1009` from 9b frame scripts is logged and the match stays up like FMC. Check: `[v09b] characters id=knux_sora n=2`, `[v09b] spawn`, `uncaught tolerate — stay in match`, no `fatal-now` / title bounce.

### Metal Sonic (and other 9b) smash `frame1` #1009 spam at match load

Symptom: Starting a match with Metal Sonic (and similar 0.9b packs) floods `[ssf2_stream] UNCAUGHT … #1009` with stack `metal_forwardsmash_…/frame1` → `MovieClip/gotoAndStop` → `HitBoxManager$/getOrCreate`. Match still loads (`tolerate — stay in match`).

Cause: Same bake path as knuxbomb. `getOrCreate` seeks every label; nested attack clips run timeline `frame1` that touches null API/owner. AS3 does not catch those in the `try/catch` around `gotoAndStop`.

Function: `StreamCrash.noteHitboxBake1009` — when stack is `HitBoxManager`/`getOrCreate`, one summary line instead of a full dump per frame. Editing the pack SWF is the only way to remove the throw itself.

Log: `uncaught tolerate — hitbox bake #1009 (0.9b frame script @…)` then occasional `n=`.

### Push-apart `#1009` every tick (`InteractiveSprite.hitTest`)

`Character.m_pushAwayOpponents` calls `hitTest` with optimized true. A 0.9b fighter with no `CurrentAnimation` hit `mySprite.CurrentAnimation.getHitBoxes` and threw Error #1009 every frame. [Match frame](match-frame.md) null-guards `my` the same way as `their`, and skips the `Missing hitboxes` print on the optimized path so a null `fall` anim does not spam the log. Check: no `#1009` at `InteractiveSprite$/hitTest` from `m_pushAwayOpponents`; no storm of `Missing hitboxes for animation … fall`.

### Stuck on `fall` / frozen until hit

Upspecial ends in `DISABLED` (helpless); touching ground sets `HEAVY_LAND`. Shell always `playFrame("heavyland")` in that state; knux has no `heavyland` label (Bandana Dee does), so the sprite stayed on `fall`, land lag never finished (`done`), and controls stayed locked until a hit forced a state change. FMC only plays `heavyland` when `Utils.hasLabel`; otherwise `land`. Shell also gates V9B `playFrame` id updates with `hasLabel` (`currNull key=…_heavyland label=fall` was the earlier symptom). Check: up-B → land → idle without getting hit; no Missing hitboxes / `currNull … heavyland`.

### `extraHitTests` Proxy recurse (`call name=extraHitTests … branch=err`)

`SSF2GameObject.extraHitTests` calls the Ext when `"extraHitTests" in _api`. `V09bActor` is a Proxy over the wrapper, so `in` was true and the call bounced into the wrapper with a non-sprite caller (`branch=err`). FMC’s Ext hook is optional and returns false. `V09bActor.extraHitTests` is declared and returns false. Check: no `[v09b] call name=extraHitTests`.

### knux_sora: Adapt `#1063` / `#1006` on bomb listeners and timers

`knuxbomb/frame1` calls `SSF2API.addEventListener(self, GROUND_TOUCH, …)`. The character stub always forwarded owner-first into `m_api`. Beta `SSF2API` is 3-arg and has no `createTimer`, so the stub threw `#1063` / `#1006`. FMC’s `SSF2API update for 9b` null-splits: null → `m_api` with beta arity, else `owner.addEventListener` / `owner.createTimer`. [Character import](character-import.md) `SwfNineBApiStub` applies that rewrite on import (and to already-copied fighters when re-run). `V09bApi` still unwraps Ext → `.owner` from get* so the owner is the engine sprite that owns those methods. Check: import note or patched stub `param1.createTimer`; no storm of `#1063` on `SSF2API$/addEventListener` or `#1006` on `createTimer`/`destroyTimer`.

### Timeline `#1065` Variable SSF2Event is not defined

Symptom: fox4/Eggman (and other 0.9b) frame scripts throw `ReferenceError #1065: Variable SSF2Event is not defined` (e.g. `fox_idle_137/frame1`). Mod Manager `ssf2_stream` logs and tolerates; Sandbox often hides the same throw.

Cause: timeline Multinames look up bare `SSF2Event` in the **character** `ApplicationDomain` default package. The SWF only ships `com.mcleodgaming.ssf2api.core.SSF2Event`. Injecting default-package `SSF2Event` into the engine domain logs `ok=1 via=engine` but does **not** stop `#1065`.

Fix: [Character import](character-import.md) `SwfNineBSsf2Event` merges the stub’s `DoABC2` (default-package `SSF2Event` + `StubMain`) into the fighter SWF with lazy cleared (`flags=0`), marker `.ssf2event-merged`. When a merged SWF still reports `bare=0` at load (Eggman/Spider-Man had the marker and StubMain ABC but CSS still threw `#1065`), `V09bSsf2EventInject.ensureInDomain` also `loadBytes` the stub into that character domain from `V09bLoad.characters`.

Log: `[v09b] SSF2Event char id=<id> bare=1 via=have` or `bare=0 via=need` then `inject ok=1 via=char:<id>`; no `Variable SSF2Event is not defined` on CSS idle or match.

### Timeline `#1065` Variable SSF2API is not defined

Symptom: Sailor Moon (and similar) `jump_midair` / other frames throw `ReferenceError #1065: Variable SSF2API is not defined` during `Character.playFrame` → `gotoAndStop`.

Cause: same Multiname rule as `SSF2Event` — bare `SSF2API` must exist in the **character** domain. Packs that only ship `com.mcleodgaming.ssf2api.core.SSF2API` (or none in that domain) fail the bare lookup even when `initAPI` wired the packaged stub.

Fix: stub SWF also exports default-package `SSF2API` (forwards to engine `com.mcleodgaming.ssf2.api.SSF2API` via `getDefinitionByName`). `ensureInDomain` re-injects when `api=0` even if `SSF2Event` is already present.

Log: `SSF2Event char id=<id> bare=… api=0 via=need` then `inject ok=1 via=char:<id>`; midair jump must not log `Variable SSF2API is not defined`.

### Timeline `#1065` Variable InteractiveSprite is not defined

Symptom: Toon Link (and similar) `link_new_fsmash_34/frame15` throws `ReferenceError #1065: Variable InteractiveSprite is not defined` during `stancePlayFrame` → `gotoAndStop`.

Cause: same Multiname rule as `SSF2Event` / `SSF2API` — bare `InteractiveSprite` must exist in the **character** domain. Engine class is `com.mcleodgaming.ssf2.engine.InteractiveSprite`; timeline coerce / `InteractiveSprite()` looks up the default package.

Fix: stub SWF also exports default-package `InteractiveSprite`. `ensureInDomain` re-injects when `sprite=0` even if event and api are already present.

Log: `SSF2Event char id=<id> … sprite=0 via=need` then `inject ok=1 via=char:<id>`; fsmash must not log `Variable InteractiveSprite is not defined`.

### Timeline `#1006` getCamera is not a function

Symptom: Falcon-based 0.9b (Spider-Man) `Get_Up_157/frame1`, `Land_43/frame1`, and dash-attack frames throw `TypeError #1006: getCamera is not a function` (first use hitch / freeze).

Cause: those frames call `com.mcleodgaming.ssf2api.core.SSF2API.getCamera().shake(...)`. Older embedded stubs never declared `getCamera` (they have `shakeCamera` only), so the call is not a function even when `m_api` is set. Match reload still needs `V09bLoad.rebind` so `initAPI` fills `m_api`, but rebind alone does not add the missing stub method.

Fix: `SwfNineBApiStub` inserts `getCamera` → `m_api.getCamera()` when the packaged stub lacks it (import and `EnsureUnderCharacterExpansions`). `V09bApiHost.getCamera` already forwards to beta. Rebind stays required for a fresh MC.

Log: stub export shows `function getCamera`; match land / get-up must not log `#1006: getCamera is not a function`.

### Timeline `#1063` destroyTimer Expected 1 got 3

Symptom: Falcon FSmash / FinalSmash frames call `self.destroyTimer(1, 0, func)` on the engine sprite from `getCharacter` → `#1063` and a first-use hitch.

Cause: `InteractiveSprite.destroyTimer` only accepted a `Function`. `V09bActor` already picks the Function among up to three args, but timelines get `.owner`, not the Ext.

Fix: `InteractiveSprite.destroyTimer(a, b, c)` finds the Function among the args (same as `V09bActor`).

Log: no `#1063` on `InteractiveSprite/destroyTimer` during FSmash; tolerate lines may include `UNCAUGHT ctx i=… id=…` with state info.

### Timeline `#1069` setLandingLag / getItem / flipX / getGrabbedOpponent on Character

Symptom: 0.9b frame scripts throw `ReferenceError #1069: Property setLandingLag not found on com.mcleodgaming.ssf2.engine.Character` (and the same for `getItem`, `flipX`, `getGrabbedOpponent`).

Cause: `V09bApi.getCharacter` returns the engine sprite (`.owner`), so timelines call Ext helpers on sealed `Character`. FMC duplicates those helpers on `Character.as`. Shell already had them on `V09bActor` only.

Fix: `Character.getItem` → `getItemAPI` (same as `SSF2Character.getItem`). `Character.setLandingLag` forwards to `APIInstance.instance` when present. `Character.flipX` mirrors when `!isFacingRight()` (FMC). `Character.getGrabbedOpponent` returns `m_grabbed[0]` or null (FMC pure Character). `V09bActor.getItem` also forwards to `getItemAPI`.

Log: no `#1069` for `setLandingLag` / `getItem` / `flipX` / `getGrabbedOpponent` on `Character` during 0.9b specials.

### Pikachu_C match start `#1069` isStandBy

Symptom: Training with `Pikachu_C` (often CPU) floods `Error #1069: Property isStandBy not found on Character` from `pika_frozen_80/moveTelly` on every timer tick.

Cause: `getCharacter` returns the engine sprite. FMC timelines call `isStandBy`; Shell only had `isStandby` and the alias on `V09bActor`.

Fix: `Character.isStandBy()` → `isStandby()`.

Check: match with Pikachu_C has no `isStandBy` `#1069` storm.

### Item pickup freezes / never attaches on 0.9b

Symptom: picking up a stage item freezes the 0.9b fighter until hit, or the grab anim plays and the item stays on the ground.

Cause: (1) engine always `playFrame("item_pickup")` but 0.9b has `item` only. (2) vanilla `itemPickupAnimationCheck` sets `ITEM_PICKUP` and returns false, relying on `item_pickup` stance scripts to call `pickupItem` — those scripts never run on 0.9b. FMC calls `pickupItem()` right after `setState(ITEM_PICKUP)`. Regression: `Character.as.patch` hunk body counts were short after item-helper inserts (`@@ 570` / `@@ 14689` / `@@ 14709`), so `apply_patch` failed early and the pickup hunks never reached the built engine.

Fix: `itemPickupAnimationCheck` → `return pickupItem()` after setState (FMC). m_controlFrames: `item_pickup` else `item` else `land`. ITEM_TOSS / old toss helper skip when `V9B`. Keep patch `@@` added counts equal to the following `+`/`=` body lines.

Log: grab attaches the item; fighter keeps moving.

### Mordecai uspec `#1063` setYSpeed Expected 1 got 2

Symptom: `ArgumentError #1063` on `Character/setYSpeed(). Expected 1, got 2` from `Mordecai___Rigby_uspec_air_*/frame4` (and other 0.9b timelines).

Cause: `V09bApi.getCharacter` returns the engine sprite. FMC `setYSpeed` takes optional `absolute`; Shell `Character` / `InteractiveSprite` only declared one argument.

Fix: `setYSpeed(amount, absolute = true)` on `InteractiveSprite`, `Character`, and `V09bActor`.

Log: no `#1063` on `setYSpeed` during uspecial.

### Pickup also jabs on 0.9b

Symptom: pressing A to pick up a stage item attaches it and also swings (`item_jab` / charge click).

Cause: `m_checkItem` picks up on `BUTTON2`, then `m_charAttack` runs the same press. `m_itemJustPickedUp` only skipped interrupt for `a_forward` / `a_air`, so standing `Attack("a")` still hit item `FrameInterrupt` → `forceAttack("item_jab")`.

Fix: V9B `Attack` returns early when `m_itemJustPickedUp` and `Atktype === 1`; interrupt skip covers all `a*` frames that frame.

Log: pickup with no `forceAttack value=item_jab` on the same press.

### Cannot swing swords / use Gust Jar on 0.9b

Symptom: holding a beam sword, bat, or Gust Jar and pressing attack does nothing useful (no swing / no jar blast), or the swing pose plays but no hitboxes / Gust Jar blast.

Cause: stage items’ `FrameInterrupt` calls `playFrame("item_jab")` and `forceAttack("item_jab")`. Beta fighters ship those labels and `aData` rows. 0.9b has `item` only and no `item_*` attacks. Remapping `forceAttack` onto `Attack("a")` armed the jab and dropped item hold boxes, so the bat/sword never connected. `getType` was also absent on `V09bActor` (bat load logged `call name=getType … absent`).

Fix: `ensureItemAttacks` copies donor `aData` onto `item_*`. `playFrame` aliases missing labels to `item` (prefer). `Attack("item_*")` skips interrupt re-entry. `V09bActor.getType` / `forceAttack` declared.

Log: `[v09b] item atk id=… add=item_jab,…`; `forceAttack value=item_jab ok=1`; bat/sword hits.

### Item smash charge / ray gun / other item states on 0.9b

Symptom: jab works; hold-smash only plays the charge click; ray gun / Gust Jar log `forceAttack ok=1` but no laser / no blast.

Cause: (1) `ensureItemAttacks` cloned `a_forwardsmash` / `b`, so every restart played `chargeClick`. (2) Hold `item` timeline `done` calls `endAttack`/`toIdle` → `forceEndAttack` at `exec=2` (also stand/fall and `CancelWhenAirborne`). So `same=1` never fired and charge reset every tick. (3) Beta characters call `item.activateItem()` from `item_*` timeline scripts; 0.9b has no those labels.

Fix: Mario-shaped `item_*` templates; skip `Attack`’s `stancePlayFrame(1)` on V9B `item_*`; `forceEndAttack` / `toIdle` ignore only charge frames (`item_smash` / `item_homerun`) unless `m_v9bItemAllowEnd`; jab/tilt/raise end on script `done` so pummel works; skip stand/fall and airborne auto-ends for all `item_*`; `v9bTickHeldItemAttack` charges smash and activates non-charge; `playFrame` keeps the `item_*` anim id.

Log: `item endAttack skipped frame=item_smash`; `item charge n=` climbs; `item activate frame=item_smash` on release; jab shows `item endAttack frame=item_jab` (no skipped).

### Item swing freezes / crashes the match on 0.9b

Symptom: picking up a beam sword (or loading items with a 9b fighter out) spam-logs `item frame from=item_jab to=a` and the game locks up.

Cause: `forceAttack("item_jab")` aliased to `Attack("a")`, which called `checkItemInterrupt("a")`, which called `forceAttack("item_jab")` again.

Fix: skip `checkItemInterrupt` when the frame was an aliased `item_*`; `forceAttack` depth guard; alias log once per pair.

Log: at most one `item frame from=item_jab to=a` line; match stays up.

### Item throw always goes right on 0.9b

Symptom: tossing while facing left still sends the item to the right.

Cause: V9B skips the `toss` stance path (FMC) and falls through to `tossItemOld` with an angle that already encodes facing (`20` vs `160`). `tossItemOld` then faces from that absolute angle and mirrors again when `!m_facingForward`, so left-facing throws collapse to ~20°.

Fix: V9B / no-toss branch uses facing-relative angles and `tossItem` (single facing mirror).

Log / check: face left, grab-toss — item travels left; stick opposite facing — back toss.

### Energy tank / assist trophy loop without activating on 0.9b

Symptom: raise / assist pose loops; damage never drops; assist never spawns.

Cause: (1) hold `item` sets `xframe=item`, so `CurrentFrame` was `item` while `m_currentAnimationID` is `item_raise` — EnergyTank only recovers on `item_raise`. (2) `v9bTickHeldItemAttack` (calls `activateItem`) was defined but never invoked from the attack tick. (3) Assist `spawnAssist` / monitor `setOwner` need `owner.$ext.getAPI().owner`.

Fix: V9B `CurrentFrame` returns `m_currentAnimationID` for `item_*`. `m_charAttack` calls `v9bTickHeldItemAttack` each tick. `V09bActor.$ext` matches author Ext (`getAPI` → wrapper).

Log / check: `[v09b] item activate frame=item_raise`; damage ticks down; assist appears; break monitor → shield on the 9b fighter.

### Trophy Stand capture on 0.9b / expansions

Symptom: stock Trophy Stand shows a generic `attack_default` figure for expansion / 0.9b fighters (no `attack_<statsName>` on the item SWF).

Cause: poses are labels on `trophystand`, not pack art.

Fix: pack ships `assets/trophy.png`. If missing, first capture bakes a mid-taunt frame into that file (else `charselect.png`). `Item.forceAttack` asks `expansions.trophyStandPose`. [Expansion character folder](expansion-character-folder.md). `V09bActor` declares barrel/release helpers so capture does not `absent`.

Log / check: `[real_expansions] trophy stand id=<id> via=trophy.png|taunt|charselect`.

## Still open

Spider-Man first special hitch after `getCamera` stub fix: hitbox bake no longer `#1006`; live special still freezes once. Stream stay-in-match tolerate now dumps `UNCAUGHT ctx` (fighter id + `getStateInfo`). Entrance `#1010` (`Entrance_30/frame21` used unset `self`) is patched in the live Spider_Man SWF. Use the ctx lines from the next special to pick the frame.

`generateItem` and similar Ext calls may still hit Error #1063 (`call name=… need=` vs argc) or other `#1009` after spawn; stream tolerates them and the match stays up. Grabs, final-smash cutscene flip/uid, and early `CHAR_HURT` still follow beta unless a hook can cover them — prefer a ModHost door over pasting FMC `Character.as` `V9B` blocks. Health-box head scale is on `BEFORE_HEALTHBOX_PAINT`. A folder whose id is a built-in stage id is still skipped by discovery. `V09bApi` forwards the calls the 0.9b stub makes during a match; a call it does not define throws when a file reaches it. Live check: import a Sandbox `(9b)*` fighter, match, expect `[v09b] characters`, `[v09b] actor wrap=`, `[v09b] spawn`, land from fall, and no `#1063`/`#1006` storm. Stock engine `StageHazard` drivers are **not** ported ([0.9b engine (no hazards)](v09b-engine.md)). Camera and backgrounds still use this page’s `V09bStage` path.

## References

1. [How FMC makes 0.9b characters](fmc-9b-characters.md): FMC-only register / validate / Ext / V9B spawn pipeline (reference for Shell parity).
2. [Built-in mods](built-in-mods.md): how a boot mod registers a patch and how to compile it.
3. [Where things are](where-things-are.md): `patches/engine2`, `tools/build-mod.ps1`, and `tools/shellbase.py build`.
4. [Character import](character-import.md): `ImportIntoShellAsync` copies a character SWF into an expansion folder.
5. [Stage import](stage-import.md): stage SWF copy into an expansion folder.
6. [Music player](music-player.md): `onPatchedPlayMusic` asks `v09b.stageMusic` when the engine passes an empty song name.
7. [0.9b engine (no hazards)](v09b-engine.md): where `SSF2.swf` lives; Shell does not port StageHazard.
8. [CSS select from head PA](css-select-from-head.md): `select_src` bust match used by the FS cutin.
