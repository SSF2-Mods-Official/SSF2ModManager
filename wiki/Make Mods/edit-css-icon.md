---
title: Edit CSS Icon
summary: Complete guide to framing expansion fighter CSS icons pixel-for-pixel — portrait drag/zoom, custom PNG upload, two-line nameplates, horizontal flip, 1px Shift nudging, and Beta base recolor preview.
order: 25
---

> **Quick Launch:** [Open "Edit CSS icon" in Mod Manager](ssf2mm://open/make-mods/edit-css-icon)

**Edit CSS icon** builds a crisp `352×352` Character Select tile (`assets/select.png`) using the exact same mask, border chrome, and nameplate typography **SSF2 Shell** renders in-game — so what you see in the live preview matches the actual Character Select screen pixel-for-pixel.

---

## Part 1: Overview & Complete Visual Breakdown

### Annotated `Edit CSS icon` Studio

![Annotated Edit CSS Icon studio showing Character selector, interactive drag/zoom canvas, in-game size preview, nameplate text, custom PNG upload, zoom/flip/nudge controls, and Save CSS icon button](../_images/m-mm-make-edit-css.png)

#### ① Top Bar — Character Selector
- **`Expansion character` dropdown:** Pick any installed expansion fighter (Beta, v0.9b, clone, or Echo) whose CSS icon you want to edit.

#### ② Left Side — Live Masked Canvas & Size Comparisons
- **Large Interactive Preview:** Left-click and **drag** freely anywhere inside the tile (no artificial drag walls) and **scroll your mouse wheel** to zoom in or out smoothly.
- **`Current select.png`:** Shows what is currently saved on disk in `assets/select.png` so you can compare before vs. after.
- **`New (in-game size)`:** Exact 1:1 preview at actual in-game CSS tile size — ideal for checking if your character’s face and text stay readable at real scale.
- **`Reset fit`:** Snaps zoom and pan position back to default framing.

#### ③ Right Side — Nameplate, Portrait Image, Zoom, Flip & Precision Nudge
| Control | What It Does |
| --- | --- |
| **`Nameplate text`** | The uppercase text rendered across the top bar of the CSS icon. **Type a double space (`  `)** to create a clean two-line nameplate (for example, `SUPER  SONIC` renders `SUPER` on line 1 and `SONIC` on line 2). |
| **`Also update display name in info.json`** | Check this if you want the character’s Display Name across Mod Manager and in-game menus to update alongside the nameplate text. |
| **`Choose image…` & `Revert`** | Replaces the artwork with any custom **`.png`** image (the file picker opens straight inside that character’s `assets/` folder). Click **`Revert`** anytime before saving to undo a newly picked PNG. |
| **`Also replace character portrait (charselect.png)`** | Updates the large Character Select bust portrait (`charselect.png`) with your chosen PNG at the same time. |
| **`Apply base costume recolor to PA`** *(Beta fighters with a base recolor in `costumes.json`)* | Applies the fighter’s base costume recolor onto the portrait artwork so the CSS icon matches their default in-game colors. |
| **`Zoom` slider (`25%` – `400%`)** | Smooth numeric zoom control alongside mouse-wheel zooming. |
| **`Flip image horizontally`** | Mirrors the portrait left-to-right so your character faces the direction you prefer on the CSS grid. |
| **`Position nudge` (`←` `→` `↑` `↓`)** | Moves the portrait **4 pixels** per click — **hold `Shift` while clicking** for ultra-precise **1-pixel** nudges! |

#### ④ Bottom Bar — Save & Folder Shortcuts
- **`Save CSS icon`** — Renders and writes the updated `assets/select.png` and remembers your framing transform in `info.json`.
- **`Open assets folder`** — Opens `<character>\assets\` directly in File Explorer.

---

### Fast Alternative: Inline Pan & Zoom Inside Manage Mods

If you don't need to change the nameplate or replace the PNG image — and just want to quickly center or zoom an icon — you can do it right inside **Manage Mods → `Characters`** (**②** below): hover the portrait, **drag** to pan, **scroll** to zoom, or **double-click** to reset!

![Annotated Manage Mods Characters view highlighting the inline CSS icon drag/zoom preview on each character card](../_images/m-mm-manage-characters.png)

---

## Part 2: Step-by-Step How-To Guides

### How Do I Fix a Cropped, Tiny, or Off-Center Character Icon?

1. Open **Make Mods → `Edit CSS icon`**.
2. Pick your fighter from the **`Expansion character`** dropdown (**①** above).
3. **Scroll** up on the large preview canvas (**②**) (or drag the **`Zoom`** slider in **③**) until the character’s head/upper torso fills the tile cleanly.
4. **Click and drag** inside the canvas (**②**) to center their face below the nameplate bar.
5. Use **`←` `→` `↑` `↓`** (holding **`Shift`** for 1px precision) while glancing at **`New (in-game size)`**, then click **`Save CSS icon`**!

![Step guide highlighting portrait drag/zoom, double-space nameplate text, and Save CSS icon](../_images/m-step-edit-css-save.png)

6. Launch SSF2 Shell to see your updated CSS portrait pixel-for-pixel in-game!

---

### How Do I Create a Clean Two-Line Nameplate (e.g., `META  KNIGHT` or `SUPER  SONIC`)?

1. Pick your fighter in **`Edit CSS icon`**.
2. Click inside **`Nameplate text`** (**③**).
3. Type the first line, press the **Spacebar TWICE (`  `)**, then type the second line (for example: `ULTRA  INSTINCT`).
4. Check **`New (in-game size)`** to confirm both lines sit cleanly inside the top bar.
5. Click **`Save CSS icon`** (**④**)!

---

### How Do I Replace Both the CSS Tile AND the Large Character Select Bust Portrait with Custom Art?

1. Save your high-resolution transparent `.png` artwork on your PC (or inside `<character>\assets\`).
2. In **`Edit CSS icon`**, click **`Choose image…`** (**③**) and pick your `.png`.
3. Check **`Also replace character portrait (charselect.png)`** so the large Character Select player-box bust updates too.
4. Check **`Flip image horizontally`** if your artwork faces the wrong way.
5. Drag and zoom to frame the face inside the CSS tile, then click **`Save CSS icon`** (**④**).
6. Launch **SSF2 Shell** and check **Character Select** — both the tile and bust portrait now show your new artwork!
