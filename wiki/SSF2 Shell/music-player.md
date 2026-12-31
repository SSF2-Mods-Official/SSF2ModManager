---
title: My Jukebox & Stage Playlists
summary: Browse every song, upload custom MP3s, build stage and menu playlists with custom frequency weights, and sync playback with Mod Manager.
order: 30
---

> **Quick Launch:** [Open My Jukebox in SSF2 Shell](ssf2mm://open/make-mods/music)

Vanilla SSF2 plays fixed music per stage and menu. **My Jukebox** is SSF2 Shell’s built-in music player and playlist manager — letting you upload `.mp3` songs directly inside the game, customize per-stage track frequency weights, build custom and menu playlists, and switch songs mid-match without external tools.

## Quick Start: 6 Ways to Open My Jukebox

- **In-Game (Anywhere):** Press **`F3`**.
- **Stage Select:** Click the **`MY JUKEBOX`** button (with the spinning album-art disc) in the bottom-right corner — or hover any stage and press **`Grab`** to open straight to that stage’s playlist.
- **Menus:** Press **`Taunt + Grab`** together, or go to **Options → Sounds**.
- **Mid-Match:** Pause the match and press **`Taunt`**.
- **From Mod Manager:** Open **Manage Mods → `Open my jukebox`**, **Make Mods → `Manage music & stage playlists`**, or click the scrolling song title on the top-left music bar.

---

## Screen Overview — What Every Part Means

![Annotated My Jukebox screen inside SSF2 Shell](../_images/ui-my-jukebox-annotated.png)

| # | Area | What it does |
| --- | --- | --- |
| **1** | **Top Navigation Tabs** | Switch between **`By Stage`** (edit any vanilla or expansion stage’s song list and frequency weights), **`By Series`** (browse tracks grouped by game/franchise), **`[Playlists]`** (Uploaded Songs, Menu Music, custom playlists, and Online downloads), and **`Search`** (find any track by title or artist). |
| **2** | **Playlists Grid** | **`Uploaded Songs`** holds every custom `.mp3` you added; **`Menu Music`** controls what plays across SSF2 menus; **`+ New`** creates a custom playlist; **`Download from Online`** lets you grab additional music tracks. |
| **3** | **Top-Right Controls** | **`← Close`** exits My Jukebox back to your previous screen; **`?`** opens in-game help tips. |
| **4** | **Player & Transport Bar** | **Prev / Play-Pause / Next**, **Loop / Shuffle** mode, live seek bar with timestamps, **spinning album-art disc** + track/artist info, **Volume**, **Settings gear** (visualizers & player options), and **Expand (`^`)**. |

---

## Uploading Custom `.mp3` Songs

1. Open **My Jukebox** and go to **`Playlists → Uploaded Songs`** *(or click **`Upload…`** when picking tracks)*.
2. Select one or more **`.mp3`** files from your computer.
3. Confirm the **Song title**, **Artist / Game**, and optional loop point (`ms`), then save.
4. SSF2 Shell adds the track straight into your library — it appears immediately inside **My Jukebox** and in the **Mod Manager music bar**.

> **Note:** Uploading a song adds it to your library; it does not automatically add it to every stage. Assign it to a stage or Menu Music below so it plays during matches or menus!

## Assigning Songs to Stages & Menu Music

### Stage Playlists (`By Stage`)
1. Click the **`By Stage`** tab and pick any vanilla or expansion stage.
2. Add or toggle tracks you want to hear on that stage.
3. Adjust each track’s **frequency slider/weight** to control how often it gets picked when a match starts on that stage.
4. Changes save automatically to your user profile.

### Menu Music (`Playlists → Menu Music`)
1. Open **`Playlists → Menu Music`** *(or **Options → `Mod Menu` → `Menu Music`*)*.
2. Add any stock or uploaded songs to the menu pool.
3. Removing the last song from **Menu Music** automatically restores the stock SSF2 menu theme.

### Quick Mute Shortcut
Press **`Ctrl + Shift + M`** anytime in-game to mute or unmute My Jukebox background music immediately.

---

## Using the Music Bar in Mod Manager

The music bar in the **top-left corner** of Mod Manager (and the 🎵 icon on the right sidebar when inside other pages) stays connected to **My Jukebox**:

- **Play, pause, skip, scrub, loop, change volume, or pick any song** straight from the launcher.
- **Sync music with the game** *(in [Settings](settings-and-updates.md))*: While SSF2 Shell is open, the launcher player stays silent and mirrors whatever is playing in-game. Picking a track in Mod Manager switches the in-game track live and displays the song title banner without doubling up audio.
- **Pause music when the game launches** *(in [Settings](settings-and-updates.md))*: Automatically pauses the launcher player when SSF2 starts.

:::details Troubleshooting My Jukebox

- **My uploaded song isn’t playing on a stage:** Remember to open **`By Stage`**, pick the stage, and turn the track on / raise its frequency slider.
- **Audio plays twice (both launcher and game):** Open **Settings** in Mod Manager and check **Sync music with the game** (or **Pause music when the game launches**).
- **Camera Background didn’t change the music (or vice versa):** By design, **My Jukebox** music and **Stage/Camera Backgrounds** are independent — changing a stage’s background keeps your music choice untouched.
- **Where are my uploaded songs and playlists stored?** Uploaded MP3s and playlists are stored under `SSF2 Shell\expansions\user\` so updates never wipe them.

:::
