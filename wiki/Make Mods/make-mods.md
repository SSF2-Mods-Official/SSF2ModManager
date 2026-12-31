---
title: How to Start Making Mods
summary: Complete tour of the Make Mods workshop — pick your first beginner-to-advanced project, understand the Compress data folder (.ssf) toggle, and explore every Create, Music & Menus, Import & Share, and Tools action.
order: 10
---

> **Quick Launch:** [Open Make Mods in Mod Manager](ssf2mm://open/make-mods)

**Make Mods** is your all-in-one creator workshop inside Mod Manager. Whether you have never touched Flash in your life (and just want to recolor a character, upload MP3s, draw a companion Buddy, or build a custom Event) or you are an experienced modder cloning `.fla` files and compiling ActionScript 3 Shell mods, **Make Mods** gives every tool a plain, verb-first button — and every sub-screen has a **`?` / `Open Wiki ↗`** button that opens its guide directly.

---

## Step-by-Step Guide

:::steps
:::step 1. Open Make Mods & Pick Your First Project
![Annotated Make Mods top section showing Compress data folder toggle, CREATE tools, and MUSIC & MENUS shortcuts](../_images/m-mm-make-top.png)

**Do this:** Click **`Make Mods`** in Mod Manager (or click the **Quick Launch** button above) and pick a project under **`CREATE`** or **`MUSIC & MENUS`** that matches your tools:
- **0 External Tools:** **`Make a costume recolor`**, **`Manage music & stage playlists`**, **`Edit the menu background`**, or **`Make a new event`**.
- **Any Free Image Editor:** **`Edit CSS icon`** or **`Create a buddy`**.
- **Adobe Animate / Flash CS6 (or Experimental Peptide):** **`Create a character`** or **`Create a stage`**.

**You should see:** Every creation tool organized cleanly into **`CREATE`** and **`MUSIC & MENUS`** — with **`Compress data folder (.ssf)`** checked at the top for normal play.

:::stuck Stuck on this step?
Not sure what to build first? Start with [Create a Buddy](create-a-buddy.md) (just PNG sprites!) or [Make a New Event](add-event.md) (0 external tools!) — both take under 20 minutes from start to playable!
:::
:::step 2. Build or Import Your Content Inside Make Mods
![Annotated Make Mods bottom section showing IMPORT & SHARE actions and advanced TOOLS including Convert to FLA, Compile a mod folder, Pressor, and Experimental Peptide](../_images/m-mm-make-bottom.png)

**Do this:** Click the button for your project (or scroll down to **`IMPORT & SHARE`** if you already have `.swf`, `.ssf`, `.ssfe`, or `.zip` files on disk, or **`TOOLS`** for decompiling, compiling AS3, Pressor, or Experimental Peptide).

**You should see:** The dedicated sub-screen opens with clear fields and a built-in **`?` / `Open Wiki ↗`** button if you want step-by-step help for that tool.

:::stuck Stuck on this step?
Keep **`Compress data folder (.ssf)`** at the top **checked** while playing normally — only uncheck it when you specifically want to inspect uncompressed `.swf` files inside `SSF2 Shell\data\`.
:::
:::step 3. Polish Visuals & Playtest in Training or Debug Mode
![Annotated Edit CSS Icon screen showing interactive portrait framing, nameplate controls, and Save CSS icon button](../_images/m-mm-make-edit-css.png)

**Do this:** Polish fighter portraits with **`Edit CSS icon`** (or swap `stagepreview.png` for stages), then click **`Debug`** on the Mod Manager Home screen (or use [Configure](configure.md) → **`Training`** + **`Load match immediately`**) to test your mod and confirm zero errors in the [Log Window](debug-and-hitboxes.md).

**You should see:** Your custom character, stage, buddy, event, or audio loads cleanly in-game with crisp portraits and zero ActionScript errors.

:::stuck Stuck on this step?
Don’t see your new mod in-game? Restart SSF2 Shell after creating or importing, check **Manage Mods** to verify it is **`Enabled`**, and check **Page 2+** on Character Select or Stage Select!
:::
:::step 4. Fill In Credits (`Edit mod info`) & Export a Clean `.ssfe`
![Visual 4-step release pipeline from Edit mod info to Package .ssfe, Test Import, and Upload to GameBanana](../_images/w-package-flow-diagram.png)

**Do this:** Scroll to **`IMPORT & SHARE`**, open **`Edit mod info`** to save your Name, Creator, Type, Version, Description, and Dependencies into `info.json`, then open **`Package a mod to share`** and click **`Package`**!

**You should see:** Mod Manager exports a lightweight, FLA-free **`.ssfe`** file ready for Discord or GameBanana **1-Click Install**!

:::stuck Stuck on this step?
Want the full release and GameBanana submission checklist? Open [Package & Share a Mod](package-mods.md)!
:::
:::

---

## Complete Visual Reference

### Top Half of Make Mods (`Compress data folder`, `CREATE`, `MUSIC & MENUS`)

![Annotated Make Mods top section showing Compress data folder toggle, CREATE tools, and MUSIC & MENUS shortcuts](../_images/m-mm-make-top.png)

#### ① `Compress data folder (.ssf)` Toggle
Sits at the very top of **Make Mods**:
- **Checked (Default):** Keeps SSF2 Shell’s `data/` files compressed as `.ssf` (smaller disk footprint and standard playing format).
- **Unchecked:** Decompresses `data/` files into plain `.swf` files so you can inspect or study them directly in JPEXS or Flash tools. Re-check anytime to re-compress cleanly!

#### ② `CREATE` Section (8 Tools)
| Button | What It Does | Full Guide |
| --- | --- | --- |
| **`Create a character`** | Clones any vanilla or expansion fighter into a standalone expansion pack with editable `.fla`, extracted `assets/`, `costumes.json`, `info.json`, and `announcer.mp3`. | [Create a Character](add-character.md) · [Open](ssf2mm://open/make-mods/create-character) |
| **`Edit CSS icon`** | Frames fighter portraits, creates two-line nameplates, swaps `charselect.png`, flips horizontally, and applies Beta base recolors. | [Edit CSS Icon](edit-css-icon.md) · [Open](ssf2mm://open/make-mods/edit-css-icon) |
| **`Create a stage`** | Clones any vanilla or expansion stage into a standalone pack with editable `.fla` and `stagepreview.png`. | [Create a Stage](add-stage.md) · [Open](ssf2mm://open/make-mods/create-stage) |
| **`Create a buddy`** | Scaffolds a ready-to-edit companion buddy folder with `icon.png`, all 8 sprite strips, 3 template MP3s, and `buddy.json`. | [Create a Buddy](create-a-buddy.md) |
| **`Open stage background folder`** | Opens `<SSF2 Shell>\expansions\stage_backgrounds\` to drop custom `.png`, `.jpg`, `.gif`, `.mp4`, `.flv`, or `.swf` stage backdrops. | [Stage & Camera Backgrounds](stage-backgrounds.md) · [Open](ssf2mm://open/make-mods/stage-background) |
| **`Make a costume recolor`** | Launches SSF2 Shell directly into **Custom Colors (Palette Maker)**. | [Custom Colors](costume-recolors.md) · [Open](ssf2mm://open/make-mods/costume-recolor) |
| **`Make a new event`** | Remixes an Event match with custom stage, stage background, music, rules, and fighters — compiled automatically. | [Make a New Event](add-event.md) · [Open](ssf2mm://open/make-mods/new-event) |
| **`Compile an event`** | Rebuilds an existing custom Event pack after hand-editing its ActionScript *(greyed out until you create at least one custom event)*. | [Compile an Event](compile-event.md) · [Open](ssf2mm://open/make-mods/compile-event) |

#### ③ `MUSIC & MENUS` Section (3 Shortcuts)
Each button launches SSF2 Shell straight into that in-game editor *(cleanly restarting SSF2 if it is already open)*:
- **`Manage music & stage playlists`** → [My Jukebox & Stage Playlists](music-player.md) · [Open](ssf2mm://open/make-mods/music)
- **`Manage game intros`** → [Manage Game Intros](game-intros.md) · [Open](ssf2mm://open/make-mods/intros)
- **`Edit the menu background`** → [Menu Backgrounds](menu-background.md) · [Open](ssf2mm://open/make-mods/menu-background)

---

### Bottom Half of Make Mods (`IMPORT & SHARE` & `TOOLS`)

![Annotated Make Mods bottom section showing IMPORT & SHARE actions and advanced TOOLS including Convert to FLA, Compile a mod folder, Pressor, and Experimental Peptide](../_images/m-mm-make-bottom.png)

#### ① `IMPORT & SHARE` Section (5 Tools)
- **`Import a character`** — Import loose `.swf`/`.ssf` fighters or Beta / v0.9b / FMC / Sandbox character folders. → [Import a Character](import-character.md) · [Open](ssf2mm://open/make-mods/import-character)
- **`Import a stage`** — Import loose `.swf`/`.ssf` stages or Beta / v0.9b / FMC / Sandbox stage folders. → [Import a Stage](import-stage.md) · [Open](ssf2mm://open/make-mods/import-stage)
- **`Import a mod pack`** — Install `.ssfe`, `.zip`, `.rar`, `.7z` archives or extracted mod folders. → [Import a Mod Pack](import-mod-pack.md) · [Open](ssf2mm://open/make-mods/import-mod-pack)
- **`Edit mod info`** & **`Package a mod to share`** — Fill in `info.json` credits/dependencies and export clean `.ssfe` packs or shareable `.zip` builds. → [Package & Share a Mod](package-mods.md) · [Open](ssf2mm://open/make-mods/package-mod)

#### ② `TOOLS` Section (4 Tools)
- **`Convert a SSF2 file to FLA`** — Decompile any `.swf` or `.ssf` into an editable Flash `.fla`. → [Convert a SSF2 File to FLA](convert-to-fla.md) · [Open](ssf2mm://open/make-mods/convert-to-fla)
- **`Compile a mod folder`** — Compile custom ActionScript 3 SSF2 Shell mods using the bundled compiler. → [Compile a Mod Folder](compile-mod-folder.md) · [Open](ssf2mm://open/make-mods/compile-mod-folder)
- **`Use Pressor (compress / decompress)`** — Convert files manually between `.swf` and `.ssf`. → [Use Pressor](pressor.md) · [Open](ssf2mm://open/make-mods/pressor)
- **`Peptide (Experimental)`** — Optional experimental visual editor — kept separately under **Experimental** → [Peptide (Experimental)](peptide.md).

---

## More How-To Guides

### How Do I Pick the Right First Mod Project for My Skill Level?

| Your Skill Level | Best First Project | External Programs Needed? | Start Here |
| --- | --- | --- | --- |
| **Total Beginner (0 Tools)** | Recolor a fighter, upload `.mp3` songs, swap stage/menu backgrounds, or add a custom boot intro video. | **None** — everything is built right into SSF2 Shell! | [Custom Colors](costume-recolors.md) · [My Jukebox](music-player.md) · [Stage Backgrounds](stage-backgrounds.md) · [Manage Game Intros](game-intros.md) |
| **Beginner (Art / Sprites Only)** | Upgrade a fighter’s CSS icon & nameplate, or draw a companion Buddy from 8 sprite strips. | Any free image editor (*Paint.NET*, *GIMP*, *Aseprite*, *Photopea*) | [Edit CSS Icon](edit-css-icon.md) · [Create a Buddy](create-a-buddy.md) |
| **Intermediate (No Flash)** | Build a custom Event match with your own fighters/rules/music, or package a modpack to share with friends. | **None** — Mod Manager bundles the compiler! | [Make a New Event](add-event.md) · [Package & Share a Mod](package-mods.md) |
| **Advanced (Full Modding)** | Clone a character or stage `.fla` to edit movesets/sprites/hitboxes, or write ActionScript 3 Shell mods. | **Adobe Animate** / **Flash CS6** *(or Experimental [Peptide](peptide.md))* | [Create a Character](add-character.md) · [Create a Stage](add-stage.md) · [Compile a Mod Folder](compile-mod-folder.md) |

:::details Troubleshooting Make Mods

- **Why is `Compile an event` greyed out?** It automatically enables as soon as you create at least one custom Event with [Make a New Event](add-event.md).
- **Should I leave `Compress data folder (.ssf)` checked?** Yes — keep it checked for normal playing. Only uncheck it temporarily when inspecting raw `.swf` files in `SSF2 Shell\data\`.

:::
