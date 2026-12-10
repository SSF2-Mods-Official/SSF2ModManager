---
title: Create a Stage
summary: Clone an existing stage into an expansion pack with an editable FLA and extracted assets, then test it in-game.
order: 80
---

> **Quick Launch:** [Open "Create a stage" in Mod Manager](ssf2mm://open/make-mods/create-stage)

![Create a stage screen](../_images/ui-create-stage.png)

Cloning duplicates any stage already in your game into its own expansion pack so you can customize its geometry, artwork, camera, and music without modifying vanilla files.

## Step 1: Clone a Base Stage

1. Open **Make Mods** → **Create a stage**.
2. **Stage to base yours on:** Choose the vanilla or expansion stage you want to clone.
3. **Display name:** Type the stage name shown on the Stage Select Screen.
4. **Internal ID:** Auto-filled from your display name (used for linkages and folder name).
5. Click **Create stage**.

Mod Manager automatically:
- Converts the stage into an editable **`.fla`** inside `FLA/` for Adobe Animate / Flash CS6
- Extracts available stage assets into the pack folder
- Registers the stage in your expansion list so it shows up automatically on the Stage Select Screen

## Step 2: Test & Reorder In-Game

- Click **Test in-game** on the completion screen to load straight into Training mode on your new stage.
- Click **Open mod folder** to edit your `.fla` or replace `stagepreview.png`.
- To move where your stage appears on the grid, open **Manage Mods** → **Open stage select editor** and drag it to any slot.

## Related Stage Tools

- Want to put a PNG, GIF, MP4, FLV, or SWF behind an existing stage without Flash? See [Stage Backgrounds](stage-backgrounds.md).
- Have a loose `.swf` or `.ssf` stage file to add? See [Import a Stage](import-stage.md).
