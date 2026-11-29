# Handoff — costume Class-cache open — 2026-11-29

## Goal
Costumes menu: Hayven-correct PAs/stock/labels and paint-all under 500ms. No BMD blank path.

## Done
- Profile after lean live: cost was getLibraryMC×N (`newPa≈2.2s` `newStock≈2.0s`), not palette (`palMs≈24`).
- `beginGridSymbolCache` + `movieClipClass` via `constructor` / `loaderInfo.applicationDomain` (current-domain getDefinition failed → `paCls=0`).
- Live Pikachu: `paCls=1 stockCls=1` `paintMs=235` `newPaMs=0 newStockMs=0` `ok=1`.
- Fixture budget 500; fails missing PA / undefined label / bitmap-cache / paintMs>500 — PASS.
- Wiki `costume-selector-grid.md` + store `docs/costumes-hayven-open-proof.md` updated.
- SWF in `Build/data/ssf2mm/palette_maker/`.

## Not Done / Next
- George feel-check vs Hayven (Pikachu + expansion).
- Optional: trim `preRevealMs` (~273 ensure+list) if chrome still hesitates.

## Key Decisions & Context
- Reject BMD tile cache (blanked PAs / clipped stock / `undefined` labels).
- Stock stays natural live MC; PA shallow palette only.
- Class must not be plain `flash.display.MovieClip` (would blank).

## How to Verify
1. `tools\build-mod.ps1 palette_maker` → costume_open PASS.
2. Open Pikachu costumes; log `grid paint all … ms=<500 drip=0 ok=1` and `grid paint profile … newPaMs=0`.

## Open Questions
- None for stock open path; expansion Class resolve not re-verified this pass.
