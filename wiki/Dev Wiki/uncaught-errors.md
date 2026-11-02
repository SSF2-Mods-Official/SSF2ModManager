---
title: Uncaught errors
summary: A live match stays up when a script error is thrown. A results win clip error stays on the character select. Other menu and black-screen errors still leave the match.
order: 100
group: Build
---

# Uncaught errors

## Info

| Uncaught errors |
| --- |
| Policy | `handleUncaughtStorm` |
| Mod | `manager_bridge` |
| Related | [Stream debug](stream-debug.md) |

A match with `StageData` up (loading or live) logs an uncaught error and stays on the stage. A results win clip that calls `playSound` after its character file is unloaded is logged and does not open the title.

## Contents

1. [How it works](#how-it-works)
2. [Fixed](#fixed)
3. [Files](#files)
4. [References](#references)

## How it works

`handleUncaughtStorm` stays in the match when the error is not fatal. Fatal means there is no `StageData`, the error id is 1069, or the UI has been torn down. `isLiveMatchContext` is true whenever `GameController.stageData` exists, including during stage load before `isStarted`. Leaving the results screen unloads the character file. `onEnterFrame` returns after `gotoCharScreen`, and `updatePalettes` catches a win clip whose `playSound` throws.

| Function | What it does | Log line |
| --- | --- | --- |
| `updatePalettes` | Plays each results win clip. A clip whose character file is already unloaded does not leave the screen. | `[MatchResults] win clip` |
| `onEnterFrame` | Returns after `gotoCharScreen` so the win clip is not played on the way out. | — |
| `isLiveMatchContext` | True when `GameController.stageData` is set | — |
| `handleUncaughtStorm` | Logs a StageData-present error and returns. Any other fatal error tears the match down and opens the title. | `uncaught tolerate — stay in match` |
| `handleUncaughtStorm` | A #1009 whose stack is `MatchResultsMenu` and `playSound` is logged. The character select stays up. | `uncaught tolerate — results win clip` |

## Fixed

### 0.9b timeline #1010 during stage load ended the match

A 0.9b frame script threw Error #1010 before `isStarted`. `isLiveMatchContext` required `isStarted`, so the storm path tore the match down. It now stays when `stageData` is up. The line is `uncaught tolerate — stay in match`.

## Files

| What | Path |
| --- | --- |
| `handleUncaughtStorm` | `SSF2 Shell Base/shell/src/mods/manager_bridge/src/StreamCrash.as` |
| `updatePalettes` | `SSF2 Shell Base/patches/engine2/patches/com/mcleodgaming/ssf2/menus/MatchResultsMenu.as.patch` |

## References

1. [Stream debug](stream-debug.md) — how F5 launches the game that runs this mod.
