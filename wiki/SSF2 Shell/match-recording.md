---
title: Match Recording (MP4)
summary: Complete guide to SSF2 Shell's built-in MP4 Match Recorder — auto-recording matches with 4K thumbnails, manual Ctrl+Shift+R recording, live Ctrl+Shift+Q quality switching, and smart auto-pruning without OBS.
order: 80
---

In vanilla SSF2 Beta, saving a video of a match requires setting up external capture software like OBS. **SSF2 Shell** includes a built-in **Match Recorder** that records crisp **`.mp4` videos** (with GPU H.264 video, AAC audio, and generated 4K thumbnails) automatically after every match or manually on demand — straight into `Documents\SSF2 Recordings\`.

> **MP4 Video vs. `.ssfrec` Replay:** Match Recordings are **real `.mp4` videos** you can drop straight onto Discord, YouTube, or Twitter/X — they never desync even if you later update or uninstall mods! If you instead want lightweight input replays inside the game, see [Vault Replay Browser (.ssfrec)](vault-replays.md).

---

## Part 1: Overview & Complete Visual Breakdown

### How to Open Match Recordings Settings

Go to **Main Menu → `Options` → `MOD MENU` → `MATCH RECORDINGS`** (**④** below):

![Annotated In-Game Mod Menu Hub highlighting MATCH RECORDINGS at bottom-left](../_images/m-shell-mod-menu-hub.png)

---

### Match Recordings Screen — Every Option Explained

![Annotated Match Recordings screen showing AUTO-RECORD MATCHES toggle, RECORDING QUALITY selector, MAX RECORDINGS KEPT limit, OPEN RECORDINGS FOLDER button, and Ctrl+Shift+R shortcut hint](../_images/m-shell-recordings.png)

| Callout | Option / Control | What It Does |
| --- | --- | --- |
| **①** | **`AUTO-RECORD MATCHES: OFF / ON`** | When **`ON`**, SSF2 Shell automatically starts recording when a Versus/Solo match begins and saves the finished `.mp4` + thumbnail when the match ends! Automatically skips **Training Mode** and **Attract Mode** demos so your folder stays clean. |
| **②** | **`RECORDING QUALITY`** | Choose between three built-in bitrate/resolution presets:<br>• **`DISCORD`** — Smaller file size optimized for quick Discord uploads.<br>• **`HIGH`** — Balanced crisp quality and moderate file size.<br>• **`MAX (NATIVE)`** — Full native crispness for YouTube montages and editing. |
| **③** | **`MAX RECORDINGS KEPT`** | Controls automatic rolling cleanup for **auto-recorded** matches (for example, `10` keeps your 10 most recent auto-recorded matches and automatically prunes older ones, or set unlimited). **Manual recordings (`Manual ...mp4`) are never auto-pruned!** |
| **④** | **`OPEN RECORDINGS FOLDER`** | Opens **`Documents\SSF2 Recordings\`** immediately in Windows File Explorer (thumbnails live inside **`Documents\SSF2 Recordings\Thumbnails\`**). |
| **⑤** | **Keyboard Shortcuts** | **`Ctrl + Shift + R`** — Manually start or stop a recording at any time (even in Training Mode or menus!).<br>**`Ctrl + Shift + Q`** — Cycle recording quality live (**`Discord`** → **`High`** → **`Max`**) with an on-screen confirmation banner. |

---

## Part 2: Step-by-Step How-To Guides

### How Do I Turn On Automatic Recording for All My Matches?

1. Inside SSF2 Shell, go to **Options → `MOD MENU` → `MATCH RECORDINGS`**.
2. Click **`AUTO-RECORD MATCHES`** (**①** above) to switch it from **`OFF`** to **`ON`**.
3. Click **`RECORDING QUALITY`** (**②**) to pick **`DISCORD`**, **`HIGH`**, or **`MAX (NATIVE)`**.
4. Set **`MAX RECORDINGS KEPT`** (**③**) to how many recent matches you want saved automatically (e.g., `10` or `25`) so your hard drive never fills up.
5. Play any match — as soon as the match finishes, your `.mp4` video and thumbnail are already waiting in **`Documents\SSF2 Recordings\`**!

---

### How Do I Manually Record a Training Mode Combo or Menu Clip?

Because Auto-Record intentionally skips Training Mode so your disk doesn’t fill with hour-long labbing files, use manual recording whenever you want to capture a combo:

1. Enter **Training Mode** (or any match/menu).
2. Press **`Ctrl + Shift + R`** — recording starts immediately!
3. Perform your combo or showcase.
4. Press **`Ctrl + Shift + R`** again to stop and save the `.mp4`.
5. Click **`OPEN RECORDINGS FOLDER`** inside **Match Recordings** (or open **`Documents\SSF2 Recordings\`**) — your file is saved with a **`Manual ...mp4`** prefix so auto-pruning will never delete it!

---

### How Do I Quickly Switch Recording Quality Without Leaving a Match?

1. At any time inside SSF2 Shell, press **`Ctrl + Shift + Q`**.
2. An on-screen confirmation banner pops up cycling through **`Discord`** → **`High`** → **`Max`**.
3. Your next recording immediately uses that quality preset!

:::details Troubleshooting Match Recording

- **I turned Auto-Record ON, played Training Mode, and got no video:** Auto-Record intentionally skips Training Mode and Attract Mode demos. Press **`Ctrl + Shift + R`** to manually start/stop recording inside Training Mode!
- **Where are the generated 4K thumbnails stored?** Look inside **`Documents\SSF2 Recordings\Thumbnails\`**.
- **My Discord upload says the video file is too big:** Switch **`RECORDING QUALITY`** to **`DISCORD`** (or press **`Ctrl + Shift + Q`** until it says `Discord`) for compact Discord-friendly `.mp4` files.
- **Want to browse `.ssfrec` input replays inside the game instead?** See [Vault Replay Browser (.ssfrec)](vault-replays.md).

:::
