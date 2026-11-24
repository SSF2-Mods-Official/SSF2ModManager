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
| Example | GameBanana / one-click voice pack (`mode:sounds`); Make Mods local voice (stock SWF + `sounds/`) |
| Related | [One-click install](one-click-install.md), [GameBanana installs](gamebanana-installs.md), [Engine resources](resource-cache.md) |

An alt is another voice for a character the game already has. **Make Mods** and **one-click / GameBanana** voice packs keep the stock character SWF and play clips from `sounds/` (`mode:sounds`). A shrunk sound-only SWF must not be set as `UrlOverride` — that replaces the whole character and breaks the match.

## Contents

1. [How to use it](#how-to-use-it)
2. [How it works](#how-it-works)
3. [Files](#files)
4. [Rebuild](#rebuild)
5. [Check](#check)
6. [Fixed](#fixed)
7. [References](#references)

## How to use it

**Download (GameBanana / one-click):** installs as **Alt of …** with sounds exported into `sounds/`, `mode:sounds`, and every clip listed in `replacements.json` so the alt voices play. Jump cycles stock, then each such alt. No character SWF copy / no `UrlOverride`.

**Make Mods → Character Alts:** Install exports sounds into `expansions/alts/local/<character>/<name>/sounds/` and writes `sounds/linkages.json`. There is **no** copied `character.swf` in that folder. `alts.json` uses `mode: "sounds"`. The game keeps the stock character and plays files from `sounds/` when the alt is active. Jump cycles the alt; costume-tied also selects that costume.

**Manage Mods → Alts → Edit:** name / scope / Pick in game…, plus sound editor (dropdown `*`, replaced count, preview, replace, restore, side-by-side, play both). Replace matches the new clip’s volume to the original, updates `sounds/` only (no SWF inject). **Remove** deletes the alt.

**Match HUD:** with no nametag, the damage counter shows the alt `name`.

**CSS nameplate:** when the picked character has at least one jump alt, the player box shows `DisplayName i/n` immediately (stock is `1`, total includes stock). Example: two alts → `Mario 1/3` on stock, `Mario 2/3` after JUMP1.

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `CharacterAltsService.InstallSounds` | Local voice alt: folder + `mode:sounds`, no `files` map / no character SWF copy. | `[alts] install … mode=sounds` |
| `CharacterAlts.apply` | `mode:sounds`: clear `UrlOverride`, register disk sounds. Legacy `files` map still sets `UrlOverride` (avoid for voice packs). | `[alts] apply mode=sounds character=<id>`, `[alts] apply resource=…` |
| `CharacterAlts.tryGetAltSound` | Active sound-only alt: disk `Sound` for linkages in `replacements.json` (one-click marks all; Make Mods marks edits). Lazy-load. | `[alts] sounds replaced=<n>`, `[alts] sound load path=` |
| `OneClickReceive` alt install | Export sounds from the alt SWF (JPEXS), `InstallSounds`, write `linkages.json` + full `replacements.json`. Do not `ShrinkToSounds` + `UrlOverride`. | `[alts] install … mode=sounds`, `[oneclick] alt sounds=` |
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
Symptom: jump showed the alt name (`… 2/2`) then the match spawned with `[hitbox] getOrCreate id=null` and ended. Cause: one-click `ShrinkToSounds` + `files` `UrlOverride` loaded a DoABC-less sound SWF as the character. Fix: install as `mode:sounds` (stock SWF + exported clips); migrate old `files` alts the same way. Log: `[alts] apply mode=sounds`; match has no `apply resource=… url=expansions/alts/…` for that character.

## References

1. [One-click install](one-click-install.md)
2. [GameBanana installs](gamebanana-installs.md)
3. [Engine resources](resource-cache.md)
