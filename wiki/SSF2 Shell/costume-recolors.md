---
title: Custom Colors (Palette Maker & Color Vault)
summary: Complete guide to recoloring any vanilla or expansion fighter live inside SSF2 Shell — every studio button explained, linked forms (Zelda/Sheik, Bowser/Giga Bowser), live stage playtesting, and sharing color sheets.
order: 40
---

> **Quick Launch:** [Open Custom Colors in Mod Manager](ssf2mm://open/make-mods/costume-recolor)

**Custom Colors** (built on **VAL’s** original **Palette Maker** and expanded natively into **SSF2 Shell**) is a full live sprite-recoloring studio right inside SSF2. You can recolor *any* vanilla or expansion fighter, adjust highlights and shadows with precision, test your costume live in gameplay, pair transforming fighters together, and share color sheets with friends — with zero Flash or Photoshop required.

---

## Part 1: Overview & Complete Visual Breakdown

### How to Open Custom Colors (2 Ways)

1. **From Mod Manager:** Open **Make Mods → `Make a costume recolor`** (launches SSF2 Shell straight into Custom Colors).
2. **From Inside SSF2 Shell:** Go to **Main Menu → `Vault` → `MANAGE COSTUMES`** (**⑤** in the Vault screen below), then open **Custom Colors** / **Color Vault**.

![Annotated SSF2 Shell Main Menu showing the Vault button](../_images/m-shell-main-menu.png)

![Annotated Vault screen highlighting MANAGE COSTUMES at the bottom](../_images/m-shell-vault.png)

---

### Custom Colors Studio — Every Button & Panel Explained

![Annotated Custom Colors studio showing Top Bar, Character Selector, Preview Toolbar, Shade Ramp & Isolation Tools, Color Groups, and RGB/HSV/#HEX Sliders](../_images/m-shell-custom-colors.png)

#### ① Top Bar
| Button | What It Does |
| --- | --- |
| **`COSTUME NAME:`** | Type a custom name for your recolor (shown on Character Select and inside Color Vault). |
| **`SAVE`** | Saves your costume permanently to `SSF2 Shell\expansions\user\` so it appears automatically when cycling costumes on Character Select. |
| **`?`** | Opens built-in studio help tips. |
| **`COSTUMES`** | Opens **Manage Costumes / Color Vault** to view, equip, reorder, delete, or import saved and community palettes. |
| **`SHARE`** | Export your costume as a shareable color sheet `.png` (or import a friend’s color sheet!). |
| **`SETTINGS`** | Adjust studio preview and display preferences. |
| **`BACK`** | Exits Custom Colors. |

#### ② Character Selector
- Click **`<` / `>`** or open the fighter dropdown (e.g., `GOKU ▾`) to switch between **any** vanilla or expansion fighter in your installation.

#### ③ Preview Toolbar
- **Undo (`↶`) / Redo (`↷`)** — Step backward or forward through every color edit.
- **`TEST`** — Playtest your recolor live right on the stage behind the studio (move, jump, attack, and check special effects!).
- **`FLASH`** — Flashes the currently selected color group on the fighter sprite so you can instantly see *which exact pixels* belong to that group.
- **`VIEW`** — Hides the editor panels so you can admire your fighter cleanly on stage and use the **Hidden-UI Studio Bar** (explained below).
- **`RESET`** — Resets the entire fighter preview back to their default base palette.

#### ④ Shade Ramp & Isolation Tools
- **Shade Swatches (left column of squares):** Click any individual shade (highlight, midtone, shadow) inside the active color group to fine-tune lighting.
- **`MASK`** — Highlights masked sprite regions so you can inspect group boundaries clearly.
- **`ISOLATE`** — Isolates only the active color group against the rest of the sprite for clean precision editing.
- **`SAME`** — Links/matches identical shade values together.
- **`SWITCH PRIMARY`** — Changes which shade acts as the primary anchor color for that group.

#### ⑤ Color Groups & Palette Tools
- **Color Group List (e.g., `ARMS`, `EYES`, `GI TOP`):** Each row displays the region name, color swatch, and live `R, G, B` values. Click any row to start recoloring that region.
- **`PALETTE`** — Load or apply saved/preset color palettes.
- **`NEW GROUP`** — Split out a new custom color group for extra-granular control.
- **`MULTI`** — Select multiple color groups simultaneously and shift all of them together!

#### ⑥ Color Picker & Channel Sliders
- **`RGB` / `HSV` Toggle** — Switch between Red/Green/Blue sliders and Hue/Saturation/Value sliders. *(Tip: **`HSV`** is usually the easiest way to turn a red outfit into blue or gold while keeping all natural shading intact!)*
- **`RESET`** — Resets **only** the currently selected color group (leaves your other edits untouched).
- **`#HEX` Box** — Paste or type an exact hex code (for example, `#FF2A68` or `#00E5FF`).
- **`PICK` (Eyedropper)** — Click **`PICK`**, then click directly on any pixel of the fighter’s sprite to jump straight to that pixel’s color group automatically!
- **`RED` / `GRN` / `BLU` / `ALPHA` Sliders** — Fine-tune each channel and opacity.

---

### Hidden-UI Studio Bar & Linked Forms

- **When UI is Hidden (`VIEW`):** A slim studio bar appears at the bottom with **`Show UI`**, **`Change music`** (opens My Jukebox), **`Change stage`** (reloads the studio on any stage you pick), **`Change time of day`** (on Rest Area), and **`Go to rest area`**. Your last-used stage and song are remembered per character!
- **Linked Forms (Transformations):** Transforming fighters — such as **Zelda / Sheik** and **Bowser / Giga Bowser** — stay paired automatically. Saving a costume for either form opens the pair list so both forms stay matched on the exact same costume slot across portraits, body sprites, and HUDs.

---

## Part 2: Step-by-Step How-To Guides

### How Do I Create & Save My First Custom Fighter Recolor?

1. Open **Custom Colors** (**Make Mods → `Make a costume recolor`** *or* in-game **Vault → `MANAGE COSTUMES`**).
2. Use the **Character Selector** (**②** above) to pick the fighter you want to recolor.
3. Click **`PICK`** (**⑥**) and click right on the part of the fighter’s outfit you want to change (or click a named row like `GI TOP` in **⑤**).
4. Click **`FLASH`** (**③**) if you want to confirm exactly which pixels belong to that group.
5. Toggle **`HSV`** and slide **Hue** to shift the color cleanly while keeping all shading intact (or paste a `#HEX` code), then click **`TEST`** and **`SAVE`**.

![Step guide highlighting PICK, HSV sliders, TEST playtesting, COSTUME NAME, and SAVE in Custom Colors](../_images/m-step-colors-pick-hsv.png)

6. Repeat for hair, eyes, shoes, gloves, or aura groups.
7. Click **`TEST`** (**③**) to run around, jump, and throw moves to verify how your recolor looks in motion!
8. Type a name in **`COSTUME NAME:`** (**①**) and click **`SAVE`**.
9. Go to **Character Select**, pick that fighter, and cycle costumes — your custom recolor is already waiting in their costume slots!

---

### How Do I Share a Custom Costume with Friends (or Import Theirs)?

1. Open **Custom Colors**, load your saved costume from **`COSTUMES`** (**①**).
2. Click **`SHARE`** (**①**) to export a compact shareable **color sheet `.png`**.
3. Send that `.png` over Discord or GameBanana.
4. To import someone else’s costume: click **`SHARE`** (or **`COSTUMES`** → Import), select their color sheet `.png`, and save it to your fighter!

---

### How Do I Reorder, Manage, or Delete Saved Costumes?

1. Open **Vault → `MANAGE COSTUMES`** *(or click **`COSTUMES`** inside Custom Colors)*.
2. Select the fighter whose costumes you want to organize.
3. Reorder slots, preview community/Color Vault palettes, or delete old test recolors cleanly.

:::details Troubleshooting Custom Colors

- **Do I need to clone a character just to give them a new costume?** **No!** Custom Colors appends new costume slots directly onto the existing fighter. Only use [Create a Character](add-character.md) if you want a separate roster slot or moveset changes.
- **My costume saved, where is it on Character Select?** Pick the fighter on Character Select and cycle through their costumes (Attack/Special/Taunt depending on your bindings, or click their portrait) — custom costumes appear right after the built-in costumes.
- **Will updating Mod Manager delete my custom recolors?** No — all custom palettes are stored safely inside `SSF2 Shell\expansions\user\`.

:::
