---
title: Game fullscreen
summary: OS maximize becomes Flash fullscreen, and leaving fullscreen stays on the smaller window.
order: 46
group: Shell
---

# Game fullscreen

## Info

| Game fullscreen |
| --- |
| Engine | `Main.windowStateChanged` converts a native maximize into `StageDisplayState.FULL_SCREEN_INTERACTIVE` |
| Mod | `StreamLaunchPrefs.armFullscreenGuard` replaces that listener |
| Keys | Ctrl+F toggles fullscreen through `Main.toggleFullScreen` |
| Related | [Launcher shell](launcher-shell.md) |

A native maximize is turned into Flash fullscreen. Leaving fullscreen must stay on the restored window.

## Contents

1. [How it works](#how-it-works)
2. [Fixed](#fixed)
3. [Check](#check)
4. [References](#references)

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `StreamLaunchPrefs.armFullscreenGuard` | Removes `Main.windowStateChanged` and listens itself. A maximize while fullscreen is ignored. A maximize within 800 ms of fullscreen ending only calls `restore`. A user maximize still enters fullscreen. | `[ssf2_stream] fullscreen guard` |
| `StreamLaunchPrefs.onWindowState` | User maximize: `restore`, then `displayState = FULL_SCREEN_INTERACTIVE`. Already fullscreen: ignore. Just left fullscreen: `restore` once. | `[ssf2_stream] fullscreen arm` / `fullscreen skip maximize` / `fullscreen leave keep window` |
| `Main.toggleFullScreen` | Ctrl+F sets `displayState` on or off. The argument is the desired state; the stock body toggles from the current state. | `[ssf2_stream] fullscreen off` |

## Fixed

### Fullscreen snapped back and froze

Symptom: On CSS, fullscreen then a smaller window, and the game stops responding. The Mod Manager log is `Win32Exception (1816)` at `HwndTarget.UpdateWindowPos`.

Cause: `Main.windowStateChanged` treats every normal-to-maximized change as a new fullscreen request. AIR sends that change while already fullscreen and again when fullscreen ends. `restore` plus `toggleFullScreen` fight until the window quota is gone.

Fix: `onWindowState` ignores a maximize that happens while fullscreen, and a maximize just after fullscreen ends only restores the smaller window.

## Check

Boot log includes `fullscreen guard`. Maximize the game once: one `fullscreen arm`, and the process stays responding. Leave fullscreen: `fullscreen off`, and if AIR maximizes on the way out, one `fullscreen leave keep window`. The window stays the smaller size. `ssf2mm-debug.log` does not gain a new 1816 line from that resize.

## References

1. [Launcher shell](launcher-shell.md) — the Mod Manager window, which is a layered window and hits quota 1816 when the game resizes in a loop.
