---
title: "SSF2 Beta Mod Manager & Shell v1.0"
date: "2026-12-25"
author: "SSF2 Mods"
excerpt: "Plug-and-play public release! Modern Check for Updates, GPU 1x/2x fullscreen upscaling, Match Recorder, Voices Plus, Full Stage backgrounds, CSS/SSS Editor polish, RoA/Crusade stage porting, and streamlined Mod Manager UI."
featured_image: "hero.svg"
tags:
  - release
  - shell
draft: false
---

![SSF2 Beta Mod Manager & Shell v1.0](hero.svg)

### Plug-and-Play Release & Modern Updater

- **Ready-to-Play Download:** No more multi-step setup wizard — unzip the release folder, open **SSF2ModManager.exe**, and click **Play**.
- **Modern Check for Updates:** Rebuilt **Check for Updates.exe** with a sleek dark UI matching Mod Manager. Updates only the individual files that changed over public HTTPS (no Git or GitHub sign-in required), and in-app update checks hand off straight to it.
- **Cleaner Launcher & Settings:** Reorganized **Settings** into **Appearance**, **Updates & Music**, and a collapsed **Advanced** section (including a one-click **Developer Setup** for contributors), moved **Compress data folder (`.ssf`)** to the top of **Make Mods**, switched Mod Manager backgrounds to crisp Stage Select previews, and streamlined **Configure** to playable modes.
- **One-Click Debug Mode:** Clicking **Debug** launches SSF2 in debug mode with the live SSF2 log window open and automatically closes the log and exits debug mode when SSF2 closes.

### Performance & GPU Fullscreen Upscaling

- **GPU 1x (Speed) & GPU 2x (Quality):** Added native D3D11 RCAS fullscreen upscaling right inside SSF2's **Options → Quality → Fullscreen Quality** menu, with live switching, ESC to exit fullscreen, and automatic window-size restore.
- **Always-On In-Match Performance Boosts:** Crisp in-match rendering, cached fighter shadows, and static stage layer caching keep matches smooth in both Windowed and Fullscreen.

### In-Game Mod Menu, Recordings, Audio & Visuals

- **Reorganized Mod Menu & Recordings:** Cleaner Mod Menu hub with a dedicated **Recordings** section (quality, max saved recordings, `Ctrl+Shift+R` manual toggle) that automatically skips Training Mode and Attract Mode demos.
- **Voices Plus & Announcer / SFX Packs:** Added a one-click **Download Voices Plus** button under **Mod Menu → Announcer & SFX** with automatic Mod Manager handoff and full support for custom Announcer & SFX packs.
- **Full Stage Backgrounds & Spinning Jukebox Disc:** Toggle between **CAM BG** and **FULL STAGE** for both Menu Backgrounds and in-match Stage Backgrounds (unified into one steady full-screen layer), plus a live spinning album-art disc on **My Jukebox** buttons.
- **Bundled Intros (Random Pool):** Comes pre-loaded with custom intros set to the **Random** pool by default.

### Roster, Controllers, Stage Porting & Make Mods

- **CSS & Stage Select Editor Polish:** Fixed Page 2 icon dragging, locked custom layouts so dragging never reshuffles rows, and added a bright drop-side indicator bar in both CSS and Stage Select editors.
- **Controller Profiles & Auto-Tag:** Added **Auto-Tag: ON/OFF** on the Controls menu and fixed P1→P2 keyboard profile collisions.
- **Rivals of Aether & Crusade Stage Porting:** Expanded GML hazard/terrain physics (including Dig Dug support) and added automatic safety guards for unsupported stage hazards.
- **Make Mods & Workshop Upgrades:** Includes **Edit CSS Icon** (with inline drag/zoom), **Stage Backgrounds MEDIA picker**, direct launch into **Custom Colors** (Palette Maker), Echo fighter & bundled costume auto-detection, Event dependency warnings, and two-way Wiki links.

[v1.0 release](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/releases/latest)
