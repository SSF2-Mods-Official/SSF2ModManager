---
title: Install & Setup
summary: Download, unzip, and launch modded Super Smash Flash 2 in under a minute — plus updating and folder layout.
order: 10
---

**SSF2 Mod Manager** comes ready to play with **SSF2 Shell** — a modded version of *Super Smash Flash 2* (Beta 1.4.0.1) that lets you install new characters, stages, buddies, costumes, music, events, and quality-of-life mods in one click.

> ⚠️ **Upgrading from a version older than v1.0?**
> Delete your old Mod Manager files and download a fresh **v1.0+** build instead — pre-v1.0 builds cannot update in place to v1.0.

![Mod Manager home screen](../_images/Mod Manager Beta.png)

## Quick Start (4 Steps)

1. **Download:** Grab the latest `.zip` from [SSF2-Mod-Manager-Build Releases](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/releases/latest).
2. **Unzip:** Right-click the `.zip` file → **Extract All…** and extract it to a normal folder like `Desktop\SSF2 Mod Manager` or `Documents\SSF2 Mod Manager`.
   - *Do not run `SSF2ModManager.exe` from inside the `.zip` preview window, and avoid `Program Files` (Windows blocks writing mods there).*
3. **Open:** Double-click **`SSF2ModManager.exe`**.
   - If Windows shows a blue **"Windows protected your PC"** SmartScreen pop-up, click **More info** → **Run anyway**.
4. **Play or Download Mods:** Click **Play** to launch SSF2 Shell immediately, or click **Download Mods** to install characters, stages, buddies, and packs in one click.

## Your First 5 Minutes

Once Mod Manager is open, here are the best places to go next:

| Goal | Where to go |
| --- | --- |
| Learn what every button in the launcher does | [Tour of Mod Manager](launcher-overview.md) |
| Browse & install characters, stages, and packs | [Download Mods](download-mods.md) |
| Turn mods on/off, stack Echo fighters, or open in-game editors | [Manage Mods](manage-mods.md) |
| Explore what SSF2 Shell adds inside the game | [In-Game Mod Menu & Features](in-game-features.md) |
| See all hotkeys or fix a problem | [Hotkeys, FAQ & Troubleshooting](shortcuts-and-faq.md) |

## Keeping Mod Manager & SSF2 Shell Updated

You have two easy ways to stay up to date:

- **Automatic updates (recommended):** Open **Settings** (gear icon on the right sidebar) and keep **Update Mod Manager / Shell automatically** checked. When an update is ready, Mod Manager hands off to **`Check for Updates.exe`**.
- **Manual check:** Double-click **`Check for Updates.exe`** inside your Mod Manager folder anytime. It downloads only the individual files that changed over HTTPS — no Git or GitHub account required — while keeping your installed mods and settings intact.

> **Tip:** Want GameBanana mods you downloaded to update automatically too? Enable **Auto-update installed GameBanana mods** in [Settings, Themes & Updates](settings-and-updates.md).

## What’s Inside Your Folder

Knowing the basic folder layout helps when backing up mods or dropping in custom files:

| File / Folder | What it is |
| --- | --- |
| `SSF2ModManager.exe` | The main desktop launcher. |
| `Check for Updates.exe` | Standalone updater for Mod Manager and SSF2 Shell. |
| `SSF2 Shell\` | The modded SSF2 game folder (`SSF2.exe`, `data\`, `expansions\`). |
| `SSF2 Shell\expansions\` | Where your installed characters, stages, buddies, events, voice alts, intros, and stage backgrounds live. |
| `SSF2 Shell\expansions\user\` | Your saved SSF2 Shell user data (custom costumes, controller profiles, My Jukebox playlists, CSS/SSS layouts). |
| `Next2Flash\` | Bundled compiler/decompiler toolchain used by **Make Mods** (no manual Java/Flex setup needed). |
| `%AppData%\SSF2ModManager\` | Launcher settings, themes, and cache. |

:::details Troubleshooting Install & First Launch

- **"Windows protected your PC" (SmartScreen):** Click **More info** → **Run anyway**. This appears on new unsigned Windows apps.
- **Antivirus flags or deletes a file:** Add your extracted Mod Manager folder as an exclusion in Windows Security / your antivirus, then re-extract or run `Check for Updates.exe`.
- **"Could not find SSF2 Shell" message:** Make sure you extracted the entire `.zip` (not just the `.exe`) so the `SSF2 Shell` folder sits right next to `SSF2ModManager.exe`. You can also point Mod Manager to it under **Settings → Advanced → SSF2 Shell folder**.
- **Game won’t open or closes immediately:** Click **Debug** on the Mod Manager home screen to launch with the live **SSF2** log window open, then check [Hotkeys, FAQ & Troubleshooting](shortcuts-and-faq.md) or share the log in [Discord](discord.md).

:::
