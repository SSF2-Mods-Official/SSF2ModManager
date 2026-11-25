---
title: Menu background
summary: A stage's camera art sits behind the menus. A stored id with extra digits uses the real stage. After a match it is painted again once the stage file is ready.
order: 40
group: Build
---

# Menu background

## Info

| Menu background |
| --- |
| Mod | `menu_background` |
| Pick | `data/ssf2mm/menu_background/mod.json` |
| Related | [Built-in mods](built-in-mods.md) |

A stage's camera backgrounds are the art behind the menus. A stored id that is not a resource drops trailing digits until it matches one: `battlefield22` is `battlefield2`. An id that still does not match is cleared, and the space backdrop stays. Leaving a match unloads that stage file, and the first paint can run before the file's clips exist.

## Contents

1. [How it works](#how-it-works)
2. [Fixed](#fixed)
3. [Files](#files)
4. [References](#references)

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `ensureAndPaint` | `trimKnownStageId` drops trailing digits until the id is a resource (`battlefield22` becomes `battlefield2`) and keeps that id. An id that is still unknown is logged once, the save is cleared, and `menu_bg_space` is painted. A known id loads the stage file and paints again on the next frame when that file had to load | `[menu_background] stage id ` |
| `paintStageBackgrounds` | Beta: `camera.backgrounds` linkages. 0.9b: when that array is empty, `v09b.backgroundClips` from the stage MC (no stage stub — stub can #1010). | `[menu_background] stage id <id>` / `via=v09b n=` |
| `onMatchEnd` | Ends the match suspension and paints menus that are still on screen | — |

## Fixed

### 0.9b camera BG not previewed on Stage Select

Symptom: SHIELD on a 0.9b stage locked the flag, but the menu stayed on space/beta art (beta stages previewed).

Function: `paintStageBackgrounds` — fall through to `v09b.backgroundClips` when `camera.backgrounds` is empty.

Log line: `[menu_background] stage id <id> via=v09b n=`

### MENU_SHOW re-ensures the same stage over and over

Each menu open called `ensureResourcesLoaded` even when the stage SWF was already Loaded. `ensureAndPaint` now paints directly in that case.

### Space backdrop after an unknown stage id

The menu stayed on the space backdrop. `mod.json` stored `battlefield22`. `ensureAndPaint` logged `[menu_background] skip unknown stage battlefield22`, cleared the save, and painted `menu_bg_space`. `trimKnownStageId` now shortens that id to `battlefield2`.

## Files

| What | Path |
| --- | --- |
| `ensureAndPaint`, `trimKnownStageId` | `SSF2 Shell Base/shell/src/mods/menu_background/src/MenuBackgroundMod.as` |

## References

1. [Built-in mods](built-in-mods.md) — `menu_background` is one of the shell mods.
