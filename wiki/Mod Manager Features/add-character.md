---
title: Create a Character
summary: Clone an existing fighter into a ready-to-edit expansion pack with FLA, assets, costumes, and instant in-game testing.
order: 70
---

> **Quick Launch:** [Open "Create a character" in Mod Manager](ssf2mm://open/make-mods/create-character)

![Create a character screen](../_images/ui-create-character.png)

Cloning copies any fighter already in your game into a brand-new, plug-and-play expansion pack so you never break the original fighter.

## Step 1: Clone a Base Fighter

1. Open **Make Mods** → **Create a character**.
2. **Character to base yours on:** Pick the fighter you want to use as your template (listed by Display Name).
3. **Display name:** Type the name shown in-game (spaces are fine, e.g. `Clone Dee`).
4. **Internal ID:** Auto-filled from your display name using letters, numbers, and underscores (`Clone_Dee`). If a warning appears, that ID is already taken — pick a different name.
5. Click **Create character** and wait for it to finish.

Mod Manager automatically builds a complete expansion folder under `expansions/character/<id>/` with:
- An editable **`.fla`** file inside `FLA/` (open in Adobe Animate / Flash CS6 and export back to `<id>.swf` in the pack folder when editing)
- Extracted **`assets/`** (CSS portraits, `select.png`, stock icon, and series icon)
- **`costumes.json`**, **`info.json`**, and **`announcer.mp3`**

## Step 2: Test & Customize

When cloning finishes, the **Character created** screen lets you:
- **Test in-game:** Launches straight into Training mode with your new character against a random vanilla opponent.
- **Edit CSS icon:** Jumps straight to [Edit CSS Icon](edit-css-icon.md) pre-selected to your new character so you can update their portrait and nameplate.
- **Open mod folder:** Opens the character's expansion folder in File Explorer.
- **Clone another character:** Start another clone right away.

## Need to Import an Existing Fighter File Instead?

- For loose `.swf` / `.ssf` files, see [Import a Character](import-character.md).
- For `.ssfe`, `.zip`, `.rar`, `.7z`, or extracted folders, see [Import a Mod Pack](import-mod-pack.md).
- If you only want a recolor (not a brand-new slot), use [Make a Costume Recolor](costume-recolors.md).
