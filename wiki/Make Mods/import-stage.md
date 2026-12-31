---
title: Import a Stage
summary: Complete guide to importing loose .swf or .ssf stage files — or Beta, v0.9b, FMC, and Sandbox stage folders — with automatic real-camera preview capture and unnamed-stage naming prompts.
order: 55
---

> **Quick Launch:** [Open "Import a stage" in Mod Manager](ssf2mm://open/make-mods/import-stage)

Use **Import a stage** whenever you have loose **`.swf`** or **`.ssf`** stage files on your computer — or want to batch-scan a **Beta**, **v0.9b**, **FMC**, or **Sandbox** stage folder. Mod Manager automatically installs each stage into `<SSF2 Shell>\expansions\stages\`, captures a real camera shot for `stagepreview.png`, and makes sure every stage has a clean readable name on Stage Select.

> **Have a `.ssfe`, `.zip`, `.rar`, or `.7z` archive instead?** Drag and drop it onto Mod Manager or use [Import a Mod Pack](import-mod-pack.md). Looking to port Rivals of Aether, Crusade, or MUGEN stages? See [Porting RoA](porting-roa.md), [Porting Crusade](porting-crusade.md), or [Porting MUGEN](porting-mugen.md) *(Experimental)*!

---

## Step-by-Step Guide

:::steps
:::step 1. Open Make Mods → Import a stage
![Annotated Make Mods bottom section highlighting Import a stage under IMPORT & SHARE](../_images/m-mm-make-bottom.png)

**Do this:** Open **Mod Manager → `Make Mods`**, scroll to **`IMPORT & SHARE`**, and click **`Import a stage`** *(or click the **Quick Launch** button above)*.

**You should see:** The **`Import a stage`** window opens with **`Browse files…`**, **`Browse folder…`**, and an empty stage queue.

:::stuck Stuck on this step?
Have a `.zip`, `.rar`, `.7z`, or `.ssfe` modpack instead of loose `.swf`/`.ssf` stage files? Drag and drop it directly onto Mod Manager or use [Import a Mod Pack](import-mod-pack.md)!
:::
:::step 2. Browse Loose `.swf` / `.ssf` Stage Files (or Scan a Folder)
![Annotated Import a stage window showing Browse files, Browse folder, pending stage list with display names, preview capture, and Import stages button](../_images/m-ui-import-stage.png)

**Do this:** Queue your stage files and check their display names:
1. Click **`Browse files…`** (**①**) to pick one or more loose `.swf` / `.ssf` stage files — **OR** click **`Browse folder…`** to scan an entire Beta, v0.9b, FMC, or Sandbox folder automatically.
2. Review the **Pending Stage Queue** (**②**) and rename any raw filenames into clean stage titles.
3. Click **`Import stages`** (**④**).

**You should see:** Mod Manager installs each queued stage into `<SSF2 Shell>\expansions\stages\` and automatically captures a real camera shot for `stagepreview.png`!

:::stuck Stuck on this step?
If a stage file has no embedded title, Mod Manager pops up the **Unnamed stage prompt** — just type a readable name and confirm so it never shows up as a cryptic filename on Stage Select!
:::
:::step 3. Launch SSF2 Shell & Find Your Stage on Page 2+
![Annotated Stage Select bottom bar showing Page arrows, SET STAGE BG, and My Jukebox](../_images/m-shell-sss-bar.png)

**Do this:** Click **`Home` → `Play`** in Mod Manager, go to **Stage Select**, and click **`← PAGE 1 →`** *(or press `SXP`)* to flip to **Page 2+** and pick your newly imported stage!

**You should see:** Your imported stage appears with its captured `stagepreview.png` thumbnail and loads cleanly into matches.

:::stuck Stuck on this step?
Want your imported stage right on **Page 1** of Stage Select? Open **Manage Mods → `Open stage select editor`** (or in-game **Options → `MOD MENU` → `EDIT STAGE SELECT`**) and drag it onto Page 1!
:::
:::step 4. Manage, Credit & Assign Custom Music to Your Imported Stage
![Annotated Manage Mods Stages view showing search, type filter, Copy Credits, and per-stage controls](../_images/m-mm-manage-stages.png)

**Do this:** Open **Manage Mods → `Stages`** anytime to toggle **`Enabled`**, inspect the stage folder, copy credits, or remove a stage — and open [My Jukebox & Stage Playlists](music-player.md) → **`By Stage`** to assign custom `.mp3` tracks to your imported stage!

**You should see:** Every imported stage cleanly searchable and organized by type (Beta, v0.9b, RoA, Crusade, MUGEN, Stage Builder) inside **Manage Mods → `Stages`**.

:::stuck Stuck on this step?
Want to clone a built-in stage so you can edit its `.fla` in Adobe Animate or Flash CS6? Use [Create a Stage](add-stage.md) instead!
:::
:::

---

## Complete Visual Reference

### Annotated `Import a stage` Window

![Annotated Import a stage window showing Browse files, Browse folder, pending stage list with display names, preview capture, and Import stages button](../_images/m-ui-import-stage.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`Browse files…` & `Browse folder…`** | **`Browse files…`** adds one or more loose `.swf` / `.ssf` stage files. **`Browse folder…`** scans a Beta, v0.9b, FMC, or Sandbox folder for stages automatically. *(Use **`Clear list`** anytime to reset.)* |
| **②** | **Pending Stage Queue** | Lists every queued stage so you can review or rename any stage’s **`Display name`** before importing. |
| **③** | **Automatic Preview Capture & Unnamed Prompt** | Mod Manager automatically captures a real camera shot for `stagepreview.png`. If a stage file has no embedded title, Mod Manager prompts you to type a friendly name so it never shows up on Stage Select as a cryptic filename! |
| **④** | **`Import stages`** | Installs every queued stage cleanly into `<SSF2 Shell>\expansions\stages\` so it appears on Page 2+ of Stage Select. |

---

## More How-To Guides

### Organizing & Customizing Imported Stages

- **Toggle, inspect folder, copy credits, or uninstall:** Open **Manage Mods → `Stages`**.
- **Move onto Page 1 of Stage Select:** Open [Stage Select Editor](stage-select-editor.md).
- **Customize stage music:** Open [My Jukebox & Stage Playlists](music-player.md) → **`By Stage`** and pick your imported stage!
- **Clone a built-in stage to edit its `.fla` in Flash:** Use [Create a Stage](add-stage.md).

:::details Troubleshooting Stage Imports

- **Stage didn’t show up on Stage Select:** Close and relaunch SSF2 Shell after importing, check **Manage Mods → `Stages`** to verify **`Enabled`** is checked, and flip to **Page 2+** with **`← PAGE 1 →`**.
- **Preview thumbnail looks blank or off:** Open the stage’s folder via **Manage Mods → `Stages` → `Open folder`** and replace `stagepreview.png` with any crisp screenshot you prefer!

:::
