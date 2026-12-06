# Handoff — play stays responsive — 2026-12-06

## Goal
Play starts SSF2 without freezing the Mod Manager window.

## Done
- `ShellDirectLaunchService.StartOffUi` queues `Process.Start` on the thread pool. Play and Configure both call it.
- `StartOffUi_DoesNotWaitOnTheCallingThread` passed.
- Earlier today: release publish keeps one `runtime/ffmpeg/ffmpeg.exe` (`7f3af26`).

## Not Done / Next
- No new GitHub release. v0.9.5 players still lack bundled ffmpeg until the next ship.
- Live check: Play, and the Mod Manager window still paints while SSF2 starts.
- Live check: Manage Mods on a large install (first cards paint, rest follow).

## Done
- `publish.ps1` publishes with `RequireBundledFfmpeg` and the zip test fails if that entry is missing.
- The csproj copies only `ffmpeg.exe` to `runtime/ffmpeg/ffmpeg.exe` and keeps it out of the single-file bundle.
- `fetch-native-tools.ps1` drops `ffprobe.exe` and `ffplay.exe`.
- `FfmpegPublishLayoutTests` covers a license-only zip, a good zip, and an extra `ffprobe.exe`.

## Not Done / Next
- No new GitHub release was cut. Players on v0.9.5 still have the old zip until the next ship.
- Live check: open Manage Mods on a large install and confirm the window paints before the rest of the cards arrive.

## How to Verify
```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj -c Release --filter FullyQualifiedName~FfmpegPublishLayoutTests
```
Unset `SSF2MM_PUBLISH_ZIP` for that run. `publish.ps1` sets it to `dist/SSF2ModManager-win-x64.zip`.
