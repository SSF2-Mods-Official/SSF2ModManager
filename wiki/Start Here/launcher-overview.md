---
title: Tour of Mod Manager
summary: A visual walkthrough of every tile, sidebar button, the music bar, and drag-and-drop installing on the home screen.
order: 12
---

Here is every part of the **SSF2 Beta Mod Manager** home screen so you know where everything lives at a glance.

![Annotated Mod Manager home screen](../_images/ui-launcher-annotated.png)

## Main Home Tiles

| # | Area | What it does |
| --- | --- | --- |
| **1** | **Music Bar** | Built-in mini music player synced with **My Jukebox**. Scrub the timeline, click the scrolling track title to jump to music tools, use Prev / Play-Pause / Next / Loop, pick any song from the dropdown arrow (`⌄`), or click the speaker icon for volume. See [My Jukebox & Stage Playlists](music-player.md). |
| **2** | **Manage Mods** | Turn installed mods on/off, stack Echo fighters, drag/zoom character CSS icons inline, edit Voice Alts, copy credits, or jump straight into the in-game CSS, Stage Select, and Jukebox editors. See [Manage Mods](manage-mods.md). |
| **3** | **Play** | Launches **SSF2 Shell** immediately. *(If **Remember** is checked in Configure, Play launches straight into your saved match preset instead of the title screen.)* |
| **4** | **Download Mods** | Browse GameBanana, archived community mods, Crusade stages, MUGEN stages, RoA stages, and RoA buddies — or paste links and queue batch downloads. See [Download Mods](download-mods.md). |
| **5** | **Make Mods** | The workshop hub for creating characters, stages, buddies, costumes, events, CSS icons, custom music/intros/backgrounds, importing archives, and packaging mods to share. See [How to Start Making Mods](make-mods.md). |
| **6** | **Configure** | Skip the title screen and boot straight into Versus, Training, Classic / Classic Plus, All-Star, Events, Stadium, Arena, or Online with pre-picked rules and fighters. See [Configure](configure.md). |
| **7** | **Docs** | Opens this Wiki. |
| **8** | **Debug** | Launches SSF2 Shell in debug mode and opens the live **SSF2** log window side-by-side. When you close SSF2, debug mode turns off and the log closes automatically. See [Debug Mode, Logs & Hitbox Viewer](debug-and-hitboxes.md). |
| **9** | **Right Sidebar** | Quick utility buttons, version label (`v1.0`), and live clock. Click the bottom arrow (`>`) to expand text labels. |

## Right Sidebar Icons (Top to Bottom)

| Icon | Name | What it opens |
| --- | --- | --- |
| 🎵 *(when away from Home)* | **Music** | Pops out the mini music player while you are inside another page (Download Mods, Manage Mods, etc.). |
| 📰 | **News** | Release notes and announcements synced from GitHub (same posts as [Changelog](changelog.md)). |
| ⚙️ | **Settings** | Themes, launcher & menu backgrounds, update settings, music sync, and the collapsed **Advanced** section. See [Settings, Themes & Updates](settings-and-updates.md). |
| 👥 | **Credits** | Credits for Mod Manager, SSF2 Shell, testers, and your installed mods. |
| 💬 | **Discord** | Opens the [SSF2 Mods Official Discord](discord.md) invite. |
| ☕ | **Support** | Opens the optional support / buy-a-coffee link. |
| ⚡ | **JPEXS** | Opens the bundled **JPEXS Free Flash Decompiler** (FFDec) for inspecting `.swf` files. |
| 📄 | **Open log** | Opens the launcher & game log viewer window (`LauncherLogWindow`). |
| `>` | **Expand** | Toggles between compact icon rail and full icon + text labels. |

## Drag & Drop Mod Installing

You don't even have to open **Import a Mod Pack** to install a file you downloaded manually:

1. Drag any supported file or extracted mod folder straight from File Explorer onto the **Mod Manager window** and drop it.
2. **Supported drop types:** `.ssfe`, `.zip`, `.rar`, `.7z`, `.swf`, `.ssf`, or any unpacked mod folder.
3. Mod Manager automatically scans the file, verifies `.ssfe` packages, installs the mod(s), and reports what was installed.

> **Fun tip:** On the Home screen, pressing **`F1`** starts the bouncing SSF2 logo screensaver (press any key or click to stop it).
