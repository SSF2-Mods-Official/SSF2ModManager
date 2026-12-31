---
title: Edit CSS Icon
summary: Customize any expansion character's Character Select icon — portrait framing, zoom, custom PNG, two-line nameplate, horizontal flip, and Beta base recolor.
order: 25
---

> **Quick Launch:** [Open "Edit CSS icon" in Mod Manager](ssf2mm://open/make-mods/edit-css-icon)

![Edit CSS icon editor](../_images/ui-edit-css-icon.png)

**Edit CSS icon** generates a crisp `352×352` Character Select icon (`assets/select.png`) using the exact same mask, border chrome, and nameplate layout SSF2 Shell renders in-game — so the live preview matches the in-game tile pixel-for-pixel.

## Quick Start

1. Open **Make Mods → `Edit CSS icon`** and choose any installed expansion fighter from **`Expansion character`**.
2. Drag the portrait inside the large preview box to reposition it and scroll your mouse wheel to zoom.
3. Edit **`Nameplate text`** (type a **double space** for a two-line name) and click **`Save CSS icon`**.

---

## Every Control Explained

### Left Side — Interactive Preview
- **Large masked preview:** Left-click and **drag** freely anywhere inside the box (no artificial drag walls) and **scroll** to zoom.
- **`Current select.png`:** Shows what is currently saved on disk in `assets/select.png` before your edits.
- **`New (in-game size)`:** Shows an exact 1:1 preview at actual in-game CSS tile size so you can check readability at a glance.
- **`Reset fit`:** Resets your zoom and pan position back to default.

### Right Side — Nameplate, Image & Framing
- **`Nameplate text`:** The uppercase name drawn across the top bar of the CSS icon.
  - **Two-line names:** Type a **double space (`  `)** where you want a clean line break (for example, `SUPER  SONIC` puts `SUPER` on line 1 and `SONIC` on line 2).
  - **`Also update display name in info.json`:** Check this if you want the character’s display name in Mod Manager lists and in-game menus to update alongside the icon text.
- **`Portrait / bust image`:**
  - **`Choose image…`** — Picks a custom `.png` image (opens directly inside that character’s `assets/` folder for convenience).
  - **`Revert`** — Undoes a newly chosen image before saving.
  - **`Also replace character portrait (charselect.png)`** — Replaces the large Character Select bust portrait with your chosen PNG as well.
  - **`Apply base costume recolor to PA`** *(Beta characters with a base palette recolor in `costumes.json`)* — Toggles applying the character’s base costume recolor to the portrait artwork so the icon matches their in-game default palette.
- **`Zoom` slider (`25%` – `400%`)** & **`Flip image horizontally`:** Fine-tune scale or mirror the portrait so your character faces the direction you prefer.
- **`Position nudge` (`←` `→` `↑` `↓`):** Moves the portrait 4 pixels per click — **hold `Shift` while clicking** for ultra-precise **1-pixel** nudges.

### Bottom Bar
- **`Save CSS icon`** — Writes the updated `assets/select.png` and remembers your framing transform in `info.json`.
- **`Open assets folder`** — Opens `<character>\assets\` directly in File Explorer.

> **Fast Shortcut:** If you only need quick pan/zoom adjustments (without changing nameplate text or swapping the PNG), you can also hover and **drag / scroll / double-click** directly on any character’s icon inside [Manage Mods → Characters](manage-mods.md)!
