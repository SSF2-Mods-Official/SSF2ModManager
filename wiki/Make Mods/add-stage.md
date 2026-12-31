---
title: Create a Stage
summary: Complete guide to cloning any vanilla or expansion stage into a standalone expansion pack with editable FLA and stagepreview.png, playtesting, rearranging on Stage Select, and assigning music.
order: 30
---

> **Quick Launch:** [Open "Create a stage" in Mod Manager](ssf2mm://open/make-mods/create-stage)

**Create a stage** duplicates any vanilla or expansion stage already in your SSF2 Shell installation into its own standalone expansion pack so you can edit platforms, ledges, camera bounds, blast zones, hazards, and artwork in **Adobe Animate / Flash CS6** — without ever overwriting vanilla game files.

> **Don’t need Flash?**
> - Just want to put a custom image, GIF, video, or SWF behind an existing stage? Use [Stage & Camera Backgrounds](stage-backgrounds.md).
> - Want to port stages from Rivals of Aether, Crusade, or MUGEN? See [Porting RoA](porting-roa.md), [Porting Crusade](porting-crusade.md), or [Porting MUGEN](porting-mugen.md).
> - Want to draw custom 2D/3D stages right inside SSF2 Shell? Try the experimental [2D & 3D Stage Builder](stage-builder.md)!

---

## Part 1: Overview & Complete Visual Breakdown

### Annotated `Create a stage` Window

![Annotated Create a stage screen showing Base Stage selector, Display Name, Internal ID, Optional Peptide checkbox, and Create Stage button](../_images/m-ui-create-stage.png)

| Callout | Field / Control | What It Does |
| --- | --- | --- |
| **①** | **`Stage to base yours on`** | Pick the vanilla or expansion stage whose platform layout or code structure you want to start from (for example, *Battlefield* for a 3-platform layout or *Final Destination* for a clean flat stage). |
| **②** | **`Display name`** | The stage title shown on Stage Select and in Manage Mods. |
| **③** | **`Internal ID`** | Auto-filled from your Display Name using letters, numbers, and underscores only (used for the folder name, `.swf` file, and internal ActionScript linkages). |
| **④** | **`Setup for Peptide (Experimental)`** | Leave **unchecked** for standard **Adobe Animate / Flash CS6** modding. Check only if editing in experimental [Peptide](peptide.md). |
| **⑤** | **`Create stage`** | Clones the stage, rewires linkages, generates `stagepreview.png` and `info.json`, and decompiles an editable `.fla`! |

---

### What Gets Created Inside `<SSF2 Shell>\expansions\stages\<Internal_ID>\`

| File / Folder | Purpose |
| --- | --- |
| **`<Internal_ID>.swf`** | Playable stage file automatically registered on Stage Select (Page 2+). |
| **`FLA\`** | Editable `.fla` source file for **Adobe Animate / Flash CS6** — export back over `<Internal_ID>.swf` when you make edits. |
| **`stagepreview.png`** | Stage Select grid thumbnail — replace with your own screenshot/art anytime! |
| **`info.json`** | Stage metadata (Display Name, Creator, Version, Description, Dependencies). |

---

## Part 2: Step-by-Step How-To Guides

### How Do I Clone a Stage & Playtest It Right Away?

1. Open **Mod Manager** → **`Make Mods`** → **`Create a stage`**.
2. Choose a base stage in **`Stage to base yours on`** (**①** above).
3. Enter your **`Display name`** (**②**, e.g., `Sky Sanctuary`) and check that **`Internal ID`** (**③**) has no warning.
4. Leave **`Setup for Peptide (Experimental)`** (**④**) unchecked for Adobe Animate / Flash CS6 editing.
5. Click **`Create stage`** (**⑤**).
6. On the **`Stage created!`** completion screen:
   - Click **`Test in-game`** to boot straight into **Training Mode** on your brand-new stage!
   - Click **`Open mod folder`** to open `<SSF2 Shell>\expansions\stages\<Internal_ID>\` in File Explorer.
   - Click **`Clone another stage`** to start another stage.

---

### How Do I Edit My Cloned Stage, Update Its Thumbnail, & Move It to Page 1?

1. **Edit stage art & layout:** Open `FLA\*.fla` in **Adobe Animate / Flash CS6**, adjust platforms/backgrounds/art, and Export Movie directly over `<Internal_ID>.swf` in the stage folder.
2. **Update Stage Select thumbnail:** Replace `stagepreview.png` inside the stage folder with a crisp screenshot or icon of your stage.
3. **Move onto Page 1 of Stage Select:** Open **Manage Mods → `Open stage select editor`** (or in-game **Options → `MOD MENU` → `EDIT STAGE SELECT`**) to drag your stage onto Page 1! See [Stage Select Editor](stage-select-editor.md).

![Annotated Stage Select Editor showing SORT/REMOVE, ADD, NEXT PAGE, and BACK controls](../_images/m-shell-sss-editor.png)

4. **Assign custom stage music:** Open [My Jukebox](music-player.md) → **`By Stage`**, pick your new stage, and add stock or uploaded `.mp3` songs!
5. **Package & Share:** Fill in your credits with **`Edit mod info`** and export a clean `.ssfe` using [Package & Share a Mod](package-mods.md).
