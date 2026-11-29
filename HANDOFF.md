# Handoff — Instant costume recolor (stock path) — 2026-11-28

## Goal
Pikachu/expansion costume strip opens fast; recolors not one-by-one; no post-open paint drip.

## Done
- Live diagnosed: `grid recolor instant … ms=4314 ok=0` then `grid art done n=19`.
- Fix: fade shells first; `fillCostumeTileArt(…, stockOnly=true)`; `via=stock`; no PA drip.
- Fixture green in `build-mod` (`via=stock instant=1 pa-block=1`).
- SWF in Build; **do not drive SSF2** — George full quit + relaunch to verify.
- Proof: store `docs/costumes-instant-recolor-proof.md`.

## Not Done / Next
- George confirm after relaunch: open snappy + `via=stock ok=1`, no drip.

## Key Decisions & Context
- Full PA deep on 14 tiles was the 4 s stall. Open uses stock icons only.
- Shared branch `cursor/duplicate-mode-resources-9db2`. Local commits, no push.

## How to Verify
```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" palette_maker
```
Live: full quit → relaunch → Pikachu costumes → log `via=stock ok=1`.

## Open Questions
- Awaiting George live result after relaunch.
