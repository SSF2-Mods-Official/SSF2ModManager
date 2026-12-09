---
title: Options pad
summary: Mod Menu and My Jukebox sit on the stock Options left/right mapper.
order: 44
group: Menus
---

# Options pad

## Info

| Options pad |
| --- |
| Menus | Options, Mod Menu hub |
| Mapper | `OptionsMenu.initMenuMappings` |
| Hover line | `SubMenu.desc_txt` |
| Log | `[options_pad] node=` |

Moving right, Mod Menu is the node before My Jukebox, and My Jukebox is last. Hover and click use `menu_hover` and `menu_select`. The hub rows use that same pair and `desc_txt`. Change menu music opens My Jukebox on the Menu Music playlist.

## Contents

1. [How it works](#how-it-works)
2. [Check](#check)
3. [References](#references)

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `OptionsMenu.initMenuMappings` | Builds the stock ring: Sound, Quality, Controls. Each node writes `desc_txt` on hover. | |
| `OptionsPad.insert` | Places a node by clip x, then puts `my_jukebox` last and `mod_menu` on the node before it. | |
| `OptionsMenu.joinPad` | Same order as `insert`. Back uses `back_CLICK_main`. The log lists the ring. | `[options_pad] join name=` |
| `OptionsPad.showPlan` | `ModMenuMod` imports `_shared.OptionsPad` so the class is in `mod_menu.swf`. Every Options show joins again. Skip only when the box or the clip is missing. | `[options_pad] skip name=` |
| `OptionsPadBridge.attach` | Holds `mod_menu` at x 100000 and `my_jukebox` at x 100001 for the `joinPad` x sort, then puts the drawn x back. It does not read `m_menuMapper`. | `[options_pad] node=` |
| `HubRows.blurb` | One hover sentence for each of the five hub rows. The fifth opens My Jukebox. | `[mod_menu] screen=music via=hub-row` |
| `ModHubMenu.onMenuMusic` | Leaves the hub and emits `music_player.openMenuPlaylist`. | `[mod_menu] screen=music via=hub-row` |
| `MusicPlayerUi.showMenuPlaylist` | Opens the song list for playlist `menu_music`. | `[music_player] menu playlist via=jukebox` |
| `MusicPlayerMod.showOptionsMenu` | Close from the Options My Jukebox button shows Options again. | `[music_player] close via=options` |
| `MusicPlayerMod.showModHub` | Close from Change menu music shows the Mod Menu hub again. | `[music_player] close via=mod-menu` / `[mod_menu] screen=hub via=jukebox-close` |

## Check

`OptionsPadFixture` builds the stock ring and fails unless the names end with `mod_menu`, `my_jukebox`. A second show still plans `join`. A missing clip plans `skip`. The same fixture fails if `no edit btn pid=1` would log twice. `HubRowFixture` fails unless screen 4 is `music`.

## References

1. [Controller profiles](controller-profiles.md) — another menu button added with `selectHand`, which Options does not use.
