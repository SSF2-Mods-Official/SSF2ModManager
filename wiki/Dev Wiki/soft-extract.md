---
title: Soft extract
summary: After a 1-click install, a quiet SSF2 boot bakes CSS select art and stagepreview.png for only the new packs, then quits so the next Play is fast.
order: 21
group: Mods
---

# Soft extract

## Info

| Soft extract |
| --- |
| Trigger | [One-click install](one-click-install.md) runs soft extract **before** the Keep dialog so rows show real `select.png` / `stagepreview.png`. Same for paste URL and [Expansions install folder](expansions-install.md). [Sandbox and FMC pack install](sandbox-fmc-pack-install.md) must return each placed character/stage folder (not only the pack row id) or Soft extract exits with an empty job. |
| Job file | `expansions/state/extract.json` |
| Progress | `expansions/state/extract.progress.json` — phase, current/total, detail id + elapsed seconds / `busyMs` (HUD ticks while a bake runs so the bar does not look frozen) |
| Done file | `expansions/state/extract.done` |
| Stall | Stages phase only: same id `busyMs` ≥ 45s (or progress file silent ≥ 45s) → manager kills SSF2, writes `stagepreview.skip`, incomplete retry continues without that id |
| Boot | `bootIntro=skip`, attract off; `BEFORE_INITIAL_MENU` cancels disclaimer/title — only the soft-extract HUD stays on screen |
| Skip | Game already running when the job starts (that boot still hydrates). A Play click during the job does not start a second SSF2 |
| Play | Allowed only after `play allowed`. `IsBusy` blocks `Launch` until then. Folders still missing `stagepreview.png` are `stagepreview.skip` (`extract-left`) first, so boot does not queue them |
| Related | [CSS select from head PA](css-select-from-head.md), [Expansion stage preview capture](stage-preview-capture.md) |

Listing thumbs from GameBanana or YouTube are reference only. Soft extract writes the real CSS chips and match camera `stagepreview.png`.

## Contents

