---
title: In-Game Mod Menu & Built-in Mods
summary: Complete follow-along guide and reference to everything SSF2 Shell adds inside the game — the Options screen additions, all 8 Mod Menu hub tools, Turn Mods On/Off toggles, Announcer & SFX (Voices Plus), Stadium TV, Smart CPU Recovery, and Online Sync.
order: 10
---

**SSF2 Shell** is the modded *Super Smash Flash 2* (Beta 1.4.0.1) game bundled with **SSF2 Mod Manager**. It preserves vanilla SSF2 gameplay and physics completely while adding drop-in expansion loading, in-game editors, quality-of-life upgrades, and modular built-in mods you can toggle anytime.

> **Vanilla vs. SSF2 Shell:** Vanilla SSF2 Beta has `Sounds`, `Quality`, and `Controls` inside **Options**. **SSF2 Shell** leaves all three vanilla screens intact (while enhancing them) and adds a brand-new bottom row to **Options**: **`MOD MENU`**, **`MY JUKEBOX`**, and **`STAGE BUILDER`**. *(Note: The in-game Mod Menu is opened strictly through **Options → `MOD MENU`** — there is no `F1` shortcut.)*

---

## Step-by-Step Guide

:::steps

:::step 1. Open `Options` From the SSF2 Shell Main Menu
![Annotated SSF2 Shell Main Menu showing Solo, Group, Online, Vault, Data, and Options](../_images/m-shell-main-menu.png)

**Do this:** Launch **SSF2 Shell** and click **`Options`** in the bottom-right corner of the Main Menu.

**You should see:** The upgraded **Options** screen opens with the top vanilla row (`Sounds`, `Quality`, `Controls`) and the bottom SSF2 Shell row (`MOD MENU`, `MY JUKEBOX`, `STAGE BUILDER`).

:::stuck Is there a hotkey like F1 to open Mod Menu?
No — the in-game **Mod Menu** is opened strictly from **Main Menu → `Options` → `MOD MENU`**. (Keyboard shortcuts exist for other tools, like **`F3`** for My Jukebox, **`F5`** for FPS, and **`Ctrl + Shift + R`** for MP4 Recording!)
:::

:::step 2. Enter `MOD MENU` on the Bottom SSF2 Shell Row
![Annotated SSF2 Shell Options screen comparing top vanilla row with bottom SSF2 Shell row MOD MENU, MY JUKEBOX, STAGE BUILDER](../_images/m-shell-options.png)

**Do this:** Click **`MOD MENU`** on the bottom row (**②**).

**You should see:** The 2-column **In-Game Mod Menu Hub** opens with all **8 SSF2 Shell tools** — fully navigable with mouse, keyboard, or controller!

:::stuck Don’t see STAGE BUILDER next to MOD MENU?
`STAGE BUILDER` is an **Experimental** build feature! All 8 **Mod Menu** tools and **My Jukebox** are available right now on **Stable**. See [Experimental Update Channel](experimental-channel.md) if you want to opt into Stage Builder.
:::

:::step 3. Explore All 8 Built-In Tools in the Mod Menu Hub
![Annotated In-Game Mod Menu Hub showing all 8 buttons across two columns](../_images/m-shell-mod-menu-hub.png)

**Do this:** Pick any of the 8 hub tiles — left column for **`TURN MODS ON/OFF`**, **`EDIT CHARACTER SELECT`**, **`EDIT STAGE SELECT`**, and **`MATCH RECORDINGS`**; right column for **`CHANGE MENU BACKGROUND`**, **`CHANGE MENU MUSIC`**, **`MANAGE GAME INTROS`**, and **`ANNOUNCER & SFX`**.

**You should see:** Each tool opens its own full-screen visual editor inside SSF2 Shell, and pressing Back always returns cleanly to the hub.

:::stuck Can I open these editors straight from Mod Manager too?
Yes! Mod Manager’s **Manage Mods** and **Make Mods** screens include direct shortcuts that boot SSF2 Shell straight into CSS Editor, Stage Select Editor, My Jukebox, Custom Colors, Menu Background, and Game Intros!
:::

:::step 4. Toggle Built-In Mods Live Inside `TURN MODS ON/OFF`
![Step guide highlighting clicking any green ON toggle inside Turn Mods On/Off](../_images/m-step-toggle-shell-mods.png)

**Do this:** Click **`TURN MODS ON/OFF`** (top-left of the Mod Menu hub) and click any green **`ON`** toggle — such as **`SMART CPU RECOVERY`**, **`PERFORMANCE & GPU UPSCALER`**, **`ROA BUDDIES`**, **`CONTROLLER RUMBLE`**, **`STADIUM TV`**, or **`GAME LOG`** — to flip it **`OFF`** or back **`ON`**.

