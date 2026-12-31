---
title: Import a Character
summary: Complete guide to importing loose .swf or .ssf fighter files — or Beta, v0.9b, FMC, and Sandbox folders — with automatic portrait extraction, alt selection, and inline CSS icon framing.
order: 50
---

> **Quick Launch:** [Open "Import a character" in Mod Manager](ssf2mm://open/make-mods/import-character)

Use **Import a character** when you have loose **`.swf`** or **`.ssf`** fighter files on your PC — or when you want to scan a **Beta**, **v0.9b**, **FMC**, or **Sandbox** character folder directly. Mod Manager automatically converts them into clean **SSF2 Shell** expansion packs, extracts their real CSS portrait, and lets you choose which bundled alts to keep.

> **Have a `.ssfe`, `.zip`, `.rar`, or `.7z` archive instead?** Simply drag-and-drop it straight onto Mod Manager, or use [Import a Mod Pack](import-mod-pack.md)!

---

## Part 1: Overview & Complete Visual Breakdown

### Annotated `Import a character` Window

![Annotated Import a character window showing Browse files, Browse folder, pending character list with Display Name/Internal ID, and Import characters button](../_images/m-ui-import-character.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`Browse files…` & `Browse folder…`** | **`Browse files…`** selects one or more loose `.swf` / `.ssf` fighter files. **`Browse folder…`** scans an entire Beta, v0.9b, FMC, or Sandbox folder and queues every fighter it discovers! *(Click **`Clear list`** anytime to start over.)* |
| **②** | **Pending Character Queue** | Shows every detected character along with editable **`Display name`** and auto-filled **`Internal ID`** fields so you can clean up names before importing. |
| **③** | **Preview & Review Stage** | During import, Mod Manager extracts real CSS portraits, checks for bundled alts (alts start **unchecked** so your roster stays clean unless you opt in), and lets you drag/zoom CSS icons inline! |
| **④** | **`Import characters`** | Soft-installs every queued fighter cleanly into `<SSF2 Shell>\expansions\character\` and gives you instant **`Edit CSS icon`** and **`Open folder`** buttons for each imported character! |

---

## Part 2: Step-by-Step How-To Guides

### How Do I Import Loose `.swf` / `.ssf` Character Files (Including v0.9b, FMC & Sandbox)?

1. Open **Mod Manager → `Make Mods` → `Import a character`**.
2. Click **`Browse files…`** (**①** above) and pick your `.swf` or `.ssf` fighter file(s) — **or** click **`Browse folder…`** to scan a whole Beta / v0.9b / FMC / Sandbox folder at once.
3. In the pending queue (**②**), double-check each fighter’s **`Display name`** and **`Internal ID`** and edit any raw filenames (like `DAT102`) into clean names!
4. Click **`Import characters`** (**④**).
5. If the **Review Dialog** opens:
   - Check any optional **alts** you want included *(alts default to unchecked so your roster doesn’t clutter)*.
   - Hover over any fighter’s CSS icon preview to **left-click & drag** (reposition), **scroll** (zoom), or **double-click** (reset).
6. When the **Imported characters** results list finishes, click **`Edit CSS icon`** on any fighter if you want to refine their nameplate or swap their bust PNG, or click **`Home` → `Play`** to try them immediately!

---

### How Do I Stack an Imported Character as an Echo Fighter or Fix Their Icon Later?

- **Quick pan/zoom or Echo stacking:** Open **Manage Mods → `Characters`** (**②–③** below) to drag/zoom icons inline or check **`Echo`** + pick a **Parent** fighter.

![Annotated Manage Mods Characters view showing inline CSS icon pan/zoom and Echo stacking controls](../_images/m-mm-manage-characters.png)

- **Full nameplate & portrait editor:** Open [Edit CSS Icon](edit-css-icon.md).

:::details Troubleshooting Character Imports

- **I imported a classic v0.9b fighter — do I need an extra compatibility mod?** No! SSF2 Shell’s built-in `v09b` compatibility bridge is already active by default. See [Playing Legacy SSF2 v0.9b Mods](playing-09b-mods.md) for v0.9b-specific tips.
- **Want to clone an existing fighter to edit their `.fla` in Adobe Animate?** Use [Create a Character](add-character.md) instead.

:::
