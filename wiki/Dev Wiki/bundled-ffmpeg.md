---
title: Bundled ffmpeg
summary: The release zip carries one ffmpeg.exe. FindFfmpeg reads runtime/ffmpeg/ffmpeg.exe.
order: 21
group: Build
---

# Bundled ffmpeg

## Info

| Bundled ffmpeg |
| --- |
| Exe | `runtime/ffmpeg/ffmpeg.exe` next to `SSF2ModManager.exe` |
| Lookup | `AppPaths.FfmpegExe` via `MusicEditService.FindFfmpeg` |
| Publish | `scripts/release/publish.ps1` copies that one file into the zip |
| Source | `src/ffmpeg/ffmpeg.exe` from `scripts/deps/fetch-native-tools.ps1` |
| Related | [Portable Python and JRE](portable-toolchains.md) |

Song upload resamples MP3 to 44.1 kHz with the bundled `ffmpeg.exe`. `ffprobe.exe` and `ffplay.exe` are not used.

## Contents

1. [How it works](#how-it-works)
2. [Check](#check)
3. [Fixed](#fixed)
4. [References](#references)

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `AppPaths.FfmpegExe` | Returns `runtime/ffmpeg/ffmpeg.exe`, then `runtime/ffmpeg/bin/ffmpeg.exe`, then the same two paths next to the exe. | none |
| `MusicEditService.PrepareMp3ForFlashAsync` | Runs that exe at 44.1 kHz stereo MP3. Throws when the exe is missing. | none |
| `FfmpegPublishLayout.RequireZip` | Fails when the publish zip has no `runtime/ffmpeg/ffmpeg.exe`, or when it also has `ffprobe.exe` or `ffplay.exe`. | none |

`fetch-native-tools.ps1` keeps `ffmpeg.exe` from the gyan essentials build and deletes `ffprobe.exe` and `ffplay.exe`. The publish zip gets that one exe at `runtime/ffmpeg/ffmpeg.exe`, marked `ExcludeFromSingleFile` so the single-file bundle does not swallow it.

## Check

`FfmpegPublishLayoutTests` builds a zip and calls `FfmpegPublishLayout.RequireZip`. `publish.ps1` calls the same check on `dist/SSF2ModManager-win-x64.zip`.

## Fixed

### Upload said the bundled ffmpeg was missing

v0.9.5 `SSF2ModManager-win-x64.zip` contained `ffmpeg/LICENSE` and `ffmpeg/README.txt` only. `PrepareMp3ForFlashAsync` throws `ffmpeg was not found. The bundled copy under 'runtime\ffmpeg\' is missing.` `BtnUploadSong_Click` shows that text in the Upload dialog. The gyan folder has three ~100 MB programs. The manager only starts `ffmpeg.exe`.

## References

1. [Portable Python and JRE](portable-toolchains.md) — the other bundled runtimes. Python and Java are separate from ffmpeg.
