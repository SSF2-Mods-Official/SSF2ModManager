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
| First enter | Same user-gesture stack as maximize (`FullscreenFirstToggleRules`) — no deferred timer |
| Leave grace | `m_suppressEnterUntil` blocks re-enter after `fullscreen off` |
| Keys | Ctrl+F toggles fullscreen through `Main.toggleFullScreen` |
| Related | [Launcher shell](launcher-shell.md) |

A native maximize is turned into Flash fullscreen on the first press. Leaving fullscreen must stay on the restored window.

## Contents

1. [How it works](#how-it-works)
2. [Fixed](#fixed)
3. [Check](#check)
4. [References](#references)

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `FullscreenFirstToggleRules.maximizeAction` | Pure gate: `ignore` / `leave-keep` / `enter` from arming, already-FS, leave grace, suppress window | — |
| `StreamLaunchPrefs.armFullscreenGuard` | Removes `Main.windowStateChanged` and listens itself | `[ssf2_stream] fullscreen guard` |
| `StreamLaunchPrefs.onWindowState` | User maximize: `restore` then sync `displayState = FULL_SCREEN_INTERACTIVE` (same gesture). Already fullscreen / suppress: ignore or leave-keep | `[ssf2_stream] fullscreen arm` / `fullscreen on via=maximize` / `fullscreen skip maximize` / `fullscreen leave keep window` |
| `StreamLaunchPrefs.onFullScreenEvent` | Off: stamp leave time + `m_suppressEnterUntil` so the first post-leave maximize cannot re-enter | `[ssf2_stream] fullscreen off` |
| `Main.toggleFullScreen` | Ctrl+F sets `displayState` on or off | — |

## Fixed

### Fullscreen snapped back and froze

Symptom: On CSS, fullscreen then a smaller window, and the game stops responding. The Mod Manager log is `Win32Exception (1816)` at `HwndTarget.UpdateWindowPos`.

Cause: `Main.windowStateChanged` treats every normal-to-maximized change as a new fullscreen request. AIR sends that change while already fullscreen and again when fullscreen ends. `restore` plus `toggleFullScreen` fight until the window quota is gone.

Fix: `onWindowState` ignores a maximize that happens while fullscreen, and a maximize just after fullscreen ends only restores the smaller window.

### First maximize did not enter fullscreen

Symptom: First maximize (or leave-then-maximize) failed; second press worked. Deferred `setTimeout(1)` dropped the user gesture; leave maximize could re-arm enter.

Function: `FullscreenFirstToggleRules` + sync enter in `onWindowState`; `m_suppressEnterUntil` after `fullscreen off`.

Log: first cold maximize → `fullscreen arm` then `fullscreen on via=maximize` with no prior `leave keep window`. AIR `FullscreenFirstToggleFixture` → `OK`.

## Check

Boot log includes `fullscreen guard`. Maximize once from windowed: `fullscreen arm` / `fullscreen on via=maximize` on that first press. Leave fullscreen: `fullscreen off`, then `fullscreen leave keep window` if AIR maximizes — window stays smaller (no immediate re-enter). Fixture last line `OK`.

## References

1. [Launcher shell](launcher-shell.md) — the Mod Manager window, which is a layered window and hits quota 1816 when the game resizes in a loop.
