---
title: Manage Game Intros
summary: Complete guide to switching SSF2 Shell's boot intro between Single Intro, Random Pool, or Skip Intro, previewing intros live, and uploading custom MP4/FLV videos.
order: 60
---

> **Quick Launch:** [Open "Manage game intros" in Mod Manager](ssf2mm://open/make-mods/intros)

In vanilla SSF2 Beta, the game always plays the single Beta boot intro when launching. **SSF2 Shell** lets you choose any stock SSF2 intro (**Beta**, **v0.9b**, **v0.8b**), shuffle a **Random Pool** of stock and community intros, skip the boot intro entirely, preview any intro live with audio, and upload your own custom `.mp4` or `.flv` boot intro videos!

---

## Part 1: Overview & Complete Visual Breakdown

### How to Open Manage Game Intros (2 Ways)

1. **From Inside SSF2 Shell:** Go to **Options → `MOD MENU` → `MANAGE GAME INTROS`** (**⑦** below).
2. **From Mod Manager:** Open **Make Mods → `Manage game intros`** (or click **`Manage game intros…`** inside **Configure**).

![Annotated In-Game Mod Menu Hub highlighting MANAGE GAME INTROS](../_images/m-shell-mod-menu-hub.png)

---

### Manage Game Intros Screen — Every Button Explained

![Annotated Manage Game Intros screen showing Playback Mode tabs (SINGLE INTRO, RANDOM POOL, SKIP INTRO), Intro List, and Action Buttons (SET ACTIVE INTRO, PREVIEW INTRO, UPLOAD INTRO, OPEN INTROS FOLDER)](../_images/m-shell-intros.png)

#### ① Playback Mode Tabs (Top)
| Tab | What It Does |
| --- | --- |
| **`SINGLE INTRO`** | Always plays the single intro tagged **`ACTIVE`** every time SSF2 Shell boots to the title screen. |
| **`RANDOM POOL`** | Randomly picks an intro each launch from every intro you have toggled **On** in your pool. *(SSF2 Shell comes pre-loaded with community intros in the Random Pool out of the box!)* |
| **`SKIP INTRO`** | Skips the boot intro video completely and lands straight on the SSF2 Title Screen for the fastest possible startup. |

#### ② Intro List (Left Column)
Displays all built-in SSF2 intros (`Default (Beta)`, `SSF2 v0.9b`, `SSF2 v0.8b`) plus every custom intro video saved inside `SSF2 Shell\expansions\intros\`:
- In **`SINGLE INTRO`** mode, your chosen intro shows a highlighted **`ACTIVE`** badge.
- In **`RANDOM POOL`** mode, each row shows whether it is included in or excluded from the random shuffle pool.

#### ③ Action Panel (Right Column)
| Button | What It Does |
| --- | --- |
| **`SET ACTIVE INTRO`** *(or pool toggle in Random Pool mode)* | Marks the highlighted intro as **`ACTIVE`** (or toggles it On/Off inside your Random Pool). |
| **`PREVIEW INTRO`** | Immediately plays the highlighted intro full-screen with real game audio and video, then returns cleanly back to **Manage Game Intros** when finished or skipped! |
| **`UPLOAD INTRO`** | Opens a file picker so you can select any custom `.mp4` or `.flv` video from your PC and add it to your intros library. |
| **`OPEN INTROS FOLDER`** | Opens `SSF2 Shell\expansions\intros\` directly in Windows Explorer so you can inspect, back up, or drop `.flv`/`.mp4` files in manually. |

> **Tip:** Adding a custom `.mp4` video through Mod Manager (**Manage Mods → `Intros`** or **Make Mods → `Manage game intros`**) automatically converts it into an SSF2-compatible `.flv` using the bundled `ffmpeg`!

---

## Part 2: Step-by-Step How-To Guides

### How Do I Skip the Boot Intro Completely for Faster Startups?

1. Open **Options → `MOD MENU` → `MANAGE GAME INTROS`**.
2. Click **`SKIP INTRO`** in the top mode bar (**①** above).
3. Exit back to the menus — from now on, SSF2 Shell jumps straight to the Title Screen on launch!

---

### How Do I Switch to the Classic v0.9b or v0.8b Intro (or One Specific Custom Intro)?

1. Open **Options → `MOD MENU` → `MANAGE GAME INTROS`**.
2. Click **`SINGLE INTRO`** at the top-left, pick **`SSF2 v0.9b`**, **`SSF2 v0.8b`**, or any custom intro, then click **`SET ACTIVE INTRO`** (or **`UPLOAD INTRO`** to add your own `.mp4`/`.flv`).

![Step guide highlighting SINGLE INTRO, RANDOM POOL, SKIP INTRO, SET ACTIVE INTRO, PREVIEW INTRO, and UPLOAD INTRO](../_images/m-step-intros-modes.png)

3. Click **`PREVIEW INTRO`** to watch and hear it right away!

---

### How Do I Upload My Own Custom `.mp4` or `.flv` Intro Video?

1. Open **Options → `MOD MENU` → `MANAGE GAME INTROS`** *(or **Make Mods → `Manage game intros`** in Mod Manager)*.
2. Click **`UPLOAD INTRO`** (**③** above).
3. Pick your `.mp4` or `.flv` video file from your computer.
4. Your video appears in the **Intro List** (**②**):
   - In **`SINGLE INTRO`** mode, highlight it and click **`SET ACTIVE INTRO`** so it plays every time.
   - Or switch to **`RANDOM POOL`** mode and toggle it **On** so it shuffles with your other favorites!
5. Click **`PREVIEW INTRO`** to verify audio and video playback right inside SSF2 Shell.

---

### How Do I Remove a Custom Intro I No Longer Want?

- Open **Manage Mods → `Intros`** in Mod Manager and click **`Remove`** (or uncheck **`Enabled`** to keep it archived), **OR** click **`OPEN INTROS FOLDER`** (**③** above) and delete the file directly from `SSF2 Shell\expansions\intros\`.

:::details Troubleshooting Game Intros

- **I uploaded an `.mp4` manually into `expansions/intros/` and it won’t play:** Adobe AIR plays `.flv` intros natively. Upload your `.mp4` via **UPLOAD INTRO** or **Mod Manager → Make Mods → `Manage game intros`** so Mod Manager converts it cleanly with the bundled `ffmpeg`.
- **Want to rewatch the vanilla v0.8, v0.9, or Beta intros anytime?** You can also watch them under **Main Menu → Vault** (`INTRO 0.8`, `INTRO 0.9`, `INTRO BETA`) or with **`PREVIEW INTRO`** right here!

:::
