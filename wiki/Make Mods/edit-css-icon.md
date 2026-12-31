---
title: Edit CSS Icon
summary: Complete guide to framing expansion fighter CSS icons pixel-for-pixel — portrait drag/zoom, custom PNG upload, two-line nameplates, horizontal flip, 1px Shift nudging, and Beta base recolor preview.
order: 25
---

> **Quick Launch:** [Open "Edit CSS icon" in Mod Manager](ssf2mm://open/make-mods/edit-css-icon)

**Edit CSS icon** builds a crisp `352×352` Character Select tile (`assets/select.png`) using the exact same mask, border chrome, and nameplate typography **SSF2 Shell** renders in-game — so what you see in the live preview matches the actual Character Select screen pixel-for-pixel.

---

## Step-by-Step Guide

:::steps
:::step 1. Open Edit CSS icon & Pick Your Expansion Fighter
![Annotated Edit CSS Icon studio showing Character selector, interactive drag/zoom canvas, in-game size preview, nameplate text, custom PNG upload, zoom/flip/nudge controls, and Save CSS icon button](../_images/m-mm-make-edit-css.png)

**Do this:** Open **Mod Manager → `Make Mods` → `Edit CSS icon`** *(or click the **Quick Launch** button above)* and pick your fighter from the top **`Expansion character`** dropdown (**①**).

**You should see:** The studio loads that fighter’s current `assets/select.png` on the left alongside the live masked preview and **`New (in-game size)`** 1:1 thumbnail.

:::stuck Stuck on this step?
Only expansion fighters (Beta, v0.9b, clones, or Echoes) appear in **`Expansion character`**. If your new character isn’t listed yet, confirm they are installed inside `SSF2 Shell\expansions\character\`.
:::
:::step 2. (Optional) Load a Custom PNG Portrait & Update the Bust
![Animated workflow showing dragging to pan, scrolling to zoom, typing a double-space two-line nameplate, and saving a CSS icon](../_images/w-mod-workflow-loop.webp)

**Do this:** Want to replace the default portrait artwork? Click **`Choose image…`** (**③**) to select any transparent **`.png`** image, check **`Also replace character portrait (charselect.png)`** if you want the large Character Select bust to update at the same time, and check **`Flip image horizontally`** if your character faces the wrong way.

**You should see:** Your new artwork appears immediately inside the live masked CSS frame *(click **`Revert`** anytime before saving to undo a newly picked PNG)*.

:::stuck Stuck on this step?
Editing a Beta fighter that uses a base costume recolor in `costumes.json`? Check **`Apply base costume recolor to PA`** so the portrait matches their default in-game palette!
:::
:::step 3. Drag, Zoom & Nudge for Pixel-Perfect Framing
![Step guide highlighting portrait drag/zoom, double-space nameplate text, and Save CSS icon](../_images/m-step-edit-css-save.png)

**Do this:** Frame the fighter’s face cleanly inside the CSS tile:
1. **Scroll your mouse wheel** on the large preview canvas (or drag the **`Zoom`** slider from `25%` to `400%`) until the head and upper torso fill the tile cleanly.
2. **Left-click and drag** freely anywhere inside the canvas to center their face right below the nameplate bar.
3. Click **`←` `→` `↑` `↓`** for **4-pixel** nudges — or **hold `Shift` while clicking** for **1-pixel** precision!

**You should see:** The **`New (in-game size)`** preview on the left updates live so you can verify readability at actual CSS tile size.

:::stuck Stuck on this step?
Dragged too far or lost the portrait off the edge? Click **`Reset fit`** right under the preview canvas to snap zoom and position back to default!
:::
:::step 4. Type a Clean Single- or Two-Line Nameplate & Save
![Annotated Manage Mods Characters view highlighting the inline CSS icon drag/zoom preview on each character card](../_images/m-mm-manage-characters.png)

**Do this:** Click inside **`Nameplate text`**, type the uppercase title (**press Spacebar TWICE (`  `)** to force a crisp two-line nameplate like `SUPER  SONIC` or `META  KNIGHT`), optionally check **`Also update display name in info.json`**, and click **`Save CSS icon`**!

**You should see:** `assets/select.png` writes to disk, **`Current select.png`** updates to match, and your framing transform is saved in `info.json`. Launch **SSF2 Shell** to see your new icon pixel-for-pixel on Character Select!

:::stuck Stuck on this step?
Just need a 2-second pan or zoom tweak later without changing the nameplate? Open **Manage Mods → `Characters`** (pictured above), hover over the character’s portrait, **drag** to move, **scroll** to zoom, or **double-click** to reset!
:::
:::

### Visual Check: Before vs. After Framing

:::compare Before: Off-Center & Cramped | After: Framed Portrait + Two-Line Nameplate
![Off-center cropped CSS bust and cramped single-line nameplate mistakes](../_images/w-cmp-css-bad.png)
Head cropped by the nameplate bar, portrait floating off-center, and long text squished onto one cramped line.
===
![Crisp centered Sonic CSS bust with clean two-line ALL-STAR SONIC nameplate](../_images/w-cmp-css-good.png)
Centered bust below the top bar, crisp two-line nameplate using a double space (`  `), checked at 1:1 **`New (in-game size)`**.
:::

---

## Complete Visual Reference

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

## More How-To Guides

### Fast Alternative: Inline Pan & Zoom Inside Manage Mods

If you don’t need to change the nameplate or replace the PNG image — and just want to quickly center or zoom an icon — you can do it right inside **Manage Mods → `Characters`**: hover the portrait, **drag** to pan, **scroll** to zoom, or **double-click** to reset!

### How Do I Replace Both the CSS Tile AND the Large Bust Portrait?

1. Save your high-resolution transparent `.png` artwork on your PC (or click **`Open assets folder`** to drop it into `<character>\assets\`).
2. In **`Edit CSS icon`**, click **`Choose image…`** and pick your `.png`.
3. Check **`Also replace character portrait (charselect.png)`** so the large Character Select player-box bust updates too.
4. Drag, zoom, and flip if needed, then click **`Save CSS icon`** and launch **SSF2 Shell**!

:::details Troubleshooting CSS Icons

- **My updated icon isn’t showing in-game yet:** SSF2 Shell loads icons on startup — close `SSF2.exe` and relaunch after clicking **`Save CSS icon`**.
- **My two-line nameplate didn’t split onto two lines:** Make sure you pressed the Spacebar **twice (`  `)** between the first and second words (a single space keeps everything on one line).

:::
