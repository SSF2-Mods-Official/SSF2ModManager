---
title: Character alts
summary: Voice alts can keep the stock character SWF and play clips from a sounds folder; jump cycles every alt, and the alt name can show on the match HUD.
order: 80
group: Characters
---

# Character alts

## Info

| Character alts |
| --- |
| Engine | `util/CharacterAlts.as`, `util/ResourceManager.as`, `controllers/Chip.as`, `menus/CharacterSelectMenu.as`, `engine/StageData.as`, `engine/Character.as` |
| Manager | `CharacterAltsService`, `AltSoundEditService`, Make Mods Character Alts, `AltSoundPackService` |
| Data | `expansions/alts/alts.json`; sound-only folders under `expansions/alts/local/<character>/<name>/sounds/` |
| Example | Voice: `mode:sounds`. Full: `files` + playable character SWF `UrlOverride` |
| Related | [One-click install](one-click-install.md), [GameBanana installs](gamebanana-installs.md), [Engine resources](resource-cache.md) |

An alt replaces stock for one character you already have. Two kinds:

| Kind | When | Install | In game |
| --- | --- | --- | --- |
| Voice | SWF has sounds but no playable DoABC character | `mode:sounds` + `sounds/` (+ full `replacements.json` for packs) | Stock art/moves; alt clips via `tryGetAltSound` |
| Full | SWF is a playable beta character (`DoABC` + character marks) | `files` map, full SWF copy, `UrlOverride` | Jump loads that SWF as the character |

Never `UrlOverride` a shrunk sound-only SWF — that blanks the character (`hitbox id=null`).

## Contents

1. [How to use it](#how-to-use-it)
2. [How it works](#how-it-works)
3. [Files](#files)
4. [Rebuild](#rebuild)
5. [Check](#check)
6. [Fixed](#fixed)
7. [References](#references)

## How to use it

**Download (GameBanana / one-click):** **Alt of …**. `IsFullCharacterAlt` (DoABC + character) → copy full SWF + `files` / `UrlOverride`. Otherwise → export sounds, `mode:sounds`, mark all replaced. Jump cycles stock, then each alt.

**Make Mods → Character Alts:** Install exports sounds into `expansions/alts/local/<character>/<name>/sounds/` and writes `sounds/linkages.json`. There is **no** copied `character.swf` in that folder. `alts.json` uses `mode: "sounds"`. The game keeps the stock character and plays files from `sounds/` when the alt is active. Jump cycles the alt; costume-tied also selects that costume.

**Manage Mods → Alts → Edit:** name / scope / Pick in game…, plus sound editor (dropdown `*`, replaced count, preview, replace, restore, side-by-side, play both). Replace matches the new clip’s volume to the original, updates `sounds/` only (no SWF inject). **Remove** deletes the alt.

**Match HUD:** with no nametag, the damage counter shows the alt `name`.

**CSS nameplate:** when the picked character has at least one jump alt, the player box shows `DisplayName i/n` immediately (stock is `1`, total includes stock). Example: two alts → `Mario 1/3` on stock, `Mario 2/3` after JUMP1.

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `CharacterAltsService.InstallSounds` | Local voice alt: folder + `mode:sounds`, no `files` map / no character SWF copy. | `[alts] install … mode=sounds` |
| `CharacterAlts.apply` | `mode:sounds`: clear `UrlOverride`, register disk sounds. Legacy `files` map still sets `UrlOverride` (avoid for voice packs). | `[alts] apply mode=sounds character=<id>`, `[alts] apply resource=…` |
| `CharacterAlts.tryGetAltSound` | Active sound-only alt: disk `Sound` for linkages in `replacements.json` (one-click marks all; Make Mods marks edits). Lazy-load after apply. | `[alts] sounds replaced=<n>`, `[alts] sound load path=` |
| `CharacterAlts.registerSoundFolder` | Only entries in `replacements.json` are registered; eager `ensureDiskSound` on apply caps at **16** clips (remaining load on first play). | `[alts] sounds preload cap=16` |
| `AltSoundPackService.IsFullCharacterAlt` | DoABC (72/82) and `SwfPackage.IsCharacter` → full; else voice | — |
| `OneClickReceive` alt install | Full → `Install` unshrunk owner SWF. Voice → `InstallVoicePackAsync`. Never shrink + `UrlOverride` | `[oneclick] alt kind=full\|voice` |
| `CharacterAlts.ensureDiskSound` | Return the loading `Sound`; do not fall back to stock while buffering | `[alts] sound load path=` |
| Costume change vs jump | Changing costume off a costume-tied jump pick clears that jump pick so the alt does not follow other costumes. | `[alts] clear jump pick costume mismatch p=<n>` |
| `ResourceManager.getLibrarySound` | Announcer hook, then `tryGetAltSound`, then stock library class. | — |
| `AltSoundEditService.ReplaceAsync` | Backup, volume-match to original, write `sounds/` + `replacements.json`. No SWF inject. | `[alts] sound replace …` |
| `Chip.checkControls` | JUMP1 cycles every alt; costume-tied sets costume. (JUMP2 is [Classic clear preview](classic-clear-preview.md).) | `[alts] cycle …` |
| `CharacterAlts.label` | CSS nameplate: if the character has jump alts, always `Name i/n` with stock as `1` and `n = alts + 1` (e.g. `Mario 1/3`). | — |
| `CharacterAlts.hudName` | Match HUD name when no nametag. | — |

## Files

| What | Path |
| --- | --- |
| Engine | `CharacterAlts.as`, `ResourceManager.as`, `Chip.as`, `CharacterSelectMenu.as`, `StageData.as`, `Character.as` |
| Manager | `CharacterAltsService.cs`, `AltSoundEditService.cs`, `MakeModsWindow`, `AltEditWindow` |
| Sound-only data | `…/<alt>/sounds/*.wav\|mp3`, `sounds/linkages.json`, `sounds/replacements.json`, `sounds/_originals/` |

## Rebuild

Compile engine2 (`SSF2_COMPILE_ENGINE=1`), copy into Base Build `data/engine/`. Never commit the decompiled engine.

## Check

```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter "CharacterAlts|AltSoundPack|AltSoundEdit|ExpansionMods"
```

Make Mods alt: no character `.swf` in the folder; jump plays custom VO from stock character. Replace: volume matches original; no inject. One-click voice pack: same `mode:sounds` with all clips marked replaced.

## Fixed

### Voice alt UrlOverride blanked the character
Symptom: jump showed the alt name (`… 2/2`) then the match spawned with `[hitbox] getOrCreate id=null` and ended. Cause: one-click treated voice packs like full alts (`ShrinkToSounds` + `UrlOverride`). Fix: classify full vs voice; voice → `mode:sounds`; full → unshrunk `UrlOverride` only when DoABC character. Log: `[oneclick] alt kind=voice|full`; voice → `[alts] apply mode=sounds`.

### Voice alt first play still stock
Symptom: alt selected (`sounds replaced=…`) but CSS / first swing still sounds like stock. Cause: `ensureDiskSound` returned null while the wav was buffering, so `getLibrarySound` used the stock library. Fix: return the loading `Sound`. Log: `[alts] sound load path=` then that clip is the alt file.

## References

1. [One-click install](one-click-install.md)
2. [GameBanana installs](gamebanana-installs.md)
3. [Engine resources](resource-cache.md)
