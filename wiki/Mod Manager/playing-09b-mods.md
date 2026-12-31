---
title: Playing Legacy SSF2 v0.9b Mods
summary: Step-by-step guide to downloading, locally importing, fixing CSS portraits for, and playing classic SSF2 v0.9b characters and stages inside SSF2 Shell.
order: 28
---

> **Quick Launch:** [Open Download Mods](ssf2mm://open/download-mods) · [Open Import a Character](ssf2mm://open/make-mods/import-character) · [Open Import a Stage](ssf2mm://open/make-mods/import-stage)

One of **SSF2 Shell’s** signature upgrades over vanilla SSF2 Beta is native compatibility for **classic SSF2 v0.9b characters and stages**. Thousands of beloved 0.9b mods from the older era of SSF2 can now be installed and played right alongside modern Beta fighters — either with one click from **Download Mods** or by importing your own `.ssf` / `.swf` / `.zip` files from your PC.

---

## Step-by-Step Guide

:::steps
:::step 1. Download a v0.9b Mod From the Catalog (or Grab Your Local File)
![Annotated Download Mods main screen showing category and Search box](../_images/m-mm-dl-main.png)
**Do this:** Want ready-to-play v0.9b mods online? Open **Download Mods**, leave **Category** on **`All`**, search `0.9b`, and click **`Download`**. Already have a classic `.ssf`, `.swf`, `.zip`, `.rar`, or `.7z` 0.9b mod saved on your PC? Move straight to Step 2 (or drag-and-drop it onto Mod Manager)!
**You should see:** Catalog mods download and auto-install directly into `SSF2 Shell\expansions\` with zero manual setup.
:::stuck Stuck on this step?
Have a Google Drive, MediaFire, or GameBanana link to an older v0.9b character? Paste the URL directly into the **Search** box in **Download Mods**!
:::
:::step 2. Import a Local v0.9b Character (`Make Mods → Import a character`)
![Annotated Import a Character dialog showing file picker, character name, CSS icon framing, and Import button](../_images/m-ui-import-character.png)
**Do this:** Open **Make Mods → `Import a character`**, click **`Browse…`** (**①**), and select your v0.9b character file (`.ssf`, `.swf`, `.zip`, `.rar`, `.7z`, or `DAT*.ssf`). Confirm or edit the **Character Name** (**②**), drag/zoom the portrait preview (**③**) if needed, and click **`Import`** (**④**).
**You should see:** Mod Manager automatically detects the v0.9b format, wires it into SSF2 Shell's compatibility bridge under `SSF2 Shell\expansions\characters\`, and shows an install confirmation.
:::stuck Stuck on this step?
Import failed on an old `.rar` or `.zip` containing READMEs, optional skins, and multiple `DAT` files? Extract the archive once on your PC, locate the actual character `.ssf`/`.swf` inside, and pick that file in **Import a character**.
:::
:::step 3. Import a Local v0.9b Stage (`Make Mods → Import a stage`)
![Annotated Import a Stage dialog showing stage file picker, stage name, preview thumbnail, and Import button](../_images/m-ui-import-stage.png)
**Do this:** Have a classic v0.9b stage file too? Open **Make Mods → `Import a stage`**, click **`Browse…`** (**①**) to pick your `.ssf`, `.swf`, or archive, confirm the **Stage Name** (**②**), optionally swap in a clean preview image (**③**), and click **`Import`** (**④**).
**You should see:** The classic stage installs cleanly into `SSF2 Shell\expansions\stages\` ready for **Page 2+** of Stage Select.
:::stuck Stuck on this step?
Original 0.9b stage had no thumbnail? You can pick any `.png`/`.jpg` right in the preview box (**③**) during import so it looks sharp on Stage Select!
:::
:::step 4. Polish Legacy Portraits & Optionally Stack as Echoes
![Annotated Manage Mods Characters list showing Search, inline CSS icon drag/zoom preview, and Echo stacking](../_images/m-mm-manage-characters.png)
**Do this:** Open **Manage Mods → `Characters`** to fix smaller or cropped v0.9b icons right inline: hover over the portrait to **left-click & drag** (center), **scroll** (zoom), or **double-click** (reset). Want a v0.9b variant of Goku, Mario, or Sonic to share the base character's slot? Check **`Echo`** (**③**) and choose the **Parent** fighter!
**You should see:** Your icon updates immediately and saves straight to `assets/select.png` *(want custom PNG art or a two-line Beta-style nameplate? Use [Edit CSS Icon](edit-css-icon.md)!)*.
:::stuck Stuck on this step?
Legacy v0.9b icon still looks blurry even after zooming? Open **Make Mods → `Edit CSS icon`** to upload a crisp transparent PNG portrait and match modern Beta nameplate styling pixel-for-pixel!
:::
:::step 5. Launch SSF2 Shell & Play on Page 2+
![Step guide highlighting the Page 2+ arrow and the + Add to Roster button on Character Select](../_images/m-step-css-pages-add.png)
**Do this:** Click **`Home`** → **`Play`**, open **Versus** or **Training**, and click the **`→`** page arrow on **Character Select** (or **`← PAGE 1 →`** on **Stage Select**) to find your classic v0.9b fighters and stages on **Page 2+**!
**You should see:** Your v0.9b characters and stages run natively inside **SSF2 Shell** right alongside modern Beta fighters!
:::stuck Stuck on this step?
Don't see your v0.9b fighter on Page 2+? Check if **`Echo`** is enabled on their card (making them selectable under their parent fighter), click **`+`** on CSS to check the bench, and make sure you restarted `SSF2.exe` after importing!
:::
:::

---

:::compare Before: Unframed Legacy 0.9b Crop | After: Polished Beta-Style CSS Icon
![Off-center cropped CSS icon with cramped nameplate text](../_images/w-cmp-css-bad.png)
Older v0.9b mods often shipped with tiny portrait crops or plain text that looked out of place next to Beta fighters.
===
![Crisp centered Sonic CSS icon with two-line ALL-STAR SONIC nameplate](../_images/w-cmp-css-good.png)
Drag/zoom inline in **Manage Mods** or use [Edit CSS Icon](edit-css-icon.md) for a seamless modern Beta look!
:::

---

## Complete Visual Reference

### Vanilla SSF2 Beta vs. SSF2 Shell

- **Vanilla SSF2 Beta:** Cannot load v0.9b `.ssf`/`.swf` characters or stages at all because Beta changed internal file formats, character loading, and ActionScript APIs.
- **SSF2 Shell + Mod Manager:** Automatically detects v0.9b character and stage files during download or import, wraps them in the proper `expansions/characters/` or `expansions/stages/` structure, maps legacy v0.9b engine hooks via Shell’s compatibility bridge, and generates missing metadata and icons.

### Two Ways to Install v0.9b Mods

| Method | Best For | Where to Go |
| --- | --- | --- |
| **1. One-Click from Download Mods** | Finding already-uploaded v0.9b characters & stages on GameBanana / the catalog. | **Home → `Download Mods`** (filter by Characters/Stages or search `0.9b`) |
| **2. Local File Import** | Classic `.ssf`, `.swf`, `.zip`, `.rar`, or `.7z` 0.9b mods saved on your computer or downloaded from old archives/Discord/MediaFire. | **Home → `Make Mods` → `Import a character`** or **`Import a stage`** |

### Full Portrait Overhaul in `Edit CSS icon`

![Annotated Edit CSS Icon tool showing character selector, drag/zoom canvas, nameplate controls, and Save button](../_images/m-mm-make-edit-css.png)

Open **Make Mods → `Edit CSS icon`** to upload a crisp PNG portrait, flip horizontally, customize the nameplate text with double-space line breaks, or match Beta styling!

---

## More How-To Guides

### How Do I Stack a v0.9b Character Inside a Vanilla Character’s Slot (Echo)?

1. Open **Manage Mods → Characters**.
2. Find your imported v0.9b fighter card.
3. Check the **`Echo`** box (**③**) and pick the base fighter in the **Parent** dropdown right beside it.
4. Next time you launch **SSF2 Shell**, hover over that parent fighter on Character Select and cycle alts to switch into your v0.9b Echo!

### Want to Port RoA & Crusade Mods Alongside v0.9b?

Follow [Cross-Game Roster: Port RoA Stages & Buddies, Crusade Stages & v0.9b Mods](port-roa-crusade-09b.md) for the complete cross-game walkthrough!

:::details Troubleshooting v0.9b Mods

- **My 0.9b character looks slightly different or misses a Beta-only mechanic:** SSF2 Shell’s 0.9b bridge faithfully translates v0.9b fighters into Beta, though Beta-only mechanics added after 0.9b (such as certain Final Smashes or Beta-specific grab animations) behave according to the original 0.9b fighter’s code.
- **Import failed on a `.rar` or `.zip` that contains multiple folders:** Some very old 0.9b downloads bundle READMEs, optional skins, and multiple `DAT` files inside one archive. Extract the archive once on your PC, find the actual character `.ssf`/`.swf`, and select that file in **Import a character**.
- **Want to edit a 0.9b or Beta character’s source in Flash / Adobe Animate?** See [Convert to FLA](convert-to-fla.md).

:::
