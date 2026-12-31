---
title: Create a Stage
summary: Complete guide to cloning any vanilla or expansion stage into a standalone expansion pack with editable FLA and stagepreview.png, playtesting, rearranging on Stage Select, and assigning music.
order: 30
---

> **Quick Launch:** [Open "Create a stage" in Mod Manager](ssf2mm://open/make-mods/create-stage)

**Create a stage** duplicates any vanilla or expansion stage already in your SSF2 Shell installation into its own standalone expansion pack so you can edit platforms, ledges, camera bounds, blast zones, hazards, and artwork in **Adobe Animate / Flash CS6** *(or Experimental [Peptide](peptide.md))* — without ever overwriting vanilla game files.

> **Don’t need Flash?**
> - Just want to put a custom image, GIF, video, or SWF behind an existing stage? Use [Stage & Camera Backgrounds](stage-backgrounds.md).
> - Want to port stages from Rivals of Aether, Crusade, or MUGEN? See [Porting RoA](porting-roa.md), [Porting Crusade](porting-crusade.md), or [Porting MUGEN](porting-mugen.md).
> - Want to draw custom 2D/3D stages right inside SSF2 Shell? Try the experimental [2D & 3D Stage Builder](stage-builder.md)!

---

## Step-by-Step Guide

:::steps
:::step 1. Open Make Mods → Create a stage
![Annotated Make Mods top section highlighting Create a stage under CREATE](../_images/m-mm-make-top.png)

**Do this:** Open **Mod Manager**, click **`Make Mods`**, and under **`CREATE`** click **`Create a stage`** *(or click the **Quick Launch** button above)*.

**You should see:** The **`Create a stage`** setup screen opens showing the base stage dropdown, Display Name, Internal ID, and optional Peptide checkbox.

:::stuck Stuck on this step?
Already have a loose `.swf` or `.ssf` stage file downloaded on your PC? Use [Import a Stage](import-stage.md) instead of cloning!
:::
:::step 2. Pick a Base Stage, Name It & Click Create stage
![Annotated Create a stage screen showing Base Stage selector, Display Name, Internal ID, Optional Peptide checkbox, and Create Stage button](../_images/m-ui-create-stage.png)

**Do this:** Choose a template layout, name your stage, and click **`Create stage`**:
1. In **`Stage to base yours on`** (**①**), pick the vanilla or expansion stage whose platform layout or code structure is closest to your idea (e.g., *Battlefield* for 3 platforms or *Final Destination* for a clean flat deck).
2. Type your **`Display name`** (**②**, e.g., `Sky Sanctuary`) and confirm **`Internal ID`** (**③**) shows no duplicate warning.
3. Leave **`Setup for Peptide (Experimental)`** (**④**) **unchecked** for Adobe Animate / Flash CS6 — OR check it only if editing inside Experimental [Peptide](peptide.md).
4. Click **`Create stage`** (**⑤**).

**You should see:** Mod Manager clones the stage into `<SSF2 Shell>\expansions\stages\<Internal_ID>\`, decompiles an editable `.fla`, generates `stagepreview.png` and `info.json`, and opens the **`Stage created!`** screen (`Test in-game`, `Open mod folder`, `Clone another stage`)!

:::stuck Stuck on this step?
If **`Internal ID`** shows a duplicate warning, add a short suffix (like `Sky_Sanctuary_2`) so it doesn’t collide with an existing stage.
:::
:::step 3. Test Your Clone & Edit the `.fla` (or Peptide Project)
![Annotated Peptide Installation screen showing Download Peptide and Launch Peptide alongside standard FLA editing](../_images/m-mm-make-peptide.png)

**Do this:** Click **`Test in-game`** first to verify your clean clone loads in Training Mode. Then click **`Open mod folder`** to customize your stage:
- **Adobe Animate / Flash CS6:** Open `FLA\*.fla`, adjust platforms, hazards, camera bounds, or artwork, and **Publish / Export Movie** directly over **`<Internal_ID>.swf`**.
- **Experimental Peptide:** If you checked `Setup for Peptide`, click **`Open in Peptide`**, make visual edits, and press **`Ctrl + E`** to export back into your stage folder!
- **Stage Thumbnail:** Replace **`stagepreview.png`** inside the stage folder with a crisp screenshot or art of your stage.

**You should see:** Your updated `<Internal_ID>.swf` and `stagepreview.png` load cleanly inside SSF2 Shell!

:::stuck Stuck on this step?
Never rename `<Internal_ID>.swf` or the stage folder by hand after cloning — internal linkages depend on that exact ID.
:::
:::step 4. Move Your Stage to Page 1 & Assign Custom Music
![Annotated Stage Select Editor showing SORT/REMOVE, ADD, NEXT PAGE, and BACK controls](../_images/m-shell-sss-editor.png)

**Do this:** Expansion stages start on **Page 2+** of Stage Select. Open **Manage Mods → `Open stage select editor`** (or in-game **Options → `MOD MENU` → `EDIT STAGE SELECT`**) to drag your stage onto **Page 1**, then open [My Jukebox](music-player.md) → **`By Stage`** to assign stock or uploaded `.mp3` songs!

**You should see:** Your custom stage sits right where you want it on Stage Select with your chosen soundtrack playing in matches.

:::stuck Stuck on this step?
Don’t see your stage on Stage Select? Restart SSF2 Shell, check **Manage Mods → `Stages`** to verify **`Enabled`** is checked, and click **`← PAGE 1 →`** to check Page 2+!
:::
:::step 5. Fill In Credits & Package Your Stage as a Clean `.ssfe`
![Step guide highlighting checking local mods and clicking Package to export an FLA-free .ssfe](../_images/m-step-package-ssfe.png)

**Do this:** Open **Make Mods → `Edit mod info`** to save your Creator name, Version, and Description into `info.json`, then open **Make Mods → `Package a mod to share`**, check your stage, and click **`Package`**!

**You should see:** Mod Manager creates a lightweight, FLA-free **`.ssfe`** ready to share on Discord or upload under **Map** on GameBanana!

:::stuck Stuck on this step?
Remember that GameBanana calls stages **Maps** — see [Package & Share a Mod](package-mods.md) for the complete upload checklist!
:::
:::

---

## Complete Visual Reference

### Annotated `Create a stage` Window

![Annotated Create a stage screen showing Base Stage selector, Display Name, Internal ID, Optional Peptide checkbox, and Create Stage button](../_images/m-ui-create-stage.png)

| Callout | Field / Control | What It Does |
| --- | --- | --- |
| **①** | **`Stage to base yours on`** | Pick the vanilla or expansion stage whose platform layout or code structure you want to start from (for example, *Battlefield* for a 3-platform layout or *Final Destination* for a clean flat stage). |
| **②** | **`Display name`** | The stage title shown on Stage Select and in Manage Mods. |
| **③** | **`Internal ID`** | Auto-filled from your Display Name using letters, numbers, and underscores only (used for the folder name, `.swf` file, and internal ActionScript linkages). |
| **④** | **`Setup for Peptide (Experimental)`** | Leave **unchecked** for standard **Adobe Animate / Flash CS6** modding. Check only if editing in experimental [Peptide](peptide.md). |
| **⑤** | **`Create stage`** | Clones the stage, rewires linkages, generates `stagepreview.png` and `info.json`, and decompiles an editable `.fla`! |

### What Gets Created Inside `<SSF2 Shell>\expansions\stages\<Internal_ID>\`

| File / Folder | Purpose |
| --- | --- |
| **`<Internal_ID>.swf`** | Playable stage file automatically registered on Stage Select (Page 2+). |
| **`FLA\`** | Editable `.fla` source file for **Adobe Animate / Flash CS6** — export back over `<Internal_ID>.swf` when you make edits. *(Automatically excluded when packaging `.ssfe`!)* |
| **`stagepreview.png`** | Stage Select grid thumbnail — replace with your own screenshot/art anytime! |
| **`info.json`** | Stage metadata (Display Name, Creator, Version, Description, Dependencies). |

---

## More How-To Guides

### Want to Test Stage Edits Rapidly?

Open [Configure](configure.md), set **`Starting menu`** to **`Training`**, check **`Load match immediately`**, select your custom stage, and click **`Launch`** — or launch with **`Debug`** on the Home screen to check for ActionScript warnings in the [Log Window](debug-and-hitboxes.md)!

:::details Troubleshooting Custom Stages

- **My edited stage throws an error or freezes on load:** Launch with **`Debug`** on the Mod Manager Home screen and check **`SSF2 Errors only`** in the [Log Window](debug-and-hitboxes.md) to spot the exact ActionScript error or missing symbol.
- **Stage Select thumbnail still shows the old base stage:** Replace `stagepreview.png` inside `<SSF2 Shell>\expansions\stages\<Internal_ID>\` and relaunch SSF2 Shell.

:::
