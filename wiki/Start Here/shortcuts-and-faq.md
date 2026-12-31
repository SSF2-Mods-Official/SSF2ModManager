---
title: Hotkeys, FAQ & Troubleshooting
summary: Every verified keyboard and controller shortcut in Mod Manager and SSF2 Shell, plus step-by-step fixes for the most common problems.
order: 14
---

Bookmark this page for **every verified shortcut** in both **SSF2 Shell** and **SSF2 Mod Manager**, plus clear step-by-step fixes whenever something doesn't behave as expected.

---

## Part 1: Complete Verified Shortcuts Cheat Sheet

### Inside SSF2 Shell (In-Game)

| Where | Shortcut | What it does |
| --- | --- | --- |
| **Anywhere in-game** | **`Ctrl + F`** *(or Maximize)* | Enter or exit **Fullscreen** (uses GPU 1x / 2x upscaler if selected in Options → Quality → Advanced Settings). |
| **Fullscreen** | **`ESC`** | Cleanly exit Fullscreen back to your saved windowed size. |
| **Anywhere in-game** | **`F3`** | Open **My Jukebox** (music browser, MP3 uploader, and stage playlists). |
| **Anywhere in-game** | **`Ctrl + Shift + M`** | Mute / unmute **My Jukebox** background music immediately. |
| **Anywhere in-game** | **`Ctrl + Shift + R`** | Manually start or stop **Match Recording** (`.mp4`). |
| **Anywhere in-game** | **`Ctrl + Shift + Q`** | Cycle **Match Recording** quality (`Discord` → `High` → `Max`) with an on-screen banner. |
| **Menus** | **`Taunt + Grab`** | Open **My Jukebox** from menus. |
| **Paused in match** | **`Taunt`** | Open **My Jukebox** mid-match. |
| **Stage Select** | **`Grab`** *(hovering a stage)* | Open **My Jukebox** directly to that stage’s playlist. |
| **Stage Select** | **`Shield`** *(hovering a stage)* | Lock that stage’s **Camera Background** for the next match. *(Hold 1s to also pull a song from that stage; press Shield again or Special to clear.)* |
| **Stage Select** | **`Taunt + Shield`** *(hovering a stage)* | Set that stage as your **Menu Background**. |
| **Stage Select** | **`SXP`** *(or **`← PAGE →`**)* | Cycle through multiple Stage Select pages. |
| **Anywhere in-game** | **`F5`** | Toggle lazy debug / FPS counter overlay. |
| **Debug Mode only** | **`` ` ``** *(backtick / tilde)* | Open or close the in-game **Debug Console**. |

#### Visual Quick Reference: Stage Select & Character Select Controls

![Annotated Stage Select bottom bar showing SET STAGE BG, Page arrows, and My Jukebox](../_images/m-shell-sss-bar.png)

![Annotated Character Select screen showing Next Page arrow, CSS Editor +, Buddy +, and Nametag pencil](../_images/m-shell-css.png)

---

### Inside SSF2 Mod Manager (Desktop Launcher)

| Where | Shortcut / Gesture | What it does |
| --- | --- | --- |
| **Launcher window** | **Drag & Drop** file/folder | Installs `.ssfe`, `.zip`, `.rar`, `.7z`, `.swf`, `.ssf`, or unpacked mod folders directly. |
| **Home screen** | **`F1`** | Starts the bouncing SSF2 logo screensaver (click or press any key to stop). |
| **Manage Mods → Characters** / **Import Review** / **Edit CSS Icon** | **Left-click & drag** on CSS icon | Pan/reposition the portrait inside the CSS icon mask. |
| **Manage Mods → Characters** / **Import Review** / **Edit CSS Icon** | **Mouse wheel scroll** on CSS icon | Zoom the portrait in or out. |
| **Manage Mods → Characters** / **Import Review** | **Double-click** CSS icon | Reset framing back to default. |
| **Edit CSS Icon** | **Double space (`  `)** in nameplate | Force a clean two-line nameplate (e.g. `SUPER  SONIC`). |
| **Edit CSS Icon** | **`Shift` + Nudge arrow** | Nudge portrait position by **1 pixel** instead of 4 pixels. |

---

## Part 2: Step-by-Step Troubleshooting How-Tos

### How Do I Fix a Mod That Isn’t Showing Up In-Game?

1. **Restart SSF2 Shell:** If the game was already open while you installed or toggled a mod, close SSF2 Shell and click **`Play`** again.
2. **Verify it is Enabled:** Open [Manage Mods](manage-mods.md) → **Characters** (or **Stages / Events / Buddies**) and confirm the **`Enabled`** checkbox is checked.
3. **Check Page 2+:** Expansion characters and stages past Page 1 live on **Page 2+** — click the **`→`** arrow on CSS (**①** above) or **`← PAGE 1 →`** on Stage Select!
4. **Check if it is stacked as an Echo:** Inside **Manage Mods → Characters**, if **`Echo`** is checked on a character, it is stacked under its parent fighter’s CSS slot instead of getting its own icon.
5. **Check the Roster Editor bench:** Open **Manage Mods → `Open character select editor`** (or **`Open stage select editor`**) and click **`+`** / **`ADD`** to see if the mod is sitting on the bench waiting to be placed.

---

### How Do I Fix a Zoomed-In, Cut-Off, or Blank CSS Icon?

1. **Fast inline fix:** Open **Manage Mods → Characters**, hover your mouse directly over that fighter’s icon (**③** below), **drag** to move, **scroll** to zoom, or **double-click** to reset.
2. **Full custom fix:** Open **Make Mods → [Edit CSS Icon](edit-css-icon.md)** to swap the PNG portrait, add a two-line nameplate, flip horizontally, or apply a Beta base costume recolor.

![Annotated Manage Mods Characters list highlighting inline CSS icon drag/zoom](../_images/m-mm-manage-characters.png)

---

### More Common Questions & Quick Fixes

:::details Why did a "Security Audit Warning" pop up?

Mod Manager scans `.swf` files for potentially risky ActionScript APIs before installing or running them.
- If you downloaded the mod from a trusted creator and recognize a known false positive, you can choose to proceed.
- If you aren’t sure where the file came from, click **`Cancel`** (recommended).

:::

:::details Why did a "Ported RoA Workshop Content" prompt appear?

Ported Rivals of Aether Workshop stages and buddies are tied to the PC where they were originally imported so shared builds don’t redistribute other creators’ Workshop files without credit. Follow the prompt to re-fetch those items directly from original creators or remove unavailable ones. See [Porting Rivals of Aether](porting-roa.md).

:::

:::details Why aren’t GameBanana 1-Click Install links opening Mod Manager?

1. Launch `SSF2ModManager.exe` at least once from your extracted folder so Windows registers the `ssf2mm://` protocol.
2. When your browser asks **"Open SSF2 Beta Mod Manager?"**, check **Always allow** and click **Open**.
3. **Instant workaround:** Copy the GameBanana mod URL from your browser and paste it straight into the **Search** box inside [Download Mods](download-mods.md)!

