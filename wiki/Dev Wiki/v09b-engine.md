---
title: 0.9b engine (no hazards)
summary: Where the 0.9b engine SWF lives, and that Shell does not port stock StageHazard drivers. Camera and backgrounds stay on the v09b stage path.
order: 32
group: Build
---

# 0.9b engine (no hazards)

## Info

| 0.9b engine (no hazards) |
| --- |
| Demo | `SSF2DemoV0_9b1982` — `SSF2.exe` plus `data/DAT*.ssf` |
| Engine SWF | `SSF2.swf` packed inside `SSF2.exe` (largest embedded CWS) |
| Hazard package | Exists in 0.9b `SSF2.swf` only — **not** ported to Shell |
| Shell policy | **No** StageHazard extract, pack, or match drive |
| Stage import | Art, camera, backgrounds, music via [0.9b characters and stages](v09b-compat.md) |
| Related | [Builder import](builder-import.md), [Where things are](where-things-are.md) |

0.9b stock stage hazards live in the engine SWF (`GameController.addHazard` → `StageHazard.PERFORMALL`). Shell Beta has no that package. Import does **not** bring those classes over. Named 0.9b platforms (Goonie, fall stairs) are also unsupported.

## Contents

1. [Where the engine is](#where-the-engine-is)
2. [What Shell keeps](#what-shell-keeps)
3. [What Shell does not do](#what-shell-does-not-do)
4. [Check](#check)
5. [Fixed](#fixed)
6. [References](#references)

## Where the engine is

A 0.9b demo folder is `SSF2.exe` and `data/DAT*.ssf`. Extract the largest embedded CWS from `SSF2.exe` for a local study decompile. Do not replace Shell `engine2.swf` with that file. Do not commit decompiled 0.9b hazard `.as`.

## What Shell keeps

| Piece | Where |
| --- | --- |
| Stage camera / backgrounds | `V09bStage` dress + camera props ([0.9b characters and stages](v09b-compat.md)) |
| Empty Stage Class | `V09bStageScript` so match start has a stage script Class |
| Stage SWF / music import | Builder 9b/FMC import and stage clone |

## What Shell does not do

| Not done | Why |
| --- | --- |
| `data/ssf2mm/v09b_hazards` pack | Removed — no extract/compile at import |
| `V09bHazardMap` / SoftAdapt / MATCH_START drive | Removed |
| `registerClassAlias` for Goonie / Fall platforms | Removed with the pack |
| Porting `spawnEnemy` stage helpers | Enemies conflict with Beta `InteractiveSprite` |

Stock Yoshi goonies, Bowser lava, Whispy wind logic, and the rest stay 0.9b-engine-only. Timeline clips on imported stages may still animate if the SWF plays them; that is not StageHazard support.

## Check

| Check | What proves it |
| --- | --- |
| No pack | No `Build/data/ssf2mm/v09b_hazards/` |
| Boot | No `[v09b] hazards pack boot` / `platform register` / `hazard drive` |
| Camera | Match still logs `[v09b] stage camera` / `stage props` for imported 9b stages |

## Fixed

### Hazard port abandoned

Symptom: StageHazard extract never reliably drove stock hazards on Beta.  
Action: deleted extract service, map, Builder hook, essential pack, and stageScript hazard door. Camera/backgrounds path unchanged.

## References

1. [0.9b characters and stages](v09b-compat.md) — camera, dress, empty Stage Class.
2. [Builder import](builder-import.md) — 0.9b / FMC stage import.
3. [Stage import](stage-import.md) — expansion write path.
4. [Where things are](where-things-are.md) — patches vs content.
