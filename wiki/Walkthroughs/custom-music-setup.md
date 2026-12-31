---
title: "Build Your Ultimate Soundtrack: Custom MP3s on Any Stage & Menu"
summary: Follow-along beginner walkthrough to upload your own MP3 songs with seamless loop points, customize per-stage song weights, change Menu Music, switch tracks mid-match, and sync Mod Manager's music bar.
order: 20
---

> **Quick Launch:** [Open My Jukebox in SSF2 Shell](ssf2mm://open/make-mods/music) · [Open Settings (Music Sync)](ssf2mm://open/settings)

### What You'll Build
Your own custom **SSF2 Shell** soundtrack from scratch: custom **`.mp3`** songs uploaded directly in-game with optional loop points, assigned to any stage at the exact frequency you want, a custom **Main Menu** playlist, instant mid-match track switching, and a synced Mod Manager music bar with zero overlapping audio.

### What You Need
- **Time:** ~4 minutes
- **External tools:** **0** (everything happens inside SSF2 Shell & Mod Manager — no Flash or `.swf` editing!)
- **Files:** 1 or more **`.mp3`** songs saved anywhere on your PC

---

## Step-by-Step Follow-Along

:::steps
:::step 1. Open My Jukebox From Anywhere in SSF2 Shell
![Annotated Options screen showing the MY JUKEBOX button in the bottom SSF2 Shell row](../_images/m-shell-options.png)
**Do this:** Launch **SSF2 Shell** and press **`F3`** on your keyboard from any screen — or open **Options → `MY JUKEBOX`** on the bottom SSF2 Shell row (or click the **Quick Launch** button above from Mod Manager).
**You should see:** The **My Jukebox** player opens with four top tabs (**`By Stage`**, **`By Series`**, **`Playlists`**, **`Search`**) and the playback bar along the bottom.
:::stuck Stuck on this step?
Playing with a controller and no keyboard nearby? Press **`Taunt + Grab`** together on any menu, or click **`MY JUKEBOX`** in the bottom-right corner of **Stage Select**.
:::
:::step 2. Upload Your Own MP3 Songs (With Optional Loop Points)
![Step guide highlighting Playlists -> Uploaded Songs and Menu Music tiles inside My Jukebox](../_images/m-step-jukebox-upload.png)
**Do this:** Click the **`Playlists`** tab at the top, open **`Uploaded Songs`**, and click **`Upload…`**. Select one or more **`.mp3`** files from your PC, confirm the **Song title** and **Artist / Game**, optionally type a **Loop point (`ms`)** so video-game tracks loop back smoothly after their intro, and save.
**You should see:** Your custom `.mp3` appears immediately inside **`Uploaded Songs`** and plays cleanly when you click it in the bottom transport bar.
:::stuck Stuck on this step?
Uploaded your `.mp3` but don't hear it during matches yet? That's normal — uploading adds the track to your library! Step 3 wires it onto the stage(s) you want.
:::
:::step 3. Assign Your MP3 to Any Stage & Set Frequency Sliders
![Step guide highlighting picking a stage on the left and adjusting track frequency weights in My Jukebox](../_images/m-step-jukebox-stage-weights.png)
**Do this:** Click the **`By Stage`** tab at the top, pick any vanilla, expansion, RoA, or Crusade stage on the left (for example, *Battlefield* or *Final Destination*), click **Add Song** to add your uploaded `.mp3`, and drag its **frequency slider** up. *(Want your custom song to play 100% of the time on that stage? Slide it to max and pull the other tracks down to `0`.)*
**You should see:** Your custom track appears in that stage's playlist with its active weight bar — click **`← Close`** and your playlist saves automatically to `SSF2 Shell\expansions\user\`.
:::stuck Stuck on this step?
Want a 1-second shortcut for any stage later? On **Stage Select**, hover directly over that stage tile and press **`Grab`** — My Jukebox jumps straight to *that exact stage's* playlist!
:::
:::step 4. Replace the Main Menu Music
![Annotated My Jukebox Playlists view showing Uploaded Songs, Menu Music, + New, and Download from Online tiles](../_images/m-shell-jukebox-playlists.png)
**Do this:** Click the **`Playlists`** tab and open **`Menu Music`** *(you can also reach this via **Options → `MOD MENU` → `CHANGE MENU MUSIC`**)*. Add one or more stock or uploaded songs to the list, then click **`← Close`**.
**You should see:** Your chosen song(s) take over immediately across SSF2 Shell's menus!
:::stuck Stuck on this step?
Want the original vanilla SSF2 menu theme back? Open **`Menu Music`** and remove every song from the list — SSF2 Shell automatically restores the stock theme when the list is empty.
:::
:::step 5. Swap Songs Mid-Match or Instant-Mute Anytime
![Annotated Stage Select bottom bar highlighting the MY JUKEBOX button on the right](../_images/m-shell-sss-bar.png)
**Do this:** During any match, press **Pause** and then press **`Taunt`** to open **My Jukebox** right over the paused fight, click any track, click **`← Close`**, and unpause. Anytime you want to mute or unmute Jukebox music instantly, press **`Ctrl + Shift + M`**.
**You should see:** Your new song starts playing mid-match without quitting, and **`Ctrl + Shift + M`** toggles Jukebox music on/off immediately.
:::stuck Stuck on this step?
Did your in-game music suddenly go silent? You likely bumped **`Ctrl + Shift + M`** — press **`Ctrl + Shift + M`** again to unmute, and check the volume slider on the bottom My Jukebox bar.
:::
:::step 6. Prevent Double Audio & Enable Live Launcher Sync
![Annotated Settings middle section showing Pause music when the game launches and Sync music with the game checkboxes](../_images/m-mm-settings-mid.png)
**Do this:** Back in **Mod Manager**, click the **⚙️ Settings** gear on the right sidebar, scroll to **Updates & Music**, and check **`Sync music with the game`** *(or check **`Pause music when the game launches`** if you prefer keeping the launcher music bar paused while playing)*.
**You should see:** Whenever SSF2 Shell is open, Mod Manager mutes its own playback and mirrors the live in-game song automatically — no more two songs playing at once!
:::stuck Stuck on this step?
Still hearing two songs overlapping? Confirm **`Pause music when the game launches`** or **`Sync music with the game`** is checked under **Settings → Updates & Music**.
:::
:::step 7. DJ Your In-Game Soundtrack From Mod Manager's Sidebar
![Annotated Mod Manager right sidebar highlighting the Music Player panel and Settings sync](../_images/m-mm-sidebar.png)
**Do this:** With **`Sync music with the game`** enabled and SSF2 Shell running, open the **🎵 Music** bar on Mod Manager's Home screen or right sidebar and choose any song from the dropdown (you can even type a song name to jump right to it).
**You should see:** SSF2 Shell switches to that track live and displays the in-game song banner!
:::stuck Stuck on this step?
Worried a future Mod Manager update will erase your uploaded `.mp3` files or stage weights? Never — all custom tracks and playlists live inside `SSF2 Shell\expansions\user\`, which updates always preserve.
:::
:::

---

## Visual Overview: Library Upload vs. Per-Stage Mixing

:::compare Step 1: Upload to Your Library (Playlists) | Step 2: Assign & Weight Per Stage (By Stage)
![My Jukebox Playlists tab with Uploaded Songs and Menu Music](../_images/m-shell-jukebox-playlists.png)
Upload `.mp3` files into **`Uploaded Songs`**, build **`Menu Music`**, or create custom playlists with **`+ New`**.
===
![My Jukebox By Stage tab with stage list and frequency sliders](../_images/m-shell-jukebox-bystage.png)
Pick any stage under **`By Stage`** and drag frequency sliders to control how often each song plays during matches.
:::

---

## Quick Shortcut Cheat Sheet

| Where You Are | Shortcut | What It Does |
| --- | --- | --- |
| **Anywhere in SSF2 Shell** | **`F3`** | Open **My Jukebox** immediately. |
| **Anywhere in SSF2 Shell** | **`Ctrl + Shift + M`** | Mute or unmute **My Jukebox** music instantly. |
| **Stage Select** | **`Grab`** *(hovering a stage)* | Open **My Jukebox** straight to *that stage's* playlist. |
| **Menus (Controller)** | **`Taunt + Grab`** | Open **My Jukebox** without a keyboard. |
| **Paused Mid-Match** | **`Taunt`** | Open **My Jukebox** and change songs mid-match. |

### Where to Go Next
- Want custom wallpapers, GIFs, or looping videos behind your stages and menus too? Continue to [Put Any Wallpaper, GIF, Video, or Stage Behind Matches & Menus](custom-stage-and-menu-bg.md).
- Need the complete reference for every My Jukebox button and visualizer? See [My Jukebox & Stage Playlists](music-player.md).
