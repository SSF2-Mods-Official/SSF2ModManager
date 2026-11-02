---
title: 0.9b engine and hazards
summary: Where the 0.9b engine SWF lives, how StageHazard classes run, and how import must bring them onto Beta without committing decompiled AS.
order: 32
group: Build
---

# 0.9b engine and hazards

## Info

| 0.9b engine and hazards |
| --- |
| Demo | `SSF2DemoV0_9b1982` — `SSF2.exe` plus `data/DAT*.ssf` |
| Engine SWF | `SSF2.swf` packed inside `SSF2.exe` (largest embedded CWS, ~2.2MB on build 1982) |
| Hazard package | `com.mcleodgaming.ssf2.hazards` inside that SWF (**37** classes) |
| Registration | `GameController` → `stageData.addHazard(new …)` by `StageSetting.CurrentID` |
| Tick | `StageData` runs `HAZARDS[i].PREPERFORM` / `PERFORMALL` / `POSTPERFORM` each match tick |
| Beta today | Shell `engine2` has **no** `ssf2.hazards` package |
| Runtime stand-in | [0.9b characters and stages](v09b-compat.md) `V09bStageScript` only `play()`s named clips |
| Repo rule | **Do not commit decompiled 0.9b `.as`**. Hazards must arrive via import / patch tooling that never lands McLeod sources in git |
| Related | [Builder import](builder-import.md), [Where things are](where-things-are.md) |

0.9b stage hazards are **engine classes**, not stage-file scripts. The stage SWF supplies MovieClips (for example `StageBG.whispy`). `GameController` picks a `StageHazard` subclass from the stage id and `StageData` ticks it.

## Contents

