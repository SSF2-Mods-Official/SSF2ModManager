# Handoff — costumes all-recolors-at-once — 2026-11-28

## Goal
Hayven: menu open + all shallow recolors visible immediately (no drip). Deep only for customs.

## Done
- Paint all tiles in one shot after `show()`; `drip=0`; instant grid reveal.
- Fixture `immediateRecolorsOk` fails if not all painted / dripFrames>0.
- Live Pikachu: `grid paint all n=20 pa=20 drip=0 ok=1` (ms≈5s — still slower than Hayven feel).
- SWF in Build; SSF2 stopped.

## Not Done / Next
- Speed shallow paint-all (ms≈5s for 20). Do **not** bring back ENTER_FRAME drip.
- George feel-check: all recolors together when menu opens.

## Key Decisions & Context
- George corrected: Hayven is all-at-once, not batch-3 drip.
- Shared branch `cursor/duplicate-mode-resources-9db2`; local only.

## How to Verify
1. `build-mod.ps1 palette_maker` → costume_open PASS (rejects drip).
2. Versus → Pikachu costumes → log `grid paint all … drip=0 pa=<n>`.

## Open Questions
- What makes Shell shallow ×20 take ~5s vs Hayven (library get vs replacePalette)?
