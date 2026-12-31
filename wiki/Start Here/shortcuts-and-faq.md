---
title: Hotkeys, FAQ & Troubleshooting
summary: Every keyboard and controller shortcut in Mod Manager and SSF2 Shell, plus quick fixes for common issues.
order: 14
---

Keep this page handy for every shortcut in **SSF2 Mod Manager** and **SSF2 Shell**, plus fast fixes for the most common questions.

## Complete Hotkeys & Shortcuts Cheat Sheet

### Inside SSF2 Shell (In-Game)

| Where | Shortcut | What it does |
| --- | --- | --- |
| **Anywhere in-game** | **`Ctrl + F`** (or Maximize) | Enter or exit **Fullscreen** (uses GPU 1x / 2x upscaler if selected in Options → Quality). |
| **Fullscreen** | **`ESC`** | Cleanly exit Fullscreen back to your saved windowed size. |
| **Anywhere in-game** | **`F3`** | Open **My Jukebox** (music player & stage playlists). |
| **Anywhere in-game** | **`Ctrl + Shift + M`** | Mute / unmute **My Jukebox** background music. |
| **Anywhere in-game** | **`Ctrl + Shift + R`** | Manually start or stop **Match Recording** (MP4). |
| **Anywhere in-game** | **`Ctrl + Shift + Q`** | Cycle **Match Recording** quality (`Discord` → `High` → `Max`). |
| **Menus** | **`Taunt + Grab`** | Open **My Jukebox** from a menu. |
| **Paused in match** | **`Taunt`** | Open **My Jukebox** mid-match. |
| **Stage Select** | **`Grab`** (on a hovered stage) | Open **My Jukebox** straight to that stage’s playlist. |
| **Stage Select** | **`Shield`** (on a hovered stage) | Lock that stage’s **Camera Background** for the next match. *(Hold 1s to also pull a song from that stage; Shield again or Special clears.)* |
| **Stage Select** | **`Taunt + Shield`** (on a hovered stage) | Set that stage as your **Menu Background**. |
| **Stage Select** | **`SXP`** (or page arrows) | Cycle Stage Select pages when using multiple pages. |
| **Anywhere in-game** | **`F5`** | Toggle lazy debug / FPS counter overlay. |

### Inside SSF2 Mod Manager

| Where | Shortcut / Gesture | What it does |
| --- | --- | --- |
| **Launcher window** | **Drag & Drop** file/folder | Installs `.ssfe`, `.zip`, `.rar`, `.7z`, `.swf`, `.ssf`, or extracted mod folders directly. |
| **Home screen** | **`F1`** | Starts the bouncing logo screensaver (click or press any key to stop). |
| **Manage Mods → Characters** / **Import Review** / **Edit CSS Icon** | **Drag** on CSS icon | Pan / reposition the fighter portrait inside the CSS icon mask. |
| **Manage Mods → Characters** / **Import Review** / **Edit CSS Icon** | **Scroll wheel** on CSS icon | Zoom the fighter portrait in or out. |
| **Manage Mods → Characters** / **Import Review** | **Double-click** CSS icon | Reset CSS icon framing back to default. |
| **Edit CSS Icon** | **Double space (`  `)** in nameplate | Force a clean two-line nameplate break (e.g. `SUPER  SONIC`). |
| **Edit CSS Icon** | **`Shift` + Nudge arrow** | Nudge portrait position by 1 pixel instead of 4 pixels. |

---

## Frequently Asked Questions & Troubleshooting

:::details I installed a character or stage, why isn’t it showing up in-game?

1. **Check Manage Mods:** Open **Manage Mods → Characters** (or **Stages**) and make sure the **Enabled** checkbox is checked.
2. **Check Page 2 on CSS / Stage Select:** Expansion characters and stages past the first page appear on **Page 2+** — click the **`→`** arrow next to Random on CSS (or **`NEXT PAGE`** on Stage Select).
3. **Check Echo stacking:** If a character has **Echo** checked in **Manage Mods → Characters**, it is stacked inside its parent fighter’s CSS slot instead of getting its own icon.
4. **Add it in the Roster Editor:** Open **Manage Mods → Open character select editor** (or **Open stage select editor**), click **`+`** / **`ADD`**, and check if the fighter or stage is sitting on the bench waiting to be placed.
5. **Restart the game:** Mods installed or toggled while SSF2 Shell is already running take effect the next time you launch SSF2 Shell.

