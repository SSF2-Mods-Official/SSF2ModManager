---
title: Custom Colors (Palette Maker & Color Vault)
summary: Recolor any vanilla or expansion fighter live inside SSF2 Shell, edit linked forms together, preview on any stage, and share color sheets.
order: 40
---

> **Quick Launch:** [Open Custom Colors in Mod Manager](ssf2mm://open/make-mods/costume-recolor)

**Custom Colors** (based on the original **Palette Maker** created by **VAL**, built into and expanded by **SSF2 Shell**) lets you create, preview, save, and share custom fighter recolors right inside the game — no Flash, Photoshop, or external tools required.

## Quick Start (5 Steps)

1. Open **Make Mods → `Make a costume recolor`** in Mod Manager — or in-game go to **Vault → `Manage Costumes`** *(see below)* and open **Custom Colors**.
2. Pick any vanilla or expansion fighter using the **character dropdown** at the top-left.
3. Click any **color group** on the right (like `ARMS`, `GI TOP`, `EYES`) — or use **`PICK`** to click a color directly on the sprite.
4. Adjust the colors using **RGB** or **HSV** sliders (or type a `#HEX` code).
5. Type a name in **`COSTUME NAME:`** and click **`SAVE`** — your new costume automatically shows up when cycling costumes on Character Select!

![Vault menu showing Manage Costumes and Load Replay](../_images/shell-vault.png)

---

## Screen Overview — Every Button Explained

![Annotated Custom Colors studio inside SSF2 Shell](../_images/ui-costume-recolors-annotated.png)

### ① Top Bar
- **`COSTUME NAME:`** — Name your recolor (shown on Character Select and in Color Vault).
- **`SAVE`** — Saves your costume to your SSF2 Shell user profile (`expansions/user/`).
- **`?`** — Opens in-studio help tips.
- **`COSTUMES`** — Opens **Manage Costumes / Color Vault** to view, reorder, equip, delete, or import saved and community palettes.
- **`SHARE`** — Export your recolor as a shareable color sheet PNG, or import color sheets made by friends.
- **`SETTINGS`** — Opens studio display & preview preferences.
- **`BACK`** — Exits Custom Colors.

### ② Character Selector
- Use **`<` / `>`** or click the fighter name dropdown (e.g. `GOKU ▾`) to switch to any vanilla or expansion fighter.

### ③ Preview Toolbar
- **Undo (`↶`) / Redo (`↷`)** — Step backward or forward through your color edits.
- **`TEST`** — Playtest your recolor live right on the stage behind the studio!
- **`FLASH`** — Briefly flashes the currently selected color group on the sprite so you can see exactly which pixels belong to that group.
- **`VIEW`** — Hides the color UI so you can inspect your fighter cleanly on stage (see *Hidden-UI Studio Bar* below).
- **`RESET`** — Resets the character’s preview colors back to their unmodified base.

### ④ Shade Ramp & Isolation Tools
- **Shade swatches (left squares):** Click individual shades within the selected color group to fine-tune highlights, midtones, and shadows.
- **`MASK`** — Highlights masked regions of the sprite so you can see group boundaries clearly.
- **`ISOLATE`** — Isolates the active color group against the rest of the sprite for precision edits.
- **`SAME`** — Matches/links identical color shades together.
- **`SWITCH PRIMARY`** — Changes which shade acts as the primary anchor color for the group.

### ⑤ Color Groups & Palette Tools
- **Group list (e.g. `ARMS`, `EYES`, `GI TOP`):** Each row shows the region name, swatch preview, and live `R, G, B` values. Click a row to edit it.
- **`PALETTE`** — Load or apply preset/saved palettes.
- **`NEW GROUP`** — Split out a new custom color group for finer control.
- **`MULTI`** — Select and recolor multiple color groups together at once.

### ⑥ Color Picker & Sliders
- **`RGB` / `HSV` toggle** — Switch between Red/Green/Blue sliders and Hue/Saturation/Value sliders (HSV is usually easiest for shifting a whole outfit from red to blue while keeping shading natural).
- **`RESET`** — Resets only the currently selected color group.
- **`#HEX` box** — Paste or type an exact hex color (e.g. `#FF2A68`).
- **`PICK` (Eyedropper)** — Click **`PICK`**, then click directly on any pixel of the fighter sprite to jump straight to that pixel’s color group.
- **`RED` / `GRN` / `BLU` / `ALPHA`** sliders — Fine-tune each channel and transparency.

---

## Linked Forms & Hidden-UI Preview Bar

### Linked Forms (Transformations)
Characters with linked forms — such as **Zelda / Sheik** and **Bowser / Giga Bowser** — can be recolored and paired together cleanly:
- Saving a **Bowser / Giga Bowser** or **Zelda / Sheik** costume opens the pair list so both forms stay matched on the same costume slot.
- Both portrait and body palettes update cleanly without redrawing on every animation frame.

### While the Studio UI is Hidden (`VIEW`)
When you hide the color editor UI to admire or test your costume, a control bar sits along the bottom:
- **`Show UI`** — Brings the color editor back.
- **`Change music`** — Opens **My Jukebox** for the studio.
- **`Change stage`** — Opens Stage Select and reloads the studio on any stage you pick.
- **`Change time of day`** — Available on the Rest Area stage.
- **`Go to rest area`** — Returns the studio to the default Rest Area stage.
- *(Your last used stage and song are remembered per character!)*

:::details Troubleshooting Custom Colors

- **Recoloring vs. Cloning:** You do **not** need to clone a character just to give them a new costume. Custom Colors adds extra costume slots directly to the existing fighter. Use [Create a Character](add-character.md) only if you want a brand-new separate roster slot or moveset edits.
- **Where did my saved costume go?** On Character Select, select that fighter and cycle through their costumes — your custom recolor is appended to their costume list automatically, and you can manage or reorder slots under **Vault → Manage Costumes**.

:::
