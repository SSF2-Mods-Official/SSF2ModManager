# Handoff — Manage Mods, Download Mods, Play, FLA — 2026-12-07

## Goal
Five manager fixes on local main: character row actions, Download Mods cache, search filtering, a direct Play start, and a Choose file button on Convert to FLA.

## Done
- Characters: Open folder, Alt checkbox + parent dropdown, row ordered under that parent. `ClearAlt` restores a normal character. Fixture `ManageCharacterRowTests`.
- Download Mods: fresh `BrowseModsCache` snapshot skips GameBanana until Refresh. Search debounces and calls `ApplyFilter` only. Fixtures `BrowseModsCacheFreshTests`, `BrowseSearchInputTests`.
- Play: `StartGame` calls `Process.Start` on the exe in the shell folder (`FindGameExecutableAtRoot`). Fixture `PlayDirectTests`.
- Convert to FLA: Choose file fills the combo via `DecompileFileChoice`. Fixture `DecompileFileChoiceTests`.

## Not Done / Next
- In-game check that an Alt row cycles under the parent (`[alts] mark character=`).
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
