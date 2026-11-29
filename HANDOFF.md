# Handoff — expansion costumes menu PA/stock — 2026-11-29

## Goal
Expansion costumes menu shows real PA + stock (not blank / not rand_mc).

## Done
- Class-cache rejected `flash.display::MovieClip` folder wrappers (`gridSymClassOk`); per-tile get.
- Never `rand_mc` / `random_stock` for expansions; cold open arms `expansion.ensureCostumeGridArt` + `whenCharselectReady` refill.
- Live: `grid art refill id=rosy pa=13 n=13 via=charselect-ready`; warm evilgokutwo `via=charselect` pa=11.
- Fixture: `grid sym class gate ok`.
- Wiki costume-selector-grid Fixed updated.
- Shell branch `cursor/duplicate-mode-resources-9db2`.

## Not Done / Next
1. Expansion costume pick → player HUD/box PA recolor (`costume_apply … costume=N via=costume`).
2. Commit/push Shell + MM wiki if not yet on remote.

## How to Verify
Open costumes on an expansion after CSS pick (or cold: wait for refill). Log `tile pa via=charselect` / `grid art refill … pa=N`.
