# Handoff — bundled ffmpeg — 2026-12-06

## Goal
The release zip must contain one `runtime/ffmpeg/ffmpeg.exe`.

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
