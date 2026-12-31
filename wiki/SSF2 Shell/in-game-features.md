---
title: In-Game Mod Menu & Built-in Mods
summary: Complete tour of everything SSF2 Shell adds inside the game — the Options screen additions, all 8 Mod Menu hub tools, Turn Mods On/Off toggles, Announcer & SFX (Voices Plus), Stadium TV, Smart CPU Recovery, and Online Sync.
order: 10
---

**SSF2 Shell** is the modded *Super Smash Flash 2* (Beta 1.4.0.1) game bundled with **SSF2 Mod Manager**. It preserves vanilla SSF2 gameplay and physics completely while adding drop-in expansion loading, in-game editors, quality-of-life upgrades, and modular gameplay mods you can toggle anytime.

> **Vanilla vs. SSF2 Shell:** Vanilla SSF2 Beta has `Sounds`, `Quality`, and `Controls` inside **Options**. **SSF2 Shell** leaves all three vanilla screens intact (while enhancing them) and adds a brand-new bottom row to **Options**: **`MOD MENU`**, **`MY JUKEBOX`**, and **`STAGE BUILDER`**.

---

## Part 1: Overview & Complete Visual Breakdown

### Step 0 — Finding Options on the Main Menu

![Annotated SSF2 Shell Main Menu showing Solo, Group, Online, Vault, Data, and Options](../_images/m-shell-main-menu.png)

From the SSF2 Shell Main Menu, click **`Options`** (bottom-right tile).

### The Upgraded Options Screen

![Annotated SSF2 Shell Options screen comparing top vanilla row (Sounds, Quality, Controls) with bottom SSF2 Shell row (MOD MENU, MY JUKEBOX, STAGE BUILDER)](../_images/m-shell-options.png)

| Row | Buttons | Origin |
| --- | --- | --- |
| **① Top Row** | **`Sounds`**, **`Quality`**, **`Controls`** | **Vanilla SSF2** *(enhanced by SSF2 Shell with GPU Fullscreen inside Quality → Advanced Settings, and Profiles / Auto-Tag / Rumble inside Controls)* |
| **② Bottom Row** | **`MOD MENU`**, **`MY JUKEBOX`**, **`STAGE BUILDER`** | **SSF2 Shell Additions** — your gateway to every in-game mod tool! |

---

### Inside the In-Game `MOD MENU` Hub (All 8 Buttons Explained)

> **Important:** The in-game Mod Menu is opened strictly through **Options → `MOD MENU`** (there is no `F1` shortcut).

![Annotated In-Game Mod Menu Hub showing all 8 buttons across two columns](../_images/m-shell-mod-menu-hub.png)

You can navigate the entire hub with mouse, keyboard, or controller — pressing Back inside any submenu always returns cleanly to the hub:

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

Clicking **`TURN MODS ON/OFF`** inside the Mod Menu lets you flip built-in Shell modules on or off right inside the game:

| Toggle | Default | What It Does |
| --- | --- | --- |
| **`SMART CPU RECOVERY`** | **ON** | Fixes vanilla SSF2 CPUs struggling on moving/disappearing platforms by guiding CPUs toward the nearest active platform (especially noticeable on **Poké Floats** and dynamic RoA stages). |
| **`PERFORMANCE & GPU UPSCALER`** | **ON** | Enables SSF2 Shell’s D3D11 RCAS GPU fullscreen upscaling (`GPU 1x` / `GPU 2x`) and in-match rendering optimizations. See [Performance & GPU Fullscreen](performance-and-fullscreen.md). |
| **`ROA BUDDIES`** | **ON** | Enables the Character Select `+` Buddy picker and companion buddies during matches. See [In-Game Buddies](buddies.md). |
| **`CONTROLLER RUMBLE`** | **ON** | Enables per-player controller vibration for menus, title screen, and knockback-scaled in-match hits. See [Controller Profiles, Nametags & Rumble](controls-nametags-rumble.md). |
| **`STADIUM TV`** | **ON** | Displays a live broadcast feed (switching between wide broadcast view and zoomed fighter view) on the background jumbotron of **Pokémon Colosseum** during matches! |
| **`GAME LOG`** | **ON** | Writes structured game diagnostics so Mod Manager’s [Log & Debug Console](debug-and-hitboxes.md) can help troubleshoot mods. |

### Other Always-Available Built-in Enhancements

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

## Part 2: Step-by-Step How-To Guides

### How Do I Install Voices Plus & Switch My In-Game Announcer or SFX?

1. Launch **SSF2 Shell** and go to **Options → `MOD MENU`** (**②** in the Options image above).
2. Click **`ANNOUNCER & SFX`** (**⑧** in the Mod Menu Hub image above).
3. Click **`DOWNLOAD VOICES PLUS`** so Mod Manager downloads and installs **Voices Plus** automatically.

![Step guide highlighting DOWNLOAD VOICES PLUS and the Announcer and SFX selectors](../_images/m-step-voices-plus.png)

4. Back in **`ANNOUNCER & SFX`**, click the **`ANNOUNCER:`** and **`SFX:`** rows to choose your favorite voice and sound-effect pack.
6. Press Back — your new Announcer and SFX apply immediately!

---

### How Do I Turn Off a Built-in SSF2 Shell Mod (Like Stadium TV or Smart CPU Recovery)?

1. Inside SSF2 Shell, go to **Options → `MOD MENU`**.
2. Click **`TURN MODS ON/OFF`** (top-left button).
3. Click any green **`ON`** toggle (for example, `STADIUM TV` or `ROA BUDDIES`) to switch it **`OFF`**.

![Step guide highlighting clicking any green ON toggle inside Turn Mods On/Off](../_images/m-step-toggle-shell-mods.png)

4. SSF2 Shell reloads mods and returns cleanly to the menu with that module disabled. Turn it back **`ON`** anytime!

---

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
