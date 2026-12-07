# Handoff — launcher Play — 2026-12-06

## Goal
The launcher is the manager. Play starts Super Smash Flash 2 Beta.exe and leaves launch state alone.

## Done
- `BtnPlay_Click` calls `ShellDirectLaunchService.StartGame`. That starts `Super Smash Flash 2 Beta.exe` on a pool thread (`[launch] exe=Super Smash Flash 2 Beta.exe`).
- Configure save calls `StoreRemember`. Remember lives in `expansions/state/remember.json`. Checked also writes `boot.json` and `launch.json`. The Play label reads `TryReadRemember`.
- `NeedsFullManager`, `ShowManager`, and `EnsureManagerWindow` are gone. `--open-page`, news, and install args call `LauncherWindow.ApplyCli`.
- Fixture: `StartGame_StartsBetaExeAndLeavesState` and `StoreRemember_WritesStateThePlayLabelReads`.

## Not Done / Next
- Live check: Play starts the beta exe and the launcher window still paints.
- `MainWindow` still compiles. Nothing opens it.

## How to Verify
`dotnet test src\tests\SSF2ModManager.Tests\SSF2ModManager.Tests.csproj --filter FullyQualifiedName~ShellDirectLaunchServiceTests`

## Open Questions
- None.
