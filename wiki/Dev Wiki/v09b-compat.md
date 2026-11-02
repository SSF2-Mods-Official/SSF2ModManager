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

`V09bLoad.characters` runs when the expansion has `getChar1`. It passes `V09bApi` to `initAPI` when that function exists, reads each `getCharN(null)`, and `V09bStats.transform` sets `cData.v9b`, `classAPI` to `V09bActor`, `groundToAirMultiplier` to `0.9`, copies `roll_delay` onto `climb_roll_delay`, and sets the same actor class on each projectile and item. A projectile with no `limitOverwrite` gets `false`.

The beta loader builds `new classAPI(engine wrapper)`. `V09bActor` is that object. `getCharacter` returns it. Names the beta wrapper already has are forwarded. `callProperty` logs each name once. On Error #1063 it calls the wrapper again with that method's declared argument count, filling the missing arguments with `0`. `initialize`, `update`, `dispose`, and `__dispose` stay on the actor so they are not forwarded. `isStandBy` calls `isStandby`. `killAllSpeeds` calls `resetMovement`. `inFreeState` with a boolean argument calls the wrapper `inFreeState(0)`.

`CharacterData.m_v9b` is what makes `getCharacterStat("v9b")` and `V9B` true. `importData` only copies a field that already has an `m_` variable.

`V09bClank.damage` returns `8 + 5 * priority` when the fighter is 0.9b and the priority is 0 through 7. Otherwise it returns the charged damage the engine already calculated. `Character.reactionClank` and `Projectile.reactionClank` call `ModHost.door("v09b.clankDamage", ...)`. On a projectile, a 0.9b side does not need `HasEffect` for the clank to count.

`V09bLoad.prepareStage` adds `getProp` on a timeline stage that has `cameraParameters` or `stageMusic` and does not already have `getProp`. `V09bStage.bindStageData` sets `stageData.playSpecificSound` on that document and on the display-list root. The ring calls `MovieClip(root)`, and once the stage is showing, `root` is the game document. The Sound class still comes from the stage file. `V09bStage.prop` answers `camera`, `musicLoop`, and `stage`. `stage` is `V09bStageScript`. `GameController.actuallyStartMatch` reads `getProp("stage")` before `MetaData.BASE_CLASSES`, and a 0.9b file has no `MetaData`. `SSF2API.getStage()` returns that script instance (`SSF2Stage.instance`). Stock stage scripts expose `getMidground` and the other layer getters; `V09bStageScript` forwards those to the `SSF2Stage` wrapper passed into its constructor. `V09bStage.settle` fills `cameraParameters` when it is still empty. fourside2 assigns that object in `MainTimeline.frame1`, after `Security.allowDomain`. Re-entering the frame throws Error #3207 in AIR, and the assignment never runs, so `loopLoc` stays `NaN`. `V09bFrame.read` reads `cameraParameters`, `stageMusic`, and `loopLoc` from that frame script's bytecode. `V09bStage.camera` copies the record, leaves `width_override` and `height_override` off the camera window, and maps `bg`, `bg2` through `bg5`, and `fg` to `backgrounds`. Each layer's `xPanMultiplier_<name>` and `yPanMultiplier_<name>` become `xPanMultiplier` and `yPanMultiplier` on that layer. `fg` is `foreground`. `Vcam.makeBG` builds those linkages with `getLibraryMC`. `V09bStage.dress` binds `stageData` on the live clip, then runs `settle`. `ExpansionStageResources.ensureStageClip` calls `v09b.dressStage` before it returns the clip. `loopLoc` is `musicLoop`. `getProp("music")` stays empty, because that value is a list of music resource ids and the song is a class inside the stage file. [Music player](music-player.md) `onPatchedPlayMusic` asks `v09b.stageMusic` when the engine passes an empty song name. `V09bStage.captureSong` stores that class on the clip as `v09b_stage_music`. A `stageMusic` string selects the Sound whose name contains that string. Otherwise the Sound whose name contains `bgm` is stored, then one whose name contains the stage id, then any other Sound in the file. The integer pool is variable-length `s32`, not a 4-byte int. Debug opcodes and branches do not stop the read before the `cameraParameters` object. A short read is caught, so Error #2030 cannot leave the match. `currentMusic` logs `missing` once when a stage with `cameraParameters` has no song. `nineBStageClip` instantiates `stage_` plus `getID()` from that SWF's application domain when `stage_<folder id>` was not found.

