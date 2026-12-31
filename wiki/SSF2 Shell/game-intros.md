---
title: Manage Game Intros
summary: Follow-along walkthrough and reference to switching SSF2 Shell's boot intro between Single Intro, Random Pool, or Skip Intro, previewing intros live, and uploading custom MP4/FLV videos.
order: 60
---

> **Quick Launch:** [Open "Manage game intros" in Mod Manager](ssf2mm://open/make-mods/intros)

In vanilla SSF2 Beta, the game always plays the single Beta boot intro when launching. **SSF2 Shell** lets you choose any stock SSF2 intro (**Beta**, **v0.9b**, **v0.8b**), shuffle a **Random Pool** of stock and community intros, skip the boot intro entirely, preview any intro live with audio, and upload your own custom `.mp4` or `.flv` boot intro videos!

---

## Step-by-Step Guide

:::steps

:::step 1. Open `MANAGE GAME INTROS` (In-Game or From Mod Manager)
![Annotated In-Game Mod Menu Hub highlighting MANAGE GAME INTROS](../_images/m-shell-mod-menu-hub.png)

**Do this:** Inside SSF2 Shell, go to **Options → `MOD MENU` → `MANAGE GAME INTROS`** (**⑦**) — *or* click **[Open "Manage game intros"](ssf2mm://open/make-mods/intros)** from Mod Manager (or click **`Manage game intros…`** inside **Configure**)!

**You should see:** The **Manage Game Intros** screen opens with three Playback Mode tabs across the top (**`SINGLE INTRO`**, **`RANDOM POOL`**, **`SKIP INTRO`**), your **Intro List** on the left, and the 4 **Action Buttons** on the right.

:::stuck Want the fastest possible startup with zero intro video?
Click **`SKIP INTRO`** at the top-right right away and exit — SSF2 Shell will jump straight to the Title Screen every time you launch!
:::

:::step 2. Pick Your Playback Mode (`SINGLE INTRO`, `RANDOM POOL`, or `SKIP INTRO`)
![Step guide highlighting SINGLE INTRO, RANDOM POOL, SKIP INTRO, SET ACTIVE INTRO, PREVIEW INTRO, and UPLOAD INTRO](../_images/m-step-intros-modes.png)

**Do this:** Click **`SINGLE INTRO`** to always play one chosen intro (like **`SSF2 v0.9b`** or **`SSF2 v0.8b`**), click **`RANDOM POOL`** to shuffle a fresh intro every launch (SSF2 Shell comes pre-loaded with community intros ready to shuffle!), or click **`SKIP INTRO`** to bypass boot videos completely.

**You should see:** In **`SINGLE INTRO`** mode, highlight any intro and click **`SET ACTIVE INTRO`** to stamp it **`ACTIVE`**; in **`RANDOM POOL`** mode, toggle any rows **On** or **Off** to customize your shuffle pool!

:::stuck Can I still watch vanilla v0.8, v0.9, or Beta intros anytime if I pick Skip Intro?
Yes! You can always watch them under **Main Menu → `Vault`** (`INTRO 0.8`, `INTRO 0.9`, `INTRO BETA`) or right here with **`PREVIEW INTRO`**.
:::

:::step 3. Upload Your Own Custom `.mp4` or `.flv` Intro Video (`UPLOAD INTRO`)
![Annotated Manage Game Intros screen highlighting UPLOAD INTRO and OPEN INTROS FOLDER](../_images/m-shell-intros.png)

**Do this:** Click **`UPLOAD INTRO`** on the right panel (or use **Make Mods → `Manage game intros`** in Mod Manager) and choose any `.mp4` or `.flv` video from your PC!

**You should see:** Your custom video automatically converts if needed (using Mod Manager’s bundled `ffmpeg`), saves into `SSF2 Shell\expansions\intros\`, and appears right in your **Intro List** ready to set **`ACTIVE`** or add to **`RANDOM POOL`**!

:::stuck I copied an `.mp4` manually into `expansions/intros/` and it won’t play!
Adobe AIR plays `.flv` intros natively. Always add `.mp4` files through **`UPLOAD INTRO`** or **Mod Manager → Make Mods → `Manage game intros`** so the bundled `ffmpeg` converts it into an SSF2-compatible `.flv` automatically!
:::

:::step 4. Test Audio & Video Live With `PREVIEW INTRO`
![Step guide highlighting PREVIEW INTRO and SET ACTIVE INTRO on Manage Game Intros](../_images/m-step-intros-modes.png)

**Do this:** Highlight your chosen or newly uploaded intro in the left list and click **`PREVIEW INTRO`** on the right panel!

**You should see:** Your intro plays full-screen with real game audio and video, then returns cleanly back to **Manage Game Intros** as soon as it finishes or when you skip it!

:::stuck How do I remove an old custom intro I don’t want anymore?
Open **Manage Mods → `Intros`** in Mod Manager and click **`Remove`** (or uncheck **`Enabled`** to archive it), **OR** click **`OPEN INTROS FOLDER`** and delete the file from `SSF2 Shell\expansions\intros\`.
:::

:::

---

## Complete Visual Reference

### Manage Game Intros Screen — Every Button Explained

![Annotated Manage Game Intros screen showing Playback Mode tabs (SINGLE INTRO, RANDOM POOL, SKIP INTRO), Intro List, and Action Buttons (SET ACTIVE INTRO, PREVIEW INTRO, UPLOAD INTRO, OPEN INTROS FOLDER)](../_images/m-shell-intros.png)

#### ① Playback Mode Tabs (Top)
| Tab | What It Does |
| --- | --- |
| **`SINGLE INTRO`** | Always plays the single intro tagged **`ACTIVE`** every time SSF2 Shell boots to the title screen. |
| **`RANDOM POOL`** | Randomly picks an intro each launch from every intro toggled **On** in your pool. *(Comes pre-loaded with community intros out of the box!)* |
| **`SKIP INTRO`** | Skips the boot intro video completely and lands straight on the SSF2 Title Screen for the fastest possible startup. |

#### ② Intro List (Left Column)
Displays all built-in SSF2 intros (`Default (Beta)`, `SSF2 v0.9b`, `SSF2 v0.8b`) plus every custom intro video saved inside `SSF2 Shell\expansions\intros\`.

#### ③ Action Panel (Right Column)
| Button | What It Does |
| --- | --- |
| **`SET ACTIVE INTRO`** *(or pool toggle in Random Pool mode)* | Marks the highlighted intro as **`ACTIVE`** (or toggles it On/Off inside your Random Pool). |
| **`PREVIEW INTRO`** | Immediately plays the highlighted intro full-screen with real game audio and video, then returns cleanly back to **Manage Game Intros**. |
| **`UPLOAD INTRO`** | Opens a file picker so you can select any custom `.mp4` or `.flv` video from your PC and add it to your intros library. |
| **`OPEN INTROS FOLDER`** | Opens `SSF2 Shell\expansions\intros\` directly in Windows Explorer so you can inspect or back up intro files manually. |

> **Tip:** Adding a custom `.mp4` video through Mod Manager (**Manage Mods → `Intros`** or **Make Mods → `Manage game intros`**) automatically converts it into an SSF2-compatible `.flv` using the bundled `ffmpeg`!

---

## More How-To Guides

- **Want to skip the Title Screen and menus completely too?** Open [Quick-Launch & Match Presets (Configure)](configure.md) and check **`Load match immediately`**!

:::details Troubleshooting Game Intros

- **I uploaded an `.mp4` manually into `expansions/intros/` and it won’t play:** Adobe AIR plays `.flv` intros natively. Upload your `.mp4` via **`UPLOAD INTRO`** or **Mod Manager → Make Mods → `Manage game intros`** so Mod Manager converts it cleanly with the bundled `ffmpeg`.
- **Want to rewatch the vanilla v0.8, v0.9, or Beta intros anytime?** Watch them under **Main Menu → `Vault`** (`INTRO 0.8`, `INTRO 0.9`, `INTRO BETA`) or with **`PREVIEW INTRO`** right here!

:::
