# Handoff — Sandbox render → PA trim — 2026-11-25

## Goal
Use workshop `render.png` as natural PA (trim Peach-style black gaps). Do not leave `render.png` in expansion `assets/`.

## Done
- `SandboxRenderPa.InstallFromWorkshop` writes trimmed `charselect.png` + `select_src.png` only (deletes stray `assets/render.png`)
- Removed leftover `render.png` from live Build expansion folders (Zero, Peach, …)
- Flash `beginEnsureFromRender` prefers existing `charselect` over raw render
- Wiki: [CSS select from head PA](wiki/Dev Wiki/css-select-from-head.md)

## Not Done / Next
1. Open CSS once so missing `select.png` / `classic.png` / `allstar.png` rebake (`hasStamp` false when PNG missing). Log: `select_from_head … src=render.png` or chip bake lines
2. Confirm Zero / Peach PA gap look; Peach was 207×255 → 127×175

## How to Verify
Zero `assets/` should have no `render.png`. After CSS: `assets/select.png` returns. Log `pa_recolor` / `select_from_head`.
