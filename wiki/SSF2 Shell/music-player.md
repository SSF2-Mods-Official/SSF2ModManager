---
title: My Jukebox & Stage Playlists
summary: Complete follow-along walkthrough and reference for SSF2 Shell's built-in music player — uploading custom MP3s with loop points, editing per-stage song weights, changing Menu Music, mid-match track swaps, and syncing Mod Manager's music bar.
order: 30
---

> **Quick Launch:** [Open My Jukebox in SSF2 Shell](ssf2mm://open/make-mods/music) · [Open Settings (Music Sync)](ssf2mm://open/settings)

In vanilla SSF2 Beta, every stage and menu plays fixed built-in songs unless you manually edit `.swf` data files. **My Jukebox** is SSF2 Shell’s built-in music player and playlist studio — letting you upload your own **`.mp3`** songs with optional loop points, set per-stage song frequency sliders, customize Menu Music, switch tracks mid-match, and sync cleanly with Mod Manager’s music bar with **zero external tools**.

---

## Step-by-Step Guide

:::steps

:::step 1. Open My Jukebox From Anywhere in SSF2 Shell
![Annotated Options screen showing the MY JUKEBOX button in the bottom SSF2 Shell row](../_images/m-shell-options.png)

**Do this:** Launch **SSF2 Shell** and press **`F3`** on your keyboard from any screen — or open **Options → `MY JUKEBOX`** (**②** in the bottom SSF2 Shell row), or click **[Open My Jukebox](ssf2mm://open/make-mods/music)** above!

**You should see:** The **My Jukebox** player opens with four top tabs (**`By Stage`**, **`By Series`**, **`Playlists`**, **`Search`**) and the playback transport bar along the bottom.

:::stuck Playing with a controller and no keyboard nearby?
Press **`Taunt + Grab`** together on any menu, or click **`MY JUKEBOX`** in the bottom-right corner of **Stage Select**.
:::

:::step 2. Upload Your Own `.mp3` Songs (With Optional Loop Points)
![Step guide highlighting Playlists -> Uploaded Songs and Menu Music tiles inside My Jukebox](../_images/m-step-jukebox-upload.png)

**Do this:** Click the **`Playlists`** tab at the top, open **`Uploaded Songs`**, and click **`Upload…`**. Select one or more **`.mp3`** files from your PC, confirm the **Song title** and **Artist / Game**, optionally type a **Loop point (`ms`)** so video-game tracks loop back smoothly after their intro, and save.

**You should see:** Your custom `.mp3` appears immediately inside **`Uploaded Songs`** (and in Mod Manager’s launcher music bar!) and plays cleanly when you click it.

:::stuck Uploaded my `.mp3` but don’t hear it during matches yet!
That’s normal — uploading puts the song into your library! Step 3 assigns it to the exact stage(s) you want.
:::

:::step 3. Assign Your MP3 to Any Stage & Set Frequency Sliders
![Step guide highlighting picking a stage on the left and adjusting track frequency weights in My Jukebox](../_images/m-step-jukebox-stage-weights.png)

**Do this:** Click the **`By Stage`** tab at the top, pick any vanilla, expansion, RoA, Crusade, or MUGEN stage on the left (for example, *Battlefield* or *Final Destination*), click **Add Song** to add your uploaded `.mp3`, and drag its **frequency slider** up. *(Slide it to max and pull other tracks to `0` to hear your song 100% of the time on that stage!)*

**You should see:** Your custom track appears in that stage’s playlist with its active weight bar — click **`← Close`** and your playlist saves automatically under `SSF2 Shell\expansions\user\`.

:::stuck Want a 1-second shortcut straight to any stage’s playlist later?
On **Stage Select**, hover directly over that stage tile and press **`Grab`** — My Jukebox jumps straight to *that exact stage’s* playlist!
:::

:::step 4. Replace the Main Menu Music
![Annotated My Jukebox Playlists view showing Uploaded Songs, Menu Music, + New, and Download from Online tiles](../_images/m-shell-jukebox-playlists.png)

**Do this:** Click the **`Playlists`** tab and open **`Menu Music`** *(also reachable via **Options → `MOD MENU` → `CHANGE MENU MUSIC`**)*. Add one or more stock or uploaded songs to the list, then click **`← Close`**.

**You should see:** Your chosen track(s) take over across SSF2 Shell’s menus immediately!

:::stuck How do I restore the original vanilla SSF2 menu theme?
Open **`Playlists` → `Menu Music`** and remove every song from the list — SSF2 Shell automatically restores the stock SSF2 menu theme when the list is empty.
:::

:::step 5. Swap Songs Mid-Match or Instant-Mute Anytime
![Annotated Stage Select bottom bar highlighting the MY JUKEBOX button on the right](../_images/m-shell-sss-bar.png)

**Do this:** During any match, press **Pause** and then press **`Taunt`** to open **My Jukebox** right over the paused fight, click any track, click **`← Close`**, and unpause. Anytime you want to mute or unmute Jukebox music instantly, press **`Ctrl + Shift + M`**.

**You should see:** Your new track starts playing live mid-match without quitting, and **`Ctrl + Shift + M`** toggles Jukebox music on/off immediately.

:::stuck Did your in-game music suddenly go silent?
You likely bumped **`Ctrl + Shift + M`** — press **`Ctrl + Shift + M`** again to unmute, and check the volume slider on the bottom My Jukebox bar.
:::

:::step 6. Prevent Double Audio & DJ Live From Mod Manager’s Sidebar
![Annotated Settings middle section showing Pause music when the game launches and Sync music with the game checkboxes](../_images/m-mm-settings-mid.png)

**Do this:** Open Mod Manager **[Settings](ssf2mm://open/settings)** → **Updates & Music**, and check **`Sync music with the game`** *(or **`Pause music when the game launches`** if you just want the launcher bar paused while playing)*. With **`Sync music with the game`** on, you can even pick tracks from Mod Manager’s **🎵 Music** bar while SSF2 Shell is running!

**You should see:** Mod Manager mutes its own playback whenever SSF2 Shell launches and mirrors the live in-game song cleanly — zero overlapping audio!

:::stuck Will Mod Manager updates ever erase my uploaded `.mp3` files?
Never — all custom tracks and stage playlists live inside `SSF2 Shell\expansions\user\`, which updates always preserve.
:::

:::

:::compare Step 1: Upload to Your Library (Playlists) | Step 2: Assign & Weight Per Stage (By Stage)
![My Jukebox Playlists tab with Uploaded Songs and Menu Music](../_images/m-shell-jukebox-playlists.png)
Upload `.mp3` files into **`Uploaded Songs`**, build **`Menu Music`**, browse **`Download from Online`**, or create custom playlists with **`+ New`**.
===
![My Jukebox By Stage tab with stage list and frequency sliders](../_images/m-shell-jukebox-bystage.png)
Pick any stage under **`By Stage`** and drag frequency sliders to control exactly how often each song plays during matches.
:::

---

## Complete Visual Reference

### All 6 Ways to Open My Jukebox & Shortcuts

| Where You Are | How to Open / Control My Jukebox |
| --- | --- |
| **Anywhere in SSF2 Shell** | Press **`F3`** to open **My Jukebox**; press **`Ctrl + Shift + M`** to mute/unmute instantly. |
| **Options Menu** | Go to **Options → `MY JUKEBOX`** — or **Options → `Sounds`**. |
| **Stage Select** | Click **`MY JUKEBOX`** (bottom-right) — **or** hover any stage and press **`Grab`** to open straight to *that stage’s* playlist! |
| **Any Menu (Controller/Keyboard)** | Press **`Taunt + Grab`** together. |
| **Paused Mid-Match** | Press **`Taunt`** to change songs mid-match. |
| **From Mod Manager** | Click **Manage Mods → `Open my jukebox`**, **Make Mods → `Manage music & stage playlists`**, or click the scrolling song title on Mod Manager’s music bar. |

---

### Inside My Jukebox — `Playlists` Tab Breakdown

![Annotated My Jukebox Playlists view showing top navigation tabs, Uploaded Songs / Menu Music / + New / Online Download tiles, Close & Help buttons, and bottom playback transport bar](../_images/m-shell-jukebox-playlists.png)

1. **① Top Navigation Tabs:** **`By Stage`** (per-stage pools & frequency sliders), **`By Series`** (browse by game franchise), **`Playlists`** (`Uploaded Songs`, `Menu Music`, `+ New`, `Download from Online`), and **`Search`** (find any track by title, game, or artist).
2. **② Playlist Tiles:** **`Uploaded Songs`** (custom `.mp3` files), **`Menu Music`** (menu soundtrack; empty restores default), **`+ New`** (custom playlists), and **`Download from Online`** (download additional tracks directly into your library).
3. **③ Top-Right Controls:** **`← Close`** returns cleanly to your previous screen; **`?`** shows quick in-game tips.
4. **④ Bottom Player & Transport Bar:** **Prev / Play-Pause / Next**, **Loop / Shuffle** toggle, live seek bar with timestamps, **spinning album-art disc** + track/artist readout, **Volume**, **Settings gear** (visualizers & player preferences), and **Expand (`^`)**.

---

### Inside My Jukebox — `By Stage` & Mod Manager Sidebar Sync

![Annotated My Jukebox By Stage view showing stage list, assigned tracks, frequency sliders, and add-song controls](../_images/m-shell-jukebox-bystage.png)

![Annotated Mod Manager right sidebar highlighting the Music Player panel and Settings sync](../_images/m-mm-sidebar.png)

- Click any vanilla, expansion, or ported stage (**①**), toggle assigned tracks on/off (**②**), and drag frequency sliders (**③**) to control exact match probabilities.
- In Mod Manager’s right sidebar, enable **`Sync music with the game`** under [Settings](settings-and-updates.md) to mirror live playback and switch in-game songs directly from the launcher!

---

## More How-To Guides

- **Want custom wallpapers, GIFs, or looping videos behind stages and menus too?** Follow [Put Any Wallpaper, GIF, Video, or Stage Behind Matches & Menus](custom-stage-and-menu-bg.md).
- **Want to borrow a song from a custom Camera Background stage?** On Stage Select, **hold `Shield` for 1 second** over the background stage!

:::details Troubleshooting My Jukebox

- **I uploaded an `.mp3`, why isn’t it playing during matches?** Uploading adds the track to **`Uploaded Songs`**. Open **`By Stage`**, pick the stage(s) you want, add the track, and raise its frequency slider.
- **I hear two songs playing at once (Mod Manager + SSF2 Shell):** Open Mod Manager **Settings → Updates & Music** and check **`Pause music when the game launches`** or **`Sync music with the game`**.
- **Changing my Stage/Camera Background didn’t change the music:** By design, music and backgrounds are independent! On Stage Select, **hold `Shield` for 1 second** over a background stage if you also want My Jukebox to borrow a song from that background stage.
- **Will Mod Manager updates wipe my uploaded MP3s or playlists?** No — everything saves in `SSF2 Shell\expansions\user\`, which updates keep untouched.

:::
