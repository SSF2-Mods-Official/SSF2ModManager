---
title: Match Recording (MP4)
summary: Follow-along walkthrough and reference to SSF2 Shell's built-in MP4 Match Recorder — auto-recording matches with 4K thumbnails, manual Ctrl+Shift+R recording, live Ctrl+Shift+Q quality switching, and smart auto-pruning without OBS.
order: 80
---

In vanilla SSF2 Beta, saving a video of a match requires setting up external capture software like OBS. **SSF2 Shell** includes a built-in **Match Recorder** that captures crisp **`.mp4` videos** (GPU H.264 video, AAC audio, and generated 4K thumbnails) automatically after every match or manually on demand with **`Ctrl + Shift + R`** — straight into `Documents\SSF2 Recordings\`.

> **MP4 Video vs. `.ssfrec` Replay:** Match Recordings are **real `.mp4` videos** ready for Discord, YouTube, or Twitter/X — they never desync even if you later update or uninstall mods! For tiny in-game input replays, see [Vault Replay Browser (.ssfrec)](vault-replays.md).

---

## Step-by-Step Guide

:::steps

:::step 1. Open `MATCH RECORDINGS` Inside the In-Game Mod Menu
![Annotated In-Game Mod Menu Hub highlighting MATCH RECORDINGS at bottom-left](../_images/m-shell-mod-menu-hub.png)

**Do this:** Inside SSF2 Shell, go to **Main Menu → `Options` → `MOD MENU` → `MATCH RECORDINGS`** (**④** bottom-left).

**You should see:** The **Match Recordings** screen opens displaying **`AUTO-RECORD MATCHES`**, **`RECORDING QUALITY`**, **`MAX RECORDINGS KEPT`**, **`OPEN RECORDINGS FOLDER`**, and the **`Ctrl + Shift + R`** shortcut hint.

:::stuck Do I need OBS or any external capture tool installed?
**Zero external tools!** SSF2 Shell handles GPU H.264 encoding, AAC audio, and thumbnail creation natively inside the game.
:::

:::step 2. Turn On `AUTO-RECORD MATCHES`, Pick Quality & Set Retention Limit
![Step guide highlighting AUTO-RECORD MATCHES ON, RECORDING QUALITY, MAX RECORDINGS KEPT, and OPEN RECORDINGS FOLDER](../_images/m-step-record-setup.png)

**Do this:** Click **`AUTO-RECORD MATCHES`** to flip it **`ON`**, pick your preferred **`RECORDING QUALITY`** (**`DISCORD`** for small fast uploads, **`HIGH`** for balanced crispness, or **`MAX (NATIVE)`** for YouTube editing), and set **`MAX RECORDINGS KEPT`** (for example, `10` auto-prunes older auto-recorded matches while keeping your latest 10!).

**You should see:** Every Versus and Solo match now records automatically from start to finish and saves a finished `.mp4` + 4K thumbnail straight into **`Documents\SSF2 Recordings\`**! *(Training Mode and Attract Mode demos are skipped automatically so your drive stays clean.)*

:::stuck Discord says my `.mp4` file is too large to upload!
Switch **`RECORDING QUALITY`** to **`DISCORD`** (or press **`Ctrl + Shift + Q`** anytime in-game until the banner reads **`Discord`**) for compact Discord-ready files.
:::

:::step 3. Manually Record Combos, Training Mode, or Menus (`Ctrl + Shift + R`)
![Annotated Match Recordings screen showing the Ctrl+Shift+R manual recording shortcut and folder button](../_images/m-shell-recordings.png)

**Do this:** In **Training Mode**, a **Vault Replay**, or any match/menu, press **`Ctrl + Shift + R`** to start recording manually, perform your combo or clip, and press **`Ctrl + Shift + R`** again to stop and save! Press **`Ctrl + Shift + Q`** anytime to cycle recording quality (**`Discord`** → **`High`** → **`Max`**) live without opening Options!

**You should see:** A clean **`Manual ...mp4`** file saves immediately into **`Documents\SSF2 Recordings\`** — and manual recordings are **never** deleted by **`MAX RECORDINGS KEPT`** auto-pruning!

:::stuck I turned Auto-Record ON, played Training Mode, and got no video!
Auto-Record intentionally skips Training Mode so hour-long labbing sessions don’t fill your hard drive. Just press **`Ctrl + Shift + R`** whenever you want to capture a Training Mode combo!
:::

:::step 4. Grab Your `.mp4` Videos & 4K Thumbnails (`OPEN RECORDINGS FOLDER`)
![Step guide highlighting OPEN RECORDINGS FOLDER on the Match Recordings screen](../_images/m-step-record-setup.png)

**Do this:** Click **`OPEN RECORDINGS FOLDER`** (**④**) inside **Match Recordings** (or browse directly to **`Documents\SSF2 Recordings\`** in Windows File Explorer).

**You should see:** All your finished `.mp4` videos ready to drag-and-drop into Discord or YouTube, plus auto-generated 4K thumbnails waiting inside **`Documents\SSF2 Recordings\Thumbnails\`**!

:::stuck Can I convert an old `.ssfrec` Vault Replay into an `.mp4` video?
Yes! Start playing any replay inside [Vault Replay Browser (.ssfrec)](vault-replays.md) and press **`Ctrl + Shift + R`** to capture it as a permanent `.mp4` video!
:::

:::

---

## Complete Visual Reference

### Match Recordings Screen — Every Option Explained

![Annotated Match Recordings screen showing AUTO-RECORD MATCHES toggle, RECORDING QUALITY selector, MAX RECORDINGS KEPT limit, OPEN RECORDINGS FOLDER button, and Ctrl+Shift+R shortcut hint](../_images/m-shell-recordings.png)

| Callout | Option / Control | What It Does |
| --- | --- | --- |
| **①** | **`AUTO-RECORD MATCHES: OFF / ON`** | When **`ON`**, SSF2 Shell automatically starts recording when a Versus/Solo match begins and saves the finished `.mp4` + thumbnail when the match ends! Automatically skips **Training Mode** and **Attract Mode** demos so your folder stays clean. |
| **②** | **`RECORDING QUALITY`** | Choose between three built-in presets:<br>• **`DISCORD`** — Compact file size for quick Discord uploads.<br>• **`HIGH`** — Balanced crisp quality and moderate file size.<br>• **`MAX (NATIVE)`** — Full native crispness for YouTube montages and editing. |
| **③** | **`MAX RECORDINGS KEPT`** | Controls automatic rolling cleanup for **auto-recorded** matches (e.g., `10` keeps your 10 most recent auto-recordings and prunes older ones, or set unlimited). **Manual recordings (`Manual ...mp4`) are never auto-pruned!** |
| **④** | **`OPEN RECORDINGS FOLDER`** | Opens **`Documents\SSF2 Recordings\`** immediately in Windows File Explorer (4K thumbnails live inside **`Documents\SSF2 Recordings\Thumbnails\`**). |
| **⑤** | **Keyboard Shortcuts** | **`Ctrl + Shift + R`** — Manually start or stop recording anytime (even in Training Mode or menus!).<br>**`Ctrl + Shift + Q`** — Cycle recording quality live (**`Discord`** → **`High`** → **`Max`**) with an on-screen confirmation banner. |

---

## More How-To Guides

- **Want the full setup bundle (Controls + GPU Fullscreen + Auto-Recording + Vault Replays)?** Follow [Perfect Your Setup: Controls, Crisp GPU Fullscreen & Auto-Recording](perfect-setup-and-recording.md).
- **Want to browse lightweight in-game `.ssfrec` input replays?** See [Vault Replay Browser (.ssfrec)](vault-replays.md).

:::details Troubleshooting Match Recording

- **I turned Auto-Record ON, played Training Mode, and got no video:** Auto-Record intentionally skips Training Mode and Attract Mode demos. Press **`Ctrl + Shift + R`** to manually start/stop recording inside Training Mode!
- **Where are the generated 4K thumbnails stored?** Look inside **`Documents\SSF2 Recordings\Thumbnails\`**.
- **My Discord upload says the video file is too big:** Switch **`RECORDING QUALITY`** to **`DISCORD`** (or press **`Ctrl + Shift + Q`** until it says `Discord`) for compact Discord-friendly `.mp4` files.
- **Recording on a low-end laptop causes slight slowdown:** Turn **`AUTO-RECORD MATCHES`** to **`OFF`** and use manual **`Ctrl + Shift + R`** only when capturing specific clips, and switch fullscreen to **`GPU 1x (Speed)`** in [Performance & GPU Fullscreen](performance-and-fullscreen.md).

:::
