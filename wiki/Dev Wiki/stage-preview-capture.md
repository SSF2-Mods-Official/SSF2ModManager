---
title: Expansion stage preview capture
summary: On first boot, expansion stages missing stagepreview.png boot a silent 4P match, hide fighters/HUD, screenshot the live camera, then endMatch and unload.
order: 36
group: Stages
---

# Expansion stage preview capture

## Info

| Expansion stage preview capture |
| --- |
| Scope | `expansions/stages/<folder>/` only (not stock stages) |
| Output | `stagepreview.png` in that folder |
| Skip | File already exists |
| Related | [Stage import](stage-import.md), [Camera background](camera-background.md), [Menu background](menu-background.md) |

When the game is idle after boot, each expansion stage that has no `stagepreview.png` is started as a short VS match with four invisible sandbags. The live Vcam view (HUD off) is drawn to that PNG, then `endMatch` unloads the stage so the next id can run.

## Contents

1. [How it works](#how-it-works)
2. [Files](#files)
3. [Rebuild](#rebuild)
4. [Check](#check)
5. [Fixed](#fixed)
6. [References](#references)

## How it works

After stage expansion discovery, an idle queue walks `getStageExpansions()`. Stock stages are never queued. An entry whose `stagepreview.png` already exists is skipped. One stage at a time, when `GameController.isStarted` is false: build `Game(4, Mode.VS)`, set `LevelData.stage`, four CPU sandbags, load, `startMatch`, park fighters on `terrain.camBoundary`, inject `v09b.backgroundClips` onto the Vcam BG holder (0.9b linkages often blank via `getLibraryMC`), hide HUD, fighter `MC.alpha = 0`, `BitmapData.draw(Main.Root)`, write PNG, `endMatch`. Between queue entries the sandbag SWF stays loaded (`reuse=1`); only the previous stage id is unloaded. The last capture unloads sandbag too and may return to title.

| Function | What it does | Log line |
| --- | --- | --- |
| `ExpansionStagePreviewCapture.start` | Queue expansion ids missing `stagepreview.png` | `[stage_preview] queue n=` |
| `ExpansionStagePreviewCapture.startExtract` | Queue only [Soft extract](soft-extract.md) job stage ids | `[stage_preview] queue n= via=extract` |
| `ExpansionStagePreviewCapture.captureOne` | Silent match → screenshot → teardown; keep sandbag when more ids remain | `[stage_preview] capture id= via=match reuse=0\|1` / `unload id=` |
| `ExpansionStageResources.makeStageSelectClip` | Slot icon uses the PNG when present; `ensurePreviewBorder` draws a black 2px frame on top | — |
| `ExpansionStageResources.applyBigStagePreview` | Hover preview uses the same PNG and the same black border | — |
| `ExpansionStageResources.ensurePreviewBorder` | Child `previewBorder` Shape so the stroke stays above the loaded bitmap | — |

## Files

| What | Path |
| --- | --- |
| Capture queue | `SSF2 Shell Base/shell/src/mods/expansions/src/com/mcleodgaming/ssf2/util/ExpansionStagePreviewCapture.as` |
| Discovery / SSS paint | `ExpansionStageResources.as` |
| Match boot pattern | Attract demo (`AttractMode` / `AttractDemo`) |

## Rebuild

```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" expansions
```

Full quit so `Build/data/ssf2mm/expansions/mod.swf` reloads. Delete an expansion’s `stagepreview.png` to force a recapture.

## Check

Boot with an expansion stage that has no PNG. Log: `[stage_preview] queue n=` then `capture id=<id> via=match` and `unload id=<id>`. The PNG is the in-match camera with no timer, damage HUD, or fighters. Title returns when the queue finishes.

## Fixed

### Sandbag reloaded every stage

Symptom: each `stagepreview` capture re-queued and reloaded four sandbags after `endMatch`.

Function: `finishMatchShot` / `captureOne` — unload only the stage id while the queue continues; skip `queuePlayerCharacterResource` when sandbag is already `Loaded`.

Log line: `reuse=1`

### Listing thumb blocked the capture queue

Symptom: after 1-click, `[stage_preview] queue n=0` and SSS used the GameBanana/YouTube image.

Function: import no longer copies listing shots to `stagepreview.png`; [Soft extract](soft-extract.md) captures the match camera.

Log line: `[stage_preview] queue n= via=extract`

### First of three stages had no Keep preview (id collision)

Symptom: Stage Pack soft extract queued `n=3` but only captured two; Keep showed no preview for `centralhighway2`.

Function: leftover `Downtown Highrise` folder still claimed id `centralhighway2` with a stale `stagepreview.png`; `captureOne` skipped silently. Fix: discovery prefers the folder named like the id; soft extract clears stale previews for job ids.

Log line: `[stage_preview] stale preview cleared id=` / `Skipped stage folder (id already claimed)` / `Replaced stage folder for id=`

### Clip-compose capture showed collision art

Symptom: SSS previews were red/green bound boxes or BG-only, not the live stage camera.

Function: `captureOne` — real `startMatch` + `BitmapData.draw(Main.Root)` instead of `ensureStageClip` compose.

Log line: `via=match`

### Stages left Loaded after clip capture

Symptom: stage SWFs stayed in memory after the queue.

Function: match teardown `endMatch` + `unloadResource` for stage and sandbag.

Log line: `unload id=`

### Match shot still showed HUD and sandbags

Symptom: timer and SANDBAG damage bars in `stagepreview.png`.

Function: `scrubMatchVisuals` — hide `HudRef.Container` (Menu is not a DisplayObject) and `TimerRef.TimeMC`; fighters stay on-stage at `MC.alpha = 0` so the camera still frames them.

Log line: `via=match`

### Fighters hidden with visible=false broke camera framing / BGs

Symptom: previews missing camera background layers; stage looked empty behind platforms.

Function: `ghostFighters` — `alpha = 0` only (not `visible = false` / off-stage), so Vcam still tracks spawns and draws BG layers.

Log line: `via=match`

### Spawns were off-camera so BGs looked missing

Symptom: match loaded with no camera BG in frame; sandbags not on the platform.

Function: `parkFightersOnCam` then `CamRef.showBGs` / `playBG` / `maxZoomOut` before draw.

Log line: `park cam=1 bg=`

### 0.9b camera BG linkages blank in Vcam

Symptom: `bg=N` in the log but PNG still a flat void behind platforms.

Function: `injectStageBgClips` — `v09b.backgroundClips` onto `GameController.background` with `recursiveMovieClipPlay`.

Log line: `inject bgclips n= via=gc.background`

### Expansion SSS thumbs had no black border

Symptom: expansion slot icons and big hover preview looked edge-to-edge with no frame (stock SWF icons keep a black border in art).

Function: `ensurePreviewBorder` — 2px black `previewBorder` Shape added after the PNG bitmap (or on the empty fill).

Log line: —

## References

1. [Stage import](stage-import.md) — import can ship a PNG; capture fills the gap when none is shipped.
2. [Camera background](camera-background.md) — match camera BG is what the screenshot sees.
3. [Menu background](menu-background.md) — unload pattern before the next stage load.
4. [Soft extract](soft-extract.md) — 1-click runs capture for new stages only, then quits.
5. [One-click install](one-click-install.md) — listing thumbs are not written as `stagepreview.png`.
