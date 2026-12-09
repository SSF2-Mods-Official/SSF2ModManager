---
title: How to Add or Clone a Character
summary: Clone an existing fighter to edit, import a character SWF/SSF, and manage them in-game.
order: 70
---

Open **Make Mods** and pick **Create a character** or **Import a character**.

> **Quick Launch:** [Open "Create a character" in Mod Manager](ssf2mm://open/make-mods/create-character)

## Option A: Create a Character (Make Your Own)

Cloning copies a fighter already in your game into a brand-new, plug-and-play pack so you never break the original:

1. **Character to base yours on:** Pick the fighter you want to use as your template.
2. **Display name:** Type the name shown in-game (spaces are fine, e.g. `Clone Dee`).
3. **Internal ID:** Auto-filled from your display name using letters, numbers, and underscores (`Clone_Dee`). If a warning appears, that ID is already taken — pick a different name.
4. Click **Create character** and wait for it to finish.

Mod Manager automatically builds a complete folder with:
- An editable **`.fla`** file inside `FLA/` (open in Adobe Animate / Flash CS6 and export back to `.swf` in the pack folder when editing)
- Extracted **`assets/`** (CSS portraits, stock icon, and series icon)
- **`costumes.json`**, **`info.json`**, and **`announcer.mp3`**

When it finishes, the **Character created** screen lets you **Test in-game** (launches directly into Training mode against a random vanilla character), **Open mod folder**, **Clone another character**, or **Exit**.

## Option B: Import a Loose Character File (`.swf` / `.ssf`)

Use **Import a character** only when you have a loose `.swf` or `.ssf` fighter file:

1. Click **Browse files…** and select one or more `.swf` / `.ssf` files.
2. Check **Also convert to FLA** if you want an editable `.fla` export.
3. Click **Import**.

*(If the mod is a `.ssfe` or `.zip` archive, use **Make Mods → Import a mod pack** instead.)*

## Step 2: Check In-Game

Your new character is **enabled** under **Characters** in **Manage Mods** and added to your Character Select Screen automatically.

If you want to move or reorder where they sit on the grid, click **Open character select editor** in **Manage Mods** and drag them to any slot.

> **Tip:** If you only want a recolor (not a brand-new slot), use [Palette Maker](music-player.md) instead, or mark an imported pack as an **Alt** on its card in **Manage Mods**.
