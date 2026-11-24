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
| Trigger | [One-click install](one-click-install.md) runs soft extract **before** the Keep dialog so rows show real `select.png` / `stagepreview.png`. Same for paste URL and [Expansions install folder](expansions-install.md). |
| Job file | `expansions/state/extract.json` |
| Done file | `expansions/state/extract.done` |
| Skip | Game already running (next cold boot still hydrates missing stamps / previews) |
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

Soft extract runs right after soft-install (`InstallAsync`) and **before** the Keep dialog. The manager writes `extract.json` with the new character and stage ids, sets `boot.json` to `bootIntro=skip` and `attractMode=false`, then starts `SSF2.exe`. The expansions mod reads that job: `hydrateAndExtractExpansionCss` only stamps the listed characters (charselect tries layer-delete first), then [Win screen stamp](win-screen-stamp.md) **fallback** fills missing `classic.png` / `allstar.png` (live Snap shots during Classic/All-Star replace these later), then `ExpansionStagePreviewCapture` captures listed stages missing `stagepreview.png`. When both finish, the game writes `extract.done` and exits. The Keep dialog then shows those PNGs and pack names.

| Function | What it does | Log line |
| --- | --- | --- |
| `SoftExtractService.RunAsync` | Write job, launch, wait, clear | `[soft_extract] start chars= stages=` / `done` / `skip running` |
| `ExpansionSoftExtract.load` | Read `extract.json` into the expansions mod | `[soft_extract] load chars= stages=` |
| `hydrateAndExtractExpansionCss` | Queue only job character ids (missing stamp) | `[real_expansions] select_from_head queue id= via=extract` |
| `ExpansionWinStamp.startExtract` | Fallback gradient only if classic/allstar still missing | `[win_stamp] fallback packs=` |
| `ExpansionStagePreviewCapture.startExtract` | Queue only job stage ids missing PNG | `[stage_preview] queue n= via=extract` |
| `ExpansionSoftExtract.tryFinish` | Write `extract.done` and exit | `[soft_extract] exit chars=1 stages=1` |

## Files

| What | Path |
| --- | --- |
| Manager | `src/Services/SoftExtractService.cs` |
| Job I/O + wait | called from `LauncherWindow` after `InstallAsync` |
| Expansions | `SSF2 Shell Base/shell/src/mods/expansions/src/com/mcleodgaming/ssf2/util/ExpansionSoftExtract.as` |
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

### Listing thumb blocked match capture

Symptom: `[stage_preview] queue n=0` after 1-click; SSS showed the GameBanana/YouTube shot.

Function: `SavePreview` no longer writes listing thumbs to `stagepreview.png`; the confirm UI no longer picks a preview.

Log line: `[oneclick] preview stage= from=none` then later `[stage_preview] queue n= via=extract`

### extract.done hit SecurityError under applicationDirectory

Symptom: soft extract exited but manager never saw `extract.done` (`fileWriteResource`).

Function: `ExpansionSoftExtract.tryFinish` opens `new File(nativePath)` before write (same as `writableFile`).

Log line: `[soft_extract] exit chars=1 stages=1`

### Quiet boot flags stuck after extract

Symptom: next Play logged `soft extract — intro=skip attract=0` with no `extract.json`.

Function: `SoftExtractService.ClearQuietBoot` removes `extract`, restores `bootIntro=default` and `attractMode=true` after the job.

Log line: `[soft_extract] boot cleared`

## References

1. [One-click install](one-click-install.md) — import that triggers the job.
2. [CSS select from head PA](css-select-from-head.md) — character stamp bake.
3. [Expansion stage preview capture](stage-preview-capture.md) — silent match screenshot.
