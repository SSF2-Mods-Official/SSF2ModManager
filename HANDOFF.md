# Handoff — fullscreen leave — 2026-11-27

## Goal
George's check-install list, one issue at a time. Leaving fullscreen must stay on the smaller window.

## Done
- `Main.windowStateChanged` treated every maximize as a new fullscreen, including the one AIR sends on the way out. Restore and fullscreen fought until the window quota was gone (game not responding, manager 1816).
- `StreamLaunchPrefs.armFullscreenGuard` replaces that listener. A maximize while fullscreen is ignored. A maximize just after fullscreen ends only restores. A user maximize still enters fullscreen.
- Boot log: `fullscreen guard`, then one `fullscreen arm`, `fullscreen on via=maximize`, `fullscreen off`. The process stayed responding and CSS load continued (`fit cell=20`).

## Not Done / Next
- George can still hover Black Len. Log: `[announcer] play name=taunt_len key=len`.

## Key Decisions & Context
- The stock listener stays in the engine. The mod removes it at boot. `manager_bridge` has to be the loaded SWF.
- Ctrl+F still uses `Main.toggleFullScreen`. That path logged `fullscreen off` and did not arm fullscreen again.

## How to Verify
- Boot log: `[ssf2_stream] fullscreen guard`.
- Maximize once: one `fullscreen arm` and `fullscreen on via=maximize`. Leave with Ctrl+F: `fullscreen off`, no second `fullscreen arm`. The game keeps running.

## Open Questions
- The Mod Manager was not open during the resize, so a new 1816 line was not produced. The resize no longer loops, which is what filled the window quota.
