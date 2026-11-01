---
title: 0.9b engine and hazards
summary: Where the 0.9b engine SWF lives, how StageHazard classes run, and how import should bring them onto Beta.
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
| Beta API dump | `ssf2-idk-140x-original/Beta API` |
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
8. [References](#references)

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

Decompiled Whispy (engine): blink / wait / turn / blow timers, `gotoAndPlay` on `StageBG.whispy`, `spawnEnemy(WhispyWind, …)`, wind SFX. Distant Planet, WarioWare, Nintendo 3DS, and the others follow the same `StageHazard` base with larger `runHazard` bodies.

## Hazard class list

All under `com.mcleodgaming.ssf2.hazards` in 0.9b `SSF2.swf`:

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

Official Beta wiki pages describe authoring a Stage Class for *new* content. Stock 0.9b hazards never lived there; they lived in the engine. Porting stock 0.9b behavior means bringing those engine classes (or equivalents) onto Shell, not only emitting an empty `SSF2Stage` wrapper.

`V09bStageScript` only finds clips whose names look like hazards/props and calls `play()`. That cannot replace `Whispy.runHazard` (timers, wind enemy, directed `gotoAndPlay`).

## What the Beta API dump adds

Offline HTML under `ssf2-idk-140x-original/Beta API`:

| Page | Use |
| --- | --- |
| Stage Structure | Document Class vs Stage Class for *Beta-authored* stages |
| SSF2Stage Class | Layer getters / timers for a custom Stage Class |
| SSF2API Class | `isHazardsOn()` |
| V0.9b to Beta guide | Character/API migration; does not list the engine hazard table |

Use the dump for Beta stage *API* shape. Use decompiled 0.9b `SSF2.swf` for the actual stock hazard implementations.

## Import port strategy

Goal: when an imported 0.9b/FMC stage loads in Shell, the same `StageHazard` subclass runs as in 0.9b.

1. **Lift the hazard package into Shell** — Prefer a built-in mod or `patches/engine2` that adds `com.mcleodgaming.ssf2.hazards` (base + the classes you need). Source is the decompiled 0.9b `SSF2.swf` (`StageHazard`, `Whispy`, …). Compile against Shell's `StageData` / `Utils` / `FrameTimer` / `spawnEnemy` surface. Fix renames where Beta differs.
2. **Register by stage id at match start** — Mirror `GameController`'s switch. Map expansion ids: strip a trailing series digit (`dreamland2` → `dreamland`) or keep an explicit import-time map in the stage folder (`info.json` → `v09bHazard: Whispy`). Call `stageData.addHazard(...)` when hazards are on (respect `Safe`).
3. **Do this from a door, not a full GameController paste** — A Shell patch or `v09b` door on match start / stage ready that receives `LevelData.stage` and `StageData`. Avoid duplicating the entire nested if-else into unmaintainable form; a table `id → factory` is enough.
4. **Import process role** — When Builder/stage import copies a 0.9b stage:
   - Detect stock base id (filename / `getID` / known list).
   - Write which hazard class(es) that id needs into the expansion sidecar.
   - Ensure the hazard package is present in the Shell build (one-time engine/mod work, not per-file bytecode).
   - Optional: verify the stage SWF still has the instance names the hazard expects (`StageBG.whispy`, leaves, etc.).
5. **Keep `V09bStageScript` for timeline-only motion** — Leaves, egg robo, and clips with no engine class still need `play()`. Engine `StageHazard` and timeline `play()` solve different gaps.
6. **Do not** replace Shell `engine2` with 0.9b `SSF2.swf`, and do not expect ABC rewrite of each stage SWF to recreate Whispy.

Phased rollout: `StageHazard` + `Whispy` + Distant Planet first (user-visible failures), then the rest of the registration table.

## Check

| Check | What proves it |
| --- | --- |
| Engine file | Inflated embedded SWF contains `com.mcleodgaming.ssf2.hazards.Whispy` and `StageData.addHazard` |
| Registration | Decompiled `GameController`: `CurrentID == "dreamland"` → `new Whispy(1, stageData)` |
| Tick | `StageData` match loop calls `HAZARDS[_].PERFORMALL` |
| Beta gap | Grep of Shell `engine2` source: no `ssf2.hazards` / `StageHazard` |
| Shell today | `[v09b] hazard play name=...` only proves timeline `play()`, not `Whispy.runHazard` |

## References

1. [0.9b characters and stages](v09b-compat.md) — `V09bStageScript` timeline stand-in.
2. [Builder import](builder-import.md) — 0.9b / FMC stage import entry.
3. [Stage import](stage-import.md) — expansion write path.
4. [Where things are](where-things-are.md) — `patches/engine2` vs content.
5. Offline Beta API HTML in `ssf2-idk-140x-original/Beta API` — Stage Structure / SSF2Stage / `isHazardsOn`.
6. Decompile cache (this PC): `%TEMP%\9b-engine-from-exe.swf`, `%TEMP%\9b-engine-as\` (`StageHazard.as`, `Whispy.as`, `GameController.as`, `StageData.as`).
