---
title: Edit CSS Icon
summary: Customize any expansion character's Character Select icon — portrait framing, zoom, custom PNG, multi-line nameplate, and Beta base recolor.
order: 72
---

> **Quick Launch:** [Open "Edit CSS icon" in Mod Manager](ssf2mm://open/make-mods/edit-css-icon)

![Edit CSS icon editor](../_images/ui-edit-css-icon.png)

**Edit CSS icon** builds a crisp `352×352` Character Select icon (`assets/select.png`) using the exact same mask, chrome, and nameplate layout SSF2 Shell uses in-game — so the live preview matches the saved result pixel-for-pixel.

## What You Can Edit

1. **Character picker:** Select any installed expansion character. You'll see **Current `select.png`** side-by-side with the **Live Preview** and actual CSS-sized preview.
2. **Nameplate text:** Edit the uppercase nameplate displayed in the top bar.
   - Type a **double space** (`  `) anywhere in the name to force a clean **line break** onto a second line (great for long names like `SUPER  SONIC`).
   - Check **Also update character display name (`info.json`)** if you want the character's display name across menus and lists to match.
3. **Portrait image:**
   - Click **Choose image…** to pick a new `.png` portrait — File Explorer opens directly in the active character's `assets/` folder for convenience.
   - Check **Also replace `charselect.png`** if you want your chosen image to replace the character's main bust portrait too.
4. **Position, Zoom & Flip:**
   - **Click and drag** freely inside the preview to position the portrait anywhere in the mask (no artificial drag walls!).
   - Use the **Zoom** slider (or scroll wheel) and directional nudge buttons for fine adjustments, or check **Flip horizontal**.
5. **Apply base costume recolor (Beta characters):** When a Beta character has a base palette recolor in `costumes.json`, toggle this checkbox on or off to match their in-game base appearance.
6. Click **Save CSS icon** to write `assets/select.png` (and remember your framing transform in `info.json`).

> **Quick Tip:** You can also drag and scroll-zoom any character's CSS icon directly inside **Manage Mods → Characters** and in the import review dialog!
