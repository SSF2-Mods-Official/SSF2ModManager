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

`V09bLoad.prepareStage` adds `getProp` on a timeline stage that has `cameraParameters` or `stageMusic` and does not already have `getProp`. `V09bStage.prop` answers `camera`, `musicLoop`, and `stage`. `stage` is `V09bStageScript`. `GameController.actuallyStartMatch` reads `getProp("stage")` before `MetaData.BASE_CLASSES`, and a 0.9b file has no `MetaData`. `V09bStage.settle` fills `cameraParameters` when it is still empty. fourside2 assigns that object in `MainTimeline.frame1`, after `Security.allowDomain`. Re-entering the frame throws Error #3207 in AIR, and the assignment never runs, so `loopLoc` stays `NaN`. `V09bFrame.read` reads `cameraParameters`, `stageMusic`, and `loopLoc` from that frame script's bytecode. `V09bStage.camera` copies the record, maps `width_override` and `height_override` to `width` and `height`, and maps `bg`, `bg2` through `bg5`, and `fg` to `backgrounds`. Each layer's `xPanMultiplier_<name>` and `yPanMultiplier_<name>` become `xPanMultiplier` and `yPanMultiplier` on that layer. `fg` is `foreground`. `Vcam.makeBG` builds those linkages with `getLibraryMC`. `V09bStage.dress` only runs `settle`. `ExpansionStageResources.ensureStageClip` calls `v09b.dressStage` before it returns the clip. `loopLoc` is `musicLoop`. `getProp("music")` stays empty, because that value is a list of music resource ids and the song is a class inside the stage file. [Music player](music-player.md) `onPatchedPlayMusic` asks `v09b.stageMusic` when the engine passes an empty song name. `V09bStage.captureSong` stores that class on the clip as `v09b_stage_music`. A `stageMusic` string is the class name. When `stageMusic` is empty, the Sound class whose qualified name contains `bgm` is the one stored. `currentMusic` logs `missing` once when a stage with `cameraParameters` has no song. `nineBStageClip` instantiates `stage_` plus `getID()` from that SWF's application domain when `stage_<folder id>` was not found.

| Function | What it does | Log line |
| --- | --- | --- |
| `V09bLoad.characters` | Reads `getCharN(null)` and returns the beta character list | `[v09b] characters id=<id> n=<count>` |
| `V09bStats.transform` | Sets `v9b`, `classAPI`, `groundToAirMultiplier` `0.9`, `climb_roll_delay`, projectile and item `classAPI` | No log. The fixture checks the record |
| `V09bApi` | The class passed to `initAPI`. Listeners and timers take either the old argument list or the list that starts with an owner | No log |
| `V09bActor.callProperty` | Forwards a wrapper method. On Error #1063, calls it again with the declared argument count | `[v09b] call name=<name> argc=<n> need=<m> branch=<argc or absent>` |
| `V09bClank.damage` | `8 + 5 * priority` for priority 0 through 7 | No log. The fixture checks the number |
| `V09bLoad.prepareStage` | Installs `getProp` and calls `captureSong`. `stage` is `V09bStageScript` | `[v09b] stage props id=<id>` |
| `V09bStage.settle` | `V09bFrame.read` copies `cameraParameters`, `stageMusic`, and `loopLoc` from the frame script | No log. The camera line reports `settled` |
| `V09bStage.prop` | `camera`, `musicLoop`, and `stage`. `camera` runs `settle` first | `[v09b] stage camera id=<id> layers=<n> settled=<0 or 1>` once |
| `V09bStage.captureSong` | Stores `stageMusic`, or the Sound class whose name contains `bgm`, as `v09b_stage_music` | `[v09b] stage music class=<qualified name>` |
| `V09bStage.musicName` | Reads the stored class, or a `stageMusic` string | `[v09b] stage music id=<id> name=<name> loop=<n>` or `missing` |
| `V09bStage.artLinkages` | `bg` and `bg2` through `bg5` when each value is a string | No log. The fixture checks the list |
| `V09bStage.dress` | Runs `settle` on the loaded clip | No log |
| `V09bStage.camera` | Maps `width_override`, `height_override`, and `bg` through `bg5` and `fg`, with each layer's pan multipliers | No log. The fixture checks the camera object |
| `ExpansionStageResources.nineBStageClip` | Builds `stage_` plus `getID()` | `[v09b] stage clip id=<id> linkage=<name>` |
| `OneClickReceive` folder skip | A Sandbox folder in the same download leaves the 0.9b files out. A 0.9b-only download is kept | The install window counts the left-out files |

## Files

| File | Role |
| --- | --- |
| `shell/src/mods/v09b/src/V09bMod.as` | Registers `v09b.characters`, `v09b.prepareStage`, `v09b.dressStage`, `v09b.clankDamage`, `v09b.stageMusic` |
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

### Match start on a 0.9b stage

Kwik-E-Mart (`fourside2`) logged `[v09b] stage props id=fourside2` and then Error #1010 in `GameController.actuallyStartMatch`. That line is `getProp("stage") || MetaData.BASE_CLASSES.SSF2Stage`. The file has no `MetaData`. `getProp("stage")` now returns `V09bStageScript`.

### No music on a 0.9b stage

Kwik-E-Mart's song is the class `fourside2_bgm` on the stage file. `getProp("music")` is a list of separate music resource ids, so returning that class name made the loader look for a resource that does not exist. `onPatchedPlayMusic` asks `v09b.stageMusic` when the song name is empty. The first play still logged no `[v09b] stage music` line, because `stageMusic` on the document was empty. `captureSong` stores the Sound class whose name contains `bgm`.

### No background on a 0.9b stage

Kwik-E-Mart's art is the class `fourside2_bg`, and `cameraParameters.bg` is the string `"fourside2_bg"`. `bg2` through `bg5` are `building6`, `building4`, `building2`, and `building3`. Those fields are assigned in `MainTimeline.frame1`, after `Security.allowDomain`. A live match logged `loop=NaN`, then Error #3207 when the frame was entered again. `V09bFrame.read` copies the assignment from the bytecode. The next fourside2 match logged `[v09b] stage camera id=fourside2 layers=5` and the Kwik-E-Mart picture is on screen. `Vcam.makeBG` draws `backgrounds[].linkage_id`. Each layer keeps its `xPanMultiplier_<name>` value.

### Tails argument errors

A tails2 match logged Error #1063 and Error #1006 with an empty stack after `Lucario initialized`. `callProperty` logs the method name and argument count. On #1063 it calls the wrapper method again with that method's declared argument count.

## Still open

Health-box placement, grabs, and the final-smash cutscene still use the beta branches. A 0.9b `inFreeState` call that passes several booleans uses `inFreeState(0)` rather than a bit for each flag. A folder whose id is a built-in stage id is still skipped by discovery. `V09bApi` forwards the calls the 0.9b stub makes during a match; a call it does not define throws when a file reaches it. The next tails match should show `[v09b] call name=` for each method that missed.

## References

1. [Built-in mods](built-in-mods.md): how a boot mod registers a patch and how to compile it.
2. [Where things are](where-things-are.md): `patches/engine2`, `tools/build-mod.ps1`, and `tools/shellbase.py build`.
3. [Character import](character-import.md): `ImportIntoShellAsync` copies a character SWF into an expansion folder.
4. [Stage import](stage-import.md): stage SWF copy into an expansion folder.
5. [Music player](music-player.md): `onPatchedPlayMusic` asks `v09b.stageMusic` when the engine passes an empty song name.
