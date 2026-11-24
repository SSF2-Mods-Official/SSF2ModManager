---
title: One-click identity
summary: How 1-Click reads character and stage ids and display names from beta and 0.9b SWFs, and which files are ignored.
order: 21
group: Mods
---

# One-click identity

## Info

| One-click identity |
| --- |
| Classify | `OneClickReceive.ClassifyFile` |
| Character | `CharacterCloneService.ReadImportIdentity` |
| Document | `SwfPackage.DocumentClass` |
| Related | [One-click install](one-click-install.md), [0.9b characters and stages](v09b-compat.md), [Expansions install folder](expansions-install.md) |

A download may mix fighters, misc menus, audio, and an `.exe`. Only files that look like a beta or 0.9b character, stage, song, or **costume** source are listed. Everything else stays out of the confirm list and is deleted with the temp extract.

## Contents

1. [How it works](#how-it-works)
2. [Files](#files)
3. [Check](#check)
4. [Fixed](#fixed)
5. [References](#references)

## How it works

Beta files use document class `Main` and `register("id")` with a kind key: `register("stage")`, `register("music")`, `register("characters")`, or `register("misc")`. 0.9b fighters use `{id}_fla.MainTimeline` and `getChar1`. The real `displayName` in ActionScript (e.g. `"Knuckles"`) often is **not** the next ASCII run after the key `displayName` in the constant pool — keys are clustered (`statsName`, `displayName`, `linkage_id`, …) and a leftover string such as `Mario` can sit next to `displayName`. Identity therefore prefers the document-class / `_fla` root and a display string whose letters match that id.

| Mod type | How Mod Manager identifies it | Id / display |
| --- | --- | --- |
| SSF2 0.9b character | Document `{id}_fla.MainTimeline` and `getChar1` in the SWF. Ignored roots: `misc`, `misc2`, `ssf2_audio`, `menu_*`. | Id = fla root (`knuckles`). Display = pool string matching that id (`Knuckles`), not the clustered `displayName`→`Mario` neighbor. |
| SSF2 0.9b stage | Document `*_fla.MainTimeline` (not an ignored root) plus `cameraParameters`, `stageMusic`, or a `stage_*` clip. | Id from `stage_*` / stage record / fla root; display from stage record when present. |
| SSF2 beta character | Document `Main` (or `.Main`), `register("characters")` + `register("id")`. Fallback: `IsCharacter` (`jumpSpeed` / `statsName`) when registers are missing. | Id = `register("id")`; display from `displayName` / import identity. |
| SSF2 beta stage | `register("stage")` + `register("id")`, or `backgrounds` / `stage_*` on a non-timeline (or beta) file. | Id = `register("id")` or stage linkage; display from stage identity. |
| SSF2 beta music | `register("music")` + `register("id")` (`bgm_…`), or a beta/`bgm_*` file whose song id is readable. | Id = `bgm_…`. |
| SSF2 beta costumes | `register("misc")` + `register("id", "<characterId>")` (id is the fighter, not `"misc"`). Or a sibling `misc.swf` / `costume.as` / `costumes.as` / `costumes.json` next to a classified character. Stock `misc_fla` timeline is still ignored. | Id = character linkage the costumes attach to. Not a new fighter. |
| SSF2 beta event | Not classified as a loose SWF by 1-Click. Events are Mod Manager **packs** (`info.json` type `Event` / `ssf2mm-pack.json`) deployed under `expansions/events`. | Pack folder name / `info.json` `name`. |

| Function | What it does | Log line |
| --- | --- | --- |
| `DocumentClass` | SymbolClass id 0 | — |
| `TimelineFlaRoot` | `knuckles` from `knuckles_fla.MainTimeline` | — |
| `ReadImportIdentity` | Linkage + display; for `getChar1` files, display must match the fla/doc id when the adjacent pool value does not | — |
| `ClassifyFile` | Lists characters/stages/songs/costumes; skips stock `misc`/`misc2`/`menu_*`/`ssf2_audio` timeline docs | `[oneclick] kind=costume id=amy` |
| `AttachCostumeSidecars` | After SWF classify, pairs nearby `costume.as` / `costumes.json` / bare `misc.swf` with a character in the same folder | `[oneclick] kind=costume id=<id> via=sidecar` |

Timeline document roots that are never install targets: stock `misc`, `misc2`, `ssf2_audio`, `mappings`, and any root that starts with `menu_`. A beta `register("misc")` SWF is a costume source, not that ignored timeline. The `.exe` and other non-SWF files (except costume sidecars) are never listed; the temp extract is deleted after install or cancel.

## Files

| File | Role |
| --- | --- |
| `src/Services/OneClickReceive.cs` | `ClassifyFile` filters |
| `src/Services/CharacterCloneService.cs` | `ReadImportIdentity` |
| `src/Services/SwfPackage.cs` | `DocumentClass`, `IsTimelineDocument` |

## Check

```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter "ReadImportIdentity|OneClickIdentity|Classify"
```

Knuckles `DAT100.ssf` (`knuckles_fla.MainTimeline`, `getChar1`) → id `knuckles`, display `Knuckles`. Stock `misc_fla` / `menu_modes_fla` / `ssf2_audio_fla` are not listed. A beta SWF with `register("misc")` + `register("id","amy")` lists as Costume `amy`.

## Fixed

### Knuckles display showed Mario
Symptom: 1-Click / identity read `Mario` for Knuckles DAT100. Function: `ReadImportIdentity`. Cause: ABC pool order is `displayName` then `Mario` (leftover), while AS `getChar1` sets `displayName:"Knuckles"`. Fix: when `getChar1` is present, prefer a display string that matches the fla/doc linkage, not the first pool neighbor. Log: `[oneclick] kind=character id=knuckles`.

## References

1. [One-click install](one-click-install.md) — classify and install.
2. [0.9b characters and stages](v09b-compat.md) — `getChar1` load path.
3. [Character import](character-import.md) — Shell import of the listed fighter.
4. [Expansions install folder](expansions-install.md) — drop-folder scan uses this classifier.
