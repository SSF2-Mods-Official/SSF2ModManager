---
title: Pack file allowlist
summary: Only SSF2 content from a .ssfe or pack zip is written under expansions; executables and scripts stay out.
order: 35
group: Build
---

# Pack file allowlist

## Info

| Pack file allowlist |
| --- |
| Gate | `ModPackageService.KeepInPack` |
| Copy | `ModPackageService.CopyPack` |
| Package | `PackageZip` / `PackageSsfe` use the same gate |
| Log | `[pack] skip name=<file> ext=<ext>` |
| Related | [One-click install](one-click-install.md), [SWF security audit](swf-security-audit.md) |

A Mod Manager 2.0 pack (`.ssfe` or zip with `ssf2mm-pack.json`) can hold any file the author put in the archive. Only an allowlisted extension is copied into the shell expansions folder, and the same filter applies when packaging a pack for upload.

## Contents

1. [How it works](#how-it-works)
2. [Files](#files)
3. [Check](#check)
4. [References](#references)

## How it works

`DeployExtracted` calls `CopyPack` for each mod folder. `CopyPack` skips `SkipInZip` paths (`src`, `decompiled`, `build.bat`) and then requires `KeepInPack`. A file whose extension is not on the allowlist is not written under `expansions`. The one-click temp extract is deleted after install, so skipped junk is not left on the PC.

| Function | What it does | Log line |
| --- | --- | --- |
| `KeepInPack` | True when the relative path's extension is allowlisted | — |
| `CopyPack` | Copies only keepable files into the destination folder | `[pack] skip name=<file> ext=<ext>` |
| `PackageZip` / `PackageSsfe` | Builds the archive with the same keep rule | — |

Allowlisted extensions: `.swf`, `.ssf`, `.json`, `.png`, `.jpg`, `.jpeg`, `.gif`, `.webp`, `.bmp`, `.svg`, `.mp3`, `.ogg`, `.wav`, `.flac`, `.flv`, `.md`, `.txt`, `.xml`. Everything else (`.exe`, `.dll`, `.bat`, `.cmd`, `.ps1`, `.vbs`, `.js`, `.msi`, `.scr`, `.zip`, `.as`, `.fla`, and so on) is skipped.

## Files

| File | Role |
| --- | --- |
| `src/Services/ModPackageService.cs` | `KeepInPack`, `CopyPack`, package zip |

## Check

```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter PackAllowlist
```

A pack folder with `mod.swf` and `payload.exe` deploys only `mod.swf` under expansions.

## References

1. [One-click install](one-click-install.md) — pack classify and `DeployExtracted`.
2. [SWF security audit](swf-security-audit.md) — refused Flash APIs inside SWFs that do land.
3. [Where things are](where-things-are.md) — expansions layout.