1. [Where the engine is](#where-the-engine-is)
2. [How 0.9b hazards work](#how-09b-hazards-work)
3. [Hazard class list](#hazard-class-list)
4. [How Beta differs](#how-beta-differs)
5. [What the Beta API dump adds](#what-the-beta-api-dump-adds)
6. [Import port strategy](#import-port-strategy)
7. [Check](#check)
8. [Fixed](#fixed)
9. [References](#references)

## Where the engine is

A 0.9b demo folder is `SSF2.exe` and `data/DAT*.ssf`. There is no loose `SSF2.swf` next to the packs. Extract the largest embedded CWS from `SSF2.exe` and inflate it to FWS — that file is the engine.

It contains `com.mcleodgaming.ssf2.engine.StageData`, `com.mcleodgaming.ssf2.controllers.GameController`, `com.mcleodgaming.ssf2.util.Utils`, and the full `com.mcleodgaming.ssf2.hazards` package. Raw strings include `m_hazardsOn` and `HazardsOn`. There is no `isHazardsOn` string; that name is Beta `SSF2API` wrapping `StageData.HazardsOn`.

`DAT*.ssf` packs are content (characters, stages, menus). They are not the hazard logic.

Shell Beta still plays `Build/data/engine/engine2.swf` from patches. Do not replace that with the 0.9b `SSF2.swf`.

## How 0.9b hazards work

| Piece | What it does |
| --- | --- |
| `StageData.m_hazardsOn` | Copied from `GAME.LevelData.hazards` at stage load |
| `StageData.HazardsOn` | Getter; `addHazard` skips a hazard when hazards are off unless `hazard.Safe` |
| `StageData.HAZARDS` | `Vector.<StageHazard>` filled by `addHazard` / `addHazards` |
| Match tick | For each active hazard: `PREPERFORM`, `PERFORMALL`, `POSTPERFORM` |
| `StageHazard.PERFORMALL` | When not paused: `excess()`, interval tick, then `runHazard()` |
| `GameController` (match start) | `if (StageSetting.CurrentID == "dreamland") stageData.addHazard(new Whispy(1, stageData));` — same pattern for every stock stage that has a hazard |
| Stage art | Clips the hazard drives (Whispy uses `STAGEDATA.StageBG.whispy` and spawns `WhispyWind`) |
| Timeline extras | Some stage packs also have self-playing clips (`whispywoodshazard_4` frame scripts). Those are not the engine hazard; Whispy's real behavior is `Whispy.runHazard` |
| Named platforms | Stock ids like `GooniePlatform` / `SkySanctuaryFallPlatform` resolve through `Main.getClassByName` → `registerClassAlias`. Beta only registers its own platform classes unless import/patch adds them |

Decompiled Whispy (local cache only): blink / wait / turn / blow timers, `gotoAndPlay` on `StageBG.whispy`, `spawnEnemy(WhispyWind, …)`, wind SFX. Distant Planet, WarioWare, Nintendo 3DS, and the others follow the same `StageHazard` base with larger `runHazard` bodies.

## Hazard class list

All under `com.mcleodgaming.ssf2.hazards` in 0.9b `SSF2.swf` (study locally — do not copy into the repo):

| Class | Registered when `CurrentID` is |
| --- | --- |
| `StageHazard` | Base only |
| `Whispy` | `dreamland` |
| `BirdoHazard` | `mushroomkingdom2` |
| `GalaxyTours` | `galaxytours` |
| `CastleWilyHazard` | `castlewily` |
| `YggdrasilHazard` | `towerofsalvation` |
| `MrSaturnHazard` | `saturnvalley` |
| `NamekWater` | `planetnamek` |
| `ChaosShrineHazard` | `chaosshrine` |
| `SMISnow` | `shadowmosesisland` |
| `CrateriaRain` | `crateria` |
| `ClockTownRain` + `ClockTownHazards` | `clocktown` |
| `GangplankGalleonHazard` + `GangplankWater` | `gangplankgalleon` |
| `BowsersCastleEmbers` + `ThwompHazard` + `BowsersCastleLavaHazard` | `bowserscastle` |
| `RainbowRouteHazard` | `rainbowroute` |
| `CentralHighwayHazard` | `centralhighway` |
| `WarioWareHazard` | `warioware` |
| `Nintendo3DSHazard` | `nintendo3ds` |
| `EmeraldCaveHazard` | `emeraldcave` |
| `Phase8Hazard` | `phase8` |
| `BombFactoryHazard` | `bombfactory` |
| `YoshisIslandHazard` | `yoshisisland` |
| `YoshisStoryHazard` | `yoshisstory` |
| `FoursideHazard` | `fourside` |
| `SectorZHazard` | `sectorz` |
| `CastleSiegeHazard` | `castlesiege` |
| `DistantPlanetHazard` | `distantplanet` |
| `GreenHillZoneHazard` | `greenhillzone` |
| `MK3Hazard` | `mushroomkingdom3` |
| `SmashvilleHazard` | `smashville` |
| `PeachsCastleHazard` | `peachscastle` |
| `LunarCoreHazard` | `lunarcore` |
| `TwilightTownHazard` | `twilighttown` |

Imported expansion ids are often `dreamland2`, `distantplanet2`, etc. The 0.9b switch uses the **stock** id without the trailing number.

## How Beta differs

| 0.9b | Beta / Shell |
| --- | --- |
| Hazards are `com.mcleodgaming.ssf2.hazards.*` in `SSF2.swf` | No such package in `engine2` |
| `GameController` hardcodes `addHazard` by stage id | Match uses `SSF2Stage` / `getProp("stage")` for custom stage scripts |
| `SSF2API` stub has no `isHazardsOn` | `SSF2API.isHazardsOn()` → `StageData.HazardsOn` |
| Timeline stage files have no Stage Class | Beta Stage Structure: Document Class + Stage Class for “Stage Hazards” (API docs for *custom* stages) |

Official Beta wiki pages describe authoring a Stage Class for *new* content. Stock 0.9b hazards never lived there; they lived in the engine. Porting stock 0.9b behavior means bringing those engine classes (or equivalents) onto Shell **through import/patch**, not checking decompiled sources into git.

`V09bStageScript` only finds clips whose names look like hazards/props and calls `play()`. That cannot replace `Whispy.runHazard` (timers, wind enemy, directed `gotoAndPlay`).

## What the Beta API dump adds

Offline HTML under `ssf2-idk-140x-original/Beta API`:

| Page | Use |
| --- | --- |
| Stage Structure | Document Class vs Stage Class for *Beta-authored* stages |
| SSF2Stage Class | Layer getters / timers for a custom Stage Class |
| SSF2API Class | `isHazardsOn()` |
| V0.9b to Beta guide | Character/API migration; does not list the engine hazard table |

Use the dump for Beta stage *API* shape. Use a local decompile of 0.9b `SSF2.swf` for studying stock hazard implementations (never commit that tree).

## Import port strategy

Goal: when an imported 0.9b/FMC stage loads in Shell, the same hazard behavior runs as in 0.9b — **without** `com.mcleodgaming.ssf2.hazards.*.as` living in the Shell or Mod Manager repos.

### Allowed

1. **Builder / import tooling** — At import time, read the 0.9b engine (or a private cache outside git), emit Beta-safe bytecode or patches, write only generated artifacts the license model allows (or keep them machine-local).
2. **`patches/engine2` patches** — Hand-authored Shell diffs against vanilla Beta, not pasted 0.9b class dumps.
3. **Empty Stage Class** — `V09bStageScript` remains the fallback when the hazards pack is missing.

### How import extract works

| Function | What it does | Log line |
| --- | --- | --- |
| `V09bHazardMap` | Stock base id → hazard class + interval (+ optional runCount); lists `GooniePlatform` / `SkySanctuaryFallPlatform` / `PuzzlePlankFallPlatform` | — |
| `V09bHazardMap.BaseStageId` | Strips trailing digits (`yoshisisland2` → `yoshisisland`) | Stored as `v09bBaseId` in stage `info.json` |
| `V09bHazardExtractService.EnsureHazardsPackAsync` | Finds `SSF2.swf`, FFDec-exports hazard/platform scripts into AppData cache, stubs enemy helpers (Beta `InteractiveSprite` conflicts), SoftAdapts player APIs, compiles essential `data/ssf2mm/v09b_hazards/mod.swf` (mirrored under `shell/data/ssf2mm` for overlay) | Import log: `hazards pack ready` / `hazards skipped: no 0.9b engine` |
| `SoftAdaptAsContent` | Rewrites `STAGEDATA.PlayerList` → `V09bStagePlayers.list(STAGEDATA)` and `getPlayer(` → `getPlayerByID(` (Beta has neither 0.9b API) | Stamp `soft-adapt.txt` = SoftAdaptVersion |
| `V09bHazardsMod.onBoot` | `registerClassAlias` for named platforms; `host.patch("v09b.stageScript", …)`; `MATCH_START`/`MATCH_END` hooks drive hazards | `[v09b] hazards pack boot`, `[v09b] platform register name=`, `[v09b] hazard match-drive armed` |
| `V09bStage.script` | Prefers patched `V09bHazardStageScript`; logs `via=patch` / `via=fallback` | `[v09b] stage script via=…` |
| `V09bHazardStageScript` | Builds hazard instances with Beta `StageData` and calls `PERFORMALL` each update when hazards are on. Also constructed from MATCH_START drive (guarded against double-init) | `[v09b] hazard drive id=<base> n=<n>` |

Beta has no `addHazard`. Drivers tick from the Stage Class. FMC 9b folders without `SSF2.swf` prompt once for a 0.9b install; the path is remembered under AppData.

### Not allowed

- Committing decompiled `StageHazard` / platform subclasses (or any other McLeod 0.9b `.as`) under `shell/`, `patches/`, or Mod Manager.
- Shipping those classes inside tracked `mod.swf` / `engine2.swf` that came from a dump commit.

### Not done

- Stage-enemy ports so spawns deal damage.

## Check

| Check | What proves it |
| --- | --- |
| Engine file | Inflated embedded 0.9b SWF contains `com.mcleodgaming.ssf2.hazards.Whispy` and `StageData.addHazard` |
| Registration | Decompiled `GameController`: `CurrentID == "dreamland"` → `new Whispy(1, stageData)` |
| Tick | `StageData` match loop calls `HAZARDS[_].PERFORMALL` |
| Beta gap | Grep of Shell `engine2` source: no `ssf2.hazards` / `StageHazard` |
| Repo clean | No `shell/**/ssf2/hazards/*.as` and no `GooniePlatform.as` / `SkySanctuaryFallPlatform.as` under `patches/` |
| Hazards pack | After 9b/FMC stage import: `Build/data/ssf2mm/v09b_hazards/mod.swf` exists (essential); match log `[v09b] hazard drive id=… n=` |
| Platforms | Boot log `[v09b] platform register name=GooniePlatform` (and Fall) when classes compiled |

## Fixed

### Decompiled StageHazard commit removed

Symptom: unpushed Shell Base commit dumped 0.9b `hazards/*.as` into `v09b`.  
Action: dropped that commit (`git reset` to the prior jukebox commit), deleted platform dump files, rebuilt `engine2` / `v09b` without those classes.  
Rule: hazards come back only through import/patch, not source paste.

### Import extracts hazards into expansions mod

Symptom: 9b/FMC stage import copied art only; Sanctuary/Yoshi hazards did nothing.  
Function: `V09bHazardExtractService.EnsureHazardsPackAsync` + `V09bHazardStageScript`.  
Log: `[v09b] hazards pack boot`, `[v09b] platform register name=GooniePlatform`, match `[v09b] hazard drive id=… n=`.

### Sky Sanctuary FallPlatform #1069 PlayerList

Symptom: match start on `skysanctuary2` fatals `ReferenceError #1069` at `SkySanctuaryFallPlatform()` during `StageData.findObjects`.  
Cause: 0.9b platforms/hazards use `STAGEDATA.PlayerList` and `STAGEDATA.getPlayer`; Beta `StageData` only has `getPlayerArray` / `getPlayerByID`.  
Function: `SoftAdaptAsContent` + `V09bStagePlayers.list`.  
Log: match starts without `UNCAUGHT … SkySanctuaryFallPlatform()`; boot still shows `[v09b] platform register name=SkySanctuaryFallPlatform`.

### Sky Sanctuary stairs never drop

Symptom: match loads; standing on a Sanctuary fall platform does nothing.  
Cause: `SkySanctuaryFallPlatform` fills `m_opponents` in the ctor during `findObjects`, before characters exist. SoftAdapt’s first `getPlayerArray()` was empty, so `m_opponents` stayed empty and `move()` never armed. 0.9b `PlayerList` still held slot ids at that time.  
Function: `V09bStagePlayers.list` — when `getPlayerArray()` is empty, push slot ids `1..4`.  
Log: SoftAdapt stamp `2-slot-ids`; after standing on a stair, platform shakes then falls (action 1→2).

### Stock hazards never tick (Yoshi goonies, Bowser lava, …)

Symptom: Yoshi platforms stay idle; Bowser lava never rises; no `[v09b] hazard drive` line on stages that have mapped hazards. Sanctuary fall platforms could still work (they are MovingPlatform subclasses, not StageHazard).  
Cause: `V09bHazardStageScript.initialize` never ran — stage-script door from the hazards pack to `v09b` did not stick as the live Stage Class.  
Function: `V09bHazardsMod` MATCH_START → ENTER_FRAME arms `V09bHazardStageScript` once `MovingPlatforms` exists; SoftAdapt `3-match-drive`.  
Log: `[v09b] hazard match-drive armed`, then `[v09b] hazard drive id=yoshisisland n=1` (or bowserscastle n=3).  
Note: Konoha Village has **no** `GameController.addHazard` entry in 0.9b — the hittable object is not a StageHazard (separate from this driver).

## References

1. [0.9b characters and stages](v09b-compat.md) — `V09bStageScript` timeline stand-in.
2. [Builder import](builder-import.md) — 0.9b / FMC stage import entry.
3. [Stage import](stage-import.md) — expansion write path.
4. [Where things are](where-things-are.md) — `patches/engine2` vs content.
5. Offline Beta API HTML in `ssf2-idk-140x-original/Beta API` — Stage Structure / SSF2Stage / `isHazardsOn`.
6. Decompile cache (this PC only, gitignored): `%TEMP%\9b-engine-from-exe.swf`, `%TEMP%\9b-engine-as\`.