:::

:::details My character’s CSS icon looks zoomed in, cut off, or blank

- Go to **Manage Mods → Characters**, hover over that character’s icon, and **drag** to pan, **scroll** to zoom, or **double-click** to reset.
- For full control (custom PNG portrait, multi-line nameplate, horizontal flip, or applying a Beta base costume recolor), use **Make Mods → [Edit CSS Icon](edit-css-icon.md)**.

:::

:::details Why did a "Security Audit Warning" pop up when installing a mod?

Mod Manager scans `.swf` files for potentially risky ActionScript APIs before installing or launching them.
- If you downloaded the mod from a trusted creator and recognize why it was flagged (false positive), you can choose to proceed.
- If you aren’t sure where the file came from, click **Cancel** (recommended).

:::

:::details Why did a "Ported RoA Workshop Content" prompt appear?

Ported Rivals of Aether Workshop stages and buddies are tied to the PC where they were originally imported so shared builds don’t redistribute other creators' Workshop files without credit. The prompt lets you re-fetch those items cleanly from the original creators or remove unavailable entries. See [Porting RoA, Crusade, MUGEN & 0.9b Mods](porting-mods.md).

:::

:::details Do old SSF2 v0.9b mods work in SSF2 Shell?

Yes — SSF2 Shell includes the built-in **`0.9b characters and stages`** (`v09b`) compatibility mod so many classic v0.9b characters and stages can be imported and played in Beta. Some complex 0.9b mods with unusual scripts may still have quirks. See [Porting RoA, Crusade, MUGEN & 0.9b Mods](porting-mods.md).

:::

:::details GameBanana 1-Click install links don’t open Mod Manager

1. Open `SSF2ModManager.exe` at least once from its extracted folder so it registers the `ssf2mm://` protocol handler in Windows.
2. When your browser asks **"Open SSF2 Beta Mod Manager?"**, check **Always allow** and click **Open**.
3. As a fallback, copy any GameBanana mod URL and paste it straight into the search box inside [Download Mods](download-mods.md).

:::

:::details My custom MP3 music isn’t playing or doesn’t show on a stage

1. Make sure you uploaded an **`.mp3`** inside **My Jukebox** (other formats aren't accepted directly in the uploader).
2. Uploading adds the song to your library, **not** automatically to every stage — assign it to a stage playlist inside [My Jukebox](music-player.md).
3. Check that you didn’t accidentally mute BGM with **`Ctrl + Shift + M`**.
4. If music plays in both Mod Manager and the game at once, turn on **Sync music with the game** or **Pause music when the game launches** in [Settings](settings-and-updates.md).

:::

:::details Controller rumble isn’t vibrating or my controls reset

1. Open **Options → Controls** in-game and make sure the **Rumble** checkbox (next to **Tap Jump**) is checked for your player slot.
2. Save your controls under a **Profile / Nametag** so your keyboard or controller bindings (including Tap Jump, Auto-Dash, and D-Tap Dash) stick automatically. See [Controller Profiles, Nametags & Rumble](controls-nametags-rumble.md).
3. If Rumble is checked and nothing happens, your controller or its Windows driver isn’t exposing rumble to Adobe AIR.

:::

:::details Fullscreen feels laggy or looks blurry

Open **Options → Quality → Fullscreen Quality** inside SSF2 Shell and switch to:
- **`GPU 1x (Speed)`** for the fastest performance on older/integrated GPUs.
- **`GPU 2x (Quality)`** for the sharpest upscaled visuals.
Press **`Ctrl + F`** to enter fullscreen and **`ESC`** or **`Ctrl + F`** to exit cleanly. See [Performance & GPU Fullscreen](performance-and-fullscreen.md).

:::

:::details The game crashed or a mod threw an error — how do I get help?

1. Click **Debug** on the Mod Manager home screen to reproduce the issue with the live **SSF2** log window open.
2. Copy the error lines from the log (or open the log anytime via the 📄 **Open log** icon on the right sidebar).
3. Report Mod Manager / SSF2 Shell bugs on [GitHub Issues](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/issues) or ask in the [SSF2 Mods Official Discord](discord.md) with your log and the name of the mod you were using.

:::
