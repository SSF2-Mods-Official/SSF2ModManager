---
title: My Jukebox & Stage Playlists
summary: Complete guide to SSF2 Shell's built-in music player — all 6 ways to open it, uploading custom MP3s with loop points, editing per-stage song frequency weights, changing Menu Music, and syncing with Mod Manager.
order: 30
---

> **Quick Launch:** [Open My Jukebox in SSF2 Shell](ssf2mm://open/make-mods/music)

In vanilla SSF2 Beta, every stage and menu plays fixed built-in songs unless you manually edit `.swf` data files. **My Jukebox** is SSF2 Shell’s built-in music player and playlist studio — letting you browse every song in the game, upload your own **`.mp3`** files directly in-game, customize per-stage track pools and frequency sliders, customize Menu Music, and switch tracks mid-match without external tools.

---

## Part 1: Overview & Complete Visual Breakdown

### All 6 Ways to Open My Jukebox

| Where You Are | How to Open My Jukebox |
| --- | --- |
| **Anywhere in SSF2 Shell** | Press **`F3`** on your keyboard. |
| **Options Menu** | Go to **Options → `MY JUKEBOX`** (**②** below) — or **Options → `Sounds`**. |
| **Stage Select** | Click **`MY JUKEBOX`** (with the spinning disc) in the bottom-right corner — **or** hover any stage and press **`Grab`** to open straight to *that stage’s* playlist! |
| **Any Menu (Controller/Keyboard)** | Press **`Taunt + Grab`** together. |
| **Mid-Match** | Pause the match and press **`Taunt`**. |
| **From Mod Manager** | Click **Manage Mods → `Open my jukebox`**, **Make Mods → `Manage music & stage playlists`**, or click the scrolling song title on Mod Manager’s top-left/sidebar music bar. |

![Annotated Options screen showing the MY JUKEBOX button in the bottom SSF2 Shell row](../_images/m-shell-options.png)

---

### Inside My Jukebox — Playlists Tab Breakdown

![Annotated My Jukebox Playlists view showing top navigation tabs, Uploaded Songs / Menu Music / + New / Online Download tiles, Close & Help buttons, and bottom playback transport bar](../_images/m-shell-jukebox-playlists.png)

1. **① Top Navigation Tabs:**
   - **`By Stage`** — Pick any vanilla or expansion stage to enable/disable songs and tune each song’s random frequency weight.
   - **`By Series`** — Browse every song grouped by game franchise.
   - **`Playlists`** — Manage **`Uploaded Songs`**, **`Menu Music`**, custom playlists (**`+ New`**), and **`Download from Online`**.
   - **`Search`** — Instantly find any track by song title, game, or artist.
2. **② Playlist Tiles:**
   - **`Uploaded Songs`** — Holds every custom `.mp3` track you upload from your PC.
   - **`Menu Music`** — Controls the pool of songs that play across SSF2 menus. *(Removing the last song automatically restores the stock SSF2 menu theme.)*
   - **`+ New`** — Create your own custom playlists (e.g., *Tournament Bangers*, *Chill Labbing*).
   - **`Download from Online`** — Browse and download additional music tracks straight into your library.
3. **③ Top-Right Controls:** **`← Close`** returns cleanly to your previous screen; **`?`** shows quick in-game tips.
4. **④ Bottom Player & Transport Bar:** **Prev / Play-Pause / Next**, **Loop / Shuffle** toggle, live seek bar with timestamps, **spinning album-art disc** + track/artist readout, **Volume**, **Settings gear** (visualizers & player preferences), and **Expand (`^`)**.

---

### Inside My Jukebox — `By Stage` View Breakdown

![Annotated My Jukebox By Stage view showing stage list, assigned tracks, frequency sliders, and add-song controls](../_images/m-shell-jukebox-bystage.png)

Clicking the **`By Stage`** tab lets you select any vanilla, expansion, or ported stage (**①**), view every song assigned to that stage (**②**), toggle tracks on/off, drag frequency sliders (**③**) to control how often each song plays when a match loads, and add any stock or uploaded song to that stage!

---

### Stage Select & Mod Manager Music Bar Integration

![Annotated Stage Select bottom bar highlighting the MY JUKEBOX button on the right](../_images/m-shell-sss-bar.png)

![Annotated Mod Manager right sidebar highlighting the Music Player panel and Settings sync](../_images/m-mm-sidebar.png)

- **Quick Mute Shortcut In-Game:** Press **`Ctrl + Shift + M`** anytime inside SSF2 Shell to mute or unmute My Jukebox music immediately.
- **Mod Manager Music Bar:** Play, pause, skip, scrub, loop, change volume, or pick songs straight from Mod Manager’s launcher music bar. Enable **`Sync music with the game`** in [Settings](settings-and-updates.md) so the launcher mirrors live in-game playback silently and lets you switch in-game tracks live from the launcher!

---

## Part 2: Step-by-Step How-To Guides

### How Do I Upload My Own `.mp3` Song into SSF2 Shell?

1. Open **My Jukebox** (press **`F3`**, or click **Options → `MY JUKEBOX`**).
2. Click the **`Playlists`** tab, then click **`Uploaded Songs`**.

![Step guide highlighting Playlists -> Uploaded Songs and Menu Music tiles inside My Jukebox](../_images/m-step-jukebox-upload.png)

3. Click **`Upload…`** and select one or more **`.mp3`** files from your PC.
4. Confirm or edit the **Song title**, **Artist / Game**, and optional **Loop point (`ms`)** so seamless video-game tracks loop cleanly, then save.
5. Your song immediately appears in **Uploaded Songs** and in Mod Manager’s launcher music bar!
6. **Important next step:** Uploading puts the song into your library — follow the next two guides below to assign it to specific stages or Menu Music so you hear it during matches/menus.

---

### How Do I Assign a Song (or My Uploaded MP3) to a Specific Stage?

1. Open **My Jukebox** and click the **`By Stage`** tab *(shortcut: hover that stage on Stage Select and press **`Grab`** to jump directly to its playlist!)*.
2. Click the stage you want to customize (for example, *Final Destination*, *Battlefield*, or a ported RoA/MUGEN stage).

![Step guide highlighting picking a stage on the left and adjusting track frequency weights in My Jukebox](../_images/m-step-jukebox-stage-weights.png)

3. Click **Add Song** (or browse **Uploaded Songs** / **Search**) and add the track(s) you want.
4. Drag each song’s **frequency slider** up or down:
   - Set one song to max and others to `0` if you want that song to play **100% of the time** on that stage.
   - Leave multiple songs active at balanced weights for variety every match.
5. Close My Jukebox (**`← Close`**) — your stage playlist saves automatically under `SSF2 Shell\expansions\user\`!

---

### How Do I Change the Main Menu Music?

1. Open **My Jukebox** → **`Playlists`** → **`Menu Music`** *(or go to **Options → `MOD MENU` → `CHANGE MENU MUSIC`**)*.
2. Add any stock or uploaded song(s) you want to hear on the menus.
3. Close My Jukebox — your new menu music takes over!
4. *To go back to stock SSF2 menu music:* Open **`Menu Music`** and remove all songs from the list; SSF2 Shell automatically restores the default theme.

---

### How Do I Change the Song Mid-Match Without Quitting?

1. During any match, press **Pause**.
2. Press **`Taunt`** to open **My Jukebox** right over the paused match.
3. Click any song to start playing it immediately, then click **`← Close`** and unpause!

:::details Troubleshooting My Jukebox

- **I uploaded an `.mp3`, why isn’t it playing during matches?** Uploading adds the track to **`Uploaded Songs`**. Open **`By Stage`**, pick the stage(s) you want, add the track, and raise its frequency slider.
- **I hear two songs playing at once (Mod Manager + SSF2 Shell):** Open Mod Manager **Settings → Updates & Music** and check **`Pause music when the game launches`** or **`Sync music with the game`**.
- **Changing my Stage/Camera Background didn’t change the music:** By design, music and backgrounds are independent! On Stage Select, **hold `Shield` for 1 second** over a background stage if you also want My Jukebox to borrow a song from that background stage.
- **Will Mod Manager updates wipe my uploaded MP3s or playlists?** No — everything you upload or configure saves in `SSF2 Shell\expansions\user\`, which updates keep untouched.

:::
