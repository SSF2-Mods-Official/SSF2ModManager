# Handoff — Manage Mods soft crash — 2026-11-26

## Goal
Opening Manage Mods with many installed packs must stay responsive (no soft crash / multi-second freeze).

## Done
- Root cause: `ExpansionModsService.Load` ran `CharacterFolderNormalize.ApplyAll` + `StageFolderNormalize.ApplyAll` on the UI thread (SWF align/normalize per pack)
- Load is list-only; normalize stays on import/prepare
- `CreditsService.Update` deferred to background after Load
- Manage Mods thumbs use `BitmapImageCache.GetFile`
- `GameBananaInstalls.Load` caches JSON by path+mtime (was re-parsed per row)
- Wiki: manage-mods Fixed + mod-manager-performance; test `ManageModsLoadTests` green

## Not Done / Next
1. Sync Release exe (`scripts/release/sync-release-exe.ps1`) and confirm Manage Mods opens cleanly with current ~67 chars / ~40 stages
2. Continue TODO: vanilla stage ids, CSS gaps, Future Gohan hair, remaining stage previews, virtualization if 1000+ still janks on section open

## Key Decisions & Context
- Soft crash log was a flood of `[charfolder] normalize` / `[stagefolder] normalize` on open — not thumbnail count alone
- FMC misc art stamp work from prior turn is separate; Release already had that sync once

## How to Verify
- Open Manage Mods → log `[manage_mods] load chars=` with **no** normalize flood
- `dotnet test … --filter ManageModsLoad` → Passed
- Window opens without freezing

## Open Questions
- Virtualizing the Characters/Stages card list for 1000+ rows if BuildCard still janks when opening a section
