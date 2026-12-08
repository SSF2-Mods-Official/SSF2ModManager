---
title: Menu background
summary: A picture or a stage camera clip paints every menu backdrop.
order: 30
group: Menus
---

# Menu background

## Info

| Menu background |
| --- |
| Paint | `MenuBackgroundMod.paintFile` |
| Reuse | `attachFileBitmap` |
| Log | `[menu_background] picture reuse` |
| Related | [Manage stage select](manage-stage-select.md) |

An uploaded picture is decoded once. The next menu takes that same bitmap.

## Contents

1. [How it works](#how-it-works)
2. [Files](#files)
3. [Check](#check)
4. [References](#references)

## How it works

| Function | What it does | Log |
| --- | --- | --- |
| `paintFile` | Decodes the file once into its own bitmap. `Loader.removeChild` is not used. A later menu moves that bitmap across. | `[menu_background] picture load` / `picture reuse` |
| `attachFileBitmap` | Parents the decoded bitmap on the menu that just opened. | `[menu_background] picture reuse` |
| `onMenuShow` | Calls `paintFile` when a file is the backdrop. | — |
| `MenuBackgroundMod.cancelMenuPick` | Special leaves the menu-background picker and cancels `BEFORE_CHIP_UPDATE` while the picker is open. | `[menu_background] special back` |
| `StageEditBar.placeMenuBgButtons` | Back is the same bar size as Add and sits to the left of Upload. `hookSssHandClip` puts it on the hand. | |
| `StreamCrash.handleUncaughtStorm` | A stage script error while a menu is still up is logged. Recovery runs only when the menu stack is empty. | `[ssf2_stream] uncaught tolerate — stay on menu` |

## Files

| What | Path |
| --- | --- |
| Paint | `SSF2 Shell Base/ssf2mm-src/mods/menu_background/src/MenuBackgroundMod.as` |

## Check

Switch menus with a picture set. The second menu logs `[menu_background] picture reuse` and the picture does not flash empty.

## References

1. [Manage stage select](manage-stage-select.md) — the stage-select menu that also takes this backdrop.
