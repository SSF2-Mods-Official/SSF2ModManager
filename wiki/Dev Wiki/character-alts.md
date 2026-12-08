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

An alt is a whole character SWF under a character the game already has. It is not a CSS chip and not a voice-only pack. Jump on the parent cycles stock, then each alt, and `UrlOverride` loads that SWF.

It is an alt when the linkage id matches an existing character and the display name is unchanged. `CharacterAltIdentity.Decide` is that check. Costumes and PA stay on the original id (`shareCostumes`, `sharePa`). `CharacterAltsService.MarkAsAlt` is the Manage Mods hook to set the parent later.

Alternate Voices Plus (GameBanana 641874) is many copies of the same `DATnnn.ssf`. `OneClickReceive.TryAlternateVoicesPlus` installs each file as its own alt. A zip that contains `voicesplus.json` uses that list (`via=voicesplus`): each row is `character`, `path`, and `name`. A zip without that file and with both `Vanilla Voices` and `DLC Voices` uses `AlternateVoicesPlus.ParentId` (`via=known-list`). The display name is the parentheses text (`VoiceLabel`). Shadow and Tails both use DAT64 and stay separate. Announcer and SFX banks are not fighter alts.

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

**Manage Mods → Characters:** each row has **Open folder** and an **Alt** checkbox. Checked shows a dropdown of display names: the vanilla cast from mappings and the installed characters. `MarkAsAlt` still stores that character's id. The row is listed under the parent. Unchecked calls `ClearAlt` and the row is a normal character again.

**Manage Mods → Alts:** edit name / scope / costume; **Remove** deletes the pack folder. Disk sound editor applies only to legacy `sounds/` alts.

**Match HUD / CSS nameplate:** While an alt is picked, the CSS name is that alt's name. Stock shows the vanilla name. A draggable mic sits beside the name when the character has alts, and hides when it does not. The match HUD stays the vanilla name.

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `CharacterAltsService.Install` | Full alt under `expansions/character/`; `info.json` `alts` + `altKind:full`; no `alts.json` row. | `[alts] install … altKind=full` |
| `CharacterAltsService.InstallVoicePackAsync` | Voice alt: copy SWF only; `altKind:voice`. No JPEXS / `sounds/`. | `[alts] install … altKind=voice` |
| `CharacterAltsService.IsAltPack` | `info.json` has non-empty `alts` string. | — |
| `CharacterAltsService.ClearAlt` | Removes `alts` so the folder is a normal character and restores `id` from the folder name. | `[alts] clear folder=` |
| `ManageCharacterList.ParentChoices` | Alt dropdown. `Name` is the display name (vanilla mappings and installed packs). `Id` is stored by `MarkAsAlt`. | — |
| `ManageCharacterList.OrderUnderParents` | Characters list: each alt row sits immediately under the parent it names. | — |
| `ManageCharacterList.OpenFolder` | Opens that character folder in Explorer. | `[manage_mods] open folder=` |
| `RealExpansionsMod.autoRegisterPacks` | Skips folders with `alts` so they never get a CSS chip. | `[expansions] skip alts-only folder=` |
| `CharacterAlts.load` | Reads legacy `alts.json`, then scans `character/*/info.json` with `alts`. | `[alts] load characters=<n> alts=<n> via=json+character` |
| `CharacterAlts.apply` | UrlOverride the parent to the alt SWF. Costumes and PA stay on the parent. | `[alts] apply mode=full character=<id>` / `[alts] costumes owner=<id> pa=<id>` |
| `CharacterAlts.tryGetAltSound` | Active voice alt: sound class from alt SWF `ApplicationDomain`; else legacy disk. | `[alts] sound library name=` |
| `AltSoundPackService.IsFullCharacterAlt` | DoABC + `SwfPackage.IsCharacter` → full; else voice | — |
| `OneClickReceive.TryAlternateVoicesPlus` | `voicesplus.json` when the zip has it; otherwise the known list. | `[oneclick] avp fast alts=<n> via=voicesplus` |
| `Chip.checkControls` | JUMP1 cycles every alt; costume-tied sets costume. | `[alts] cycle …` |
| `CharacterAlts.placeVoiceMark` | Draws the mic at 128.9, 51.55 when the character has alts. A mouse click on that point, or the hand box overlapping the mic, runs `cycle` and `refreshAltName`. | `[alts] voice mark character=` / `[alts] mic click p=` |
| `CharacterAlts.hudName` | Always null. The match HUD uses the vanilla display name. | — |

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
