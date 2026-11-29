# Handoff — vault PA preview-deep — 2026-11-29

## Goal
Color Vault PAs recolor like the default costumes menu.

## Done
- Root cause: vault Class-cache path used shallow `replacePalette` depth 2; PA needs `applyCostumePreview` (filter + deep).
- Shared Shell `cursor/duplicate-mode-resources-9db2` tip below; Build mod matches shell.
- Fixture asserts PA BitmapData pixels change (`vault PA pixel remap ok hits=16`).
- Log: `vault pa paint via=preview-deep` / `vault paint all … via=preview-deep`.

## How to Verify
1. Open Color Vault for a character — PAs recolored, not natural.
2. `build-mod.ps1 palette_maker` → costume_open PASS with vault PA pixel line.
