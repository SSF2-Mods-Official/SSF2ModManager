---
title: Import a Stage
summary: Complete guide to importing loose .swf or .ssf stage files — or Beta, v0.9b, FMC, and Sandbox stage folders — with automatic real-camera preview capture and unnamed-stage naming prompts.
order: 55
---

> **Quick Launch:** [Open "Import a stage" in Mod Manager](ssf2mm://open/make-mods/import-stage)

Use **Import a stage** whenever you have loose **`.swf`** or **`.ssf`** stage files on your computer — or want to batch-scan a **Beta**, **v0.9b**, **FMC**, or **Sandbox** stage folder. Mod Manager automatically installs each stage into `<SSF2 Shell>\expansions\stages\`, captures a real camera shot for `stagepreview.png`, and makes sure every stage has a clean readable name on Stage Select.

> **Have a `.ssfe`, `.zip`, `.rar`, or `.7z` archive instead?** Drag and drop it onto Mod Manager or use [Import a Mod Pack](import-mod-pack.md). Looking to port Rivals of Aether, Crusade, or MUGEN stages? See [Porting RoA](porting-roa.md), [Porting Crusade](porting-crusade.md), or [Porting MUGEN](porting-mugen.md)!

---

## Part 1: Overview & Complete Visual Breakdown

### Annotated `Import a stage` Window

![Annotated Import a stage window showing Browse files, Browse folder, pending stage list with display names, preview capture, and Import stages button](../_images/m-ui-import-stage.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`Browse files…` & `Browse folder…`** | **`Browse files…`** adds one or more loose `.swf` / `.ssf` stage files. **`Browse folder…`** scans a Beta, v0.9b, FMC, or Sandbox folder for stages automatically. *(Use **`Clear list`** anytime to reset.)* |
| **②** | **Pending Stage Queue** | Lists every queued stage so you can review or rename any stage’s **`Display name`** before importing. |
| **③** | **Automatic Preview Capture & Unnamed Prompt** | Mod Manager automatically captures a real camera shot for `stagepreview.png`. If a stage file has no embedded title, Mod Manager prompts you to type a friendly name so it never shows up on Stage Select as a cryptic filename! |
| **④** | **`Import stages`** | Installs every queued stage cleanly into `<SSF2 Shell>\expansions\stages\` so it appears on Page 2+ of Stage Select. |

---

## Part 2: Step-by-Step How-To Guides

### How Do I Import Loose `.swf` / `.ssf` Stage Files (Including v0.9b, FMC & Sandbox)?

1. Open **Mod Manager → `Make Mods` → `Import a stage`**.
2. Click **`Browse files…`** (**①** above) and pick your `.swf` or `.ssf` stage file(s) — or click **`Browse folder…`** to scan an entire stage folder.
3. Review the pending list (**②**) and edit any stage display names you want to clean up.
4. Click **`Import stages`** (**④**).
5. If Mod Manager displays the **Unnamed stage prompt**, type a clean display name for the stage and confirm.
6. Launch **SSF2 Shell**, open **Stage Select**, and click **`← PAGE 1 →`** to flip to Page 2+ and play your imported stage!

---

### How Do I Manage, Credit, Reorder, or Add Music to My Imported Stages?

- **Toggle, inspect folder, or uninstall:** Open **Manage Mods → `Stages`** (below).

![Annotated Manage Mods Stages view showing search, type filter, Copy Credits, and per-stage controls](../_images/m-mm-manage-stages.png)

- **Move onto Page 1 of Stage Select:** Open [Stage Select Editor](stage-select-editor.md).
- **Customize stage music:** Open [My Jukebox & Stage Playlists](music-player.md) → **`By Stage`** and pick your imported stage!
- **Clone a built-in stage to edit its `.fla` in Flash:** Use [Create a Stage](add-stage.md).
