---
title: Create a Character
summary: Clone any existing fighter into a standalone expansion pack complete with editable FLA, assets, costumes, announcer clip, and one-click testing.
order: 20
---

> **Quick Launch:** [Open "Create a character" in Mod Manager](ssf2mm://open/make-mods/create-character)

![Create a character screen](../_images/ui-create-character.png)

Cloning copies any vanilla or expansion fighter already in your build into a brand-new, plug-and-play expansion pack — so you can edit sprites, stats, hitboxes, or movesets without ever breaking the original fighter.

## Quick Start (Step-by-Step)

1. Open **Make Mods → `Create a character`**.
2. **Character to base yours on:** Pick the template fighter you want to clone (listed by Display Name).
3. **Display name:** Type the name shown on menus and CSS (spaces are fine, e.g. `Clone Dee`).
4. **Internal ID:** Auto-filled from your display name using letters, numbers, and underscores only (e.g. `Clone_Dee`). If a red warning appears, that ID is already used — tweak the name or ID.
5. *(Optional — Experimental)* Leave **`Setup for Peptide (Experimental)`** unchecked for standard Adobe Animate / Flash CS6 editing — or see [Peptide (Experimental)](peptide.md) if you want to edit visually in Peptide instead.
6. Click **`Create character`** and wait for cloning and FLA decompilation to finish.
   - *(If prompted to keep or clean old assets from the cloned fighter, pick which assets you want to keep.)*

---

## What Gets Created (Folder Anatomy)

Mod Manager creates `<SSF2 Shell>\expansions\character\<Internal_ID>\` with everything wired up and ready to play:

| File / Folder | Purpose |
| --- | --- |
| `<Internal_ID>.swf` | The playable fighter SWF loaded by SSF2 Shell. |
| `FLA\` | Editable `.fla` source file — open in **Adobe Animate** or **Flash CS6**, edit sprites/frames/code, and export back over `<Internal_ID>.swf` in the pack folder. |
| `assets/` | Extracted CSS icon (`select.png`), bust portrait (`charselect.png`), stock icon, and series icon. |
| `costumes.json` | Costume definitions for your fighter. |
| `info.json` | Mod metadata (Display Name, Creator, Version, Description, Dependencies). |
| `announcer.mp3` | Announcer callout clip (replace with your own `.mp3` to change what the announcer says!). |

---

## Step 2: Test & Customize From the Completion Screen

When cloning finishes, the **Character created!** screen gives you four immediate actions:

- **`Test in-game`** — Launches straight into **Training Mode** with your new character against a random vanilla opponent.
- **`Edit CSS icon`** — Opens [Edit CSS Icon](edit-css-icon.md) pre-selected to your new fighter so you can update their portrait and nameplate immediately.
- **`Open mod folder`** — Opens `<SSF2 Shell>\expansions\character\<Internal_ID>\` in File Explorer.
- **`Clone another character`** — Start another fighter right away.

## Editing & Testing Loop (Adobe Animate / Flash CS6)

1. Click **`Open mod folder`** and open the `.fla` inside `FLA\`.
2. Make your art, animation, or ActionScript edits.
3. Publish / Export Movie to **`<Internal_ID>.swf`** directly inside your character’s pack folder (replacing the cloned `.swf`).
4. Relaunch SSF2 Shell (or use [Configure](configure.md) → Training + `Load match immediately`) to playtest!
5. When finished, fill in your credits and export a clean `.ssfe` with [Package & Share a Mod](package-mods.md) *(it automatically excludes the heavy `FLA/` folder so your upload stays small)*.

:::details Need Something Different?

- **Just want a recolor, not a brand-new slot?** Use [Custom Colors](costume-recolors.md) — no Flash or cloning required.
- **Already have a `.swf` or `.ssf` character file to add?** Use [Import a Character](import-character.md).
- **Have a `.ssfe`, `.zip`, `.rar`, `.7z`, or unpacked folder?** Drag-and-drop it onto Mod Manager or use [Import a Mod Pack](import-mod-pack.md).

:::
