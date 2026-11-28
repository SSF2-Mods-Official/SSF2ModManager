---
title: Win screen stamp
summary: Soft extract writes 640×360 classic.png / allstar.png as a PA portrait on a gradient sampled from the PA colors.
order: 42
group: Characters
---

# Win screen stamp

## Info

| Win screen stamp |
| --- |
| When | Soft extract after CSS hydrate; normal boot **after** CSS hydrate via `stampFromBootFlag` (needs `charselect` / `select_src`) |
| Output | `assets/classic.png`, `assets/allstar.png` — **640×360** |
| Function | `ExpansionWinStamp.stampAllPacks` / `stampFromBootFlag` |
| Force | `expansions/state/win_stamp_force.flag` → overwrite all, then delete flag |
| Related | [Expansion character folder](expansion-character-folder.md), [CSS select from head PA](css-select-from-head.md) |

Live match Snap shots are **not** used — they looked bad. The win-screen slot is a placeholder: fighter **`charselect.png`** first (authored / install-trimmed render), else `select_src` / cssp — recolored with the base costume (`ExpansionSelectBake.paintChipExactMap`), then centered on a vertical gradient whose top/bottom colors are sampled from that recolored PA. Classic and All-Star get the same art layout; only the sample bias differs slightly (cooler vs warmer picks from the same PA). `loadSourcePng` uses `ensureBd` so a cleared cache still reloads disk charselect.

## Contents

1. [How it works](#how-it-works)
2. [Check](#check)
3. [Fixed](#fixed)
4. [References](#references)

## How it works

`stampAllPacks` walks every `expansions/character/*` folder. Soft extract and normal boot both call it **after** `hydrateAndExtractExpansionCss` (soft extract only for job ids). Early boot had no PA for wiped packs (`packs=0`). Load PA → base-costume map (`paintChipExactMap`) → sample colors → 640×360 gradient + PA. Default skips existing files; `force=1` overwrites.

| Function | What it does | Log |
| --- | --- | --- |
| `ExpansionWinStamp.startExtract` | Soft extract: stamp job chars then continue | `[win_stamp] done packs=` |
| `ExpansionWinStamp.stampFromBootFlag` | After hydrate: force-overwrite when flag exists, else fill missing | `[win_stamp] done packs= force=` |
| `ExpansionWinStamp.stampAllPacks` | All packs (or soft-extract filter); optional force | `[win_stamp] done packs= force=` |
| `ExpansionWinStamp.stampPackIfNeeded` | Charselect decode fill. While [Soft extract](soft-extract.md) stage previews are running, return without `paintChipExactMap` | `[win_stamp] hold id= via=stages` |
| `ExpansionWinStamp.stampFolder` | Prefer disk `charselect` → base map → PA-sampled gradient → classic/allstar | `[win_stamp] id= via=png+base\|clip+base classic=1 allstar=1 colors=` |
| `ExpansionWinStamp.loadSourcePng` | `ensureBd(charselect)` then select_src / select / cssp | — |
| `ExpansionSelectBake.paintChipExactMap` | Exact-RGB base `paletteSwapPA` (+ AdjustColor) on stamp PA | `pa_recolor … via=map-hs` |
| `ExpansionWinStamp.samplePaColors` | Average opaque PA pixels → top/bottom | — |

## Check

Touch `expansions/state/win_stamp_force.flag`, launch. Log `[win_stamp] done packs=<n> force=1` and per-id `colors=`. PNG is 640×360 with PA on a gradient that matches the portrait hues.

## Fixed

### Stage preview sat on starting while win stamps ran

Symptom: After characters, `progress phase=stages id=starting…` stayed there. `busyMs` froze around 32s. game.log had `stage_preview queue n=18 via=extract`, then a burst of `pa_recolor` / `win_stamp` (Gohan 60091 hits) and no stage id.

Cause: `stampPackIfNeeded` runs `paintChipExactMap` when a late charselect decode finishes. That callback lands after the stage pump is armed and blocks `ENTER_FRAME`, so the first capture never starts.

Fix: `stampPackIfNeeded` returns immediately while `ExpansionSoftExtract.stagePump` is set. Log: `win_stamp hold id= via=stages`. The next progress line is a stage id, then `stages done` or a skip.

### classic.png / allstar.png stayed natural while select got base

Symptom: Gohan (and other FMC packs) `assets/classic.png` / `allstar.png` matched natural PA; `select.png` was also natural when stamped before `costumes.json` had palettes.

Function: `ExpansionWinStamp.stampFolder` runs `ExpansionSelectBake.paintChipExactMap` on the loaded PA before sampling colors / writing. Clear `selectFromHead` + delete those three PNGs (or touch `win_stamp_force.flag`) to rebake after costumes exist.

Log: `[win_stamp] id=gohan via=png+base classic=1 allstar=1` and `pa_recolor id=gohan … hits=` / `via=map-hs`.

### Win stamp disposed folder UI charselect → Mario in CSS

Symptom: After force win stamp with base paint, Gohan player-box PA showed Mario. Log: `Error #2015` in `bitmapDataToFittedMC`, then `[palette_maker] tile pa via=rand id=gohan`.

Cause: `loadSourcePng` returns the live `ExpansionFolderUi` cache BD; stamp then `dispose()`d it when swapping to the painted clone, leaving a disposed object in `s_bd`.

Function: `stampFolder` never disposes a cache BD — only the painted / library-drawn copy it owns. `tryFolderAssetMC` drops a disposed cache entry and reloads from disk.

Log: `[win_stamp] id=gohan via=png+base` then `[real_expansions] folder UI HIT gohan_charselect` / `tile pa via=charselect id=gohan` (not `via=rand`).

### Live Snap shots abandoned

Symptom: In-match snaps were terrible (tags, lame crops).

Function: Stop arming `ExpansionWinShotCapture`; soft extract PA gradient is the placeholder again, colors from PA.

### Wipe assets/ → classic.png / allstar.png never return

Symptom: Delete pack `assets/`, boot. Select rebakes but no `classic.png` / `allstar.png`. Log `[win_stamp] done packs=0` before `select_from_head`.

Cause: Normal boot called `stampFromBootFlag` before hydrate, so `loadSourcePng` had no charselect yet and `drawLibraryPose` had no loaded SWF.

Fix: Run `stampFromBootFlag` from hydrate `onDone` (same order as soft extract). Trophy bake follows there too.

Log: `[win_stamp] id=Spider_Man via=png classic=1 allstar=1` after select files exist.

## References

1. [Soft extract](soft-extract.md) — when stamp runs.
2. [Expansion character folder](expansion-character-folder.md) — `assets/`.
3. [CSS select from head PA](css-select-from-head.md) — PA source art.
