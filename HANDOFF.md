# Handoff — Character alts are full SWFs — 2026-12-07

## Goal
Jump cycles a whole character SWF under an existing fighter. Alternate Voices Plus installs one alt per voice file.

## Done
- `CharacterAltIdentity.Decide` — same linkage and unchanged display name; kind is always `full`; costumes and PA stay on the parent.
- `CharacterAltsService.MarkAsAlt` — Manage Mods hook, no new screen.
- `AlternateVoicesPlus.ParentId` + `PlanAlts` — one alt per file; Shadow and Tails both DAT64 stay separate; announcer and SFX are not fighter alts.
- Engine `CharacterAlts.load` scans `expansions/character/*/info.json` and UrlOverrides the SWF. Log: `[alts] apply mode=full`, `[alts] costumes owner=`.
- Make Mods home no longer shows Character Alts, Edit assets, Create a stage background, or Stage asset swap.
- Tests: `CharacterAlts|AltSoundPack` — 15 passed.

## Not Done / Next
- Engine was not rebuilt (`build.ps1` was not run). The patch is source-only until the next engine compile.
- Manage Mods still has the old alt editor. `MarkAsAlt` is the hook to set a parent; no new picker was added.

## How to Verify
`dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter "CharacterAlts|AltSoundPack"`

## Open Questions
- None for this pass.
