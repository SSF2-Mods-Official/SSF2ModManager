---
title: Install & Setup
summary: Complete zero-to-playing guide — download, unzip, bypass Windows SmartScreen, understand your folders, and keep everything updated automatically.
order: 10
---

**SSF2 Mod Manager** is an all-in-one desktop launcher bundled with **SSF2 Shell** — a modded version of *Super Smash Flash 2* (Beta 1.4.0.1) that lets you install extra characters, stages, buddies, costumes, music, events, and quality-of-life features in one click. You do **not** need Adobe Flash, coding skills, or any separate game download to get started.

> ⚠️ **Upgrading from an older build (prior to v1.0)?**
> Delete your old Mod Manager folder and download a fresh **v1.0+** release instead — older pre-v1.0 builds cannot update in place to v1.0.

---

## Part 1: Overview & Folder Breakdown

When you unzip Mod Manager, everything lives cleanly inside one portable folder — nothing is scattered across Windows or `Program Files`.

![Annotated Mod Manager home screen showing every main button](../_images/m-mm-home.png)

### What’s Inside Your Extracted Folder

| File / Folder | What it does |
| --- | --- |
| **`SSF2ModManager.exe`** | The main launcher app you double-click to play, download mods, manage mods, or make mods. |
| **`Check for Updates.exe`** | Standalone updater that downloads only the files that changed (no Git or GitHub login required) while keeping all your mods and settings safe. |
| **`SSF2 Shell\`** | The ready-to-play modded SSF2 game (`SSF2.exe`, `data\`, and `expansions\`). |
| **`SSF2 Shell\expansions\`** | Stores every character, stage, buddy, event, voice alt, intro, and stage background you install. |
| **`SSF2 Shell\expansions\user\`** | Stores your personal SSF2 Shell save data (custom costumes, controller profiles, My Jukebox songs/playlists, CSS/SSS layouts). |
| **`Next2Flash\`** | Bundled compiler/decompiler toolchain used automatically by **Make Mods** (you never have to install Java or Flex manually just to use Mod Manager). |
| **`%AppData%\SSF2ModManager\`** | Stores launcher preferences (chosen theme, window background, update channel). |

---

## Part 2: Step-by-Step How-To Guides

### How Do I Install and Launch Mod Manager for the First Time?

1. **Download the latest build:** Go to [SSF2-Mod-Manager-Build Releases](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/releases/latest) and download the latest `.zip` file under **Assets**.
2. **Unzip the ENTIRE folder properly:**
   - Right-click the downloaded `.zip` file in File Explorer → click **Extract All…**.
   - Choose a normal, easy-to-find location such as **`Desktop\SSF2 Mod Manager`** or **`Documents\SSF2 Mod Manager`**.
   - *Important:* Never double-click `SSF2ModManager.exe` from inside the `.zip` preview window, and never extract into `C:\Program Files` (Windows blocks apps from writing mods there).
3. **Open `SSF2ModManager.exe`:**
   - Open your newly extracted folder and double-click **`SSF2ModManager.exe`**.
   - If Windows displays a blue **"Windows protected your PC"** SmartScreen warning, click **`More info`** → **`Run anyway`**. *(This happens because community Windows apps aren’t signed with a paid corporate certificate.)*
4. **Launch SSF2 Shell or grab your first mods:**
   - Click **`Play`** (**③** above) to launch **SSF2 Shell** right away, OR click **`Download Mods`** (**④** above) to browse and install characters, stages, and buddies in one click!

---

### How Do I Keep Mod Manager & SSF2 Shell Updated?

1. Open **Settings** by clicking the **⚙️ gear icon** on the right sidebar (click **`Expand`** at the bottom-right if you want text labels next to every icon).

![Expanded right sidebar showing Settings and all utility buttons](../_images/m-mm-sidebar.png)

2. Scroll down to **Updates & Music** and leave **`Update Mod Manager / Shell automatically`** checked (callout **①** below).
3. *(Optional)* Also check **`Auto-update installed GameBanana mods`** if you want Mod Manager to automatically download newer versions of GameBanana mods you installed.

![Settings Updates & Music section highlighting automatic update checkboxes](../_images/m-mm-settings-mid.png)

4. **Manual update anytime:** Double-click **`Check for Updates.exe`** inside your Mod Manager folder — or open **Settings → Advanced → `Check for Updates`** (callout **②** below). Close `SSF2.exe` first so no game files are locked.

![Settings Advanced section highlighting the Check for Updates button and Update channel](../_images/m-mm-settings-channel.png)

---

### Where Should I Go Next?

| What you want to do next | Step-by-step guide |
| --- | --- |
| Learn every button on the home screen & drag-and-drop | [Tour of Mod Manager](launcher-overview.md) |
| Download your first characters, stages, and packs | [How to Download & Play Mods](download-mods.md) |
| Turn mods on/off, stack Echo fighters, or edit Voice Alts | [Manage Mods](manage-mods.md) |
| Explore everything SSF2 Shell adds inside the game | [In-Game Mod Menu & Built-in Mods](in-game-features.md) |
| Look up a hotkey or fix a problem | [Hotkeys, FAQ & Troubleshooting](shortcuts-and-faq.md) |

:::details Troubleshooting Install & Startup Issues

- **Windows Defender / Antivirus quarantined a file:** Open Windows Security → Virus & threat protection → Protection history, restore the file, and add your extracted Mod Manager folder as an **Exclusion**, then run `Check for Updates.exe`.
- **"Could not find SSF2 Shell" error:** Make sure you extracted the **entire** `.zip` so the `SSF2 Shell` folder sits right next to `SSF2ModManager.exe`. If you moved `SSF2 Shell` elsewhere, point Mod Manager to it under **Settings → Advanced → `SSF2 Shell folder` → `Change`**.
- **Game opens and immediately closes:** Click **`Debug`** (**⑧** on the home screen) to launch SSF2 with the live **Log** window open, click **`Copy all`**, and share the log in [Discord](discord.md) or [GitHub Issues](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/issues).

:::
