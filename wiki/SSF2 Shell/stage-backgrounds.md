---
title: Stage & Camera Backgrounds
summary: Put another stage's moving backdrop (CAM BG or FULL STAGE), Space BG, or any custom PNG, JPG, GIF, MP4, FLV, or SWF behind any match.
order: 50
---

> **Quick Launch:** [Open Stage Background Folder in Mod Manager](ssf2mm://open/make-mods/stage-background)

In vanilla SSF2 Beta, every stage only shows its own built-in background. **SSF2 Shell** lets you swap the moving backdrop behind *any* stage in seconds — using another stage’s animated background, the menu Space backdrop, or any custom image, GIF, video, or SWF file with zero Flash editing.

## Quick Start

1. On **Stage Select**, click **`SET STAGE BG`** in the bottom-left corner *(or hover any stage and press **`Shield`**)*.
2. Pick another stage (choosing **`CAM BG`** or **`FULL STAGE`**), pick **`SPACE BG`**, or click **`MEDIA`** to choose a custom picture/video.
3. Click the actual stage you want to fight on — your match plays on that stage with your chosen backdrop behind it!

![Annotated Stage Select bar showing SET STAGE BG, Page arrows, and My Jukebox](../_images/shell-sss-annotated.png)

---

## Method 1: Use Another Stage’s Animated Background (`Camera Background`)

You can play on **Final Destination** with **Pokémon Colosseum’s** animated sky behind it — the stage geometry, blastzones, and music stay from the stage you fight on.

### Using the Stage Select Button (`SET STAGE BG`)
1. On **Stage Select**, click **`SET STAGE BG`** (bottom-left, **①** above).
2. Use the **`CAM BG` | `FULL STAGE`** toggle:
   - **`CAM BG`** — Uses only that stage’s sky / moving camera backdrop layers.
   - **`FULL STAGE`** — Shows all stage layers unified into one steady full-screen background.
3. Click the stage whose backdrop you want to borrow, then pick the stage you want to fight on.

### Using the Controller / Keyboard Shortcut (`Shield`)
- Hover over any stage on Stage Select and press **`Shield`** to lock its Camera Background for your next match.
- **Hold `Shield` for 1 second** if you also want **My Jukebox** to pull a song from that background stage.
- Press **`Shield`** again (or press **`Special`**) to clear the locked background.

### `SPACE BG`
Select **`SPACE BG`** inside the Stage BG picker to put SSF2’s animated menu space backdrop behind your match for the current session.

---

## Method 2: Use Any Custom Image, GIF, Video, or SWF (`MEDIA`)

No Flash, no pairing, and no config files required:

1. Open **Make Mods → `Open stage background folder`** in Mod Manager (this opens `<SSF2 Shell>\expansions\stage_backgrounds\`).
2. Drop any supported file into that folder:
   - **Images:** `.png`, `.jpg`, `.jpeg`, `.gif`
   - **Videos:** `.mp4`, `.flv`
   - **Flash animations:** `.swf`
3. In-game on **Stage Select**, click **`SET STAGE BG`** → **`MEDIA`** *(next to `SPACE BG`)*.
   - You can also click **`BROWSE…`** right inside the in-game popup to pick a file from anywhere on your PC and copy it straight into `stage_backgrounds` automatically!
4. Click your media file, then pick the stage you want to fight on.
5. Click **`CLEAR BG`** anytime inside the Stage BG menu to return to normal stage backgrounds.

---

## Online Matches & Custom Events

- **Online Matches:** In SSF2 Shell Online rooms, the **host’s** selected Camera Background is synced to guests automatically, while each player’s **My Jukebox** music stays independent.
- **Custom Events:** You can also pre-assign any stage or custom media background when creating an Event in [Make a New Event](add-event.md).

:::details Troubleshooting Stage & Camera Backgrounds

- **Changing the background didn't change the song:** That is intentional — music is controlled separately by [My Jukebox](music-player.md). Hold **`Shield` for 1 second** on a stage if you want to pull a song from that background stage too.
- **My custom MP4/GIF isn’t showing up in `MEDIA`:** Make sure the file is inside `<SSF2 Shell>\expansions\stage_backgrounds\` (or import it using the in-game **`BROWSE…`** button) and uses a supported extension (`.png`, `.jpg`, `.jpeg`, `.gif`, `.mp4`, `.flv`, `.swf`).

:::
