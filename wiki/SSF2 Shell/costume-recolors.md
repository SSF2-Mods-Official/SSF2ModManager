---
title: Custom Colors (Palette Maker & Color Vault)
summary: Complete follow-along walkthrough and studio reference to recoloring any vanilla or expansion fighter live inside SSF2 Shell — PICK, FLASH, HSV/RGB/#HEX, linked forms (Zelda/Sheik, Bowser/Giga Bowser), live TEST playtesting, and sharing PNG color sheets.
order: 40
---

> **Quick Launch:** [Open Custom Colors in Mod Manager](ssf2mm://open/make-mods/costume-recolor)

**Custom Colors** (built on **VAL’s** original **Palette Maker** and expanded natively into **SSF2 Shell**) is a full live sprite-recoloring studio right inside SSF2. You can recolor *any* vanilla or expansion fighter, shift highlights and shadows cleanly with **`HSV`** or **`#HEX`**, playtest moves live on stage, automatically pair transforming fighters (**Zelda / Sheik**, **Bowser / Giga Bowser**), and share **`.png` color sheets** with friends — with **zero Flash or Photoshop required**.

---

## Step-by-Step Guide

:::steps

:::step 1. Open Custom Colors (Mod Manager Quick Launch or In-Game Vault)
![Annotated Vault screen highlighting MANAGE COSTUMES at the bottom](../_images/m-shell-vault.png)

**Do this:** Click **[Open Custom Colors in Mod Manager](ssf2mm://open/make-mods/costume-recolor)** above (or **Make Mods → `Make a costume recolor`**) — *or* inside SSF2 Shell go to **Main Menu → `Vault` → `MANAGE COSTUMES`** (**⑤**) and open **Custom Colors**.

**You should see:** The **Custom Colors** studio opens with a fighter standing live on stage in the center, surrounded by the **Top Bar**, **Character Selector**, **Preview Toolbar**, **Shade Ramp**, **Color Groups**, and **RGB / HSV / #HEX Picker**.

:::stuck Do I need to clone a fighter just to give them a new skin?
**No!** Custom Colors appends unlimited extra costume slots directly onto the existing fighter — zero cloning required! Only use [Create a Character](add-character.md) if you want new sprite shapes, movesets, or a separate roster slot.
:::

:::step 2. Pick Any Vanilla or Expansion Fighter
![Annotated Custom Colors studio showing Top Bar, Character Selector, Preview Toolbar, Color Groups, and RGB/HSV/#HEX sliders](../_images/m-shell-custom-colors.png)

**Do this:** Use the **Character Selector** (**②** — click **`<` / `>`** or open the fighter dropdown such as `GOKU ▾`) to pick any vanilla or installed expansion fighter you want to recolor.

**You should see:** The fighter loads live onto the preview stage in the center, and the right-hand **Color Groups** list refreshes with all of their named outfit regions (e.g., `ARMS`, `EYES`, `GI TOP`).

:::stuck My downloaded mod fighter isn’t in the dropdown!
Close the game, open [Manage Mods](manage-mods.md) in Mod Manager, and verify that fighter is checked **`Enabled`** before launching Custom Colors.
:::

:::step 3. Target Exact Outfit Pixels with `PICK` & `FLASH`
![Custom Colors studio demonstrating the PICK eyedropper, FLASH highlight, and auto-selected Color Group](../_images/w-skin-pick-flash.png)

**Do this:** Click **`PICK`** (the eyedropper in the bottom-right panel) and click directly on the exact piece of the fighter’s outfit you want to recolor (shirt, hair, boots, gloves). Then click **`FLASH`** on the preview toolbar above the fighter to confirm your selection!

**You should see:** Custom Colors jumps straight to that exact **Color Group** (for example `GI TOP`), and **`FLASH`** blinks every pixel belonging to that group on the fighter sprite!

:::stuck Want surgical precision on tiny details or multiple armor pieces?
Use **`ISOLATE`** or **`MASK`** in the left **Shade Ramp** column to spotlight only the active group, **`NEW GROUP`** to split out a custom sub-region, or **`MULTI`** to shift multiple color groups simultaneously!
:::

:::step 4. Recolor Cleanly with `HSV` Sliders (or Exact `#HEX` Codes)
![Switching RGB to HSV, dragging the Hue slider to recolor, and previewing live with TEST](../_images/w-skin-hsv-test.png)

**Do this:** Click the **`RGB` / `HSV`** toggle to switch to **`HSV`** (Hue / Saturation / Value), then drag the **Hue** slider to shift colors cleanly while keeping every highlight and shadow ramp natural! Fine-tune **Saturation** and **Value**, paste an exact **`#HEX`** code (like `#FF2A68` or `#00E5FF`), or click individual squares in the left **Shade Ramp** column. Repeat Step 3 & Step 4 for hair, shoes, and accents.

**You should see:** The outfit transforms cleanly in real time without looking flat or washed out.

:::stuck I ruined one region — how do I reset just that group?
Click **`RESET`** inside the **right-hand Color Picker panel** to reset **only** the active color group! *(Avoid **`RESET`** on the top preview toolbar unless you want to wipe the whole fighter back to default.)* You also have full **Undo (`↶`) / Redo (`↷`)**.
:::

:::step 5. Admire Your Skin with `VIEW` & Playtest Live with `TEST`
![Step guide highlighting PICK, HSV sliders, TEST playtesting, COSTUME NAME, and SAVE in Custom Colors](../_images/m-step-colors-pick-hsv.png)

**Do this:** Click **`VIEW`** on the preview toolbar to hide all editor panels and check lighting using the slim bottom **Hidden-UI Studio Bar** (**`Change stage`**, **`Change music`**, **`Change time of day`** on Rest Area), then click **`Show UI`**. Next, click **`TEST`** on the preview toolbar to run, jump, taunt, and throw specials live on stage!

**You should see:** You take full live control of your recolored fighter in motion so you can verify hair, auras, capes, and attack animations look crisp against real stages.

:::stuck Spotted a stray un-recolored pixel during an attack?
Exit **`TEST`**, click **`PICK`** on the stray color (or check the remaining rows in **Color Groups**), refine it immediately, and **`TEST`** again.
:::

:::step 6. Name Your Costume & Click `SAVE` (Including Linked Forms!)
![Custom Colors top bar highlighting typing COSTUME NAME, clicking SAVE, and clicking SHARE](../_images/w-skin-save-share.png)

**Do this:** Click **`COSTUME NAME:`** in the top bar, type a name (such as `Cyber Blue` or `Dark Aura`), and click **`SAVE`**.

**You should see:** Your costume saves safely into `SSF2 Shell\expansions\user\` (updates never delete it!) and appears immediately in your fighter’s costume slots on Character Select!
- **Linked Forms Bonus:** For transforming fighters — such as **Zelda / Sheik** and **Bowser / Giga Bowser** — saving automatically opens the pair list so both forms stay matched on the exact same costume slot across portraits, body sprites, and HUDs!

:::stuck Saved a few drafts you want to reorder or clean up?
Click **`COSTUMES`** in the top bar (or **Vault → `MANAGE COSTUMES`**) anytime to reorder costume slots, browse community/Color Vault palettes, or delete old test skins.
:::

:::step 7. Equip on Character Select & Share as a Color Sheet (`.png`)
![Annotated Character Select Screen where custom costumes appear on your fighter](../_images/m-shell-css.png)

**Do this:** Exit Custom Colors, select your fighter on **Character Select**, and cycle their costumes to play your new skin! Want to send it to friends? Reopen the costume in Custom Colors and click **`SHARE`** in the top bar to export a compact shareable **color sheet `.png`** — friends simply click **`SHARE`** (or **`COSTUMES`** → Import) and select your `.png`!

**You should see:** Your named recolor appears right after the fighter’s built-in costumes on CSS, and exporting via **`SHARE`** creates a clean `.png` ready for Discord or GameBanana.

:::stuck My costume saved, where is it on Character Select?
Pick the fighter on Character Select and cycle costumes (click their portrait or press Attack/Special/Taunt depending on your bindings) — custom skins appear right after the built-in costumes.
:::

:::

:::compare Step A: Target Exact Pixels (PICK + FLASH) | Step B: Shift Hue & Playtest Live (HSV + TEST)
![Using PICK eyedropper and FLASH in Custom Colors to isolate GI TOP](../_images/w-skin-pick-flash.png)
Never guess which row controls which pixels — **`PICK`** + **`FLASH`** locks onto the exact outfit group (`GI TOP`) without accidentally tinting skin tones or outlines.
===
![Shifting HSV Hue and previewing the recolor live with TEST](../_images/w-skin-hsv-test.png)
Switch **`RGB`** → **`HSV`** so highlights stay bright and shadows stay deep, then click **`TEST`** to verify every animation frame live before hitting **`SAVE`**.
:::

---

## Complete Visual Reference

### Finding Custom Colors In-Game

![Annotated SSF2 Shell Main Menu showing the Vault button](../_images/m-shell-main-menu.png)

1. **From Mod Manager:** **Make Mods → `Make a costume recolor`** (boots SSF2 Shell directly into Custom Colors).
2. **From Inside SSF2 Shell:** **Main Menu → `Vault` → `MANAGE COSTUMES`** → **Custom Colors / Color Vault**.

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
- **`VIEW`** — Hides the editor panels so you can admire your fighter cleanly on stage and use the **Hidden-UI Studio Bar** (`Show UI`, `Change music`, `Change stage`, `Change time of day` on Rest Area, `Go to rest area` — last-used stage & song remembered per character!).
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
- **`RGB` / `HSV` Toggle** — Switch between Red/Green/Blue sliders and Hue/Saturation/Value sliders. *(Tip: **`HSV`** keeps all natural shading intact!)*
- **`RESET`** — Resets **only** the currently selected color group (leaves your other edits untouched).
- **`#HEX` Box** — Paste or type an exact hex code (for example, `#FF2A68` or `#00E5FF`).
- **`PICK` (Eyedropper)** — Click **`PICK`**, then click directly on any pixel of the fighter’s sprite to jump straight to that pixel’s color group automatically!
- **`RED` / `GRN` / `BLU` / `ALPHA` Sliders** — Fine-tune each channel and opacity.

---

## More How-To Guides

### Import a Friend’s Color Sheet or Reorder / Delete Costumes
1. Open **Vault → `MANAGE COSTUMES`** *(or click **`COSTUMES`** inside Custom Colors)*.
2. Select the fighter whose costumes you want to organize.
3. Click **`SHARE`** (or **`COSTUMES`** → Import) to load a `.png` color sheet, reorder slots, preview Color Vault palettes, or delete old test recolors cleanly.

:::details Troubleshooting Custom Colors

- **Do I need to clone a character just to give them a new costume?** **No!** Custom Colors appends new costume slots directly onto the existing fighter. Only use [Create a Character](add-character.md) if you want new sprite art, moveset changes, or a separate roster slot.
- **My costume saved, where is it on Character Select?** Pick the fighter on Character Select and cycle through their costumes (Attack/Special/Taunt depending on your bindings, or click their portrait) — custom costumes appear right after the built-in costumes.
- **Will updating Mod Manager delete my custom recolors?** No — all custom palettes are stored safely inside `SSF2 Shell\expansions\user\`.

:::
