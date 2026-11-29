# Handoff — Roster-scale AIR PNG fixture — 2026-11-28

## Goal
Roster-scale load (~1000) with Responding through CSS/Add. George: AIR fixture first; no live SSF2 Play/CSS verify until he says go.

## Done
- Visible AIR fixture loads **1000 distinct PNGs** (baked from 74 real `Build/expansions/character/*/assets/select.png`) via File+`loadBytes`, parks all on **one** dense page (40×25). Esc closes.
- Pass (Bangmaster-PC): first≈182ms, full≈2830ms, max_slice=8, decoded=1000, io≈4.1MB, fighters=0, budget_exceeded=0 → **OK**.
- `prepare-stamps.ps1` builds `stamps/scaleXXXX.png` (gitignored); `run-visible.ps1` / `run-fixture.ps1` call it.
- Wire-up still on shared branches (not live-verified).

## Not Done / Next
- George go-ahead → live Build verify. Do **not** launch Play/CSS until then.

## Key Decisions & Context
- Pass signal = AIR fixture with real PNG decode, not solid BitmapData.
- Stamps cycle real select.png + unique corner so each of 1000 files differs; display scaled to 20px cells.
- ADL needs `-runtime` → Shell Base `Build` (AIR 29); descriptor xmlns 29.0; swf-version 40.
- Kill-switch: `expansions/state/roster-scale.off`

## How to Verify
```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/shell/src/mods/expansions/fixture/roster-scale/run-visible.ps1"
```
Esc closes the window. Result: `%APPDATA%\RosterScaleCssFixture\Local Store\roster-scale-css-fixture.txt`

## Open Questions
- When to run live Build verify.
