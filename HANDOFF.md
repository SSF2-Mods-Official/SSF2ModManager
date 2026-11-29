# Handoff — Hayven open + external fixture — 2026-11-28

## Goal
Costumes open feels like Hayven. External fixture gates the plan before paint guesses.

## Done
- External `CostumeSelectorOpenFixture`: show-first, batch 3, PA, no deep crawl, depth-2≪12, `tagEngineCostume` share-ref.
- Live: `show()` first; defer ensure+list to first ENTER_FRAME; stock rows use `tagEngineCostume` (no cloneObject).
- Wiki + store `docs/costumes-hayven-open-proof.md`. SWF in Build. SSF2 stopped for clean George relaunch.

## Not Done / Next
- George live feel vs Hayven (Pikachu + expansion). Logs: `grid open hayven … showFirst=1`, `grid list ready`, `grid tile via=shallow`, `grid build done … deepFrames=0`.
- If still laggy: fixture already rejects sync deep / show-after; next fact is `listMs=` / per-frame paint — add one log, do not guess another paint path.

## Key Decisions & Context
- Shared Shell branch `cursor/duplicate-mode-resources-9db2`; MM `main`; local only.
- Lag root after shallow tiles: sync list+ensure before show + deep clone of stock palettes.
- `openPlanOk` is the external gate; live uses `openPaintOk` / `preRevealOk` / `listMs`.

## How to Verify
1. `build-mod.ps1 palette_maker` → costume_open PASS.
2. Launch Build → costumes on Pikachu/expansion → log lines above.

## Open Questions
- Whether expansion folder charselect decode still spikes `listMs` / first paint frame.
