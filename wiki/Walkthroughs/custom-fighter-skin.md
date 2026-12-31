---
title: How to Make a Custom Fighter Skin / Recolor & Share It
summary: Beginner-friendly follow-along walkthrough to recoloring any vanilla or expansion fighter inside SSF2 Shell's Custom Colors studio using PICK, FLASH, HSV/RGB/#HEX, live TEST playtesting, linked forms, and PNG color sheet sharing.
order: 70
---

> **Quick Launch:** [Open Custom Colors in Mod Manager](ssf2mm://open/make-mods/costume-recolor)

You don’t need Photoshop, Flash, or sprite-editing experience to give Goku, Mario, Sonic, or *any* modded expansion fighter a brand-new custom costume! **SSF2 Shell’s Custom Colors** studio (built on VAL’s Palette Maker) lets you click any pixel on a fighter, shift colors smoothly while keeping every original shadow and highlight intact, playtest attacks live on stage, and trade shareable **`.png` color sheets** with friends — right on the **Stable** build.

### What You’ll Build
A polished **custom fighter recolor** saved directly onto your fighter’s Character Select costume slots (never overwritten by updates!), automatically paired for transforming fighters like **Zelda / Sheik** and **Bowser / Giga Bowser**, plus an exported **`.png` color sheet** you can post on Discord or GameBanana.

### What You Need
- **Time:** ~5 minutes
- **External tools:** **0 external tools** (works 100% live inside SSF2 Shell on **Stable**!)
- **Note:** You do **not** need to clone a character just to add new skins — Custom Colors appends extra costume slots straight onto the existing fighter.

---

## Follow-Along Walkthrough (9 Steps)

:::steps

:::step 1. Open Custom Colors (Mod Manager Quick Launch or In-Game Vault)
![Annotated SSF2 Shell Vault screen highlighting MANAGE COSTUMES at the bottom](../_images/m-shell-vault.png)

**Do this:** Click **[Open Custom Colors in Mod Manager](ssf2mm://open/make-mods/costume-recolor)** above (or inside Mod Manager click **Make Mods → `Make a costume recolor`**). Already inside SSF2 Shell? Go to **Main Menu → `Vault` → `MANAGE COSTUMES`** and open **Custom Colors**.

**You should see:** The **Custom Colors** studio opens with your fighter standing live on stage in the center, surrounded by the **Top Bar**, **Character Selector**, **Preview Toolbar**, **Shade Ramp**, **Color Groups**, and **RGB / HSV / #HEX Picker**.

:::stuck Does Custom Colors work with downloaded expansion characters too?
Yes! Every vanilla fighter **and** every enabled expansion fighter in your installation shows up in the Character Selector dropdown.
:::

:::step 2. Pick the Fighter You Want to Recolor
![Annotated Custom Colors studio showing Top Bar, Character Selector, Preview Toolbar, Color Groups, and RGB/HSV sliders](../_images/m-shell-custom-colors.png)

**Do this:** Use the **Character Selector** at the top-left (click **`<` / `>`** or open the fighter dropdown such as `GOKU ▾`) to choose any vanilla or expansion fighter.

**You should see:** The fighter loads live onto the preview stage in the center, and the right-hand **Color Groups** list refreshes with all of their named outfit regions (for example `ARMS`, `EYES`, `GI TOP`).

:::stuck My downloaded mod character isn’t in the dropdown!
Close the game, open [Manage Mods](manage-mods.md) in Mod Manager, and verify that character is checked **Enabled** before relaunching Custom Colors.
:::

:::step 3. Target Exact Outfit Pixels with `PICK` & `FLASH`
![Custom Colors studio demonstrating the PICK eyedropper, FLASH highlight, and auto-selected Color Group](../_images/w-skin-pick-flash.png)

**Do this:** Click **`PICK`** (the eyedropper in the bottom-right Color Picker panel) and click directly on the exact piece of the fighter’s outfit you want to change (such as their shirt, hair, gloves, or shoes). Then click **`FLASH`** on the preview toolbar above the fighter to double-check your selection!

**You should see:** Custom Colors automatically highlights and selects that exact **Color Group** (for example `GI TOP`), and **`FLASH`** blinks every single pixel belonging to that group on the fighter sprite!

:::stuck Want to edit one tiny detail without touching anything else?
Use **`ISOLATE`** or **`MASK`** in the left **Shade Ramp** panel to spotlight only the active group, or click **`NEW GROUP`** if you want to split out a custom sub-region. Want to recolor 3 matching armor pieces together? Click **`MULTI`** to shift multiple groups at once!
:::

:::step 4. Recolor Cleanly with `HSV` Sliders (or Exact `#HEX` Codes)
![Switching RGB to HSV, dragging the Hue slider to recolor, and previewing live with TEST](../_images/w-skin-hsv-test.png)

**Do this:** Click the **`RGB` / `HSV`** toggle to switch to **`HSV`** (Hue / Saturation / Value), then drag the **Hue** slider to shift the outfit’s color cleanly while keeping all natural sprite shading intact! Fine-tune **Saturation** and **Value** — or click the **`#HEX`** box to paste an exact hex code (such as `#FF2A68` or `#00E5FF`). Repeat Step 3 & Step 4 for hair, accents, boots, and eyes.

**You should see:** Your fighter’s outfit transforms smoothly in real time without looking flat or washed out, because **`HSV`** shifts highlights, midtones, and shadows proportionally together.

:::stuck I messed up a color — how do I undo just one group?
Click **`RESET`** inside the **right-hand Color Picker panel** to reset **only** the active color group! (Avoid the top preview toolbar’s **`RESET`** unless you want to wipe the whole fighter back to default.) You can also click **Undo (`↶`)** or **Redo (`↷`)** anytime.
:::

:::step 5. Inspect Your Skin Cleanly with `VIEW` (Hidden-UI Studio Bar)
![Custom Colors step guide highlighting PICK, HSV sliders, TEST playtesting, COSTUME NAME, and SAVE](../_images/m-step-colors-pick-hsv.png)

**Do this:** Click **`VIEW`** on the preview toolbar above the fighter to hide all studio panels and admire your recolor unobstructed. Use the slim bottom **Hidden-UI Studio Bar** to click **`Change stage`**, **`Change music`**, or **`Change time of day`** (on Rest Area), then click **`Show UI`** to return to editing.

**You should see:** All editor panels tuck cleanly out of the way so you can check readability against bright and dark stages — and SSF2 Shell even remembers your favorite preview stage and song per fighter!

:::stuck Why check more than one stage background?
Super-dark outfits can disappear on night stages and bright neon colors can wash out on sunlit stages. One quick **`Change stage`** check makes your skin look pro everywhere!
:::

:::step 6. Playtest Attacks, Movement & Effects Live with `TEST`
![Live TEST playtesting inset verifying the new costume in motion inside SSF2 Shell](../_images/w-skin-hsv-test.png)

**Do this:** Click **`TEST`** on the preview toolbar! Move around, jump, shield, taunt, and throw normals and specials directly on the live stage behind the studio.

**You should see:** You take full live control of your recolored fighter in gameplay — letting you verify hair, aura colors, weapons, and shadows across real animation frames!

:::stuck Spotted a stray color during a special move?
Exit **`TEST`** back to the studio, click **`PICK`** or inspect the remaining rows in the **Color Groups** list (sometimes capes, belts, or attack props sit in their own group), adjust, and **`TEST`** again.
:::

:::step 7. Name Your Skin & Click `SAVE` (Including Linked Forms!)
![Custom Colors top bar highlighting typing COSTUME NAME, clicking SAVE, and clicking SHARE](../_images/w-skin-save-share.png)

**Do this:** Click **`COSTUME NAME:`** in the top bar, type a name for your skin (for example `Cyber Blue` or `Shadow Flare`), and click **`SAVE`**.

**You should see:** Your costume saves permanently to `SSF2 Shell\expansions\user\` — Mod Manager updates will never delete it!
- **Linked Forms Bonus:** Recoloring transforming fighters such as **Zelda / Sheik** or **Bowser / Giga Bowser**? Saving automatically opens the paired-form list so both transformations stay synced on the exact same costume slot across portraits, sprites, and HUDs!

:::stuck Want to reorder or clean up old test costumes?
Click **`COSTUMES`** in the top bar (or open **Vault → `MANAGE COSTUMES`**) anytime to reorder your fighter’s costume slots, browse community/Color Vault palettes, or delete old drafts.
:::

:::step 8. Equip Your Custom Skin on Character Select
![Annotated SSF2 Shell Character Select screen where custom costumes appear on your fighter](../_images/m-shell-css.png)

**Do this:** Click **`BACK`** to leave Custom Colors, open **Versus** (or **Training** / **Classic**), pick your fighter on Character Select, and cycle through their costumes!

**You should see:** Your brand-new custom recolor appears automatically right after the fighter’s built-in costumes — complete with your custom name!

:::stuck My costume saved, where is it on Character Select?
Select the fighter first, then cycle costumes (click their portrait or press your Costume Cycle key). Custom recolors always appear right after the fighter’s default costumes.
:::

:::step 9. Share Your Costume as a Color Sheet (`.png`) or Import a Friend’s!
![Custom Colors top bar highlighting the SHARE button to export or import PNG color sheets](../_images/w-skin-save-share.png)

**Do this:** Load your saved skin from **`COSTUMES`** in Custom Colors and click **`SHARE`** in the top bar to export a compact shareable **color sheet `.png`**. Drop that `.png` in Discord or on GameBanana! To install someone else’s skin, click **`SHARE`** (or **`COSTUMES`** → Import), select their `.png`, and click **`SAVE`**.

**You should see:** A clean `.png` color sheet file exports instantly — anyone running SSF2 Shell can import your exact shades in two clicks!

:::stuck Want to make a brand-new *sprite* skin (different clothes/shapes), not just a recolor?
Palette Maker recolors existing sprites cleanly in minutes. If you want to draw new sprite artwork, swap clothes, or build a standalone echo/character slot, follow [Make Your First Character Mod](make-your-first-character-mod.md)!
:::

:::

---

## Visual Lesson: The 2-Step Pro Recolor Formula

:::compare Step A: Target Exact Pixels (PICK + FLASH) | Step B: Shift Hue & Playtest Live (HSV + TEST)
![Using PICK eyedropper and FLASH in Custom Colors to isolate GI TOP](../_images/w-skin-pick-flash.png)
Never guess which row controls which pixels — **`PICK`** + **`FLASH`** locks onto the exact outfit region (`GI TOP`) without accidentally tinting skin tones or outlines.
===
![Shifting HSV Hue and previewing the recolor live with TEST](../_images/w-skin-hsv-test.png)
Switch **`RGB`** → **`HSV`** so shadows stay deep and highlights stay crisp, then click **`TEST`** to verify every attack animation before hitting **`SAVE`**.
:::

---

## Where to Go Next
- **Full Custom Colors button-by-button reference:** [Custom Colors (Palette Maker & Color Vault)](costume-recolors.md)
- **Want to build a custom textured 3D stage to match your new skin?** [How to Make Custom Textured Stages & 3D Material Looks](textured-stage-guide.md)
- **Ready to edit real sprite art or create a new roster slot?** [Make Your First Character Mod](make-your-first-character-mod.md)
