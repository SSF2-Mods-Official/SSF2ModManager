---
title: Manage Game Intros
summary: Switch between Single Intro, Random Pool, or Skip Intro, preview intros with real audio/video, and add custom MP4/FLV boot intros.
order: 60
---

> **Quick Launch:** [Open "Manage game intros" in Mod Manager](ssf2mm://open/make-mods/intros)

Vanilla SSF2 always plays the single Beta boot intro on launch. **SSF2 Shell** lets you choose any stock intro (**Beta**, **v0.9b**, **v0.8b**), skip the intro completely, shuffle a **Random Pool**, preview intros live, and add your own custom `.mp4` or `.flv` videos.

## Quick Start

1. Open **Options → `Mod Menu` → `Manage Game Intros`** in-game — *or* click **Make Mods → `Manage game intros`** in Mod Manager.
2. Pick a playback mode across the top (**`SINGLE INTRO`**, **`RANDOM POOL`**, or **`SKIP INTRO`**).
3. Select any intro on the left and use the buttons on the right to set it active, preview it, or upload new videos!

---

## Screen Overview — Every Button Explained

![Annotated Manage Game Intros screen inside SSF2 Shell](../_images/shell-mod-menu-intros-annotated.png)

### ① Playback Mode Tabs (Top)
- **`SINGLE INTRO`** — Always plays the one intro marked **`ACTIVE`** when SSF2 launches to the title screen.
- **`RANDOM POOL`** — Picks a random intro each launch from the intros you have toggled **On** in your pool. *(SSF2 Shell comes pre-loaded with community intros in the Random pool by default.)*
- **`SKIP INTRO`** — Skips the boot intro completely and goes straight to the title screen.

### ② Intro List (Left)
Lists all stock SSF2 intros (`Default (Beta)`, `SSF2 v0.9b`, `SSF2 v0.8b`) plus every custom intro stored in `SSF2 Shell\expansions\intros\`. In **Single Intro** mode, the chosen intro displays an **`ACTIVE`** badge; in **Random Pool** mode, toggle individual intros on or off for the shuffle pool.

### ③ Action Panel (Right)
- **`SET ACTIVE INTRO`** *(or pool toggle in Random Pool mode)* — Activates the selected intro (or includes/excludes it from the Random Pool).
- **`PREVIEW INTRO`** — Immediately plays the selected intro with real game video and audio, then returns cleanly to **Manage Game Intros** when it finishes or when you skip it.
- **`UPLOAD INTRO`** — Pick a custom video file from your PC to add to your intros library.
- **`OPEN INTROS FOLDER`** — Opens `SSF2 Shell\expansions\intros\` in File Explorer so you can drop in or remove `.flv` / `.mp4` files directly.

> **Tip:** You can also manage custom intro videos and check which intros are installed under **Manage Mods → Intros** in Mod Manager. Adding a video through Mod Manager automatically converts it into a game-compatible `.flv` using the bundled `ffmpeg`.
