# Handoff — expansion HUD costume PA — 2026-11-29

## Goal
Expansion costume pick recolors the player HUD/box PA (same palette as costumes menu).

## Done
- `applyPortCostume`: `RM["getCostume"](id, null, costumeId)` + `paintCostumeOntoBd` on folder Bitmap.
- Fixes: Class static getCostume (not `"getCostume" in RM`); team arg must be `null` (int team → hits=0).
- Fixture: `costume_bitmap_recolor ok hits=16`; rules `apply=1 bmp=1`.
- Live: `expansion-pick-probe.ps1 -RosterId rosy` → OK; log `costume_apply id=rosy costume=6 applied=1 hits=119907 via=costume`.
- Wiki `expansion-pick-ready` Fixed: Costume pick left HUD PA natural.
- Shell branch `cursor/duplicate-mode-resources-9db2`.

## Not Done / Next
1. George feel-check: pick expansion costume on Versus CSS — HUD PA recolors.
2. Optional: PR for Shell shared branch if not open.

## How to Verify
```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" expansions
powershell -NoProfile -ExecutionPolicy Bypass -File "scripts/expansion-pick-probe.ps1" -RosterId rosy
```
Expect probe `costume=1` OK and game.log `costume_apply … costume=6 applied=1 hits=<n> via=costume`.
