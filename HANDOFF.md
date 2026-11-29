# Handoff — Hayven vs Shell costumes research — 2026-11-28

## Goal
Explain why Hayven costumes open instantly painted while Shell is slow / PA-invisible. No more Shell paint patches until write-up done.

## Done
- Research compare: Hayven `CostumeSelectorDisplay` vs Shell palette_maker open path.
- Doc: store `docs/hayven-vs-shell-costumes-menu.md` (call graphs, root causes, ranked adopt list).
- Did **not** wire a new Shell paint fix (PAs still invisible from `stockOnly`; emergency one-liner listed as adopt #6).

## Not Done / Next
- After George reviews doc: implement adopt 1–4 (Hayven-shaped open + shallow library tiles for stock).
- Optional emergency: kill `stockOnly=true` only if PAs must return before that work.

## Key Decisions & Context
- Hayven: show menu → 3 tiles/frame → library PA+stock → `replacePalette` depth 2.
- Shell: `PaletteDeep` depth 12 + folder PA + open heuristics (`ms=4314`, then stockOnly empty PA).
- Shared branch unchanged for this research pass (doc in store; prior Shell commits remain).

## How to Verify
Read `docs/hayven-vs-shell-costumes-menu.md`. Live miss lines cited there from `game.log`.

## Open Questions
- Whether George wants emergency PA restore (#6) before the Hayven-shaped fix.
