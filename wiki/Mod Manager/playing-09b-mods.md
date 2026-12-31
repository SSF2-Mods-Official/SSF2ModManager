---
title: Playing Legacy SSF2 v0.9b Mods
summary: Step-by-step guide to downloading, locally importing, fixing CSS portraits for, and playing classic SSF2 v0.9b characters and stages inside SSF2 Shell.
order: 28
---

> **Quick Launch:** [Open Download Mods](ssf2mm://open/download-mods) · [Open Import a Character](ssf2mm://open/make-mods/import-character) · [Open Import a Stage](ssf2mm://open/make-mods/import-stage)

One of **SSF2 Shell’s** signature upgrades over vanilla SSF2 Beta is native compatibility for **classic SSF2 v0.9b characters and stages**. Thousands of beloved 0.9b mods from the older era of SSF2 can now be installed and played right alongside modern Beta fighters — either with one click from **Download Mods** or by importing your own `.ssf` / `.swf` / `.zip` files from your PC.

---

## Part 1: Overview & How v0.9b Compatibility Works

### Vanilla SSF2 Beta vs. SSF2 Shell

- **Vanilla SSF2 Beta:** Cannot load v0.9b `.ssf`/`.swf` characters or stages at all because Beta changed internal file formats, character loading, and ActionScript APIs.
- **SSF2 Shell + Mod Manager:** Automatically detects v0.9b character and stage files during download or import, wraps them in the proper `expansions/characters/` or `expansions/stages/` structure, maps legacy v0.9b engine hooks via Shell’s compatibility bridge, and generates missing metadata and icons.

### Two Ways to Install v0.9b Mods

| Method | Best For | Where to Go |
| --- | --- | --- |
| **1. One-Click from Download Mods** | Finding already-uploaded v0.9b characters & stages on GameBanana / the catalog. | **Home → `Download Mods`** (filter by Characters/Stages or search `0.9b`) |
| **2. Local File Import** | Classic `.ssf`, `.swf`, `.zip`, `.rar`, or `.7z` 0.9b mods saved on your computer or downloaded from old archives/Discord/MediaFire. | **Home → `Make Mods` → `Import a character`** or **`Import a stage`** |

### Annotated Import Windows

![Annotated Import a Character dialog showing file picker, character name, CSS icon framing, and Import button](../_images/m-ui-import-character.png)

![Annotated Import a Stage dialog showing stage file picker, stage name, preview thumbnail, and Import button](../_images/m-ui-import-stage.png)

---

## Part 2: Step-by-Step How-To Guides

### How Do I Import a Local v0.9b Character File (`.ssf` / `.swf` / `.zip`)?

If you already have a classic 0.9b character file on your hard drive:

1. Open **Mod Manager** and click **`Make Mods`** on the Home screen.
2. Scroll to the **Import** section and click **`Import a character`** (or use [Import a Character](ssf2mm://open/make-mods/import-character)).
3. Click **`Browse…`** (**①** in the first screenshot above) and select your v0.9b character file (`.ssf`, `.swf`, `.zip`, `.rar`, or `.7z`, or a `DAT*.ssf` file).
4. Mod Manager automatically scans the archive, detects whether it is a **v0.9b** or **Beta** character, and fills in the **Character Name** (**②**). Edit the name if you want it to display differently on Character Select.
5. Check the preview box (**③**): if the portrait is off-center or missing, you can drag/zoom it right away or polish it afterward in [Edit CSS Icon](edit-css-icon.md).
6. Click **`Import`** (**④**).
7. Wait for the confirmation message — Mod Manager places the ready-to-play expansion folder inside `SSF2 Shell\expansions\characters\`.
8. Click **`Home`** → **`Play`** to launch **SSF2 Shell**, open **Character Select**, and pick your v0.9b fighter! *(If Page 1 is full, check Page 2+ or rearrange slots with [Character Select Editor](character-select-editor.md).)*

---

### How Do I Import a Local v0.9b Stage File?

1. Open **Mod Manager** → **`Make Mods`** → **`Import a stage`** (or [Import a Stage](ssf2mm://open/make-mods/import-stage)).
2. Click **`Browse…`** (**①** in the second screenshot above) and pick your v0.9b stage file (`.ssf`, `.swf`, or archive).
3. Enter or confirm the **Stage Name** (**②**).
4. Verify the preview thumbnail (**③**) — if the original 0.9b mod didn't include a clean Stage Select icon, you can swap in a custom preview image right here.
5. Click **`Import`** (**④**).
6. Launch **SSF2 Shell**, go to **Stage Select**, and flip to **Page 2+** (`← PAGE 1 →`) to play your classic 0.9b stage!

---

### How Do I Fix a Blurry, Cropped, or Plain Icon on a v0.9b Character?

Many older v0.9b mods used smaller portrait crops or lacked modern Beta nameplates. You can polish them in seconds:

- **Quick pan & zoom (in Manage Mods):** Open **Manage Mods → Characters** (**②** below), hover over the character’s portrait on the left of their card, **left-click & drag** to center them, **scroll** to zoom, or **double-click** to reset.

![Annotated Manage Mods Characters list showing Search, inline CSS icon drag/zoom preview, and Echo stacking](../_images/m-mm-manage-characters.png)

- **Full portrait, nameplate, and Beta-style overhaul:** Open **Make Mods → `Edit CSS icon`** (**①–④** below) to upload a crisp PNG portrait, flip horizontally, customize the nameplate text/line breaks, or match Beta styling!

![Annotated Edit CSS Icon tool showing character selector, drag/zoom canvas, nameplate controls, and Save button](../_images/m-mm-make-edit-css.png)

---

### How Do I Stack a v0.9b Character Inside a Vanilla Character’s Slot (Echo)?

If you imported a v0.9b variant of Mario, Goku, Sonic, or Naruto and don't want them taking up an extra CSS slot:

1. Open **Manage Mods → Characters** (image above).
2. Find your imported v0.9b fighter card.
3. Check the **`Echo`** box (**③**) and pick the base fighter in the **Parent** dropdown right beside it.
4. Next time you launch **SSF2 Shell**, hover over that parent fighter on Character Select and cycle alts to switch into your v0.9b Echo!

:::details Troubleshooting v0.9b Mods

- **My 0.9b character looks slightly different or misses a Beta-only mechanic:** SSF2 Shell’s 0.9b bridge faithfully translates v0.9b fighters into Beta, though Beta-only mechanics added after 0.9b (such as certain Final Smashes or Beta-specific grab animations) behave according to the original 0.9b fighter’s code.
- **Import failed on a `.rar` or `.zip` that contains multiple folders:** Some very old 0.9b downloads bundle READMEs, optional skins, and multiple `DAT` files inside one archive. Extract the archive once on your PC, find the actual character `.ssf`/`.swf`, and select that file in **Import a character**.
- **Want to edit a 0.9b or Beta character’s source in Flash / Adobe Animate?** See [Convert to FLA](convert-to-fla.md).

:::
