---
title: Make Your First Character Mod: Clone, Edit, Fix Portraits & Test
summary: Follow-along walkthrough to clone any fighter into a standalone expansion pack, understand every file in the folder, edit in Adobe Animate/Flash CS6 or Experimental Peptide, frame a pro CSS icon, and playtest with zero errors.
order: 90
---

> **Quick Launch:** [Open "Create a character"](ssf2mm://open/make-mods/create-character) · [Open "Edit CSS icon"](ssf2mm://open/make-mods/edit-css-icon) · [Open Configure](ssf2mm://open/configure)

> **Just want a new color palette, not a separate roster slot?** Don’t clone! Use [How to Make a Custom Fighter Skin / Recolor](custom-fighter-skin.md) instead — it adds extra costumes directly onto the existing fighter with **zero external tools**.

Ready to make your very first standalone SSF2 character mod? **Create a character** clones any vanilla or expansion fighter into a clean, self-contained expansion pack under a brand-new Internal ID — so you can safely customize sprites, animations, hitboxes, stats, announcer clips, and portraits without ever breaking the original character.

- **What You’ll Build:** A fully playable standalone expansion character in `<SSF2 Shell>\expansions\character\<Internal_ID>\` with your own edits, custom announcer/portraits, a crisp centered CSS icon + two-line nameplate, and a clean Debug Mode playtest.
- **What You Need:** **~20–30 minutes**. Mod Manager handles cloning, linkage rewiring, `.fla` decompilation, CSS icon framing, and instant Training Mode launches automatically. To edit the character’s `.fla` sprites/frames/hitboxes/moveset, you’ll use **Adobe Animate / Flash CS6** *(standard workflow)* **OR** the optional free open-source **[Peptide (Experimental)](peptide.md)** visual editor built right into `Make Mods → TOOLS`.

---

## Follow Along Step-by-Step

:::steps
:::step 1. Open Make Mods → Create a character
![Annotated Make Mods top section highlighting Create a character and Edit CSS icon under CREATE](../_images/m-mm-make-top.png)

**Do this:** Open **Mod Manager**, click **`Make Mods`**, and under **`CREATE`** click **`Create a character`** *(or click the **Quick Launch** button at the top of this page)*.

**You should see:** The **`Create a character`** window opens showing the base fighter dropdown, Display Name, Internal ID, and optional Peptide checkbox.

:::stuck Stuck on this step?
Already downloaded a loose `.swf` or `.ssf` fighter from somewhere else instead of building your own? Use **Make Mods → `Import a character`** instead of cloning!
:::
:::step 2. Pick Your Base Fighter, Name Your Character & Click Create character
![Annotated Create a character screen showing Base Character dropdown, Display Name, Internal ID, Optional Peptide checkbox, and Create character button](../_images/m-ui-create-character.png)

**Do this:** Pick your template fighter, enter your Display Name and Internal ID, and click **`Create character`**:
1. In **`Character to base yours on`** (**①**), pick the vanilla or expansion fighter whose body proportions, skeleton, physics, or moveset are closest to what you want to build.
2. Type a friendly **`Display name`** (**②**, spaces are fine — e.g., `Shadow Mario` or `Clone Dee`).
3. Confirm **`Internal ID`** (**③**, auto-generated with letters, numbers, and underscores only — e.g., `Shadow_Mario`) shows no duplicate-ID warning.
4. Leave **`Setup for Peptide (Experimental)`** (**④**) **unchecked** if you’re using **Adobe Animate / Flash CS6** — OR **check it** only if you plan to edit inside the experimental [Peptide](peptide.md) visual editor!
5. Click **`Create character`** (**⑤**) and wait for cloning and `.fla` decompilation to finish.

**You should see:** The **`Character created!`** completion screen appears with four one-click buttons: **`Test in-game`**, **`Edit CSS icon`**, **`Open mod folder`**, and **`Clone another character`** *(plus **`Open in Peptide`** if you checked Peptide)*.

:::stuck Stuck on this step?
Seeing a red duplicate-ID warning under **`Internal ID`**? That ID is already used by another fighter — tweak it slightly (for example, `Shadow_Mario_2`). If cloning an expansion fighter that has extra leftover files, pick which assets to keep when prompted.
:::
:::step 3. Explore Your New Character Folder Anatomy
![Visual folder map of SSF2 Shell expansions character Internal_ID showing SWF, FLA auto-excluded, assets, costumes.json, info.json, and announcer.mp3](../_images/w-char-folder-diagram.png)

**Do this:** Click **`Open mod folder`** on the completion screen to open `<SSF2 Shell>\expansions\character\<Internal_ID>\` and match each file to the visual map above:
- **`<Internal_ID>.swf`** — The live playable fighter loaded by SSF2 Shell (this is what you overwrite when exporting edits!).
- **`FLA\`** — Your editable Flash `.fla` source file *(automatically excluded when you package a `.ssfe` later so uploads stay small!)*.
- **`assets/`** — Your CSS icon (`select.png`), large bust portrait (`charselect.png`), stock icon, and series icon.
- **`costumes.json`** & **`info.json`** — Alternate costume definitions and mod credits/metadata.
- **`announcer.mp3`** — The CSS callout clip played when picking your fighter *(replace with your own `.mp3` recording anytime!)*.

**You should see:** Every file pre-wired and ready to play immediately — zero manual folder setup needed!

:::stuck Stuck on this step?
Never rename `<Internal_ID>.swf` or the character’s folder by hand after cloning — all internal linkages are wired to that exact `Internal ID`.
:::
:::step 4. Test Your Baseline Clone Before Editing Anything
![Annotated Configure top section showing Training mode and Load match immediately for instant playtesting](../_images/m-mm-configure-top.png)

**Do this:** Click **`Test in-game`** right on the **`Character created!`** screen! *(Anytime later while iterating, open **Configure** → set **`Starting menu`** to **`Training`**, check **`Load match immediately`**, pick your fighter for P1, and click **`Launch`** for a 3-second test loop!)*

**You should see:** SSF2 Shell boots straight into **Training Mode** with your cloned fighter ready to move against a random vanilla opponent.

:::stuck Stuck on this step?
Testing before your first edit proves the base clone runs cleanly — so if anything breaks later, you’ll know right away it came from your latest edit!
:::
:::step 5. Make Your Edits (Adobe Animate / Flash CS6 — OR Experimental Peptide)
![Annotated Peptide Installation screen showing Download Peptide, Check for updates, Launch Peptide, and Open Peptide folder](../_images/m-mm-make-peptide.png)

**Do this:** Choose whichever editor matches your setup:
- **Path A — Standard (Adobe Animate / Flash CS6):**
  1. Open the `.fla` file inside `<SSF2 Shell>\expansions\character\<Internal_ID>\FLA\`.
  2. Make your sprite, frame, hitbox, stat, or ActionScript edit *(start with one small visible test change first!)*.
  3. Publish / **Export Movie** directly over **`<Internal_ID>.swf`** in `<SSF2 Shell>\expansions\character\<Internal_ID>\`.
- **Path B — No Flash (`Peptide (Experimental)`):**
  1. Install Peptide first under **Make Mods → `TOOLS` → `Peptide (Experimental)` → `Download Peptide`**.
  2. If you checked **`Setup for Peptide (Experimental)`** in Step 2, click **`Open in Peptide`** on the completion screen.
  3. Make your visual edits in Peptide, then press **`Ctrl + E`** to export compiled changes straight back into your character’s folder!

**You should see:** Your character’s **`<Internal_ID>.swf`** timestamp updates on disk with your new changes compiled in.

:::stuck Stuck on this step?
Remember that **Peptide** is an external **Experimental** open-source tool by otsono — if you hit a bug inside the Peptide editor itself, use **`Report an issue regarding Peptide ↗`** inside `Make Mods → Peptide (Experimental)`. See [Visual Editing with Peptide](peptide.md) for the full guide.
:::
:::step 6. Frame Your Custom Portrait & Two-Line Nameplate in Edit CSS Icon
![Animated workflow showing dragging to pan, scrolling to zoom, typing a double-space two-line nameplate, and saving a CSS icon](../_images/w-mod-workflow-loop.webp)

**Do this:** Click **`Edit CSS icon`** on the completion screen *(or open **Make Mods → `Edit CSS icon`**)* and select your fighter in **`Expansion character`**:
1. Click **`Choose image…`** to load your custom transparent `.png` artwork *(check **`Also replace character portrait (charselect.png)`** to update the large Character Select bust at the same time!)*.
2. **Left-click & drag** inside the large preview canvas to position the face cleanly below the nameplate bar, and **scroll your mouse wheel** (or drag the **`Zoom`** slider) to size it.
3. Type your fighter’s **`Nameplate text`** — **press Spacebar TWICE (`  `)** to create a crisp two-line nameplate (for example, `SHADOW  MARIO`).

**You should see:** Your portrait updates live inside the exact mask, border chrome, and typography SSF2 Shell renders on Character Select!

:::stuck Stuck on this step?
Artwork facing the wrong way? Check **`Flip image horizontally`**. Need hairline alignment? Click the **`←` `→` `↑` `↓`** nudge arrows (**4px** per click) — or **hold `Shift` while clicking** for ultra-precise **1-pixel** nudges!
:::
:::step 7. Check Real In-Game Size & Click Save CSS icon
![Step guide highlighting portrait drag/zoom, double-space nameplate text, and Save CSS icon](../_images/m-step-edit-css-save.png)

**Do this:** Glance at **`New (in-game size)`** on the left side to confirm the character’s face and nameplate stay crystal clear at real 1:1 CSS tile scale, check **`Also update display name in info.json`** if you changed their name, and click **`Save CSS icon`**.

**You should see:** `assets/select.png` (and `charselect.png` if checked) saves immediately, and **`Current select.png`** updates to match your new framed icon.

:::stuck Stuck on this step?
Want a super quick pan/zoom adjustment later without reopening Edit CSS Icon? Open **Manage Mods → `Characters`**, hover your mouse directly over your fighter’s icon, **drag** to move, **scroll** to zoom, or **double-click** to reset!
:::
:::step 8. (Optional) Stack Your Clone as an Echo Fighter
![Zoomed step showing inline CSS portrait drag/zoom and Echo checkbox plus Parent fighter dropdown](../_images/m-step-echo-and-icon.png)

**Do this:** *(Skip this step if you want your character to keep their own standalone CSS square!)* If you want your clone to stack cleanly inside their base fighter’s CSS slot:
1. Open **Manage Mods → `Characters`** and find your new fighter.
2. Check **`Echo`** and pick the **Parent** fighter in the dropdown right beside it.

**You should see:** Next time you launch SSF2 Shell, cycling alts on the Parent fighter switches straight into your Echo fighter! *(Uncheck **`Echo`** anytime to move them back to their own slot.)*

:::stuck Stuck on this step?
Can’t see your standalone fighter on Character Select Page 1? Check **Page 2+** by clicking the **`→`** arrow on CSS — or open **Manage Mods → `Open character select editor`** to place them wherever you want!
:::
:::step 9. Playtest in Debug Mode & Confirm Zero Errors
![Zoomed step highlighting SSF2 Errors only, Only latest run, and Copy all buttons in the Log Window](../_images/m-step-debug-copy-errors.png)

**Do this:** Close SSF2 Shell if open, click **`Debug`** (bottom-right of Mod Manager’s Home screen), and run your fighter through normals, specials, Final Smash, taunts, and KOs. Check the live **Log Window** beside the game and click **`SSF2 Errors only`** with **`Only latest run`** checked.

**You should see:** Your custom edits, portrait, and announcer play smoothly with **zero** ActionScript errors or missing hitbox warnings in the log! *(Press **`F5`** in-game for the FPS overlay, or backtick **`` ` ``** in Debug Mode to toggle the in-game Debug Console.)*

