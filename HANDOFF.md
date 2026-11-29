# Handoff — Class-cache on shared play branch — 2026-11-29

## Goal
One shared play branch for costumes Class-cache + stock/vault speed.

## Done
- Cherry-picked onto Shell `cursor/duplicate-mode-resources-9db2` tip `ce278b4` (3182d0e + ce278b4).
- MM wiki/handoff on `main` tip `2e66d8d` (not left on `cursor/costume-class-cache-dd4b`).
- Rebuilt `palette_maker` from shared tip; Build SWF hash matches shell (A2F2D6F9F4A7A0C5…, 2371633 bytes).
- Fixture PASS. Live earlier: Pikachu `paintMs≈232 ok=1` with stock shallow.

## Not Done / Next
- George feel-check stock recolors + Color Vault (`vault paint all … via=shallow`).

## How to Verify
1. Shell branch = `cursor/duplicate-mode-resources-9db2` @ `ce278b4`.
2. Build SWF same hash as `shell/data/ssf2mm/palette_maker/mod.swf`.
3. Log `grid paint all … ms=<500 ok=1`.
