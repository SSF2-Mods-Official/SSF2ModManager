---
title: Stage & Camera Backgrounds
summary: Complete follow-along guide and reference to swapping the moving backdrop behind any stage in SSF2 Shell using another stage's CAM BG or FULL STAGE, Space BG, or any custom PNG, JPG, GIF, MP4, FLV, or SWF media file.
order: 50
---

> **Quick Launch:** [Open Stage Background Folder in Mod Manager](ssf2mm://open/make-mods/stage-background)

In vanilla SSF2 Beta, every stage is locked to its own hardcoded background. **SSF2 Shell** lets you swap the backdrop behind *any* stage right from Stage Select — borrowing another stage’s animated sky/camera backdrop (`CAM BG` or `FULL STAGE`), using SSF2’s Space backdrop, or dropping in any custom **image, animated GIF, MP4/FLV video, or Flash SWF** with zero Flash editing.

---

## Step-by-Step Guide

:::steps

:::step 1. Click `SET STAGE BG` on the Stage Select Bottom Bar
![Annotated Stage Select bottom bar showing SET STAGE BG on the bottom-left, Page arrows, and MY JUKEBOX](../_images/m-shell-sss-bar.png)

**Do this:** Go to **Versus** or **Training → Stage Select**, and click **`SET STAGE BG`** (**①**) in the bottom-left corner.

**You should see:** Stage Select switches into background-picking mode displaying **`> Pick a stage to use as background`**, **`CANCEL BG`**, **`SPACE BG`**, **`MEDIA`**, and the **`CAM BG | FULL STAGE`** toggle!

:::stuck Want a 1-second controller shortcut without clicking the bottom bar?
Simply hover over any stage on **Stage Select** and press **`Shield`** to lock its Camera Background (or **hold `Shield` for 1 second** to borrow a song from that stage in My Jukebox too!).
:::

:::step 2. Choose `CAM BG` vs. `FULL STAGE` & Pick Any Stage Backdrop
![Step guide highlighting CANCEL BG, SPACE BG, MEDIA, and the CAM BG | FULL STAGE toggle](../_images/m-step-stage-bg-cam.png)

**Do this:** Click the bottom-right **`CAM BG | FULL STAGE`** toggle (**⑤**) to choose whether to borrow only the sky/camera parallax layers (**`CAM BG`**) or the entire unified stage artwork (**`FULL STAGE`**), then click any vanilla, expansion, RoA, Crusade, or MUGEN stage tile (or click **`SPACE BG`** for SSF2’s animated Space backdrop).

**You should see:** Your chosen backdrop locks in cleanly — now click the actual playable stage you want to fight on (for example, *Final Destination* or *Battlefield*)!

:::stuck Want to put your own wallpaper, GIF, or MP4 video behind the stage instead?
Click **`MEDIA`** (**④**) on this toolbar and follow **Step 3**!
:::

:::step 3. Upload Any Custom Picture, GIF, MP4, FLV, or SWF (`MEDIA → BROWSE…`)
![Step guide highlighting BROWSE..., CLEAR BG, and clicking any media tile in Stage Background Media](../_images/m-step-stage-bg-browse.png)

**Do this:** Click **`MEDIA`** (**④**), click **`BROWSE…`** (**②**), and select any `.png`, `.jpg`, `.jpeg`, `.gif`, `.mp4`, `.flv`, or `.swf` file from your PC — then click its tile in the media grid (**①**) to lock it! *(You can also drop multiple files straight into `<SSF2 Shell>\expansions\stage_backgrounds\` via **[Open Stage Background Folder](ssf2mm://open/make-mods/stage-background)**.)*

**You should see:** SSF2 Shell copies your media into `stage_backgrounds\` automatically and locks it as your active stage backdrop!

:::stuck My video or GIF isn’t showing up in the MEDIA grid!
Double-check that the file has a supported extension (`.png`, `.jpg`, `.jpeg`, `.gif`, `.mp4`, `.flv`, `.swf`) and check additional pages using **`PREV` / `NEXT`** (**⑤**).
:::

:::step 4. Pick Your Playable Stage & Fight (or Reset Anytime with `CANCEL BG`)
![Annotated Stage Select in SET STAGE BG mode showing CANCEL BG and active backdrop controls](../_images/m-shell-stage-bg-popup.png)

**Do this:** Click the playable stage you want to fight on! Your match loads with that stage’s exact platforms, ledges, and blastzones in front of your custom moving backdrop — and in **Online** rooms, the host’s Camera Background even syncs automatically to guests! Whenever you want normal stage backgrounds back, click **`SET STAGE BG` → `CANCEL BG`** (or **`MEDIA` → `CLEAR BG`**, or press **`Shield`** / **`Special`**).

**You should see:** Smooth gameplay on your favorite competitive layout with a totally fresh sky, stage scene, GIF, or looping video behind you!

:::stuck Changing the background didn’t change the music!
That’s by design so you can mix visuals and music independently! To pull a song from the background stage too, **hold `Shield` for 1 second** over that stage on Stage Select, or pick any track in [My Jukebox](music-player.md).
:::

:::

:::compare CAM BG (Sky & Parallax Layers Only) | FULL STAGE (Complete Unified Stage Scene)
![Stage BG popup highlighting CAM BG mode for sky and distant camera parallax layers](../_images/w-cmp-cam-bg.png)
**`CAM BG`** borrows only the sky and distant moving camera layers — cleanest and easiest to read during fast matches!
===
![Stage BG popup highlighting FULL STAGE mode for the complete unified stage scene backdrop](../_images/w-cmp-full-stage.png)
**`FULL STAGE`** brings over the complete stage artwork unified into one steady full-screen backdrop — awesome for scenic RoA, Crusade, and MUGEN art!
:::

---

## Complete Visual Reference

### The `SET STAGE BG` Overlay Controls

![Annotated Stage Select in SET STAGE BG mode showing the prompt, CANCEL BG, SPACE BG, MEDIA, and CAM BG | FULL STAGE toggle](../_images/m-shell-stage-bg-popup.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`> Pick a stage to use as background`** | Confirms you are choosing the *backdrop* (not the playable stage yet). Click any vanilla or expansion stage tile to borrow its background! |
| **②** | **`CANCEL BG`** | Exits background-picking mode or clears an active custom stage background override. |
| **③** | **`SPACE BG`** | Puts SSF2’s animated menu **Space** backdrop behind your match for the current session. |
| **④** | **`MEDIA`** | Opens the **Stage Background Media** browser to pick any custom `.png`, `.jpg`, `.jpeg`, `.gif`, `.mp4`, `.flv`, or `.swf` file! |
| **⑤** | **`CAM BG` \| `FULL STAGE`** | Controls *which layers* are borrowed: **`CAM BG`** (sky/moving camera layers only) or **`FULL STAGE`** (all stage layers unified into one full-screen backdrop). |

---

### The `Stage Background Media` Modal

![Annotated Stage Background Media modal showing file grid, BROWSE button, CLEAR BG, CLOSE, and PREV/NEXT pagination](../_images/m-shell-stage-bg-media.png)

| Callout | Button | What It Does |
| --- | --- | --- |
| **①** | **Media File Grid** | Shows every image, GIF, video, and SWF inside `<SSF2 Shell>\expansions\stage_backgrounds\`. Click any tile to lock it as your backdrop! |
| **②** | **`BROWSE…`** | Opens a Windows file picker for any `.png`, `.jpg`, `.jpeg`, `.gif`, `.mp4`, `.flv`, or `.swf` — copied automatically into `stage_backgrounds\`! |
| **③** | **`CLEAR BG`** | Removes any active custom media background and restores normal stage backgrounds. |
| **④** | **`CLOSE`** | Closes the media modal back to Stage Select. |
| **⑤** | **`PREV` / `NEXT`** | Flips through pages when you have lots of saved background media files. |

---

### Fast Controller & Keyboard Shortcuts + Online & Events
- **Lock another stage’s Camera Background:** Hover any stage on Stage Select and press **`Shield`**.
- **Lock background AND borrow a song from that stage:** Hover the stage and **hold `Shield` for 1 second** — **My Jukebox** pulls a track from that background stage too!
- **Clear locked background:** Press **`Shield`** again (or press **`Special`**).
- **Online Sync:** In SSF2 Shell Online rooms, the **host’s** Camera Background syncs automatically to guests while each player’s **My Jukebox** soundtrack stays independent.
- **Custom Events:** Permanently bake a stage or custom media background into any custom Event using [Make a New Event](add-event.md).

---

## More How-To Guides

- **Want custom wallpapers, GIFs, or videos behind your *Main Menu* and *Mod Manager launcher* too?** Follow [Put Any Wallpaper, GIF, Video, or Stage Behind Matches & Menus](custom-stage-and-menu-bg.md) or [Menu Backgrounds](menu-background.md).

:::details Troubleshooting Stage & Camera Backgrounds

- **I changed the background, why didn’t the music change?** That’s intentional so you can mix visuals and music independently! To pull a song from the background stage too, **hold `Shield` for 1 second** on that stage, or pick any song via [My Jukebox](music-player.md).
- **My custom video or GIF doesn’t appear in `MEDIA`:** Verify it has a supported extension (`.png`, `.jpg`, `.jpeg`, `.gif`, `.mp4`, `.flv`, `.swf`) and was added via **`BROWSE…`** or placed directly inside `<SSF2 Shell>\expansions\stage_backgrounds\`.
- **Want to change the *Main Menu* background instead?** See [Menu Backgrounds](menu-background.md).

:::
