---
title: Create a Character
summary: Complete guide to cloning any vanilla or expansion fighter into a standalone expansion pack with editable FLA, extracted assets, costumes.json, announcer.mp3, and one-click Training Mode playtesting.
order: 20
---

> **Quick Launch:** [Open "Create a character" in Mod Manager](ssf2mm://open/make-mods/create-character)

**Create a character** clones any vanilla or expansion fighter already in your SSF2 Shell installation into a brand-new, self-contained expansion pack. Because everything is cleanly duplicated under a new Internal ID, you can edit sprites, animations, hitboxes, stats, sounds, or movesets in **Adobe Animate / Flash CS6** without ever modifying or breaking the original character.

> **Just want a new color palette, not a separate character slot?** Don’t clone! Use [Custom Colors (Palette Maker)](costume-recolors.md) instead — it adds extra costume slots directly onto the existing fighter with zero Flash required.

---

## Part 1: Overview & Complete Visual Breakdown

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

## Part 2: Step-by-Step How-To Guides

### How Do I Clone a Fighter & Playtest Them in Under 2 Minutes?

1. Open **Mod Manager** → **`Make Mods`** → **`Create a character`**.
2. In **`Character to base yours on`** (**①** above), pick your base fighter (for example, `Mario`, `Goku`, or `Bandana Dee`).
3. Type your fighter’s **`Display name`** (**②**, e.g., `Clone Dee`).
4. Confirm **`Internal ID`** (**③**, e.g., `Clone_Dee`) shows no duplicate-ID warning.
5. Leave **`Setup for Peptide (Experimental)`** (**④**) unchecked for standard Flash/Animate editing.
6. Click **`Create character`** (**⑤**).
   - *(If cloning an expansion fighter that has leftover extra files, Mod Manager may ask which old assets to keep or clean — pick what you need.)*
7. Wait for cloning and `.fla` decompilation to finish. On the **`Character created!`** completion screen, you get four one-click actions:
   - **`Test in-game`** — Launches straight into **Training Mode** with your new character against a random vanilla opponent!
   - **`Edit CSS icon`** — Opens [Edit CSS Icon](edit-css-icon.md) pre-loaded with your new fighter.
   - **`Open mod folder`** — Opens `<SSF2 Shell>\expansions\character\<Internal_ID>\` in File Explorer.
   - **`Clone another character`** — Start another fighter right away.

---

### How Do I Customize My Cloned Fighter’s CSS Icon & Nameplate?

1. Click **`Edit CSS icon`** on the completion screen *(or open **Make Mods → `Edit CSS icon`** anytime later)*.
2. Swap in your custom portrait PNG, drag/zoom to frame it, type your nameplate (double space for two lines), and click **`Save CSS icon`**!

![Annotated Edit CSS Icon screen showing interactive portrait framing, nameplate controls, and Save CSS icon button](../_images/m-mm-make-edit-css.png)

---

### How Do I Edit the Fighter in Adobe Animate / Flash CS6 and Test My Changes?

1. Click **`Open mod folder`** (or open **Manage Mods → `Characters` → `Open folder`**) and open the `.fla` file inside the **`FLA\`** subfolder in **Adobe Animate** or **Flash CS6**.
2. Make your art, sprite, hitbox, or ActionScript edits.
3. Publish / **Export Movie** directly over **`<Internal_ID>.swf`** inside `<SSF2 Shell>\expansions\character\<Internal_ID>\`.
4. Open Mod Manager’s [Configure](configure.md) → **`Training`** + **`Load match immediately`**, select your fighter, and click **`Launch`** for instant 3-second playtesting!
5. Want to watch for ActionScript warnings or runtime errors while testing? Launch with **`Debug`** on the Home screen and inspect the [Log & Debug Console](debug-and-hitboxes.md).
6. When your fighter is finished, fill in your credits and export a clean `.ssfe` with [Package & Share a Mod](package-mods.md) *(it automatically strips the heavy `FLA\` folder so your upload stays lightweight)*.

:::details Need Something Else?

- **Already have a `.swf` or `.ssf` fighter file you downloaded elsewhere?** Use [Import a Character](import-character.md) (or see [Playing Legacy SSF2 v0.9b Mods](playing-09b-mods.md)).
- **Have a `.ssfe`, `.zip`, `.rar`, or `.7z` modpack?** Drag and drop it onto Mod Manager or use [Import a Mod Pack](import-mod-pack.md).
- **Want to stack your cloned fighter inside their base fighter’s CSS slot?** Check **`Echo`** and pick the parent fighter in [Manage Mods → Characters](manage-mods.md).

:::
