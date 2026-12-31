---
title: Create a Character
summary: Complete guide to cloning any vanilla or expansion fighter into a standalone expansion pack with editable FLA, extracted assets, costumes.json, announcer.mp3, framed CSS icons, and one-click Training Mode playtesting.
order: 20
---

> **Quick Launch:** [Open "Create a character"](ssf2mm://open/make-mods/create-character) · [Open "Edit CSS icon"](ssf2mm://open/make-mods/edit-css-icon) · [Open Configure](ssf2mm://open/configure)

**Create a character** clones any vanilla or expansion fighter already in your SSF2 Shell installation into a brand-new, self-contained expansion pack. Because everything is duplicated under a new Internal ID, you can safely edit sprites, animations, hitboxes, stats, announcer clips, portraits, or movesets in **Adobe Animate / Flash CS6** *(or the optional Experimental [Peptide](peptide.md) visual editor)* without ever breaking the original character.

> **Just want a new color palette, not a separate character slot?** Don’t clone! Use [Custom Colors (Palette Maker)](costume-recolors.md) instead — it adds extra costume slots directly onto the existing fighter with **zero external tools**.

---

## Step-by-Step Guide

:::steps
:::step 1. Open Make Mods → Create a character
![Annotated Make Mods top section highlighting Create a character and Edit CSS icon under CREATE](../_images/m-mm-make-top.png)

**Do this:** Open **Mod Manager**, click **`Make Mods`**, and under **`CREATE`** click **`Create a character`** *(or click the **Quick Launch** button above)*.

**You should see:** The **`Create a character`** window opens showing the base fighter dropdown, Display Name, Internal ID, and optional Peptide checkbox.

:::stuck Stuck on this step?
Already downloaded a loose `.swf` or `.ssf` fighter file from somewhere else instead of building your own? Use [Import a Character](import-character.md) instead of cloning!
:::
:::step 2. Choose Your Base Fighter, Display Name & Internal ID
![Annotated Create a character screen showing Base Character dropdown, Display Name, Internal ID, Optional Peptide checkbox, and Create Character button](../_images/m-ui-create-character.png)

**Do this:** Pick your template fighter, enter your Display Name and Internal ID, and click **`Create character`**:
1. In **`Character to base yours on`** (**①**), pick the vanilla or expansion fighter whose physics, proportions, skeleton, or moveset are closest to what you want to build.
2. Type a friendly **`Display name`** (**②**, spaces are fine — e.g., `Shadow Mario` or `Clone Dee`).
3. Confirm **`Internal ID`** (**③**, letters, numbers, and underscores only — e.g., `Shadow_Mario`) shows no red duplicate-ID warning.
4. Leave **`Setup for Peptide (Experimental)`** (**④**) **unchecked** for standard **Adobe Animate / Flash CS6** editing — OR check it only if you plan to edit inside Experimental [Peptide](peptide.md).
5. Click **`Create character`** (**⑤**) and wait for cloning and `.fla` decompilation to finish.

**You should see:** The **`Character created!`** completion screen appears with four one-click actions: **`Test in-game`**, **`Edit CSS icon`**, **`Open mod folder`**, and **`Clone another character`** *(plus **`Open in Peptide`** if you checked Peptide)*.

:::stuck Stuck on this step?
Seeing a red duplicate-ID warning under **`Internal ID`**? That ID is already taken — adjust it slightly (e.g., `Shadow_Mario_2`). If cloning an expansion fighter with extra leftover files, choose which assets to keep when prompted.
:::
:::step 3. Explore Your New Character Folder Anatomy
![Visual folder map of SSF2 Shell expansions character Internal_ID showing SWF, FLA auto-excluded, assets, costumes.json, info.json, and announcer.mp3](../_images/w-char-folder-diagram.png)

**Do this:** Click **`Open mod folder`** on the completion screen to inspect `<SSF2 Shell>\expansions\character\<Internal_ID>\` and match each file to the visual map above (`<Internal_ID>.swf`, `FLA\` auto-excluded on `.ssfe` export, `assets/`, `costumes.json`, `info.json`, and `announcer.mp3`).

**You should see:** Every file pre-wired and ready to play immediately — zero manual folder setup needed!

:::stuck Stuck on this step?
Never rename `<Internal_ID>.swf` or the character folder manually after cloning — internal ActionScript linkages are wired to that exact `Internal ID`.
:::
:::step 4. Test Your Baseline Clone Before Making Edits
![Annotated Configure top section showing Training mode and Load match immediately for instant playtesting](../_images/m-mm-configure-top.png)

**Do this:** Click **`Test in-game`** right on the **`Character created!`** screen! *(Anytime later while iterating, open [Configure](configure.md) → **`Training`** + **`Load match immediately`**, pick your fighter for P1, and click **`Launch`** for instant 3-second test loops!)*

**You should see:** SSF2 Shell boots straight into **Training Mode** with your cloned fighter against a random vanilla opponent.

:::stuck Stuck on this step?
Testing once before editing proves the clean clone runs fine — so if an error pops up later, you immediately know it came from your latest change!
:::
:::step 5. Edit Your Fighter (Adobe Animate / Flash CS6 — OR Experimental Peptide)
![Annotated Peptide Installation screen showing Download Peptide, Check for updates, Launch Peptide, and Open Peptide folder](../_images/m-mm-make-peptide.png)

**Do this:** Choose whichever editor fits your setup and export your changes back over `<Internal_ID>.swf`:
- **Path A — Standard (Adobe Animate / Flash CS6):** Open the `.fla` file inside `<Internal_ID>\FLA\`, make your sprite, frame, hitbox, stat, or ActionScript edit *(start with one small visible test change first!)*, and **Publish / Export Movie** directly over **`<Internal_ID>.swf`** in the character’s root folder.
- **Path B — No Flash (`Peptide (Experimental)`):** Install Peptide under **Make Mods → `TOOLS` → `Peptide (Experimental)` → `Download Peptide`**, click **`Open in Peptide`** on the completion screen (when `Setup for Peptide` was checked), make visual edits, and press **`Ctrl + E`** in Peptide to export compiled changes straight back into your character folder!

**You should see:** `<Internal_ID>.swf` updates on disk with your compiled edits ready to test.

:::stuck Stuck on this step?
**Peptide** is an external **Experimental** open-source tool by otsono — report editor bugs via **`Report an issue regarding Peptide ↗`** inside `Make Mods → Peptide (Experimental)`. See [Visual Editing with Peptide](peptide.md).
:::
:::step 6. Frame Your Portrait & Two-Line Nameplate in Edit CSS Icon
![Animated workflow showing dragging to pan, scrolling to zoom, typing a double-space two-line nameplate, and saving a CSS icon](../_images/w-mod-workflow-loop.webp)

**Do this:** Click **`Edit CSS icon`** on the completion screen *(or open **Make Mods → `Edit CSS icon`**)*, pick your fighter, click **`Choose image…`** to load a transparent `.png` *(check **`Also replace character portrait (charselect.png)`** to update the large CSS bust too!)*, **drag** to center the face, **scroll** to zoom, and press **Spacebar TWICE (`  `)** in **`Nameplate text`** for a crisp two-line nameplate (e.g., `SHADOW  MARIO`).

**You should see:** Your portrait updates live inside the exact mask, border chrome, and typography SSF2 Shell renders on Character Select!

:::stuck Stuck on this step?
Portrait facing the wrong way? Check **`Flip image horizontally`**. Need hairline alignment? Click **`←` `→` `↑` `↓`** (**4px** per click) — or **hold `Shift` while clicking** for **1-pixel** nudges!
:::
:::step 7. Check Real In-Game Size & Click Save CSS icon
![Step guide highlighting portrait drag/zoom, double-space nameplate text, and Save CSS icon](../_images/m-step-edit-css-save.png)

**Do this:** Verify your icon looks crisp in **`New (in-game size)`** on the left, check **`Also update display name in info.json`** if you updated the name, and click **`Save CSS icon`**.

**You should see:** `assets/select.png` (and `charselect.png` if checked) writes cleanly and **`Current select.png`** updates to match!

:::stuck Stuck on this step?
Need a quick pan/zoom adjustment later without reopening Edit CSS Icon? Open **Manage Mods → `Characters`**, hover your fighter’s icon, **drag** to pan, **scroll** to zoom, or **double-click** to reset!
:::
:::step 8. (Optional) Stack Your Clone as an Echo Fighter
![Zoomed step showing inline CSS portrait drag/zoom and Echo checkbox plus Parent fighter dropdown](../_images/m-step-echo-and-icon.png)

**Do this:** *(Skip this if you want your character to have their own standalone CSS square!)* Open **Manage Mods → `Characters`**, find your fighter, check **`Echo`**, and select the **Parent** fighter in the dropdown right beside it.

**You should see:** Cycling alts on the Parent fighter on Character Select switches cleanly into your Echo fighter! *(Uncheck **`Echo`** anytime to return them to their own slot.)*

:::stuck Stuck on this step?
Standalone fighter not on Page 1 of CSS? Click the **`→`** arrow on CSS to check **Page 2+**, or rearrange them onto Page 1 with [Character Select Editor](character-select-editor.md)!
:::
:::step 9. Playtest in Debug Mode & Confirm Zero Errors
![Zoomed step highlighting SSF2 Errors only, Only latest run, and Copy all buttons in the Log Window](../_images/m-step-debug-copy-errors.png)

**Do this:** Close SSF2 Shell, click **`Debug`** (bottom-right of Mod Manager’s Home screen), test every move, taunt, Final Smash, and KO, then inspect the **Log Window** with **`SSF2 Errors only`** and **`Only latest run`** checked.

**You should see:** Your custom edits, portrait, and announcer play smoothly with **zero** ActionScript errors or missing hitbox warnings! *(Press **`F5`** for FPS, or backtick **`` ` ``** in Debug Mode for the Debug Console.)*

