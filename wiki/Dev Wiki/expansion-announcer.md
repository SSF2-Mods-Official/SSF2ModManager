---
title: Expansion announcer
summary: Pack-root announcer.mp3, or the shared narrator_expansion clip when a pack has none.
order: 41
group: Characters
---

# Expansion announcer

## Info

| Expansion announcer |
| --- |
| Pack file | Pack-root `announcer.mp3` |
| Shared fallback | `data/ssf2mm/expansions/narrator_expansion.mp3` (from idk FLA `narrator_expansion.wav`, linkage `narrator_expansion`) |
| Id | `narrator_<statsName>` when pack/fallback is loaded; CSS chip also plays `narrator_expansion` when no pack id |
| Related | [Expansion character folder](expansion-character-folder.md), [Chip CSS](character-select-portrait.md) |

Vanilla CSS `cxp` already calls `playVoiceEffect("narrator_expansion")`. That linkage sits in the idk `ssf2_audio.fla` library, but shipped `ssf2_audio.swf` / `sound/Main.as` never registered it — so the call was a miss. Shell ships the clip under `data/ssf2mm/expansions/` and the expansions mod loads it.

## Contents

1. [How it works](#how-it-works)
2. [Files](#files)
3. [Rebuild](#rebuild)
4. [Check](#check)
5. [Fixed](#fixed)
6. [References](#references)

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `ExpansionAudioResources.ensureFallbackAnnouncer` | Load shared `narrator_expansion.mp3` once | `[ResourceManager] Loaded narrator_expansion fallback` |
| `loadExpansionAnnouncer` / `tryLoadExpansionAnnouncerFromFolder` | Pack `announcer.mp3` → `m_expansionAnnouncerSound[statsName]` | `Loaded expansion announcer.mp3 for <id>` |
| `ensurePackAnnouncer` | If pack has no mp3, assign the shared fallback Sound to that statsName | `announcer fallback id=<id> via=narrator_expansion` |
| `getExpansionAnnouncerId` | `narrator_<id>` when a Sound is registered for that pack | — |
| `aliasAnnouncer` | Copies the pack Sound (or shared fallback) from the folder sanitize name onto the roster id in `info.json` (`Black_Len` → `len`, `Gohan` → `gohan`) | `[announcer] alias id=len key=Black_Len` |
| `tryGetExpansionAnnouncerSound` / `soundForAnnouncerKey` | Serves that Sound for `narrator_<id>` and `taunt_<id>`, including the shared fallback | `[announcer] play name=taunt_len key=len` |
| `loadRealExpansionCostumesSidecars` | Loads pack-root `announcer.mp3` (or fallback) under the folder sanitize name, then aliases to `info.json` id | `Loaded expansion announcer.mp3 for Black_Len` / `announcer fallback id=Gohan via=narrator_expansion` |
| `Chip.sayCharacter` | CSS select plays `narrator_<roster id>` then `taunt_<roster id>` | `[announcer] play name=narrator_len key=len` |
| `Chip.playExpansionAnnouncer` | Expansion cycle: pack stats id, else `narrator_expansion` | — |

Classic / results call `narrator_<StatsName>` through `getLibrarySound` → `tryGetExpansionAnnouncerSound`. Without a pack file, the fallback Sound under that statsName prevents a silent miss (and avoids feeling like `narrator_failure`).

## Files

| What | Path |
| --- | --- |
| Shared mp3 | `SSF2 Shell Base/shell/data/ssf2mm/expansions/narrator_expansion.mp3` → Build `data/ssf2mm/expansions/` |
| Source wav (idk) | `ssf2-idk-…/src/sound/ssf2_audio.fla` → `LIBRARY/.../narrator_expansion.wav` |
| Loader | `ExpansionAudioResources.as` |
| Template | `_Template Character/announcer.mp3` (same clip) |

## Rebuild

```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" expansions
```

Copy `shell/data/ssf2mm/expansions/narrator_expansion.mp3` into Build `data/ssf2mm/expansions/` when the data sync does not.

## Check

Pick an expansion with no `announcer.mp3` on CSS and in Classic. Log: `announcer fallback id=<id> via=narrator_expansion`. Hear the expansion callout, not silence / failure.

A pack that has `announcer.mp3` plays that file on CSS select. Log: `[announcer] play name=taunt_len key=len`.

## Fixed

### Black Len announcer was silent

Symptom: Black Len’s `announcer.mp3` never played on CSS. The file loads under the SWF stats name `Black_Len`. The chip calls `playVoiceEffect("taunt_" + charName)` with the roster id `len`. Function: `aliasAnnouncer` copies that Sound onto the `info.json` id. `tryGetExpansionAnnouncerSound` accepts `taunt_` as well as `narrator_`. Log: `[announcer] alias id=len key=Black_Len`. CSS select then logs `[announcer] play name=taunt_len key=len`.

### Expansion CSS select stayed silent (pack and fallback)

Symptom: Every expansion chip was silent — packs with `announcer.mp3` and packs that only had the shared `narrator_expansion` fallback. Boot loaded under the folder sanitize name (`Black_Len`, `Gohan`) via `loadRealExpansionCostumesSidecars`, and never aliased onto the `info.json` roster id (`len`, `gohan`). `Chip.sayCharacter` asks for `narrator_<roster id>` / `taunt_<roster id>`. `aliasAnnouncer` also skipped the shared fallback Sound, and `soundForAnnouncerKey` refused to return it. Function: `loadRealExpansionCostumesSidecars` aliases after load; `rememberAnnouncerId` / `soundForAnnouncerKey` serve pack and fallback. Log: `[announcer] alias id=len key=Black_Len` then `[announcer] play name=narrator_len key=len` (or `narrator_gohan` for a pack with no mp3).

## References

1. [Expansion character folder](expansion-character-folder.md) — pack-root `announcer.mp3`
2. [Soft extract](soft-extract.md) — post-install bake (does not cover announcer)
