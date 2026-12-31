---
title: Create a Stage
summary: Clone any existing stage into a standalone expansion pack with an editable FLA and extracted assets, then playtest immediately.
order: 30
---

> **Quick Launch:** [Open "Create a stage" in Mod Manager](ssf2mm://open/make-mods/create-stage)

![Create a stage screen](../_images/ui-create-stage.png)

Cloning duplicates any vanilla or expansion stage already in your build into its own standalone expansion pack so you can edit platforms, camera bounds, hazards, and artwork in **Adobe Animate / Flash CS6** without touching vanilla game files.

> **Don’t need Flash?**
> - Just want to put a custom image, GIF, video, or SWF behind an existing stage? Use [Stage Backgrounds](stage-backgrounds.md).
> - Want to build custom 2D/3D stages visually inside the game without Flash? Check out the [2D & 3D Stage Builder](stage-builder.md) under **Experimental**.

## Step-by-Step: Cloning a Stage

1. Open **Make Mods → `Create a stage`**.
2. **Stage to base yours on:** Pick the vanilla or expansion stage whose layout or structure you want to start from.
3. **Display name:** Type the stage name shown on Stage Select.
4. **Internal ID:** Auto-filled from your display name (letters, numbers, and underscores only — used for folder name and SWF linkages).
5. *(Optional — Experimental)* Leave **`Setup for Peptide (Experimental)`** unchecked for standard Adobe Animate / Flash CS6 editing — or see [Peptide (Experimental)](peptide.md).
6. Click **`Create stage`**.

Mod Manager automatically creates `<SSF2 Shell>\expansions\stages\<Internal_ID>\` with:
- A playable `<Internal_ID>.swf` registered on Stage Select
- An editable **`.fla`** inside `FLA\`
- **`stagepreview.png`** and **`info.json`**

---

## Testing & Editing Your Stage

From the **Stage created!** screen:
- **`Test in-game`** — Launches straight into Training Mode on your new stage.
- **`Open mod folder`** — Opens the stage folder in File Explorer so you can edit `FLA\*.fla` (export back to `<Internal_ID>.swf` when done) or replace `stagepreview.png`.
- **`Clone another stage`** — Start another stage immediately.
- **Reorder on Stage Select:** Open [Manage Mods](manage-mods.md) → **`Open stage select editor`** to drag your stage anywhere on the grid.
- **Assign custom music:** Open [My Jukebox](music-player.md) → **`By Stage`** and pick your new stage to customize its playlist!
