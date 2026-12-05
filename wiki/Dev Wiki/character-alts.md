---
title: Character alts
summary: Alts install as character expansions with info.json alts=parent; Jump cycles under the parent; full swaps the SWF, voice plays that SWF’s library audio.
order: 80
group: Characters
---

# Character alts

## Info

| Character alts |
| --- |
| Engine | `util/CharacterAlts.as`, `util/ResourceManager.as`, `controllers/Chip.as`, `menus/CharacterSelectMenu.as`, `RealExpansionsMod.as` |
| Manager | `CharacterAltsService`, Make Mods Character Alts, `AltSoundPackService`, Manage Mods Alts |
| Data | `expansions/character/<Name>/` + `info.json` (`alts`, `altKind`); legacy `expansions/alts/alts.json` still dual-read |
| Example | `"alts": "mario"`, `"altKind": "voice"` — Jump on Mario, stock art, SWF library sounds |
| Related | [One-click install](one-click-install.md), [Expansion character folder](expansion-character-folder.md), [Engine resources](resource-cache.md) |

An alt is a character pack under `expansions/character` that names a parent in `info.json`. It is **not** a CSS chip. Jump on the parent cycles stock, then each alt.

| Kind | When | Install | In game |
| --- | --- | --- | --- |
| Voice | SWF has sounds but no playable DoABC character | Copy SWF + `altKind: voice` | Stock art/moves; clips from that SWF’s library via `tryGetAltSound` |
| Full | SWF is a playable character (`DoABC` + character marks) | Copy SWF + `altKind: full` | Jump `UrlOverride`s the parent to that SWF |

Legacy installs under `expansions/alts/` with `alts.json` / `mode:sounds` still load until removed.

## Contents

1. [How to use it](#how-to-use-it)
2. [How it works](#how-it-works)
3. [Files](#files)
4. [Rebuild](#rebuild)
5. [Check](#check)
6. [Fixed](#fixed)
7. [References](#references)

## How to use it

**Download (GameBanana / one-click):** **Alt of …**. `IsFullCharacterAlt` → full pack; else voice pack. Both land in `expansions/character/<name>/` with `"alts": "<parentId>"`. Jump cycles stock, then each alt.

**Make Mods → Character Alts:** Install copies the chosen SWF into `expansions/character/` with `altKind: voice` (audio from that SWF). No `sounds/` export.

**Manage Mods → Alts:** edit name / scope / costume; **Remove** deletes the pack folder. Disk sound editor applies only to legacy `sounds/` alts.

**Match HUD / CSS nameplate:** unchanged — alt `name` on HUD when no nametag; Jump alts show `DisplayName i/n` on the player box.

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `CharacterAltsService.Install` | Full alt under `expansions/character/`; `info.json` `alts` + `altKind:full`; no `alts.json` row. | `[alts] install … altKind=full` |
| `CharacterAltsService.InstallVoicePackAsync` | Voice alt: copy SWF only; `altKind:voice`. No JPEXS / `sounds/`. | `[alts] install … altKind=voice` |
| `CharacterAltsService.IsAltPack` | `info.json` has non-empty `alts` string. | — |
| `RealExpansionsMod.autoRegisterPacks` | Skips folders with `alts` so they never get a CSS chip. | `[expansions] skip alts-only folder=` |
| `CharacterAlts.load` | Merges legacy `alts.json` + scan of `character/*/info.json` with `alts`. | `[alts] load characters=<n> alts=<n> via=json+character` |
| `CharacterAlts.apply` | Full: `UrlOverride` parent → pack SWF. Voice: clear override + load SWF library. Legacy `mode:sounds` still uses `sounds/`. | `[alts] apply mode=full\|voice\|sounds character=<id>` |
| `CharacterAlts.tryGetAltSound` | Active voice alt: sound class from alt SWF `ApplicationDomain`; else legacy disk. | `[alts] sound library name=` |
| `AltSoundPackService.IsFullCharacterAlt` | DoABC + `SwfPackage.IsCharacter` → full; else voice | — |
| `OneClickReceive` alt install | Full → `Install`. Voice → `InstallVoicePackAsync`. | `[oneclick] alt kind=full\|voice` |
| `Chip.checkControls` | JUMP1 cycles every alt; costume-tied sets costume. | `[alts] cycle …` |
| `CharacterAlts.label` / `hudName` | CSS nameplate `Name i/n`; match HUD name when no nametag. | — |

## Files

| What | Path |
| --- | --- |
| Pack | `expansions/character/<Name>/<swf>.swf`, `info.json` (`alts`, `altKind`, `scope`, `costume?`, `name`, `gamebanana?`) |
| Legacy | `expansions/alts/alts.json`, `expansions/alts/…/sounds/` |
| Engine | `CharacterAlts.as`, `ResourceManager.as`, `Chip.as`, `RealExpansionsMod.as` |
| Manager | `CharacterAltsService.cs`, `MakeModsWindow`, `AltEditWindow`, `OneClickReceive` |

## Rebuild

Compile engine2 (`SSF2_COMPILE_ENGINE=1`) and the expansions mod; copy into Base Build `data/engine/` and `data/ssf2mm/`. Never commit the decompiled engine.

## Check

```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter "CharacterAlts|AltSoundPack|ExpansionMods"
```

One-click / Make Mods alt: folder under `expansions/character/`; `info.json` has `alts`; no CSS chip for that pack; Jump on parent cycles. Full → art/moves swap (`[alts] apply mode=full`). Voice → stock art + SWF audio (`[alts] apply mode=voice`, `[alts] sound library`).

## Fixed

### Voice alt UrlOverride blanked the character
Symptom: jump showed the alt name then the match spawned with `[hitbox] getOrCreate id=null`. Cause: voice packs used shrunk SWF + `UrlOverride`. Fix: classify full vs voice; voice never UrlOverrides. Log: `[oneclick] alt kind=voice|full`.

### Voice alt first play still stock
Symptom: alt selected but first swing still stock. Cause: disk sound returned null while buffering. Fix: return the loading `Sound`. Log: `[alts] sound load path=`.

### Alts lived outside character expansions
Symptom: separate `expansions/alts/` tree and central `alts.json`; voice needed JPEXS export. Fix: install under `expansions/character` with `info.json` `alts`; voice uses SWF library audio; skip CSS register when `alts` is set. Log: `[alts] load … via=json+character`, `[expansions] skip alts-only folder=`.

## References

1. [One-click install](one-click-install.md)
2. [Expansion character folder](expansion-character-folder.md)
3. [GameBanana installs](gamebanana-installs.md)
4. [Engine resources](resource-cache.md)