**You should see:** SSF2 Shell reloads your built-in modules cleanly and applies your preference immediately with zero manual file editing!

:::stuck Should I leave these 6 built-in mods ON?
Yes — all 6 are enabled by default and designed to improve visuals, performance, and quality of life without altering SSF2 gameplay physics! Only turn one **`OFF`** if you prefer a strict vanilla look (like disabling `STADIUM TV`) or are troubleshooting a GPU driver issue.
:::

:::step 5. Install `Voices Plus` & Switch Announcer / SFX Packs
![Step guide highlighting DOWNLOAD VOICES PLUS and the Announcer and SFX selectors](../_images/m-step-voices-plus.png)

**Do this:** From the Mod Menu hub, click **`ANNOUNCER & SFX`** (bottom-right). Click **`DOWNLOAD VOICES PLUS`** to let Mod Manager download and install the **Voices Plus** audio pack automatically, then click the **`ANNOUNCER:`** and **`SFX:`** rows to cycle through your installed packs!

**You should see:** The download button updates to **`VOICES PLUS (INSTALLED)`** once complete, and your selected Announcer and SFX packs activate immediately across menus and matches!

:::stuck Where do manual custom Announcer or SFX packs go?
Click **`OPEN ANNOUNCER FOLDER`** or **`OPEN SFX FOLDER`** right inside **`ANNOUNCER & SFX`** to jump straight to the exact `expansions/` folder in Windows Explorer!
:::

:::

---

## Complete Visual Reference

### The Upgraded `Options` Screen

![Annotated SSF2 Shell Options screen comparing top vanilla row (Sounds, Quality, Controls) with bottom SSF2 Shell row (MOD MENU, MY JUKEBOX, STAGE BUILDER)](../_images/m-shell-options.png)

| Row | Buttons | Origin |
| --- | --- | --- |
| **① Top Row** | **`Sounds`**, **`Quality`**, **`Controls`** | **Vanilla SSF2** *(enhanced by SSF2 Shell with GPU Fullscreen inside Quality → Advanced Settings, and Profiles / Auto-Tag / Rumble inside Controls)* |
| **② Bottom Row** | **`MOD MENU`**, **`MY JUKEBOX`**, **`STAGE BUILDER`** | **SSF2 Shell Additions** — your gateway to every in-game mod tool! |

---

### Inside the In-Game `MOD MENU` Hub (All 8 Buttons Explained)

![Annotated In-Game Mod Menu Hub showing all 8 buttons across two columns](../_images/m-shell-mod-menu-hub.png)

| Column | Button | What It Opens | Full Guide |
| --- | --- | --- | --- |
| **Left ①** | **`TURN MODS ON/OFF`** | Toggle optional built-in SSF2 Shell gameplay/feature mods on or off live in-game. | See below |
| **Left ②** | **`EDIT CHARACTER SELECT`** | Rearrange fighters, add benched expansion fighters, or adjust CSS page count. | [Character Select Editor](character-select-editor.md) |
| **Left ③** | **`EDIT STAGE SELECT`** | Rearrange stages, move expansion/ported stages to Page 1, or bench unused stages. | [Stage Select Editor](stage-select-editor.md) |
| **Left ④** | **`MATCH RECORDINGS`** | Configure automatic MP4 match recording, video quality, retention limit, and `Ctrl + Shift + R` shortcuts. | [Match Recording (MP4)](match-recording.md) |
| **Right ⑤** | **`CHANGE MENU BACKGROUND`** | Replace the menu backdrop with any stage (`CAM BG` / `FULL STAGE`), image, GIF, or video. | [Menu Backgrounds](menu-background.md) |
| **Right ⑥** | **`CHANGE MENU MUSIC`** | Pick custom songs or playlists to play on SSF2 menus. | [My Jukebox & Stage Playlists](music-player.md) |
| **Right ⑦** | **`MANAGE GAME INTROS`** | Choose Single Intro, Random Pool, or Skip Intro, preview intros live, and upload custom `.mp4`/`.flv` videos. | [Manage Game Intros](game-intros.md) |
| **Right ⑧** | **`ANNOUNCER & SFX`** | One-click install **Voices Plus**, switch installed Announcer & SFX packs, or open their folders. | See below |

---

### Built-In Gameplay & Visual Mods (`TURN MODS ON/OFF`)

![Annotated Turn Mods On/Off screen showing all six toggleable built-in SSF2 Shell mods](../_images/m-shell-turn-mods-onoff.png)

