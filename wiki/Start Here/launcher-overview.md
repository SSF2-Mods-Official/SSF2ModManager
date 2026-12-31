---
title: Tour of Mod Manager
summary: Visual walkthrough of every single home screen tile, expanded sidebar button, top-left music bar, drag-and-drop installing, and live log viewer.
order: 12
---

Before diving into modding, this guide shows you **every single button, panel, and shortcut** on the **SSF2 Beta Mod Manager** home screen so nothing ever feels hidden or confusing.

---

## Part 1: Overview & Complete Screen Breakdown

![Annotated Mod Manager home screen with numbered callouts 1 through 9](../_images/m-mm-home.png)

### Main Home Tiles (Callouts ①–⑧)

| # | Tile | What it does | Full Guide |
| --- | --- | --- | --- |
| **1** | **Music Bar** | Built-in mini music player synced with **My Jukebox**. Shows the track seek bar, scrolling song title, Prev / Play-Pause / Next / Loop buttons, song picker arrow (`⌄`), and volume slider. | [My Jukebox & Stage Playlists](music-player.md) |
| **2** | **Manage Mods** | Organizer for every installed mod: enable/disable, stack Echo fighters, frame CSS icons inline, edit Voice Alts, copy credits, remove mods, and quick-launch SSF2 Shell’s in-game editors. | [Manage Mods](manage-mods.md) |
| **3** | **Play** | Launches **SSF2 Shell** immediately. *(If **`Remember`** is checked inside Configure, Play boots straight into your saved preset instead of the Title Screen.)* | [Configure](configure.md) |
| **4** | **Download Mods** | Browse, search, paste URLs, queue batch downloads, or 1-Click install characters, stages, buddies, and packs from GameBanana, Archive, Crusade, MUGEN, and RoA Workshop. | [How to Download & Play Mods](download-mods.md) |
| **5** | **Make Mods** | Full workshop for creating characters, CSS icons, stages, buddies, costumes, events, custom music/intros/backgrounds, importing archives, and packaging mods to share. | [How to Start Making Mods](make-mods.md) |
| **6** | **Configure** | Skip the title screen and boot straight into Versus, Training, Classic / Peril Roulette, All-Star, Events, Stadium, Arena, Vault, or Online with custom rules and fighters. | [Configure](configure.md) |
| **7** | **Docs** | Opens this Wiki in your browser. | — |
| **8** | **Debug** | Launches SSF2 Shell in Adobe AIR debug mode and automatically opens the live **Log** window side-by-side. Closing SSF2 automatically exits debug mode and closes the log. | [Debug Mode, Logs & Hitbox Viewer](debug-and-hitboxes.md) |
| **9** | **Right Sidebar** | Always-accessible rail for News, Settings, Credits, Discord, Support, JPEXS, Open Log, version/channel label, and live clock. | See below |

---

### Right Sidebar Buttons (Callout ⑨)

Click the bottom arrow (`>`) on the right sidebar to expand full text labels anytime:

![Expanded right sidebar showing all text labels and the music bar](../_images/m-mm-sidebar.png)

| Button | What it opens |
| --- | --- |
| **🎵 Music** *(appears when you leave Home)* | Pops out the mini music player while you are inside Download Mods, Manage Mods, Settings, or Make Mods. |
| **News** | Release notes and update announcements synced from GitHub (same posts as [Changelog](changelog.md)). |
| **Settings** | Themes, launcher & menu backgrounds, clock format, auto-updates, music sync, update channels, and Developer Setup. See [Settings, Themes & Updates](settings-and-updates.md). |
| **Credits** | Credits for Mod Manager, SSF2 Shell, testers, and your installed community mods. |
| **Discord** | Opens the [SSF2 Mods Official Discord](discord.md) invite. |
| **Support** | Opens the optional support link. |
| **JPEXS** | Launches the bundled **JPEXS Free Flash Decompiler** (FFDec) for inspecting `.swf` files. |
| **Open log** | Opens the live **Log** window (`Mod Manager` and `SSF2` logs with filters and `Copy all`). |
| **`< Collapse` / `> Expand`** | Toggles between compact icon rail and full labels. |
| **Bottom Info (`v1.0` / `v1.0 (Exp) Build #` + Clock)** | Shows your exact version, whether you are on Stable or Experimental, and the live clock (12h AM/PM or 24h in Settings). |

---

## Part 2: Step-by-Step How-To Guides

### How Do I Install a Mod File by Drag-and-Drop?

You don’t have to hunt through menus to install a mod archive you already downloaded:

1. Open **Mod Manager** and keep its window visible on screen.
2. Open **File Explorer** and find your mod file or extracted mod folder.
   - **Supported file types:** `.ssfe`, `.zip`, `.rar`, `.7z`, `.swf`, `.ssf`, or any unpacked mod folder.
3. **Click, drag, and drop** the file (or multiple files at once!) directly onto the Mod Manager window.
4. Wait for the **"Scanning…"** overlay to finish — Mod Manager verifies `.ssfe` seals, installs every detected mod into `SSF2 Shell\expansions\`, and displays a confirmation box listing everything installed!

---

### How Do I Control Music From the Launcher?

1. Look at the **Music Bar** in the top-left corner of the Home screen (**①** in the first image — or click the **🎵** icon at the top of the right sidebar from any sub-page).
2. Click the **dropdown arrow (`⌄`)** on the right side of the music bar to pick any stock or uploaded song by name (you can type to jump to a song).
3. Drag the blue **seek dot** to scrub, use **Prev / Play-Pause / Next / Loop**, or click the **speaker/note icon** to pop open the vertical volume slider.
4. Click the **scrolling track title** itself to jump straight into music tools, or turn on **Sync music with the game** in [Settings](settings-and-updates.md) so picking a track in the launcher changes the song inside SSF2 Shell live!

---

### How Do I Open and Copy Logs for Help?

1. Click **`Open log`** on the right sidebar (or click **`Debug`** on the home screen to capture a live game session).
2. Use the bottom checkboxes (**①** below) to filter between **`Mod Manager`**, **`SSF2`**, **`SSF2 Errors only`**, and **`Only latest run`**.
3. Click **`Copy all`** (**②** below) to copy the clean log to your clipboard before opening a bug report on [GitHub Issues](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/issues).

![Annotated Log Window showing filters and Copy all button](../_images/m-mm-log-window.png)

> **Easter Egg:** Pressing **`F1`** while sitting on the Mod Manager Home screen starts the bouncing SSF2 logo screensaver (press any key or click anywhere to stop it).
