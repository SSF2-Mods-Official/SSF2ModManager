---
title: Install & Setup
summary: Complete zero-to-playing guide — download, unzip, bypass Windows SmartScreen, understand your folders, and keep everything updated automatically.
order: 10
---

**SSF2 Mod Manager** is an all-in-one desktop launcher bundled with **SSF2 Shell** — a modded version of *Super Smash Flash 2* (Beta 1.4.0.1) that lets you install extra characters, stages, buddies, costumes, music, events, and quality-of-life features in one click. You do **not** need Adobe Flash, coding skills, or any separate game download to get started.

> ⚠️ **Upgrading from an older build (prior to v1.0)?**
> Delete your old Mod Manager folder and download a fresh **v1.0+** release instead — older pre-v1.0 builds cannot update in place to v1.0.

---

## Step-by-Step Guide

:::steps
:::step 1. Download & Extract the Complete Release Folder
![Annotated Mod Manager home screen showing every main button](../_images/m-mm-home.png)
**Do this:** Go to [SSF2-Mod-Manager-Build Releases](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/releases/latest) and download the latest `.zip` under **Assets**. Right-click the downloaded `.zip` in File Explorer → click **`Extract All…`** → extract to an easy-to-find folder like **`Desktop\SSF2 Mod Manager`** or **`Documents\SSF2 Mod Manager`**.
**You should see:** One clean portable folder containing `SSF2ModManager.exe`, `Check for Updates.exe`, `SSF2 Shell\`, and `Next2Flash\`.
:::stuck Stuck on this step?
Never double-click `SSF2ModManager.exe` from inside Windows' `.zip` preview window, and never extract into `C:\Program Files` (Windows blocks apps from writing mods there). Always use **Extract All…** into a normal user folder first!
:::
:::step 2. Launch `SSF2ModManager.exe` (Bypass SmartScreen Once)
![Annotated Mod Manager home screen highlighting Play and Download Mods tiles](../_images/m-mm-home.png)
**Do this:** Open your newly extracted folder and double-click **`SSF2ModManager.exe`**. If Windows shows a blue **"Windows protected your PC"** SmartScreen popup, click **`More info`** → **`Run anyway`**. *(This appears only because community Windows apps aren't signed with a paid corporate certificate.)*
**You should see:** The **SSF2 Beta Mod Manager** Home screen opens cleanly with **`Play`**, **`Download Mods`**, **`Manage Mods`**, **`Make Mods`**, **`Configure`**, **`Docs`**, and **`Debug`** tiles ready.
:::stuck Stuck on this step?
Windows Defender or your antivirus quarantined a file? Open **Windows Security → Virus & threat protection → Protection history**, restore the file, add your extracted Mod Manager folder as an **Exclusion**, and run **`Check for Updates.exe`**.
:::
:::step 3. Open Settings From the Right Sidebar
![Expanded right sidebar showing Settings and all utility buttons](../_images/m-mm-sidebar.png)
**Do this:** Click the **⚙️ gear icon** on the right sidebar to open **Settings** *(click **`> Expand`** at the bottom-right if you want full text labels beside every icon)*.
**You should see:** The **Settings** page opens with **Appearance**, **Updates & Music**, and a collapsed **`▸ Advanced`** section.
:::stuck Stuck on this step?
Want to jump straight into playing right away? You can click **`Play`** on the Home screen at any time to launch **SSF2 Shell**, or click **`Download Mods`** to grab your first characters and stages first!
:::
:::step 4. Confirm Auto-Updates Are Turned On
![Settings Updates & Music section highlighting automatic update checkboxes](../_images/m-mm-settings-mid.png)
**Do this:** Scroll to **Updates & Music** and leave **`Update Mod Manager / Shell automatically`** checked (**①**). *(Optional: also check **`Auto-update installed GameBanana mods`** so downloaded GameBanana mods update automatically too!)*
**You should see:** Mod Manager now automatically checks for new releases and runs **`Check for Updates.exe`** while keeping all of your mods and `SSF2 Shell\expansions\user\` save data completely safe.
:::stuck Stuck on this step?
Want to update manually anytime? Close `SSF2.exe` first so no game files are locked, then double-click **`Check for Updates.exe`** in your folder — or click **`Check for Updates`** inside **Settings → `▸ Advanced`**!
:::
:::step 5. Know Where Manual Updates & Update Channels Live
![Settings Advanced section highlighting the Check for Updates button and Update channel](../_images/m-mm-settings-channel.png)
**Do this:** Click **`▸ Advanced`** at the bottom of Settings to see **`Check for Updates`** and the **`Update channel`** dropdown (kept on **`Stable (Recommended)`** by default). Then click **`Home`** → **`Download Mods`** (to install your first mods) or **`Play`** to launch **SSF2 Shell**!
**You should see:** **SSF2 Shell** boots cleanly with your portable install ready for one-click mods, custom music, and in-game editors.
:::stuck Stuck on this step?
Game opens and immediately closes? Click **`Debug`** on the Home screen to launch with the live **Log** window open, click **`Copy all`**, and open a report on [GitHub Issues](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/issues).
:::
:::

---

## Complete Visual Reference

When you unzip Mod Manager, everything lives cleanly inside one portable folder — nothing is scattered across Windows or `Program Files`.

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

## More How-To Guides

### Where Should I Go Next?

| What you want to do next | Step-by-step guide |
| --- | --- |
| Follow a complete zero-to-modded bundle walkthrough | [Zero to Modded SSF2: Download, Fix Icons & Stack Echoes](first-mod-pack.md) |
| Learn every button on the home screen & drag-and-drop | [Tour of Mod Manager](launcher-overview.md) |
| Download your first characters, stages, and packs | [How to Download & Play Mods](download-mods.md) |
| Turn mods on/off, stack Echo fighters, or edit Voice Alts | [Manage Mods](manage-mods.md) |
| Explore everything SSF2 Shell adds inside the game | [In-Game Mod Menu & Built-in Mods](in-game-features.md) |
| Look up a hotkey or fix a problem | [Hotkeys, FAQ & Troubleshooting](shortcuts-and-faq.md) |

:::details Troubleshooting Install & Startup Issues

- **Windows Defender / Antivirus quarantined a file:** Open Windows Security → Virus & threat protection → Protection history, restore the file, and add your extracted Mod Manager folder as an **Exclusion**, then run `Check for Updates.exe`.
- **"Could not find SSF2 Shell" error:** Make sure you extracted the **entire** `.zip` so the `SSF2 Shell` folder sits right next to `SSF2ModManager.exe`. If you moved `SSF2 Shell` elsewhere, point Mod Manager to it under **Settings → Advanced → `SSF2 Shell folder` → `Change`**.
- **Game opens and immediately closes:** Click **`Debug`** (**⑧** on the home screen) to launch SSF2 with the live **Log** window open, click **`Copy all`**, and open a report on [GitHub Issues](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/issues).

:::