| Toggle | Default | What It Does |
| --- | --- | --- |
| **`SMART CPU RECOVERY`** | **ON** | Fixes vanilla SSF2 CPUs struggling on moving/disappearing platforms by guiding CPUs toward the nearest active platform (especially noticeable on **Poké Floats** and dynamic RoA stages). |
| **`PERFORMANCE & GPU UPSCALER`** | **ON** | Enables SSF2 Shell’s D3D11 RCAS GPU fullscreen upscaling (`GPU 1x` / `GPU 2x`) and in-match rendering optimizations. See [Performance & GPU Fullscreen](performance-and-fullscreen.md). |
| **`ROA BUDDIES`** | **ON** | Enables the Character Select `+` Buddy picker and companion buddies during matches. See [In-Game Buddies](buddies.md). |
| **`CONTROLLER RUMBLE`** | **ON** | Enables per-player controller vibration for menus, title screen, and knockback-scaled in-match hits. See [Controller Profiles, Nametags & Rumble](controls-nametags-rumble.md). |
| **`STADIUM TV`** | **ON** | Displays a live broadcast feed (switching between wide broadcast view and zoomed fighter view) on the background jumbotron of **Pokémon Colosseum** during matches! |
| **`GAME LOG`** | **ON** | Writes structured game diagnostics so Mod Manager’s [Log & Debug Console](debug-and-hitboxes.md) can help troubleshoot mods. |

### Other Always-Available Built-In Enhancements
- **Perhaps Sandbag *(Optional — Off by default in Mod Manager)*:** Enable under **Manage Mods → `Mods`** in Mod Manager to give 1.4.0.1 Sandbag 6-region color separation, 11 classic *Perhaps Sandbag* costumes, and Haitam’s Google Chrome alt while keeping vanilla and Color Vault costumes identical.
- **Online Sync *(Always Active)*:** In SSF2 Shell Online rooms, the room host’s chosen **Camera Background** syncs automatically to guests while each player keeps their own **My Jukebox** music; matching expansion packs work seamlessly together.
- **Linked-Form Costumes *(Always Active)*:** Transforming fighters (**Zelda / Sheik**, **Bowser / Giga Bowser**) stay synced cleanly across Palette Maker, CSS portraits, and battle HUDs.

---

### `ANNOUNCER & SFX` Screen (Voices Plus & Custom Audio Packs)

![Annotated Announcer & SFX screen showing Announcer selector, SFX selector, folder buttons, and Download Voices Plus button](../_images/m-shell-announcer-sfx.png)

1. **① `ANNOUNCER:` Row:** Click `<` / `>` or the row to cycle between stock SSF2 Announcer and any installed Announcer packs (such as Melee, Brawl, Ultimate, or custom voices).
2. **② `SFX:` Row:** Cycle between stock SSF2 battle/menu SFX and any installed SFX packs.
3. **③ `OPEN ANNOUNCER FOLDER` / `OPEN SFX FOLDER`:** Opens the exact `expansions/` folders in Windows Explorer so you can drop in custom Announcer or SFX packs manually.
4. **④ `DOWNLOAD VOICES PLUS`:** One-click download button that hands off directly to **Mod Manager** to download and install the **Voices Plus** pack automatically (changes to `VOICES PLUS (INSTALLED)` once installed).

---

## More How-To Guides

### Complete Directory of SSF2 Shell Feature Guides
- [Character Select Editor](character-select-editor.md)
- [Stage Select Editor](stage-select-editor.md)
- [My Jukebox & Stage Playlists](music-player.md)
- [Custom Colors (Palette Maker & Color Vault)](costume-recolors.md)
- [Stage & Camera Backgrounds](stage-backgrounds.md)
- [Menu Backgrounds](menu-background.md)
- [Manage Game Intros](game-intros.md)
- [Controller Profiles, Nametags & Rumble](controls-nametags-rumble.md)
- [Match Recording (MP4)](match-recording.md)
- [Vault Replay Browser (.ssfrec)](vault-replays.md)
- [Classic Mode Plus (Peril Roulette)](classic-mode-plus.md)
- [In-Game Buddies (RoA & Custom Companions)](buddies.md)
- [Performance & GPU Fullscreen Upscaling](performance-and-fullscreen.md)
- *(Experimental)* [2D & 3D Stage Builder](stage-builder.md)

:::details Troubleshooting In-Game Mod Menu

- **Why didn’t pressing `F1` open the Mod Menu?** SSF2 Shell does not bind Mod Menu to `F1` — always open it via **Main Menu → `Options` → `MOD MENU`**.
- **My `DOWNLOAD VOICES PLUS` button didn’t finish:** Make sure **Mod Manager** is running in the background (or open **Download Mods** inside Mod Manager directly) and check your internet connection.
- **I turned off a built-in mod and want it back:** Return to **Options → `MOD MENU` → `TURN MODS ON/OFF`** and click the red **`OFF`** switch to turn it back **`ON`** anytime.

:::