:::stuck Stuck on this step?
Spotted a red error under **`SSF2 Errors only`**? The log pinpoints the exact linkage, hitbox, or ActionScript line — fix it in your `.fla` (or Peptide), re-export `<Internal_ID>.swf`, and test again. See [Debug Mode, Logs & Hitbox Viewer](debug-and-hitboxes.md).
:::
:::

### Visual Polish Check: Spot the CSS Icon Difference

:::compare Before: Off-Center & Cramped | After: Pro Framing + Two-Line Nameplate
![Off-center cropped CSS bust and cramped single-line nameplate mistakes](../_images/w-cmp-css-bad.png)
Character head cut off or floating off-center, and long single-line nameplate squished across the top bar.
===
![Crisp centered Sonic CSS bust with clean two-line ALL-STAR SONIC nameplate](../_images/w-cmp-css-good.png)
Portrait zoomed and centered cleanly below the bar, sharp two-line nameplate using a double space (`  `), checked at 1:1 **`New (in-game size)`**.
:::

---

## Complete Visual Reference

### Annotated `Create a character` Window

![Annotated Create a character screen showing Base Character dropdown, Display Name, Internal ID, Optional Peptide checkbox, and Create Character button](../_images/m-ui-create-character.png)

| Callout | Field / Control | What It Does |
| --- | --- | --- |
| **①** | **`Character to base yours on`** | Pick the template fighter you want to clone (lists every vanilla and installed expansion fighter by Display Name). Pick someone whose physics, skeleton, or moveset is closest to what you want to build! |
| **②** | **`Display name`** | The friendly name displayed in Mod Manager, menus, and Character Select (spaces are fine, e.g., `Shadow Mario` or `Clone Dee`). |
| **③** | **`Internal ID`** | Auto-generated from your Display Name using letters, numbers, and underscores only (e.g., `Shadow_Mario`). Used for the folder name, `.swf` filename, and internal ActionScript linkages. *(If a red warning appears, that ID is already taken — adjust the ID slightly.)* |
| **④** | **`Setup for Peptide (Experimental)`** | Leave **unchecked** for standard **Adobe Animate / Flash CS6** modding. Check only if you plan to edit inside the experimental visual editor — see [Peptide (Experimental)](peptide.md). |
| **⑤** | **`Create character`** | Duplicates the fighter, rewires linkages, extracts portraits/icons/audio, and decompiles a ready-to-edit `.fla`! |

