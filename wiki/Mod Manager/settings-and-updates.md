---
title: Settings, Themes & Updates
summary: Complete guide to Mod Manager themes, custom launcher image/GIF/video backgrounds, AM/PM clock, automatic updates, music sync, update channels, and advanced folder paths.
order: 50
---

> **Quick Launch:** [Open Settings in Mod Manager](ssf2mm://open/settings)

Open **Settings** anytime by clicking the **⚙️ gear icon** on the right sidebar of Mod Manager. Every preference is organized cleanly into three sections: **Appearance**, **Updates & Music**, and a collapsed **Advanced** section for update channels, folder paths, and contributor tools.

---

## Part 1: Overview & Complete Visual Breakdown

### Section 1 — Appearance (Themes, Backgrounds & Clock)

![Annotated Settings top section showing Theme selector, Menu background, Use as Mod Manager background, Upload custom background, and AM/PM clock](../_images/m-mm-settings-top.png)

| Callout / Control | What It Does |
| --- | --- |
| **① `Theme`** | Switches Mod Manager’s color theme immediately — choose from 13 built-in themes: `theme-default`, `theme-dark`, `theme-light`, `theme-neon`, `theme-midnight`, `theme-forest`, `theme-friendly`, `theme-highcontrast`, `theme-pastel`, `theme-retro`, `theme-solarized`, `theme-sunset`, and `theme-vampire`. |
| **② `Menu background`** | Picks which stage appears behind **SSF2 Shell’s** in-game menus (choose **`None`** for the stock SSF2 menu background). Syncs with the in-game [Menu Background](menu-background.md) picker! |
| **③ `Use as Mod Manager background`** | When **checked**, Mod Manager’s own launcher background mirrors your chosen in-game **Menu background** stage using its crisp Stage Select preview. |
| **④ `Mod Manager background` + `Upload`** *(shown when ③ is unchecked)* | Pick any stage preview, choose **`None`** for the clean SSF2 logo backdrop, or click **`Upload`** to set any custom **image (`.png`/`.jpg`), animated `.gif`, or looping video (`.mp4`/`.webm`)** behind Mod Manager! |
| **⑤ `Use AM/PM clock`** | Checked displays 12-hour `AM/PM` time at the bottom of the right sidebar; unchecked displays 24-hour time. |

---

### Section 2 — Updates & Music

![Annotated Settings middle section showing Auto-update Mod Manager/Shell, Auto-update GameBanana mods, Pause music on launch, and Sync music with game](../_images/m-mm-settings-mid.png)

| Callout / Control | What It Does |
| --- | --- |
| **① `Update Mod Manager / Shell automatically`** | Automatically checks for new Mod Manager and SSF2 Shell updates and runs **`Check for Updates.exe`** when a new release is ready. |
| **② `Auto-update installed GameBanana mods`** | When **Download Mods** spots a newer version of a GameBanana mod you already installed, Mod Manager downloads and updates it automatically without prompting. |
| **③ `Pause music when the game launches`** | Automatically pauses Mod Manager’s sidebar music player as soon as **SSF2 Shell** opens so you never hear two soundtracks overlapping. |
| **④ `Sync music with the game`** | While SSF2 Shell is running, the Mod Manager sidebar music player stays muted and mirrors the live in-game song (updating whenever menus or stages change). Clicking a track in the launcher bar switches the in-game track live and pops up the in-game song banner! |

---

### Section 3 — Advanced *(Collapsed by Default)*

Click **`▸ Advanced`** at the bottom of Settings to reveal update channels, folder paths, and developer tools:

![Annotated Settings Update Channel section showing Stable vs Experimental dropdown and Check for Updates button](../_images/m-mm-settings-channel.png)

![Annotated Settings Advanced paths showing SSF2 Shell folder, Next2Flash path, Download temp folder, and Developer Setup button](../_images/m-mm-settings-advanced.png)

| Control | What It Does |
| --- | --- |
| **`Update channel` + `Check for Updates`** | Switch between **`Stable (Recommended)`** and **`Experimental (Early test builds)`**. Switching channels or clicking **`Check for Updates`** runs **`Check for Updates.exe`**. See [Experimental Update Channel](experimental-channel.md). |
| **`SSF2 Shell folder` + `Change`** | Displays the active `SSF2 Shell` directory. Click **`Change`** only if you moved your Shell folder or want Mod Manager to manage a second Shell build. |
| **`Next2Flash` + `Change`** | Shows the bundled **Next2Flash** compiler/decompiler path used by **Make Mods**. |
| **`Download temp` + `Open temp folder`** | Opens the staging folder used for 1-Click downloads and archive extraction (cleaned automatically on launch). |
| **`SSF2 Beta Mod Manager Developer Setup`** (`Developer Setup` / `Wiki guide`) | One-click contributor setup that clones `SSF2ModManager`, `SSF2 Shell Base`, and `Next2Flash`, decompiles `engine2`, and exposes one-click build buttons. See [Contributing & Developer Setup](developer-setup.md). |

---

## Part 2: Step-by-Step How-To Guides

### How Do I Change Mod Manager’s Color Theme?

1. Click the **⚙️ gear icon** on the right sidebar to open **Settings**.
2. Click the **`Theme`** dropdown (**①** in the first image).
3. Pick any theme (for example, `theme-midnight`, `theme-neon`, `theme-light`, or `theme-highcontrast`).
4. The entire Mod Manager interface updates immediately — no restart required!

---

### How Do I Set a Custom Image, Animated GIF, or Video as My Launcher Background?

1. Open **Settings** (**⚙️**).
2. Make sure **`Use as Mod Manager background`** is **unchecked** — this unlocks the separate **Mod Manager background** controls and **`Upload`** button.

![Zoomed step showing Theme picker and unchecking Use as Mod Manager background to Upload custom GIF or video](../_images/m-step-custom-launcher-bg.png)

3. Click **`Upload`** and pick any image (`.png`, `.jpg`), animated `.gif`, or video (`.mp4`, `.webm`) from your PC.
4. Your custom background appears immediately behind the launcher and loops automatically if it’s a GIF or video!
5. *Want to go back to matching your in-game stage?* Just re-check **`Use as Mod Manager background`**.

---

### How Do I Sync the Launcher Music Bar with SSF2 Shell In-Game?

1. Open **Settings** (**⚙️**) and scroll to **Updates & Music**.
2. Check **`Sync music with the game`** (**④** in the second image).
3. Launch **SSF2 Shell** — the music bar on Mod Manager’s right sidebar now tracks whatever song is playing in-game without double-playing audio, and clicking any song in the sidebar changes the live in-game music on the fly!

---

### How Do I Manually Check for Updates (or Switch Update Channels)?

1. Close **SSF2 Shell** (`SSF2.exe`) first so no game files are locked.
2. Open **Settings** (**⚙️**), scroll down, and click **`▸ Advanced`** to expand it.
3. Click **`Check for Updates`** to run **`Check for Updates.exe`** immediately, or change **`Update channel`** between **`Stable (Recommended)`** and **`Experimental (Early test builds)`**.

![Zoomed step showing Update channel dropdown and Check for Updates button inside Settings Advanced](../_images/m-step-switch-channel.png)

4. See [Experimental Update Channel](experimental-channel.md) before opting into Experimental test builds.

:::details Troubleshooting Settings & Updates

- **My uploaded GIF/video background isn’t showing up:** Make sure **`Use as Mod Manager background`** is **unchecked**, otherwise Mod Manager overrides your upload with the in-game stage preview.
- **`Check for Updates` says files are in use:** Close `SSF2.exe` and any File Explorer / JPEXS windows opened inside `SSF2 Shell\`, then run **`Check for Updates`** again.
- **I moved my `SSF2 Shell` folder to another drive:** Open **Settings → `▸ Advanced` → `SSF2 Shell folder` → `Change`** and point it to the new `SSF2 Shell` folder.

:::
