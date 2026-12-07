---
title: Menu music
summary: Custom Menu Music playlist tracks play through the local file path when a menu asks for menumusic.
---

# Menu music

| Menu music |
| --- |
| Code | `MusicPlayerMod.playMenuPlaylist` |
| Log | `[music_player] menu playlist id=<id> via=local` |

A custom Menu Music playlist is a list of song ids. After a match the menus ask for `menumusic`. `playPinnedMenu` plays an uploaded track with `playLocalTrack`. Stock menu ids still use `playMusicStock`.

## Contents

1. [How it works](#how-it-works)
2. [References](#references)

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `MusicPlayerMod.playMenuPlaylist` | Picks a track from the Menu Music playlist when the game requests `menumusic`. | `[music_player] menu playlist id=` |
| `MusicPlayerMod.playPinnedMenu` | Uploaded ids play from the local file. Stock ids use `playMusicStock`. | `[music_player] menu playlist id=<id> via=local` |

## References

1. [Character alts](character-alts.md) — CSS alt names, not music.