:::

:::details Why isn’t my custom MP3 playing on a stage (or why do I hear two songs at once)?

- **Not playing on a stage:** Uploading an MP3 in **My Jukebox** adds it to your library — you still need to open **`By Stage`**, pick the stage, and enable that track / raise its frequency weight. Also make sure you didn’t mute BGM with **`Ctrl + Shift + M`**.
- **Two songs playing at once:** Open **Settings → Updates & Music** and check **`Sync music with the game`** or **`Pause music when the game launches`**.

:::

:::details Why isn’t Fullscreen crisp or smooth?

Open **Options → Quality → `ADVANCED SETTINGS`** inside SSF2 Shell and set **`Fullscreen Quality`** to **`GPU 1x (Speed)`** (fastest for laptops/integrated GPUs) or **`GPU 2x (Quality)`** (sharpest). Press **`Ctrl + F`** to enter fullscreen and **`ESC`** or **`Ctrl + F`** to exit cleanly. See [Performance & GPU Fullscreen](performance-and-fullscreen.md).

:::

:::details Why isn’t Controller Rumble vibrating or why did my controls reset?

- Open **Options → Controls** in SSF2 Shell, switch your device to your controller, and check the **`Rumble`** box. (If nothing vibrates while checked, your controller/driver isn't exposing rumble to Adobe AIR.)
- Create or select a **Profile** under **`Profiles`** in **Options → Controls** so all your bindings (and Tap Jump / Auto-Dash / D-Tap Dash) stay saved permanently. See [Controller Profiles, Nametags & Rumble](controls-nametags-rumble.md).

:::

:::details The game crashed or a mod threw an error — how do I report it?

1. Click **`Debug`** on the Mod Manager home screen and reproduce the issue.
2. In the live **Log** window, click **`Copy all`**.
3. Open a report with your log (plus your Mod Manager version/channel from the bottom-right corner and the mod name) on [GitHub Issues](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/issues) *(for Peptide-editor bugs, report on [Peptide GitHub Issues](https://github.com/otsono/Peptide/issues))*.

:::
