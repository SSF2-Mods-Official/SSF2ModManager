# Handoff — Roster-scale load design — 2026-11-28

## Goal
Design a roster-scale asset load system (~1000 chars) that keeps Windows Responding through CSS and Add to Roster. Design + fixtures only until George approves — no Play/CSS production wire-up.

## Done
- Call graph for CSS enter + Add to Roster on live Shell `cursor/duplicate-mode-resources-9db2` @ `b65c040` (why stamp-only still empty CSS / freezes).
- Design doc + proof in Project store: `docs/roster-scale-load-design.md`, `docs/roster-scale-load-proof.md`; call graph `internal/roster-scale-call-graph.md`.
- Fixture harness in MM (not wired to Play): `src/Services/RosterScale/*` + `RosterScaleLoadTests` — N=1000 index/chip/pump green under budgets.
- Stamp-only Disclaimer→Title Responding proof unchanged (prior handoff / internal play-stamp-only doc).

## Not Done / Next
- George reviews design + open decisions (index path, misc SWF vs PNG, blank chip policy, Responding gate).
- Phase 1 only after approval: MM write index on install; Shell load behind flag on shared play branch — do not open a fresh overwrite branch.

## Key Decisions & Context
- Preference: No Not Responding = fail; one shared Shell play branch `cursor/duplicate-mode-resources-9db2`.
- Stamp-only moved folder register to first CSS `MENU_SHOW` — that is the empty CSS + freeze root for scale.
- Fixtures prove budgets; live AIR Responding is a later manual gate.

## How to Verify
```
dotnet test "src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj" --filter "FullyQualifiedName~RosterScaleLoadTests" -c Release
```

## Open Questions
- See design doc § Open decisions for George.
