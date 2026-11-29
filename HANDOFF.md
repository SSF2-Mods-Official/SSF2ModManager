# Handoff — vault PA + random pool — 2026-11-29

## Goal
1) Color Vault PAs recolor like local costumes. 2) Random costume pool = stock + favorites only.

## Done
- Shared Shell `cursor/duplicate-mode-resources-9db2` tip `d80601c` (pushed).
- Vault PA: `tilePaletteFor` combines body+PA; empty `paletteSwapPA` no longer wins.
- Random pool: `buildRandomCostumePool` + `GameController.setupRandomCostumes` door `palette.randomCostumePool` on live 0f132 patch set; engine rebuilt into Build.
- Fixture PASS: `vault PA palette gates ok` / `random costume pool gates ok`.
- Build: palette_maker mod + engine2 from shared tip.

## Not Done / Next
- George feel-check Color Vault PA recolors + random-character costumes stay in favorites/cycle.

## How to Verify
1. Color Vault: PAs match stock recolors (not natural).
2. Pick random character → costume is stock or favorited only.
3. `build-mod.ps1 palette_maker` → costume_open PASS.
