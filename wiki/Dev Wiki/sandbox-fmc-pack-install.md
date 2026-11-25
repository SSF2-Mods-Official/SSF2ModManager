---
title: Sandbox and FMC pack install
summary: Drop a Sandbox or FMC game zip into expansions/install; the manager maps DAT/workshop files once and installs without per-file clone storms.
order: 23
group: Mods
---

# Sandbox and FMC pack install

## Info

| Sandbox and FMC pack install |
| --- |
| Detect | `SandboxFmcPackService.TryDetect` |
| Mappings | `PackMappingsFinder.Find` |
| Install | `SandboxFmcPackService.InstallAsync` |
| Wire | [Expansions install folder](expansions-install.md), [One-click install](one-click-install.md) |
| Map | Pack vs Shell mappings (`guid` / id) → install only unique or changed rows |
| Loose | Top-level `data/*.swf` not named `DAT##` (Sandbox `V9B*` / `SBX*`) classified like 1-Click |
| Related | [Character alts](character-alts.md), [Builder import](builder-import.md) |

A **Sandbox** zip is a full client (`Sandbox.exe` / `SSF2 Sandbox.exe` + `data/DAT*.ssf`) or a `workshop/` tree. **FMC** is `data/character` + `data/stage` (Beta also has `data/modes`). These are not GameBanana Modded/Vanilla trees. One-click must not classify every DAT as its own character import.

## Contents

1. [How to use it](#how-to-use-it)
2. [How it works](#how-it-works)
3. [Files](#files)
4. [Check](#check)
5. [Fixed](#fixed)
6. [References](#references)

## How to use it

1. Drop `matz-sandbox.zip` (or an FMC / Sandbox folder) into `expansions/install/`.
2. Manage Mods → **Check install folder** (or open the zip via 1-Click).
3. Confirm one **Sandbox pack** / **FMC pack** row.
4. Install finishes in minutes: stock-id fighters become **default full alts**, new ids become expansions, stages/songs place once. AIR / `.exe` / `.dll` are skipped.

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `PackMappingsFinder.Find` | Folder/zip → character/stage/music map (JSON, mappings.ssf, or main SWF → DAT) | `[pack_map] via=` |
| `EnsureAirMainSwfAlias` | AIR Sandbox hides main SWF as `META-INF/AIR/version.xml` (CWS); copy to `SSF2.swf` for key lookup | `[pack_map] air main alias` |
| `FindMappingsDatName` | Manifest `misc.mappings.file_pub`, or constant-pool `mappings.ssf` + `DAT###.ssf` (matz → `DAT326.ssf`) | (feeds `via=manifest+DAT…`) |
| `SandboxFmcPackService.TryDetect` | Zip/folder → `Sandbox` / `FmcNineB` / `FmcBeta` / null | `[pack_install] detect kind=` |
| `SandboxFmcPackService.InstallAsync` | Compare pack vs Shell mappings; install unique/changed only; skip runtime junk | `[pack_install] start` / `done chars= stages= songs= ms=` |
| `InstallCharactersFromDats` | Pack map row → DAT; stock id with new guid → default full alt; FMC-only new id → expansion. Sandbox skips vanilla roster gaps (`sora`) and non-roster (`masterhand`, `dummies`) | `[pack_install] alt id=` / `skip vanilla-gap` / `skip non-roster` |
| `InstallFmcCharacters` | `workshop/character` → fighter SWF + **usable** sidecars via `InstallUsableCharacterSidecars` | `[pack_install] char id=` / `sidecars n=` |
| `InstallUsableCharacterSidecars` | `portrait.png`→`PA.png` + `assets/select_src.png`; `costumes.as` + `metal.as`→one `costumes.json` with `metal`; `announcer.mp3`. Skips `render.png` (Shell never loads it) | `[pack_install] sidecars` |
| `InstallWorkshopMusic` | `workshop/music/<Stage Name>/*.mp3` → Uploaded Songs + stage playlist (`playlists.json` / `songcache.json`) | `[pack_install] music stage= tracks=` |
| `InstallLooseDataSwfs` | Sandbox extras sitting beside DATs (`V9BKnuckles.swf`, `SBXWindyHill.swf`, …): classify SWF → char/stage/song; skip unmapped / non-roster | `[pack_install] loose kind= id=` |
| `CharacterAlts.apply` | `default:true` alt is active when Jump has not picked stock | `[alts] apply mode=full … via=default` |
| Classify short-circuit | `ClassifyArchive` / install-folder scan emits one pack item, not hundreds of DATs | `[oneclick] pack kind=Sandbox` |

Stock CSS chips stay; sandbox art/moves show because the default full alt UrlOverrides the stock SWF. Jump still returns to stock.

## Files

| What | Path |
| --- | --- |
| Mappings finder | `src/Services/PackMappingsFinder.cs` |
| Pack install | `src/Services/SandboxFmcPackService.cs` |
| Alts default | `CharacterAltsService.WriteAltInfo` (`default`), `CharacterAlts.as` |
| Drop folder | `expansions/install/` |

## Check

```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter "PackMappingsFinder|SandboxFmcPack"
```

FMC folder → `[pack_map] via=json:…`; Sandbox overhaul → `[pack_map] via=` with roster counts; `matz-sandbox.zip` → `[pack_map] air main alias` then `via=manifest+DAT326` (or scan) with `chars≥10`. Install → `[pack_install] done …`; CSS Mario Jump → `[alts] apply mode=full via=default`.

## Fixed

### Sandbox zip installed every DAT as an expansion
Symptom: Check install folder on a Sandbox client zip created dozens of stock-named packs (`Fox`, `fps`, `gotoAndStop`) and often crashed mid-import. Cause: `ClassifyArchive` listed every `data/DAT*.ssf`. Fix: detect Sandbox/FMC packs and run `SandboxFmcPackService.InstallAsync`. Log: `[pack_install] detect kind=Sandbox`.

### Matz Sandbox zip had no SSF2.swf for mappings
Symptom: `PackMappingsFinder.Find` returned null on `matz-sandbox.zip`. Cause: main SWF is `META-INF/AIR/version.xml` (CWS), not `Sandbox.exe` or a top-level `SSF2.swf`; mappings live in `DAT326.ssf` named next to `mappings.ssf` in the constant pool. Fix: `EnsureAirMainSwfAlias` + pool `FindMappingsDatName`. Log: `[pack_map] air main alias META-INF/AIR/version.xml -> SSF2.swf`.

### Matz V9B/SBX SWFs skipped as “nothing new”
Symptom: `data/V9B*.swf` and `data/SBX*.swf` never installed; pack reported `chars=0`. Cause: those files are not mapping `file` / `file_pub` targets, so the DAT delta ignored them. Fix: `InstallLooseDataSwfs` classifies every non-`DAT##` top-level `data` SWF. Log: `[pack_install] loose kind=Character id=knuckles`.

## References

1. [Expansions install folder](expansions-install.md)
2. [One-click install](one-click-install.md)
3. [Character alts](character-alts.md)
4. [Builder import](builder-import.md)
