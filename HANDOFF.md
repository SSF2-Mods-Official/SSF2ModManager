# Handoff — Manage Mods, Download Mods, Play, FLA — 2026-12-07

## Goal
Five manager fixes on local main: character row actions, Download Mods cache, search filtering, a direct Play start, and a Choose file button on Convert to FLA.

## Done
- Characters: Open folder, Alt checkbox. Dropdown shows display names, including vanilla. `MarkAsAlt` stores the id. Fixture `AltParentChoiceTests`.
- Download Mods paints the cache, then checks in the background. Fixture `DownloadModsOpenTests`.
- Soft extract fixture `SoftExtractEndTests.Download_Install_Runs_Ssf2_Until_Done` installs FixtureGaw into Shell Base Build and starts real `SSF2.exe`. It passed: hydrate queued the character, `[soft_extract] exit`, then `play allowed`, about 37s. Title is skipped while `extract.json` exists. `Ssf2StreamMod.startSoftExtractHydrate` calls `loadRealExpansionUiTemplates` because the played engine never does.
- Play: `StartGame` calls `Process.Start` on the exe in the shell folder (`FindGameExecutableAtRoot`). Fixture `PlayDirectTests`.
- Convert to FLA: Choose file fills the combo via `DecompileFileChoice`. Fixture `DecompileFileChoiceTests`.

- `CharacterInstallName` refuses a hash filename. Fixture `CharacterInstallName_HashFile_DoesNotStayTheStoredName` passed. The Riku folder already on disk was not reinstalled.
- `RosterIndexService.EntryFromFolder` now skips alt packs (`info.json` `"alts"`) and disabled packs (`"enabled": false`), and `RosterManifestIndex.CurrentVersion` bumped to `2` so `EnsureIndex` auto-rebuilds stale `v1` `roster-index.json` files. `Build\expansions\state\roster-index.json` rebuilt (`Version=2`, `Count=75`). Fixture `RosterScaleLoadTests` passed (7/7).

## Not Done / Next
- User in-game confirmation in `SSF2.exe` (`Group -> Smash`) that the full CSS renders with all stamped icons and no retry loop.
- Play was not launched here. Log line is `[launch] exe= via=direct`.
- Download Mods still waits on the network when the catalog cache is missing. That is the one open that cannot be instant.

## Key Decisions & Context
- A fresh catalog is the 6 hour snapshot. Refresh is the network path.
- Screen launches still use `FindGameExecutable` (may scan). The Play click does not.
- Alt packs stay in the Alts section and also sit under the parent in Characters.

## How to Verify
```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter "FullyQualifiedName~ManageCharacterRowTests|FullyQualifiedName~BrowseModsCacheFreshTests|FullyQualifiedName~BrowseSearchInputTests|FullyQualifiedName~PlayDirectTests|FullyQualifiedName~DecompileFileChoiceTests"
```
Passed: 5.

## Open Questions
- None.
