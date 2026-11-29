# Handoff — Roster-scale AIR fixture + wire — 2026-11-28

## Goal
Roster-scale load (~1000) with Responding through CSS/Add. George: AIR fixture first; no live SSF2 Play/CSS verify until he says go.

## Done
- AIR fixture **PASS**: `SSF2 Shell Base/shell/src/mods/expansions/fixture/roster-scale/` — N=1000 index resolve + chip attach under 8ms ENTER_FRAME pump; fighters=0; hash=1000; max_slice=2ms; first=0; full≈1333ms; ADL Responding streak OK.
- C# `RosterScaleLoadTests` still 6/6.
- Wire-up on shared branches (not live-verified): MM `RosterIndexService` → `expansions/state/roster-index.json`; Shell `ExpansionRosterIndex` + budgeted warm; menu_editor defer-icons + Add-from-index; kill-switch `roster-scale.off`.
- Proof: Project store `docs/roster-scale-wire-proof.md`.

## Not Done / Next
- George go-ahead → live Build verify (real roster + optional scale packs). Do **not** launch Play/CSS until then.
- Optional: fold ExpansionFolderUi tryFolderAssetMC deeper into the AIR fixture with real PNG decode.

## Key Decisions & Context
- Pass signal = AIR fixture, not C# alone, not live probe.
- ADL needs `-runtime` pointing at Shell Base `Build` (AIR 29 captive); descriptor xmlns 29.0; swf-version 40.
- Kill-switch: `expansions/state/roster-scale.off`

## How to Verify
```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/shell/src/mods/expansions/fixture/roster-scale/run-fixture.ps1"
dotnet test src/tests/SSF2ModManager.Tests --filter "FullyQualifiedName~RosterScaleLoadTests" -c Release
```

## Open Questions
- When to run live Build verify.
