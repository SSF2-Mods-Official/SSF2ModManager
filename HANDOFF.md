# Handoff — CSS grid scale — 2026-11-27

## Goal
George's check-install list, one issue at a time. A large CSS should lay out as a finished grid.

## Done
- A saved page with uneven rows (14, 12, 13, 10, 1, …) was fitted as 15 rows and the cell dropped to 11.
- `GridRows.packEven` rebuilds that page into rows of 14 (`random` last) before fit. Load bake and the live layout both do it.
- Boot log: `grid pack rows=8 cols=14`, `fit cell=20`, `lens=14,14,14,14,14,14,14,4`, `load bake … cell=20`.

## Not Done / Next
1. CSS fullscreen then a smaller window freezes; Mod Manager `Win32Exception` 1816.
2. George can still hover Black Len. Log: `[announcer] play name=taunt_len key=len`.

## Key Decisions & Context
- Pack runs on the in-memory page. It does not rewrite a hand-built page that is already full rows of 14.
- Cell 20 is the fit for 8 rows above the player boxes (`hLim=21`). Stock 4×42 stays 42.

## How to Verify
- Open Character Select. Log: `grid pack rows=8` and `fit cell=20` with `lens=14,14,14,14,14,14,14,4`.
- Chips form even rows above the player boxes.

## Open Questions
- GridRows fixture was not run here (no AIR `adl` on this machine). The boot log is the check.