1. [How it works](#how-it-works)
2. [Files](#files)
3. [Rebuild](#rebuild)
4. [Check](#check)
5. [Fixed](#fixed)
6. [References](#references)

## How it works

Soft extract runs right after soft-install (`InstallAsync`) and **before** the Keep dialog. The manager writes `extract.json` with the new character and stage ids, sets `boot.json` to `bootIntro=skip` and `attractMode=false`, then starts `SSF2.exe`. Soft extract does **not** open Disclaimer or the title menu — a full-screen HUD shows phase counts while work runs. **Fast path:** `css.loadFinish` skips `warmCssRosterAwait` (no full-roster select warm). Stages-only jobs skip win-stamp and jump to `startExtract`. Capture uses a short boot wait (`bootWait=3`). When both finish, the game writes `extract.done` and exits.

| Function | What it does | Log line |
| --- | --- | --- |
| `SoftExtractService.RunAsync` | Write job, launch `SSF2.exe` on a **background** thread (`BuildTrust` must not freeze the Mod Manager UI), poll `extract.progress.json`, wait until `extract.done` (`reached done`). The next launch waits until no SSF2 pid is left (`idle pids=0`), including after a stall kill. Hue then trophy run before `play allowed`. A folder still missing `stagepreview.png` is `stagepreview.skip` with `extract-left` before that line. `ShellDirectLaunchService.Launch` and `ShellConfigureLaunchService.Launch` return without starting a process while `IsBusy` | `[soft_extract] reached done` / `phase=hue start` / `phase=hue done n=` / `phase=trophy start` / `phase=trophy done n=` / `idle pids=` / `play allowed` / `play blocked` / `skip stage=` |
| `BuildTrust.Check` (+ soft extract) | Hashes audited expansion SWFs; soft extract passes `IProgress` so busy text shows `Checking expansion SWFs i/n` | — |
| `StampFallbackSelectFromCharselect` | Unknown ModHost id left no `select.png`: copy `charselect.png` → `select.png` + `selectFromHead` | `[soft_extract] fallback select id=` |
| `WriteAdjustColorCostumesMissing` | Same AdjustColor slot list as Flash `writeAdjustColorCostumes` when `costumes.json` / `.as` missing (FMC stamp skipped Flash bake) | `[soft_extract] hue costumes id=` |
| `WriteTrophyFromCharselectMissing` | Copy `charselect.png` → `trophy.png` so Play does not mass-load fighters for Trophy Stand | `[soft_extract] trophy id=` |
| `TryReadProgress` | Busy label + `current/total` fraction + `busyMs` for the Mod Manager busy bar; wait loop reports every poll so the bar keeps moving | — |
| `MarkStagePreviewSkipped` | Write `stagepreview.skip` under the stage folder so retry / boot capture leave that id alone | `[soft_extract] skip stage=` |
| `LockForWork` | Busy overlay: indeterminate bar until a fraction is known; soft extract sets `BusyProgress` from `TryReadProgress` | — |
| `ExpansionSoftExtract.load` | Read `extract.json`; show progress HUD; skip title | `[soft_extract] load chars= stages=` |
| `ExpansionSoftExtract.report` | Update HUD + `extract.progress.json` (`phase`, `current`, `total`, `detail`, `busyMs`) | `[soft_extract] progress phase= …` |
| `ExpansionSoftExtract.noteCharItem` | Tick character count **after** each CSS bake finishes (not at queue) | `[soft_extract] progress phase=characters` |
| `ExpansionSoftExtract.noteCharQueue` | Set HUD total when SWF ensure starts | `[soft_extract] progress … id=loading SWFs…` |
| `onHudFrame` | ~4×/sec rewrite progress file + show `(Ns)` on the current detail while a long bake runs | (file mtime advances during one id) |
| `RealExpansionsMod.onCssLoadFinish` | Soft extract: skip `warmCssRosterAwait` / full CSS bake wait | `[soft_extract] css.loadFinish via=fast` |
| `hydrateAndExtractExpansionCss` | Queue only job character ids; stages-only → `startExtract` immediately. Loads **one** fighter SWF at a time, and does not load that resource again when a later job id resolves to it. A job id that is not a resource (`Black_Len`) loads the registered `info.json` id (`len`). Stamp writes into that folder. Never `ensureResourcesLoaded` the whole job list (OOM) | `[real_expansions] select_from_head id Black_Len -> len` / `ensure batch id=` / `skip reload id=` / `[soft_extract] stages-only` |
| `ExpansionWinStamp.startExtract` | Fallback gradient only if classic/allstar still missing | `[win_stamp] fallback packs=` |
| `ExpansionStagePreviewCapture.startExtract` | Queue only job stage ids missing PNG | `[stage_preview] queue n= via=extract` |
| `Ssf2StreamMod.startSoftExtractHydrate` | Played `engine2.swf` never calls `loadRealExpansionUiTemplates`, so the job stays on `phase=boot`. This calls it when `extract.json` exists | `[ssf2_stream] soft extract hydrate start` |
| `StreamBootIntro.routeInitialMenu` | Soft extract: `cancel` disclaimer/intro and **do not** `showTitleAfterBootSkip` | `BEFORE_INITIAL_MENU soft extract — no title` |
| `ExpansionSoftExtract.tryFinish` | Write `extract.done` and exit | `[soft_extract] exit chars=1 stages=1` |

## Files

| What | Path |
| --- | --- |
| Manager | `src/Services/SoftExtractService.cs` |
| Job I/O + wait | called from `LauncherWindow` after `InstallAsync` |
| Expansions | `SSF2 Shell Base/ssf2mm-src/mods/expansions/src/com/mcleodgaming/ssf2/util/ExpansionSoftExtract.as` |
| Char filter | `ExpansionCssSidecars.as` |
| Stage filter | `ExpansionStagePreviewCapture.as` |
| Skip intro / attract | `StreamLaunchPrefs.as` (reads extract.json) |

## Rebuild

```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" expansions
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" manager_bridge
```

## Check

Install a character and a stage with no `stagepreview.png`. Log: `[soft_extract] start`, `[soft_extract] load`, `select_from_head … via=extract`, `[stage_preview] queue n= via=extract`, `capture id= via=match`, `[soft_extract] exit`. Next Play opens without a long CSS bake for those ids.

## Fixed

### Soft extract stayed on starting and opened the title

Symptom: `extract.progress.json` stayed `phase=boot` detail `starting…`. The log was `BEFORE_INITIAL_MENU skip intro → title` and never `select_from_head … via=extract`.

Function: `Ssf2StreamMod.startSoftExtractHydrate` calls `ModHost.loadRealExpansionUiTemplates`. `StreamBootIntro.routeInitialMenu` returns when `extract.json` exists. `ExpansionCssSidecars.hydrateAndExtractExpansionCss` leaves boot.

Log line: `BEFORE_INITIAL_MENU soft extract — no title`

### Play overlapped the extract process

Symptom: Check install stalled on `battlefield3`, started a second SSF2, logged `done` with stages still missing, then Play logged `stage_preview queue n=6 via=boot`.

Cause: `RunJobAsync` moved on when its `Process` handle ended. The real pid was still writing the log, and Play was allowed as soon as the method returned.

Fix: `WaitForGameExitAsync` before every extract launch and before `play allowed`. Play calls `Launch` only when `IsBusy` is false. After the incomplete retry, each folder still missing `stagepreview.png` gets `stagepreview.skip` (`reason=extract-left`) so the next boot logs `queue n=0 via=boot`. Log: `idle pids=0`, `play allowed`, `play blocked`, `skip stage=`.

### Soft extract hung on one stage until SSF2 was closed
Symptom: Busy bar stayed on one stage (e.g. Mario Circuit) with no further captures; closing SSF2 triggered incomplete retry and the rest continued. Cause: Flash ENTER_FRAME can freeze so `LOAD_TIMEOUT_MS` never fires; incomplete retry then re-queued the same id. Fix: manager stall watchdog (`busyMs` / progress mtime ≥ 45s) kills SSF2, writes `stagepreview.skip`, and retries only remaining missing PNGs; wait loop reports every poll so the bar keeps moving. Log: `[soft_extract] stall id=` / `skip stage=`.

### Check install folder looked stuck on Stage Mario Circuit
Symptom: Busy overlay text stayed on the last pack-install line (`Stage Mario Circuit…`) with an empty progress bar; debug log stopped at `[soft_extract] start` with no `launch pid=`. Cause: `LaunchExtractGame` → `BuildTrust.Check` ran on the UI thread before the first `await`, so Progress callbacks never painted and the bar stayed at 0. Fix: yield, launch on a worker thread, indeterminate busy bar, then `current/total` from `extract.progress.json`. Log: `[soft_extract] launch pid=`.

### Soft extract stuck on “Preparing CSS art…” with no ticks
Symptom: Console / busy overlay stayed on `Preparing CSS art and stage previews (N chars…)` for a long time (BuildTrust hashing dozens of SWFs, then SSF2 boot before `extract.progress.json`). Fix: stream `Checking expansion SWFs i/n`, `Starting SSF2…`, then elapsed wait / Flash `CSS portraits current/total` every poll. Log / UI: those lines instead of one frozen Preparing.

### Listing thumb blocked match capture

Symptom: `[stage_preview] queue n=0` after 1-click; SSS showed the GameBanana/YouTube shot.

Function: `SavePreview` no longer writes listing thumbs to `stagepreview.png`; the confirm UI no longer picks a preview.

Log line: `[oneclick] preview stage= from=none` then later `[stage_preview] queue n= via=extract`

### extract.done hit SecurityError under applicationDirectory

Symptom: soft extract exited but manager never saw `extract.done` (`fileWriteResource`).

Function: `ExpansionSoftExtract.tryFinish` opens `new File(nativePath)` before write (same as `writableFile`).

Log line: `[soft_extract] exit chars=1 stages=1`

### Quiet boot flags stuck after extract

Symptom: next Play logged `soft extract — intro=skip attract=0` with no `extract.json`, or Play looked frozen because a leftover `extract.json` re-ran stage capture (null `StageData` / #1009). Cause: soft extract launched outside `SoftExtractService.RunAsync` (manual SSF2) never called cleanup. Fix: `EnsureNormalBoot` clears job + quiet boot; every `ShellDirectLaunchService.Launch` / configure Play calls it first.

Log line: `[soft_extract] boot cleared`

### Soft extract still opened title / no progress

Symptom: Import launch looked like a normal boot (loader → disclaimer/title) with no count of remaining CSS/stage work. Cause: `bootIntro=skip` still called `showTitleAfterBootSkip`, and soft extract had no HUD. Fix: soft-extract cancel path skips title; `ExpansionSoftExtract.report` drives an on-stage progress overlay + `extract.progress.json`. Log: `BEFORE_INITIAL_MENU soft extract — no title` / `[soft_extract] progress phase=`.

### One stage soft extract took minutes

Symptom: Soft extract for a single stage sat on the progress HUD for a long time before capture. Cause: `css.loadFinish` still ran `warmCssRosterAwait` over every expansion select chip, and stages-only jobs still walked win-stamp. Fix: soft extract skips roster warm; stages-only jumps to `startExtract`; extract `bootWait=3`. Log: `[soft_extract] css.loadFinish via=fast` / `[soft_extract] stages-only`.

### Soft extract skipped almost every character then quit

Symptom: Job listed 29 folders (`Dio Brando`, …) but log only queued `megamanx` / `X` / `zero` then `chars done`; game exited with most packs missing `assets/select.png`. Cause: `wantsCharacter` exact-matched job strings; CSS scan uses sanitized `Dio_Brando`. Fix: register sanitize aliases in `load`, match in `wantsCharacter`; manager job writes both leaf + sanitized id. Log: `select_from_head queue id=… via=extract` for each missing chip.

### Progress HUD stuck on one character count

Symptom: Soft-extract overlay stayed at e.g. `27/33` with the same id and no elapsed time while CSS still baked. Cause: `noteCharItem` fired at queue time (race) and the HUD only redrew on count changes. Fix: tick after bake; `noteCharQueue` sets total at SWF ensure; `onHudFrame` rewrites progress ~4×/sec with `(Ns)` / `busyMs`. Log: `progress phase=characters` advances; detail shows seconds.

### Soft extract “done” then Play kept capturing stage previews

Symptom: After Check install folder / three packs, soft extract logged `stages done` / `done`, Keep appeared, then a normal Play ran `[stage_preview] queue n= via=boot` for more stages. Cause: soft extract deleted `stagepreview.png` before capture and counted load-timeouts as finished; job stage ids that did not match discovery were never queued; `EnsureNormalBoot` cleared the job so the next boot hydrated every still-missing PNG. Fix: do not delete previews until a successful write (overwrite in place); job lists folder name + resource id; manager retries once for folders still missing a PNG. Log: `[soft_extract] incomplete stages=` / no surprise `via=boot` flood after Keep.

### Check install folder skipped soft extract (security check)

Symptom: After pack install, Keep opened with no SSF2 bake; debug log `[soft_extract] launch fail … expansions/ssf2mm/expansions/mod.swf`. Cause: [SWF security audit](swf-security-audit.md) treated a leftover built-in mod under legacy `expansions/ssf2mm` as a hostile expansion. Fix: skip that tree in the audit; remove stray `mod.swf` on layout ensure. Log: `[soft_extract] launch pid=`.

### Soft extract OOM loading every fighter at once

Symptom: Check install folder soft extract hit Error #1000 (`URLLoader/onComplete`) after queuing ~67 chars; crash recover → title. Cause: `hydrateAndExtractExpansionCss` called `ensureResourcesLoaded` with the full id list so Flash held dozens of fighter SWFs before any dispose. Fix: load one id, `captureAndDisposeExpansionCss`, then the next. Log: `select_from_head ensure batch id=` / `Disposed expansion fighter after CSS capture`.

### Play still queued via=hue after Check install stamped select

Symptom: All packs had `selectFromHead` + `select.png`, but Play logged `select_from_head ensure n=` with `via=hue` for dozens of folders. Cause: FMC / Soft extract skipped Flash bake when select PNG existed, so `writeAdjustColorCostumes` never ran; hydrate queued every pack without `costumes.json`. Fix: manager `WriteAdjustColorCostumesMissing` after soft extract; Flash `needsHueCostumes` also returns false when `costumes.json` / `.as` is on disk. Log: `[soft_extract] hue costumes n=` then boot `select_from_head queue empty`.

### Play OOM on trophy bake after Check install

Symptom: `select_from_head queue empty` then `[real_expansions] trophy bake need n=56` → Error #1000. Cause: boot `bakeAllMissingFromBoot` force-loaded every pack missing `trophy.png`. Fix: Soft extract writes trophy from charselect; boot copies charselect→trophy with no SWF load and defers the rest on demand. Log: `trophy bake … via=charselect-file` / `defer n=`.

### Soft extract missed every pack then Play baked them

Symptom: Check install logged `select_from_head miss id=Black_Len` (and the same for the other packs). First Play then mass-baked select art. Cause: the job id is the folder name (`Black_Len`) and ModHost registered `info.json` `id` (`len`). Function: `loadExtractCharsOneByOne`. It loads the registered id, and `packFolder` finds the folder by that `info.json` id so `select.png` / `select_src.png` / `charselect.png` land there. Log: `select_from_head id Black_Len -> len`.

### Soft extract miss left Toon Link without select.png

Symptom: Soft extract never baked `Toon Link` (unknown ModHost id); Play rebaked. Fix: `StampFallbackSelectFromCharselect` copies `charselect.png` → `select.png` + stamp. Log: `[soft_extract] fallback select id=Toon Link`.

### Stock remaster stages skipped in extract queue

Symptom: Soft extract left `Battlefield` / `arkmaxim` / `Waiting Room` without `stagepreview.png` while other pack stages captured. Cause: the extract allow list was folder + info id, and a bumped id did not match. Fix: extract allow also matches the folder in `entry.file`. A pack stage whose id is a vanilla stage bumps (`battlefield` → `battlefield2`) so vanilla stays. Log: `Stage folder id bump from=` / extract `queue n=` includes those stages.

## References

1. [One-click install](one-click-install.md) — import that triggers the job.
2. [CSS select from head PA](css-select-from-head.md) — character stamp bake.
3. [Expansion stage preview capture](stage-preview-capture.md) — silent match screenshot.
