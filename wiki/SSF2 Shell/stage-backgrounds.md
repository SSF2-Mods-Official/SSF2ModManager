---
title: Stage & Camera Backgrounds
summary: Complete guide to swapping the moving backdrop behind any stage in SSF2 Shell using another stage's CAM BG or FULL STAGE, Space BG, or any custom PNG, JPG, GIF, MP4, FLV, or SWF media file.
order: 50
---

> **Quick Launch:** [Open Stage Background Folder in Mod Manager](ssf2mm://open/make-mods/stage-background)

In vanilla SSF2 Beta, every stage is locked to its own hardcoded background. **SSF2 Shell** lets you swap the background behind *any* stage right from Stage Select — borrowing another stage’s animated sky/camera backdrop, using SSF2’s Space backdrop, or dropping in any custom **image, animated GIF, MP4/FLV video, or Flash SWF** with zero Flash editing.

---

## Part 1: Overview & Complete Visual Breakdown

### Step 1 — The Stage Select Bottom Bar

![Annotated Stage Select bottom bar showing SET STAGE BG on the bottom-left, Page arrows, and MY JUKEBOX](../_images/m-shell-sss-bar.png)

Look at the bottom-left corner of **Stage Select**: **`SET STAGE BG`** (**①**) is your entry point to all stage background overrides.

---

### Step 2 — The `SET STAGE BG` Overlay Controls

Clicking **`SET STAGE BG`** turns Stage Select into background-picking mode with a dedicated bottom toolbar:

![Annotated Stage Select in SET STAGE BG mode showing the prompt, CANCEL BG, SPACE BG, MEDIA, and CAM BG | FULL STAGE toggle](../_images/m-shell-stage-bg-popup.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`> Pick a stage to use as background`** | Confirms you are currently choosing the *backdrop* (not the playable stage yet). Click any vanilla or expansion stage tile to borrow its background! |
| **②** | **`CANCEL BG`** | Exits background-picking mode or clears an active custom stage background override. |
| **③** | **`SPACE BG`** | Puts SSF2’s animated menu **Space** backdrop behind your match for the current session. |
| **④** | **`MEDIA`** | Opens the **Stage Background Media** browser to pick any custom `.png`, `.jpg`, `.jpeg`, `.gif`, `.mp4`, `.flv`, or `.swf` file! |
| **⑤** | **`CAM BG` \| `FULL STAGE`** | Controls *which layers* are borrowed when you pick another stage:<br>• **`CAM BG`** — Uses only that stage’s sky / moving camera backdrop layers.<br>• **`FULL STAGE`** — Shows all stage layers unified into one steady full-screen background. |

---

### Step 3 — The `Stage Background Media` Modal

Clicking **`MEDIA`** (**④** above) opens your custom media library:

![Annotated Stage Background Media modal showing file grid, BROWSE button, CLEAR BG, CLOSE, and PREV/NEXT pagination](../_images/m-shell-stage-bg-media.png)

| Callout | Button | What It Does |
| --- | --- | --- |
| **①** | **Media File Grid** | Shows every image, GIF, video, and SWF inside `<SSF2 Shell>\expansions\stage_backgrounds\`. Click any tile to lock it as your backdrop! |
| **②** | **`BROWSE…`** | Opens a Windows file picker so you can select any `.png`, `.jpg`, `.jpeg`, `.gif`, `.mp4`, `.flv`, or `.swf` anywhere on your PC — SSF2 Shell copies it automatically into `stage_backgrounds\`! |
| **③** | **`CLEAR BG`** | Removes any active custom media background and restores normal stage backgrounds. |
| **④** | **`CLOSE`** | Closes the media modal back to Stage Select. |
| **⑤** | **`PREV` / `NEXT`** | Flips through pages if you have lots of saved background media files. |

---

### Fast Controller & Keyboard Shortcuts (No Mouse Needed!)

- **Lock another stage’s Camera Background:** Hover over any stage on Stage Select and press **`Shield`**.
- **Lock background AND borrow a song from that stage:** Hover over the stage and **hold `Shield` for 1 second** — **My Jukebox** also pulls a track from that background stage!
- **Clear locked background:** Press **`Shield`** again (or press **`Special`**).

---

### Online Sync & Custom Events

- **Online Matches:** In SSF2 Shell Online rooms, the **host’s** selected Camera Background syncs automatically to guests so everyone sees the same stage backdrop, while each player’s **My Jukebox** soundtrack stays independent.
- **Custom Events:** You can permanently bake a stage or custom media background into any custom Event using [Make a New Event](add-event.md).

---

## Part 2: Step-by-Step How-To Guides

### How Do I Play on Final Destination with Pokémon Colosseum’s (or Any Stage’s) Moving Background?

1. Go to **Versus** or **Training** → **Stage Select**.
2. Click **`SET STAGE BG`** in the bottom-left corner (**①** in the first image).
3. Choose **`CAM BG`** (sky/camera layers only) or **`FULL STAGE`** (entire background scene) using the bottom-right toggle, then click the backdrop stage.

![Step guide highlighting CANCEL BG, SPACE BG, MEDIA, and the CAM BG | FULL STAGE toggle](../_images/m-step-stage-bg-cam.png)

4. Click **Pokémon Colosseum** (or any vanilla/expansion/MUGEN/RoA stage whose backdrop you want).
5. Now click **Final Destination** (the actual playable stage you want to fight on).
6. Your match loads on **Final Destination’s** exact platforms, ledges, and blastzones — with **Pokémon Colosseum’s** animated world moving behind you!

---

### How Do I Put a Custom Wallpaper, Animated GIF, or MP4 Video Behind Any Stage?

1. On **Stage Select**, click **`SET STAGE BG`** → **`MEDIA`** (**④** in the second image).
2. Click **`BROWSE…`** and select any `.png`, `.jpg`, `.jpeg`, `.gif`, `.mp4`, `.flv`, or `.swf` file on your computer.

![Step guide highlighting BROWSE..., CLEAR BG, and clicking any media tile in Stage Background Media](../_images/m-step-stage-bg-browse.png)

   - *(Alternatively, in Mod Manager click **Make Mods → `Open stage background folder`** and drop multiple files straight into `<SSF2 Shell>\expansions\stage_backgrounds\`.)*
3. Click your media file in the grid (**①** in the third image) to select it.
4. Click the stage you want to fight on — your custom image, looping GIF, or video plays live behind the stage during the entire match!

---

### How Do I Turn Off a Custom Stage Background and Go Back to Normal?

- Click **`SET STAGE BG`** → **`CANCEL BG`** (or **`MEDIA` → `CLEAR BG`**) on Stage Select — or simply press **`Shield`** / **`Special`** if you locked a stage via shortcut.

:::details Troubleshooting Stage & Camera Backgrounds

- **I changed the background, why didn’t the music change?** That’s intentional so you can mix visuals and music independently! To pull a song from the background stage too, **hold `Shield` for 1 second** on that stage, or pick any song via [My Jukebox](music-player.md).
- **My custom video or GIF doesn’t appear in `MEDIA`:** Verify it has a supported extension (`.png`, `.jpg`, `.jpeg`, `.gif`, `.mp4`, `.flv`, `.swf`) and was added either via **`BROWSE…`** or placed directly inside `<SSF2 Shell>\expansions\stage_backgrounds\`.
- **Want to change the *Main Menu* background instead?** See [Menu Backgrounds](menu-background.md).

:::
