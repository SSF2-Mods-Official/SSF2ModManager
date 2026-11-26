# Handoff — Soft extract progress ticks — 2026-11-26

## Goal
Soft extract / Check install must show live progress (not a frozen “Preparing CSS art…” line).

## Done
- Quiet Play boot work from prior turn (select/hue/trophy stamps)
- Soft extract progress: `BuildTrust.Check` streams `Checking expansion SWFs i/n`; launch + wait report elapsed / Flash bake ticks

## Not Done / Next
1. Confirm E2E / Check install shows SWF check + CSS portraits lines (quit SSF2 if a prior extract is still running)
2. Sync Release exe when shipping
3. Vanilla Battlefield / FD id conflicts

## Key Decisions & Context
- Frozen “Preparing…” was BuildTrust hashing with no `IProgress` between Preparing and Baking
- Wiki soft-extract Fixed: Soft extract stuck on Preparing…

## How to Verify
- Check install folder or `SoftExtractService.RunAsync` with Progress → console/UI shows `Checking expansion SWFs`, then `CSS portraits n/m` or `Waiting for SSF2… (Ns)`

## Open Questions
- None
