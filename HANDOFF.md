# Handoff — simple charselect keep — 2026-11-25

## Goal
If charselect.png exists, do not overwrite; use it for player box + classic/allstar. select.png never uses charselect — only base-recolored select_src.

## Done
- writeCharselectPng keep; select = paintChipExactMap(select_src) into plate
- classic/allstar prefer charselect (stamp when charselect caches)
- Near-RGB slack for SWF AA; verified Zero charselect 7127b kept; select purple down / gold up; win_stamp png+base

## How to Verify
Log `charselect keep` + `pa_recolor … hits=` high. Disk charselect mtime stable. select.png from select_src only.
