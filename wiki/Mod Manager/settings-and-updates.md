---
title: Settings, Themes & Updates
summary: Customize themes, launcher and menu backgrounds, clock format, music sync, automatic updates, update channels, and advanced paths.
order: 50
---

> **Quick Launch:** [Open Settings in Mod Manager](ssf2mm://open/settings)

![Mod Manager Settings screen](../_images/ui-settings.png)

Open **Settings** anytime by clicking the **⚙️ gear icon** on the right sidebar of Mod Manager. Settings are organized into three clean groups: **Appearance**, **Updates & Music**, and a collapsed **Advanced** section.

---

## Appearance

| Setting | What it does |
| --- | --- |
| **Theme** | Switch between Mod Manager’s built-in color themes (`theme-default`, `theme-dark`, `theme-light`, `theme-neon`, `theme-midnight`, `theme-forest`, `theme-friendly`, `theme-highcontrast`, `theme-pastel`, `theme-retro`, `theme-solarized`, `theme-sunset`, `theme-vampire`). Changes apply immediately. |
| **Menu background** | Picks which stage appears behind SSF2 Shell’s in-game menus (choose **`None`** to keep the stock SSF2 menu background). |
| **Use as Mod Manager background** | When checked, Mod Manager’s own launcher backdrop automatically matches your chosen in-game **Menu background** stage using its crisp Stage Select preview. |
| **Mod Manager background** + **`Upload`** *(shown when "Use as Mod Manager background" is unchecked)* | Pick a different stage preview, choose **`None`** for the SSF2 logo, or click **`Upload`** to use any custom **image, animated GIF, or video** (animated files loop automatically) behind the launcher window. |
| **Use AM/PM clock** | Checked shows 12-hour AM/PM time at the bottom of the right sidebar; unchecked shows 24-hour time. |

---

## Updates & Music

| Setting | What it does |
| --- | --- |
| **Update Mod Manager / Shell automatically** | Automatically checks for new Mod Manager and SSF2 Shell releases and hands off to **`Check for Updates.exe`** when an update is available. |
| **Auto-update installed GameBanana mods** | When **Download Mods** detects a newer GameBanana file for a mod you already installed, it downloads and updates it automatically without prompting. |
| **Pause music when the game launches** | Automatically pauses the Mod Manager music bar as soon as SSF2 Shell starts so you don't hear two songs at once. |
| **Sync music with the game** | While SSF2 Shell is open, the Mod Manager music bar stays silent and mirrors whatever is playing in-game (including menu/stage changes). Picking a song from the launcher bar switches the in-game track and pops up the in-game song title banner. |

---

## Advanced *(Collapsed by Default)*

Click **▸ Advanced** at the bottom of Settings to reveal power-user and contributor controls:

| Setting | What it does |
| --- | --- |
| **Update channel** + **`Check for Updates`** | Switch between **`Stable (Recommended)`** and **`Experimental (Early test builds)`**. Switching channels or clicking **`Check for Updates`** launches **`Check for Updates.exe`**. See [Experimental Update Channel](experimental-channel.md). |
| **SSF2 Shell folder** + **`Change`** | Shows the path to your `SSF2 Shell` directory. Click **`Change`** only if you moved your Shell folder or want to point Mod Manager at a separate Shell build. |
| **Next2Flash** + **`Change`** | Path to the bundled **Next2Flash** compiler/decompiler folder used by **Make Mods**. |
| **Download temp** + **`Open temp folder`** | Opens the temporary staging folder used for 1-Click downloads and archive extraction (automatically swept clean on launch). |
| **SSF2 Beta Mod Manager Developer Setup** (`Developer Setup` / `Wiki guide`) | One-click contributor setup that clones the 3 project repositories (`SSF2ModManager`, `SSF2 Shell Base`, `Next2Flash`), decompiles `engine2`, and provides one-click build buttons. See [Contributing & Developer Setup](developer-setup.md). |

:::details Troubleshooting Settings & Updates

- **My uploaded video/GIF background isn’t showing:** Make sure **Use as Mod Manager background** is **unchecked** so Mod Manager uses your custom upload instead of mirroring the in-game stage.
- **Check for Updates fails or says files are in use:** Close `SSF2.exe` (and any open JPEXS/Explorer windows inside `SSF2 Shell`) before running `Check for Updates.exe`.
- **I switched to Experimental and want to go back to Stable:** Open **Settings → Advanced → Update channel**, pick **`Stable (Recommended)`**, and let `Check for Updates.exe` switch your files back cleanly.

:::
