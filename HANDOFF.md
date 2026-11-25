# Handoff — Three-pack 100% checklist — 2026-11-25

## Goal
**100%** on `work/THREE-PACK-PORT-CHECKLIST.md` via `scripts/verify-three-pack-port.ps1`.

## Done
- Soft-extract HUD: post-bake `noteCharItem`, `noteCharQueue`, `(Ns)` / `busyMs` heartbeat (~4×/sec)
- Stage preview queue muted: `muteAudioSession` → `SoundMixer` vol 0 for whole queue; log `audio mute=1` / `0`
- Soft extract run finished (`exit chars=1 stages=1`); verify script Join-Path PS5.1 fix
- Checklist last run: **91.2%** (310/340)

## Not Done / Next
1. Stages still missing PNG after `load-timeout` (cellgames, cybersworld, mmzerostage, arkmaxim, Battlefield, …)
2. Workshop costumes B6/B7 not ported
3. `casinonightzone3` missing info/swf
4. Verify until exit 0 / 100%

## Key Decisions & Context
- HUD ticks after bake, not at queue (was why 27/33 looked frozen)
- Mute is session-wide on stagepreview pump, not one-shot after `startMatch`

## How to Verify
```
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\verify-three-pack-port.ps1
```
Mute: `[stage_preview] audio mute=1` then `audio mute=0` on exit.
HUD: `extract.progress.json` detail shows `(Ns)` while busy.

## Open Questions
- Whether remaining load-timeouts need engine DISABLE_MUSIC early-return vs longer timeout
