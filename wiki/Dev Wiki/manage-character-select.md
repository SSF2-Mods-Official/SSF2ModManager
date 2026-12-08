---
title: Manage character select
summary: Make Mods opens Versus character select and the roster editor.
order: 10
group: Characters
---

# Manage character select

## Info

| Manage character select |
| --- |
| Button | Make Mods `BtnManageCss_Click` |
| Launch screen | `cssedit` |
| Menu key | `LaunchScreen.menuKey` → `versus_css` |
| Editor event | `css_editor.open` |
| Log | `cssedit menu ready` |
| Related | [Where things are](where-things-are.md) |

Manage Character Select writes `expansions/state/launch.json` with `screen` `cssedit`. The stream opens Versus character select. The editor enters live edit when that grid is ready.

## Contents

1. [How it opens](#how-it-opens)
2. [How it works](#how-it-works)
3. [Files](#files)
4. [Rebuild](#rebuild)
5. [Check](#check)
6. [Fixed](#fixed)
7. [References](#references)

## How it opens

`BtnManageCss_Click` calls `ShellDirectLaunchService.Launch` with `ScreenCssEdit`. `MmDirectMod` (in the `manager_bridge` pack) reads `launch.json` and leaves any screen other than `css` or `sss` to `Ssf2StreamMod`. The stream has already stored `cssedit`.

`LaunchScreen.menuKey("cssedit")` returns `versus_css`. `isCssScreen` uses that key, so `tickWaitHome` sets phase `open_css` and `showCssMenu` opens `vsMenu`. When the grid is ready, `notifyCssEdit` logs `cssedit menu ready` and emits `css_editor.open`.

`CssEditorMod.onCssEditOpen` calls `enterLiveEdit` on `css_editor.open`. The editor sprite is not on the display list, so its own `ENTER_FRAME` does not run. If the menu is not on screen yet, the wait is `m_host.stage`. The log is `cssedit open tries=`.

A game that is already running receives the same `cssedit` screen on `applyLaunch`. The command is not rewritten to `css`.

## How it works

| Function | What it does | Log |
| --- | --- | --- |
| `LaunchScreen.menuKey` | Maps `cssedit` to `versus_css`. Other screens stay as written. | |
| `isCssScreen` | Uses `menuKey`, so `cssedit` takes the character-select open path. | `home settled — opening CSS/mode select` |
| `showCssMenu` | Opens `vsMenu` for `versus_css`. | `opened CSS vsMenu (reset+show)` |
| `notifyCssEdit` | Emits `css_editor.open` after the grid is ready. | `cssedit menu ready` |
| `onCssEditOpen` | Calls `enterLiveEdit` on the host event. A late menu waits on `m_host.stage`. | `cssedit open tries=` |
| `onCssMenuShow` | Lays the saved grid onto Versus, Training, Classic, All-Star, Online, and the event character menu. | `[css_editor] show ` |
| `CssEditorMod.leaveOnSpecial` | Special leaves the character select editor. It does not call `Chip.checkControls`. | `[css_editor] special back` |
| `RosterPump.afterSlice` | One retry adds at most 16 missing ids. A warm cap of 120 left `CharMCHash` there while `need` was 232, so the loading mask stayed. The slice continues until the hash meets the saved roster. PNG warm is the full roster, not 120. | `[css_editor] roster retry hash=` |
| `ExpansionPortraitResources.flushCssIconsDirty` | When the roster index is on, a select decode does not call `updateIcons`. | `[real_expansions] css select fill via=roster-scale skip=updateIcons` |
| `CssGridLayout.pinReadyPrompt` | After the grid fit, finds `SubMenu.readyToFight` (or name fallbacks), raises it to the top, pins near `m_hudY`, calls `updateGameIsReady`, then forces `visible` when the menu reports ready. Log only when vis/name changes. | `[css_editor] ready prompt name=` |

## Files

| What | Path |
| --- | --- |
| Screen map | `data/ssf2mm/ssf2_stream/src/LaunchScreen.as` |
| Open path | `Ssf2StreamMod.tickWaitHome`, `notifyCssEdit` |
| Editor | `SSF2 Shell Base/ssf2mm-src/mods/menu_editor/src/CssEditorMod.as` |
| Slice | `RosterFill.as`, `CssGridLayout.spawnMissingSlice` |
| Fixture | `ssf2mm-src/mods/menu_editor/fixture/RosterFillFixture.as` |
| Button | `MakeModsWindow.BtnManageCss_Click` |
| Fixture | `data/ssf2mm/ssf2_stream/fixture` |

## Rebuild

Compile `Built-in: manager_bridge` and `Built-in: menu_editor` from Make Mods → **Compile** or SSF2 Stream **Compile**. The paths are on [Where things are](where-things-are.md). A running game keeps the old swf until a full quit.

## Check

Full quit, then Make Mods → Manage Character Select. The log has `opened CSS vsMenu`, `cssedit menu ready`, and `cssedit open tries=`. The edit chrome is on the grid.

The fixture, from `ssf2_stream/fixture`: `run-fixture.ps1`. `%APPDATA%\LaunchScreenFixture\Local Store\launch-screen-fixture.txt` says `OK`.


## Fixed

### Roster fill stops at hash 50

Symptom: Versus and Edit Character Select log `roster retry hash=50 need=117` and the window stops responding. `retryIncompleteRoster` called `updateIcons` for the whole shortfall, which sync-loads every missing select. Function: `RosterFill.action`. Scale takes `slice`. `CssGridLayout.spawnMissingSlice` places at most four missing ids. `flushCssIconsDirty` does not call `updateIcons` while the roster index is on. Log: `[css_editor] roster slice hash=`.

### Next page needs a mouse click

Symptom: the hand can sit on the next-page tile and Attack does nothing. `pollGamepadEdit` ran only while editing. Function: `CssEditorMod` compact frame. Play mode calls that poll, and Attack on the tile runs `activatePageTile`. Log: `css page=`.

### Page 2 stays on Versus outside Versus

Symptom: the next-page tile in Training or Classic does not show that mode's page 2. `layoutVersusPage` always laid out `vsMenu`. Function: `CssEditorMod.layoutVersusPage`. It refreshes and lays out `m_menu`, the menu on screen. Log: `css page=`.

### Classic CSS loading mask stays up

Symptom: Classic character select shows the loading cover and it never leaves. The cover was shown while the icon hash was one short of the saved roster. Layout then finished that icon in the same call, so the retry that hides the cover never started. Function: `CssEditorMod.timeCssShowWork`. When the hash has caught the roster, `hideRosterLoad` runs. Log: `roster load hide hash=`.

### Training CSS fatal after a full Versus page

Symptom: Training character select crashes with `TypeError #1034` in `Chip/checkCollision` after Versus was showing the large page. The page-next tile was a `Sprite` in the icon list, and the hand casts each hit to `MovieClip`. Function: `CssPaging.pageClip`. The tile is a `MovieClip`. Log: `[css_editor] cursor page=`.

## References

1. [Where things are](where-things-are.md) — the compile command, and that a running game keeps the old swf.
2. [Character select portrait](character-select-portrait.md) — the player-box portrait on the grid this button opens.
3. Wiki — the Info, Contents, and References shape.
