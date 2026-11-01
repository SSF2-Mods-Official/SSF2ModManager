---
title: 0.9b engine and hazards
summary: Where the 0.9b engine SWF lives, how stage hazards actually run, and how import should port them onto Beta.
order: 32
group: Build
---

# 0.9b engine and hazards

## Info

| 0.9b engine and hazards |
| --- |
| Demo | `SSF2DemoV0_9b1982` — `SSF2.exe` plus `data/DAT*.ssf` |
| Engine SWF | `SSF2.swf` (packed inside `SSF2.exe`, not a loose file next to the DATs) |
| Stage packs | Each `DAT*.ssf` is a CWS SWF (characters, stages, menus) |
| Beta API dump | `ssf2-idk-140x-original/Beta API` (offline McLeod wiki HTML) |
| Runtime stand-in | [0.9b characters and stages](v09b-compat.md) `V09bStageScript` |
| Related | [Builder import](builder-import.md), [Where things are](where-things-are.md) |

The 0.9b match engine is `SSF2.swf`. Stage hazard *behavior* for stock 0.9b stages lives in the stage file's timeline clips. The engine only keeps those clips ticking and exposes whether hazards are on.

## Contents

1. [Where the engine is](#where-the-engine-is)
2. [How 0.9b hazards work](#how-09b-hazards-work)
3. [How Beta hazards work](#how-beta-hazards-work)
4. [What the Beta API dump adds](#what-the-beta-api-dump-adds)
5. [Import port strategy](#import-port-strategy)
6. [Check](#check)
7. [References](#references)

## Where the engine is

A 0.9b demo folder is `SSF2.exe` and `data/DAT*.ssf`. There is no loose `SSF2.swf` beside those packs. The engine SWF is embedded in `SSF2.exe` (largest embedded CWS, ~2.2MB on build 1982). Inflate that block to a plain FWS and you have `SSF2.swf`.

That file contains `com.mcleodgaming.ssf2.engine`, `StageData`, `m_hazardsOn`, `HazardsOn`, and `recursiveMovieClipPlay`. It does **not** contain `isHazardsOn` — that name is a Beta `SSF2API` wrapper around `StageData.HazardsOn`.

The `DAT*.ssf` packs are content. Dream Land is a stage pack (`dreamland_fla`, `whispywoodshazard_4`). Character packs ship a small `com.mcleodgaming.ssf2api.core.SSF2API` stub for timeline scripts. Those stubs are not the match engine.

Shell Beta's played engine is still `Build/data/engine/engine2.swf` from [Where things are](where-things-are.md). Do not hand-edit a decompiled 0.9b `SSF2.swf` into Shell Base.

## How 0.9b hazards work

| Piece | What it does |
| --- | --- |
| `StageData.m_hazardsOn` | Set from the match's hazards flag when the stage loads |
| `StageData.HazardsOn` | Getter the API layer reads |
| `advanceAllStageFrames` / `recursiveMovieClipPlay` | Keep stage FG/BG (and nested clips) advancing while the match runs |
| `stopAllStageFrames` | Stops those clips (match setup / pause paths) |
| `m_apiInstance.initialize` / `update` | Calls a stage API object when the file provides one |
| Stage timeline clip | The real hazard state machine (labels, `gotoAndPlay`) |

Example: Dream Land's `dreamland_fla.whispywoodshazard_4` is only frame scripts. Frame handlers jump between `loop_right`, `blow_right`, `loop_left`, and `blow_left`. There is no `SSF2Stage` subclass and no `isHazardsOn` call in that clip. If the engine keeps the clip playing, Whispy runs. If something leaves the clip on frame 1 stopped, Whispy does nothing.

Other stages use the same pattern with different names (`hazardMC`, `hazardSignWario_9`, or prop names without the word hazard). [0.9b characters and stages](v09b-compat.md) already lists the name rules `V09bStageScript` uses.

## How Beta hazards work

| Piece | What it does |
| --- | --- |
| Document Class (`Main` / `MetaData`) | Id, GUID, camera, music, `getProp` |
| Stage Class | Extends `SSF2Stage`; this is where Stage Hazards are supposed to live |
| `SSF2API.isHazardsOn()` | `true` when `StageData.HazardsOn` is on |
| `SSF2API.getStage()` | Current `SSF2Stage` instance |
| `SSF2Stage.getMidground` / `getForeground` / `getBackground` | Layer roots for hazard clips |
| `GameController` → `getProp("stage")` or `MetaData.BASE_CLASSES.SSF2Stage` | Builds `m_apiInstance`, then `initialize` / `update` each tick |

A 0.9b stage file has no Document Class and no Stage Class. Shell fills that gap at runtime with `getProp` and `V09bStageScript` (see [0.9b characters and stages](v09b-compat.md)). That stand-in only `play()`s matching clips. It does not rebuild a per-stage state machine from frame labels.

## What the Beta API dump adds

Offline pages under `ssf2-idk-140x-original/Beta API` (saved McLeod Dev Wiki):

| Page | Fact that matters |
| --- | --- |
| Stage Structure | Components: background image, stage container layers, **Document Class** (metadata), **Stage Class** (advanced behavior, *i.e. Stage Hazards*) |
| SSF2Stage Class | Extends `SSF2BaseAPIObject`. Interface for stage playback; used to create basic stage hazards and events. Layer getters and timers live here |
| SSF2API Class | `isHazardsOn():Boolean`. Quality `stage_effects` is separate (`enabled` / `simple` / `disabled`) and is per-stage animation policy, not the hazards toggle |
| V0.9b to Beta Content Upgrade Guide | Beta adds Stage and Platform APIs via external AS3. Character upgrade path: timeline → Document Class + extension class. Stages follow the same idea: hazards move into an `SSF2Stage` subclass, not into the engine |
| V0.9a to v0.9b | Character/API initializer on the FLA — not a hazard recipe |

Nothing in that dump says to copy `StageData` hazard fields out of 0.9b into Beta. The documented port is content-side: give the stage a Stage Class.

## Import port strategy

Do **not** port `StageData` hazard code from 0.9b `SSF2.swf` into Shell `engine2`. Beta already has `m_hazardsOn`, `HazardsOn`, frame advance, and `isHazardsOn`. The gap is the missing Stage Class on imported timeline stages.

Preferred import path (Builder / stage import, after the SWF is copied):

1. **Inventory** — Scan the stage ABC for MovieClip classes and instance names that match the hazard/prop rules in [0.9b characters and stages](v09b-compat.md). Record frame labels and `addFrameScript` / `gotoAndPlay` targets (Whispy-style).
2. **Emit a Stage Class** — Generate a small AS3 class that extends `SSF2Stage` (or a Shell-safe stand-in compiled into the stage SWF):
   - `initialize`: resolve clips through `getMidground` / `getForeground` / `getBackground` (same layers the Beta API documents).
   - `update`: return when `!SSF2API.isHazardsOn()`; otherwise keep each hazard clip on its timeline (play, or drive the same label jumps the frame scripts already encode).
   - `dispose`: drop references.
3. **Wire `getProp("stage")`** — Either inject Document/`getProp` metadata into the imported SWF so Beta constructs that class, or keep handing the class through the existing `v09b.prepareStage` path. Import-time injection is the long-term FMC/Sandbox shape; `V09bStageScript` stays the runtime fallback until injection is solid.
4. **Leave engine alone** — No `StageData.as.patch` that reimplements 0.9b hazard logic. Engine patches stay limited to Beta bugs (for example the existing `m_hazardsOn` init patch).
5. **Do not rely on name `play()` alone for complex stages** — Timeline-only `play()` is enough for a clip whose frame scripts are self-contained (Whispy). Stages that stash hazard state in root timeline variables or that call into a 0.9b API need the generated Stage Class (or a recorded script rewrite), not a second engine port.

Out of scope for this page: character 0.9b API (`V09bActor`), song HUD, bitmap smoothing.

## Check

| Check | What proves it |
| --- | --- |
| Engine file | Inflated embedded SWF from `SSF2DemoV0_9b1982\SSF2.exe` contains `StageData` and `m_hazardsOn` as raw strings; `isHazardsOn` is absent |
| Stage-side hazard | Decompile `whispywoodshazard_4` from Dream Land's DAT/SWF — only `gotoAndPlay` label hops |
| Beta contract | Stage Structure + SSF2Stage pages name Stage Class as the hazard home; SSF2API lists `isHazardsOn` |
| Shell today | Match log `[v09b] hazard on=1 clips=<n>` and `[v09b] hazard play name=...` from `V09bStageScript` |

## References

1. [0.9b characters and stages](v09b-compat.md) — runtime `V09bStageScript` and hazard name rules.
2. [Builder import](builder-import.md) — where 0.9b / FMC 9B stage files enter Shell.
3. [Stage import](stage-import.md) — expansion folder write path.
4. [Where things are](where-things-are.md) — Shell `engine2` patches vs content packs.
5. Offline Beta API HTML in `ssf2-idk-140x-original/Beta API` — Stage Structure, SSF2Stage, SSF2API, V0.9b to Beta guide (source for the Beta contract rows above).