:::stuck Stuck on this step?
Spotted a red error in **`SSF2 Errors only`**? The log points straight to the broken linkage, missing hitbox, or ActionScript line. Fix it in your `.fla` (or Peptide), re-export `<Internal_ID>.swf`, and test again — Mod Manager automatically turns debug mode back off when you close SSF2 Shell!
:::
:::

---

## Visual Polish Check: Spot the CSS Icon Difference

:::compare Before: Off-Center & Cramped | After: Pro Framing + Two-Line Nameplate
![Off-center cropped CSS bust and cramped single-line nameplate mistakes](../_images/w-cmp-css-bad.png)
Character head cut off or floating off-center, and long single-line nameplate squished across the top bar.
===
![Crisp centered Sonic CSS bust with clean two-line ALL-STAR SONIC nameplate](../_images/w-cmp-css-good.png)
Portrait zoomed and centered cleanly below the bar, sharp two-line nameplate using a double space (`  `), checked at 1:1 **`New (in-game size)`**.
:::

---

## Where to Go Next

- **Ready to package and publish your fighter?** Follow [Package Your Mod (.ssfe) & Publish to GameBanana](package-and-upload-gamebanana.md) *(Mod Manager automatically excludes the heavy `FLA\` folder!)*.
- **Want the deep-dive references?** Read [Create a Character](add-character.md), [Edit CSS Icon](edit-css-icon.md), [Visual Editing with Peptide](peptide.md), and [Debug Mode, Logs & Hitbox Viewer](debug-and-hitboxes.md).
