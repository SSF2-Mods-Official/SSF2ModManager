# Handoff — Alternate Voices Plus fast install — 2026-12-07

## Goal
Alternate Voices Plus installs one alt per voice file. A zip with Vanilla Voices and DLC Voices uses the known list and does not open the SWFs.

## Done
- `TryAlternateVoicesPlus` classifies that zip from entry names. Log: `[oneclick] avp fast alts=<n> via=known-list`.
- Display name is the parentheses text. Folder is `<character id> <display>` so shared names do not collide.
- 111 alts are in `SSF2 Shell Base\Build\expansions\character`. Example: `mario Kevin Z. Afghani`.
- Voice packs are not detected as Sandbox packs.

## Not Done / Next
- Engine was not rebuilt (`build.ps1` was not run). The patch is source-only until the next engine compile.
- Manage Mods still has the old alt editor. `MarkAsAlt` is the hook to set a parent; no new picker was added.

## How to Verify
`dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter "CharacterAlts|AltSoundPack"`

## Open Questions
- None for this pass.
