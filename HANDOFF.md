# Handoff — Keep folder charselect — 2026-11-25

## Goal
Do not overwrite existing `assets/charselect.png`; bake `select.png` from that PA with base costume recolor.

## Done
- `findRenderPng` prefers existing `charselect.png` (no `render.png` required)
- `writeCharselectPng` skips write when file exists — log `charselect keep`
- `finishEnsureFromPa` / SWF path call `ensureLoadedForPack` before `paintChipExactMap`
- Verified Zero: charselect stayed 177×196; `src=render.png`; `pa_recolor … hits=7783 via=map-hs`; `select.png` rebaked
- Peach charselect stayed 127×175 (`charselect keep`)
- Wiki Fixed on [CSS select from head PA](wiki/Dev Wiki/css-select-from-head.md)

## Not Done / Next
1. `(9b) Peach` still `pa_recolor err=no-pal` (no costumes for that pack id) — separate from keep-charselect
2. User eyeball Zero CSS chip vs player-box PA

## How to Verify
Full quit → CSS. Log: `render schedule … file=charselect.png` / `charselect keep` / `pa_recolor id=Zero … via=map-hs`. Disk `charselect.png` mtime/size unchanged across rebake.
