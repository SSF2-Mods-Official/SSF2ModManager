# Handoff — Costumes + fullscreen first try — 2026-11-28

## Goal
Fast costumes menu (Responding), expansion costume apply on select/switch, fullscreen works first press. Fixtures wired into every `build-mod` run.

## Done
- Costumes open: shells sync + deferred PA under budget (`CostumeSelectorOpenRules` / `artFillStep`). Live `grid open shells=14 deferArt=1 ms=4`.
- Expansion costume apply: `ExpansionCssPaPaint.applyPortCostume` after park (`css_sprite_preview` disabled). Live `costume_apply … costume=6 applied=1 via=costume`.
- Fullscreen first: sync enter + `m_suppressEnterUntil`. Live first maximize → `arm` / `on via=maximize` (no leave-keep first).
- Fixtures in build: palette_maker / expansions / manager_bridge `fixture/run-build-fixtures.ps1` hooked from `tools/build-mod.ps1`.
- Wiki: costume-selector-grid, expansion-pick-ready, game-fullscreen. Proof: store `docs/costumes-fullscreen-proof.md`.

## Not Done / Next
- Optional: George visual confirm costume strip recolor + leave-fullscreen stays windowed.
- When vanilla install available: `shellbase.py build` for engine2 mapped changePic (mod path covers live).

## Key Decisions & Context
- Shared play branch only: Shell `cursor/duplicate-mode-resources-9db2`, MM `main`. No fresh overwrite branch. Local commits, no push.
- `css_sprite_preview` is disabled — costume recolor must live in `paintPort`.
- Stock Mario fallback stays for stock only (`costumeApplyOk`).

## How to Verify
```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" palette_maker manager_bridge expansions
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/expansion-pick-probe.ps1 -RosterId len
```
Expect fixtures OK; live `costume_apply … applied=1`; CSS costume open `grid open … deferArt=1`; first maximize `fullscreen on via=maximize`.

## Open Questions
- None for the three fixes.
