---
title: Pressor
summary: Compress and uncompress `.ssf`, and create a moddable build from a game folder.
order: 90
group: Tools
---

# Pressor

## Info

| Pressor |
| --- |
| Service | `PressorService` |
| UI | Make Mods → Pressor |
| Formats | zlib + optional `l`/`n` garbage header, or zlib-only SWF |
| Related | [Where things are](where-things-are.md) |

Pressor turns `data/*.ssf` into plain `.swf` and the other way around. Create moddable build copies a game folder into Documents, sorts each DAT into `sound`, `stage`, `character`, `menu`, `modes`, or `misc` (same folders `Resource.Location` uses), then patches `SSF2.swf` and `mappings.swf` so `SSF2.exe` can launch.

## Contents

1. [How to use it](#how-to-use-it)
2. [How it works](#how-it-works)
3. [Files](#files)
4. [Check](#check)
5. [Fixed](#fixed)
6. [References](#references)

## How to use it

Open Make Mods → Pressor. Uncompress turns `.ssf` into `.swf`. Compress turns `.swf` into `.ssf`. Create moddable build asks for a game folder that has `data` and `DAT*.ssf`, then writes `Documents\SSF2 Beta (Moddable) Build {stamp}`. FFDec must be available so the engine and mappings can be patched; without that patch the sorted folder will not boot.

## How it works

Official and many community installs wrap the SWF in zlib with an `l`/`n` garbage header. Some folders (Project Sandbag style, and some custom builds) are zlib with a raw `FWS`/`CWS`/`ZWS` SWF and no garbage header. Decompress always tries both. Create moddable build uses that auto path so either kind of install sorts. After the files are placed, `GamePrepareService.MakeRunnableAsync` patches Resource for raw SWF loads, turns off `encrypt_files`, rewrites the embedded manifest and `mappings.swf` `file` fields to `.swf`, and writes `.ssf2mm-pressor-state.json`.

| Function | What it does | Log line |
| --- | --- | --- |
| `PressorService.Decompress(bytes, out mode)` | Inflates zlib, strips a garbage header when present, else keeps a raw SWF | Mode is `WithGarbageHeader` or `ZlibOnly` |
| `PressorService.Decompress(bytes, WithGarbageHeader)` | Same as auto after inflate: header when valid, else raw SWF | Throws only when neither works |
| `PressorService.CreateModdableBuildAsync` | Copies the folder, uncompresses each `data` `.ssf`, places by mappings or `ReadAssetSort`, then makes the install runnable | `mappings {count}` then `Patching engine…` then `Moddable build {path}` |
| `GamePrepareService.MakeRunnableAsync` | Engine + manifest + mappings patch on an already-sorted friendly `.swf` layout | `mappings.swf metadata updated to .swf file names.` |

## Files

| What | Path |
| --- | --- |
| Service | `src/Services/PressorService.cs` |
| Tests | `src/tests/SSF2ModManager.Tests/Services/PressorAndReFlashTests.cs` |
| Make Mods UI | `src/Views/MakeModsWindow.xaml` |

## Check

`dotnet test --filter PressorServiceTests` from `src/tests/SSF2ModManager.Tests`. Create moddable build on a zlib-only folder reports success counts and writes `.swf` under `data/character` (and the other buckets).

## Fixed

### Create moddable build fails on zlib-only DAT

Symptom: every `DAT*.ssf` fails with `Could not read the garbage header` while the inflated bytes already start with `FWS`.

Function: `CreateModdableBuildAsync` called `Decompress(raw, WithGarbageHeader)`, which threw when the garbage header parse failed even though the inflate was a SWF.

Log line: `Failed DAT0.ssf: Could not read the garbage header.`

Fix: after inflate, if the buffer is already a SWF, return it as `ZlibOnly`. Create moddable build and uncompress use that path.

### Sorted moddable build will not launch

Symptom: `data` has friendly `.swf` folders, but `SSF2.exe` still expects DAT / compressed loads.

Function: `CreateModdableBuildAsync` only sorted files. `GamePrepareService.MakeRunnableAsync` was missing.

Log line: `Patching engine and mappings for runnable .swf layout…`

Fix: after sort, patch `SSF2.swf` (Resource raw SWF, `encrypt_files=false`, manifest `.swf`) and rewrite `mappings.swf` `file` fields.

### Black screen — Invalid JSON parse in ResourceManager

Symptom: boot dies with `SyntaxError: Error #1132: Invalid JSON parse input` in `ResourceManager$cinit`.

Function: `RewriteManifestBinary` Base64-wrapped a fork manifest that `JSON.parse(new String(...))` expects as plain UTF-8 JSON.

Log line: `Manifest is plain JSON (fork JSON.parse); writing UTF-8 .swf file fields.`

Fix: when ResourceManager uses plain `JSON.parse`, write rewritten JSON bytes as UTF-8 (not Base64).

### Character select — Invalid JSON parse in Mappings

Symptom: CSS dies with `#1132` in `Mappings()` / `CharacterSelectBox`.

Function: `RewriteMappingsSwfFileFieldsAsync` wrote stock Utils.e ciphertext. This fork tries `JSON.parse(new String(mappingsJSON))` first.

Log line: `mappingsJSON is plain JSON; writing UTF-8 .swf file fields.`

Fix: when `Mappings.as` uses that plain parse, write UTF-8 JSON into `mappingsJSON`.

## References

1. [Where things are](where-things-are.md) — data folders and `CreateModdableBuildAsync` row.
2. [Builder import](builder-import.md) — 0.9b folders that still use `DAT*.ssf`.
