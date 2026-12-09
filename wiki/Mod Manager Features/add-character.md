---
title: How to Add or Clone a Character
summary: Clone an existing fighter to edit, import a character SWF/SSF, and place them on the select screen.
order: 70
---

Open **Make Mods** → **Character**.

## Option A: Clone a Character (Make Your Own)

Cloning copies a fighter already in your game into a brand-new pack so you never break the original:

1. **Character to clone:** Pick the fighter you want to base yours on.
2. **Display name:** The name shown in-game (spaces are fine, e.g. `Clone Dee`).
3. **Character name (linkages):** Auto-filled from your display name using letters, numbers, and underscores (`Clone_Dee`). If the box turns red, that ID is already taken — pick a different name.
4. **Keep using clone's assets:**
   - **Checked:** Shares the original fighter's UI portraits/sounds (faster, smaller).
   - **Unchecked:** Gives your clone its own separate assets so you can customize everything.
5. **Do not convert to FLA:** Leave **unchecked** if you want an editable `.fla` file (for Adobe Animate / Flash CS6) generated in `FLA/`.
6. Click **Clone character** and wait for it to finish.

## Option B: Import a Loose Character File (`.swf` / `.ssf`)

Use **Import a character** only when you have a loose `.swf` or `.ssf` fighter file:

1. Click **Browse** and select one or more `.swf` / `.ssf` files.
2. Check **Do not convert to FLA** if you just want to play without an `.fla` export.
3. Click **Import**.

*(If the mod is a `.ssfe` or `.zip` archive, use **Package mods → Install a mod archive** instead.)*

## Step 2: Put Them on the Character Select Screen

1. Make sure your new character is checked **On** under **Characters** in **Manage Mods**.
2. Click **Character select** on the Character screen (or **Open character select editor** in **Manage Mods**).
3. Drag your new fighter onto any cell on the grid (add a row or page if your grid is full).

> **Tip:** If you only want a recolor (not a brand-new slot), use [Palette Maker](music-player.md) instead, or mark an imported pack as an **Alt** on its card in **Manage Mods**.