| Function | What it does | Log line |
| --- | --- | --- |
| `V09bLoad.characters` | Reads `getCharN(null)` and returns the beta character list | `[v09b] characters id=<id> n=<count>` |
| `V09bStats.transform` | Sets `v9b`, `classAPI`, `groundToAirMultiplier` `0.9`, `climb_roll_delay`, projectile and item `classAPI` | No log. The fixture checks the record |
| `V09bApi` | The class passed to `initAPI`. Listeners and timers take either the old argument list or the list that starts with an owner | No log |
| `V09bActor.callProperty` | Forwards a wrapper method. On Error #1063, calls it again with the declared argument count | `[v09b] call name=<name> argc=<n> need=<m> branch=<argc or absent>` |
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
| `ExpansionStageResources.uniqueExpansionId` | A folder whose id is already a Beta stage keeps that Beta file and is registered as the next free id | `[ResourceManager] Discovered stage expansion: <id>` |
| `OneClickReceive` folder skip | A Sandbox folder in the same download leaves the 0.9b files out. A 0.9b-only download is kept | The install window counts the left-out files |
| `SwfBitmapSmoothing.Disable` | In the SWF, smoothed bitmap fills (`0x40` / `0x41`) become non-smoothed (`0x42` / `0x43`). Import and `DisableUnder` call it | Fixture: fill `0x41` → `0x43` |

## Files

| File | Role |
| --- | --- |
| `shell/src/mods/v09b/src/V09bMod.as` | Registers `v09b.characters`, `v09b.prepareStage`, `v09b.dressStage`, `v09b.clankDamage`, `v09b.stageMusic`, `v09b.backgroundClips` |
| `src/Services/SwfBitmapSmoothing.cs` | Rewrites smoothed bitmap fills in expansion SWFs |
| `shell/src/mods/v09b/src/V09bLoad.as` | Character list and stage `getProp` |
| `shell/src/mods/v09b/src/V09bStats.as` | Stat record |
| `shell/src/mods/v09b/src/V09bApi.as` | `initAPI` class |
| `shell/src/mods/v09b/src/V09bActor.as` | Wrapper proxy |
| `shell/src/mods/v09b/src/V09bClank.as` | Clank damage |
| `shell/src/mods/v09b/src/V09bStage.as` | Camera record and embedded song |
| `shell/src/mods/v09b/src/V09bFrame.as` | Reads the frame-script assignment from the stage file |
| `shell/data/ssf2mm/v09b/mod.json` | Mod listing |
| `patches/engine2` and each `patches/vanilla/<sha>` | `ResourceManager.as`, `Character.as`, `CharacterData.as`, `Projectile.as` |
| `expansions/.../ExpansionStageResources.as` | `prepareStage` and `nineBStageClip` |
| `src/Services/OneClickReceive.cs` | Keeps a 0.9b-only download |

## Rebuild

`tools/build-mod.ps1 v09b` and `tools/build-mod.ps1 expansions` from `SSF2 Shell Base`. The engine patches apply on the next `python tools/shellbase.py build`. The played `engine2.swf` stays the previous build until that command runs. `v09b/fixture/run-fixture.ps1` checks the stat, clank, and camera functions without the engine.

## Check

1. `run-fixture.ps1` ends with `OK`.
2. `tools/build-mod.ps1 v09b` and `tools/build-mod.ps1 expansions` succeed.
3. One-click tests: a `V.9B` folder alone is listed; a download that also has Sandbox still leaves the 0.9b file out.
4. After an engine rebuild, a match with an imported 0.9b character logs `[v09b] characters`. A 0.9b stage logs `[v09b] stage props` and `[v09b] stage clip`.

## Fixed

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

`pokemonstadium3` logged `[v09b] stage props id=pokemonstadium3` and then Error #2030 in `V09bFrame.skipNamespaces`. The integer pool was read as 4-byte values. That file's integer is a 3-byte `s32`, so the namespace pool started too early and the read ran off the end of the ABC. `getProp("camera")` called `settle` again outside the dress catch, and the match returned to the title. Integers and uints are variable-length. `readBytes` catches a short read and logs `[v09b] frame read err=`.

