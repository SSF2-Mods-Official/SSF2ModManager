# Handoff — Gohan base asset recolor — 2026-11-25

## Goal
Bake base costume palette into expansion `select.png`, `classic.png`, and `allstar.png` (charselect/select_src stay natural).

## Done
- Wiki: css-select-from-head, win-screen-stamp, costume-recolor (+ beta-select rule)
- `ExpansionWinStamp.stampFolder` calls `ExpansionSelectBake.paintChipExactMap` before stamp (`via=png+base`)
- Cleared gohan stamp + `win_stamp_force.flag`; rebuilt expansions mod; relaunched
- Verified log: `pa_recolor id=gohan pairs=163 hits=12057 via=map-hs`; `[win_stamp] id=gohan via=png+base classic=1 allstar=1 force=1` (win PA hits=193092)

## Not Done / Next
1. User eye-check gohan CSS chip + Classic/All-Star stamps in-game
2. Optional: other packs stamped before FMC costumes still need clear stamp / force flag

## Key Decisions & Context
- `select_src` / `charselect` stay natural (magenta map colors OK on disk)
- Win stamp force flag overwrites every missing-or-forced pack once then deletes

## How to Verify
Log after CSS hydrate: `pa_recolor id=gohan … via=map-hs` and `[win_stamp] id=gohan via=png+base`.
Assets: `Build/expansions/character/gohan/assets/{select,classic,allstar}.png`

## Open Questions
- None for this bake path
