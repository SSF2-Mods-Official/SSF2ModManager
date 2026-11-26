# Handoff — soft extract stall skip — 2026-11-26

## Goal
Hung stage preview (e.g. Mario Circuit) must timeout/skip without a manual SSF2 close; busy bar keeps moving through incomplete retry.

## Done
- Wiki: soft-extract + stage-preview-capture Fixed (stall / capture-timeout / `stagepreview.skip`)
- `SoftExtractService`: 45s stall watchdog (`busyMs` / silent progress) → kill SSF2, `MarkStagePreviewSkipped`, heartbeat report every poll
- `MissingStagePreviewIds` ignores folders with `stagepreview.skip`
- Flash `ExpansionStagePreviewCapture`: `CAPTURE_TIMEOUT_MS=40000`, match-stuck idle, honor/write `stagepreview.skip`
- Expansions `mod.swf` rebuilt and copied to `Build/data/ssf2mm/expansions/`

## Not Done / Next
- Rebuild/run Mod Manager with the C# stall changes
- Re-run Check install folder (or 1-click with many stages); confirm hung stage logs `[soft_extract] stall id=` / `skip stage=` then retry continues
- Or Flash-side: `[stage_preview] fail id= reason=capture-timeout` / `skip id=` without manager kill

## Key Decisions & Context
- Flash load-timeout (20s) cannot fire when ENTER_FRAME is frozen — manager stall is the safety net
- `stagepreview.skip` prevents incomplete retry from re-hanging the same id

## How to Verify
- Log: `[soft_extract] stall id=` → `skip stage=` → `incomplete stages=` (without the skipped id) → `done`
- Busy overlay keeps updating (`Stage previews n/m: id (Ns)`) through retry

## Open Questions
- None
