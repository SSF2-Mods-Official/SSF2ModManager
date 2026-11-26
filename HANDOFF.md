# Handoff — Gohan CSS PA Mario — 2026-11-25

## Goal
Gohan player-box PA showed Mario after base win-stamp.

## Done
- Cause: `ExpansionWinStamp` disposed the folder UI `charselect` cache BD after `paintChipExactMap`
- Fix: never dispose cache BD; only owned painted/clip copies; `getBd` drops disposed and reloads
- Wiki Fixed on win-screen-stamp + character-select-portrait
- Rebuilt expansions mod; relaunched — no `#2015` after latest `registerMappedCharacter: gohan`

## Not Done / Next
1. **Confirm with user:** pick Gohan on CSS — PA should be Gohan. Log: `folder UI HIT gohan_charselect` / `tile pa via=charselect id=gohan` (not `via=rand`)
2. Then: Metal Sonic `select.png` stale
3. Then: Zero PA base recolor / weird CSS recolor

## How to Verify
Pick Gohan on Character Select. Log must not show `tile pa via=rand id=gohan` or `#2015` on `bitmapDataToFittedMC` for that pick.