### Saturn Valley has no picture and no song

`saturnvalley2` logged `[v09b] stage camera id=saturnvalley2 layers=0 settled=0` and `[v09b] stage music id=saturnvalley2 missing`. `MainTimeline.frame1` picks a song with `randomSort` and then assigns `cameraParameters`. That script contains debug opcodes and branches, so the straight-line reader returned before `newobject`. The camera object at the end of the script has `bg` `saturnvalley2_bg`. The Sound classes are `rockinsaturn` and `FinalShowdownBossmusic`. Neither name contains `bgm`. The same shape is `pokemonstadium3_bg` with loop `13042`.

### A 0.9b hazard stays on its first frame

The match log was `[v09b] hazard on=1 clips=0` on Distant Planet (`children=25`), Hidden Leaf Village, and Sky Sanctuary. Those files do not export a class whose name contains `hazard`. Distant Planet's props are `foregroundLeaf` and `pikminLeaf`. Sky Sanctuary's are `eggroboclip` and `IslandTilt`. Dream Land's Whispy is still `whispywoodshazard_4`. `initialize` watches the movie `dress` counted. `update` calls `play` on each clip that matches. Zero clips logs `[v09b] hazard names n=<n> sample=<classes>`.

### A 0.9b platform does not move

Smashville's moving platform logged `[v09b] stage markers id=smashville2 children=23 typed=0 platforms=0 move=0`. `smashvillePlatformBack_17.frame1` sets `type` to `platform` and `movement1` with `xSpeed` `2.4`, and that script has not run when the match reads the clip. The stage clip built with `new` has no `loaderInfo` bytes. `V09bFrame.arm` reads the loaded document and copies `frame1` onto each clip. `StageData.findObjects` only calls `PERFORMALL` for a platform whose `className` resolves. `DynamicPlatform` is not in the beta class list, so the clip was built and never ticked. `registerClassAlias` maps that name to `MovingPlatform`. A live Smashville match showed the town sliding. The log is `[v09b] platform slide x=-95.2 y=62.8` and `fg=4`.

### The first 0.9b song stays on the next stage

Every 0.9b stage played as the id `v09b_stage_music`. `SoundQueue.playMusicStock` returns when that id is already `m_currentSongID`. `ResourceManager.getLibraryClass` also stops at the first loaded stage whose document has `v09b_stage_music`. The stage document has no `getID`, so the log stayed `name=v09b_stage_music` and the song HUD never ran. `playName` uses `LevelData.stage`. The log line is `[v09b] stage music id=<id> name=v09b_stage_music:<id>`.

### Tails argument errors

A tails2 match logged Error #1063 and Error #1006 with an empty stack after `Lucario initialized`. `callProperty` logs the method name and argument count. On #1063 it calls the wrapper method again with that method's declared argument count.

## Still open

Health-box placement, grabs, and the final-smash cutscene still use the beta branches. A 0.9b `inFreeState` call that passes several booleans uses `inFreeState(0)` rather than a bit for each flag. A folder whose id is a built-in stage id is still skipped by discovery. `V09bApi` forwards the calls the 0.9b stub makes during a match; a call it does not define throws when a file reaches it. The next tails match should show `[v09b] call name=` for each method that missed. Stock engine `StageHazard` drivers are **not** ported ([0.9b engine (no hazards)](v09b-engine.md)). Camera and backgrounds still use this page’s `V09bStage` path.

## References

1. [Built-in mods](built-in-mods.md): how a boot mod registers a patch and how to compile it.
2. [Where things are](where-things-are.md): `patches/engine2`, `tools/build-mod.ps1`, and `tools/shellbase.py build`.
3. [Character import](character-import.md): `ImportIntoShellAsync` copies a character SWF into an expansion folder.
4. [Stage import](stage-import.md): stage SWF copy into an expansion folder.
5. [Music player](music-player.md): `onPatchedPlayMusic` asks `v09b.stageMusic` when the engine passes an empty song name.
6. [0.9b engine (no hazards)](v09b-engine.md): where `SSF2.swf` lives; Shell does not port StageHazard.
