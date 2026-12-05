# Handoff — manage mods load — 2026-12-04

## Goal
Keep private home paths out of tests, and open Manage Mods quickly with a large install.

## Done
- Nine test files read `SSF2_SHELL_BUILD`, `SSF2_FMC_BETA_ROOT`, or `SSF2_SANDBOX_ROOT` and return when unset.
- `ExpansionModsService.Load` indexes GameBanana once and does not crop `select.png`.
- Manage Mods draws the first 24 cards, then the rest on the background dispatcher.
- `Load_OneThousandCharacters_FinishesUnderTwoSeconds` passed (Release, 2 tests, 0 failed).

## Not Done / Next
- Live check: open Manage Mods on a large install and confirm the window paints before the rest of the cards arrive.

## How to Verify
```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj -c Release --filter FullyQualifiedName~ManageModsLoadTests
```