---

### Exact Anatomy of Your New Character Folder

Mod Manager creates `<SSF2 Shell>\expansions\character\<Internal_ID>\` containing every file wired up and ready to play immediately:

| File / Folder | Purpose | How You Customize It |
| --- | --- | --- |
| **`<Internal_ID>.swf`** | The playable compiled fighter loaded by SSF2 Shell. | Overwrite this file when publishing/exporting from Adobe Animate / Flash CS6. |
| **`FLA\`** | Editable Flash `.fla` source file. | Open in **Adobe Animate** or **Flash CS6**, edit sprites/frames/hitboxes/ActionScript, and Export Movie back to `<Internal_ID>.swf`. *(Automatically excluded when packaging `.ssfe`!)* |
| **`assets/`** | Extracted CSS icon (`select.png`), bust portrait (`charselect.png`), stock icon, and series icon. | Edit visually with [Edit CSS Icon](edit-css-icon.md) or replace PNGs directly. |
| **`costumes.json`** | Costume & palette definitions for your fighter. | Add or edit alternate costume palettes. |
| **`info.json`** | Mod metadata (Display Name, Creator, Version, Description, Dependencies). | Edit cleanly inside **Make Mods → `Edit mod info`**. |
| **`announcer.mp3`** | Announcer callout clip played when picking your fighter on CSS. | Replace with your own `.mp3` recording! |

---

## More How-To Guides

### Ready to Package & Share Your Finished Fighter?

When your character plays cleanly in Debug Mode, fill in your credits via **`Edit mod info`** and export a clean `.ssfe` with [Package & Share a Mod](package-mods.md) — Mod Manager automatically strips the heavy **`FLA\`** folder so your upload stays lightweight!

:::details Troubleshooting & Related Tools

- **Already have a `.swf` or `.ssf` fighter file you downloaded elsewhere?** Use [Import a Character](import-character.md) (or see [Playing Legacy SSF2 v0.9b Mods](playing-09b-mods.md)).
- **Have a `.ssfe`, `.zip`, `.rar`, or `.7z` modpack?** Drag and drop it onto Mod Manager or use [Import a Mod Pack](import-mod-pack.md).
- **Want to stack your cloned fighter inside their base fighter’s CSS slot?** Check **`Echo`** and pick the parent fighter in [Manage Mods → Characters](manage-mods.md).
- **Want full control over portraits and two-line nameplates?** Read [Edit CSS Icon](edit-css-icon.md).

:::
