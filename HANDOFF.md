# Handoff — Zero / Metal / Dio select recolor — 2026-11-25

## Goal
Zero PA/select issues; Metal Sonic + Dio `select.png` not base-recolored.

## Done
- Cause: soft extract / hydrate baked select before `costumes.json` was in `getCostume` (`err=no-pal`)
- Fix: `ExpansionCostumeResources.ensureLoadedForPack` before `ensureFromResource`
- Cleared stamps + rebaked Zero / Metal Sonic / Dio Brando (+ win stamps)
- Log: `pa_recolor id=Zero … hits=653 via=map-hs`; `Metal_Sonic … hits=67168`; `Dio_Brando … hits=15341`

## Not Done / Next
1. User confirm Zero CSS chip + costume-strip PA recolor look right (charselect stays natural on purpose)
2. User confirm Metal Sonic + Dio select chips look base-recolored

## How to Verify
CSS: Zero / Metal Sonic / Dio chips. Log `pa_recolor id=… via=map-hs` (not `err=no-pal`).
