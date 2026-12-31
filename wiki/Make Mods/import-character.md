---
title: Import a Character
summary: Complete guide to importing loose .swf or .ssf fighter files — or Beta, v0.9b, FMC, and Sandbox folders — with automatic portrait extraction, alt selection, and inline CSS icon framing.
order: 50
---

> **Quick Launch:** [Open "Import a character" in Mod Manager](ssf2mm://open/make-mods/import-character)

Use **Import a character** when you have loose **`.swf`** or **`.ssf`** fighter files on your PC — or when you want to scan a **Beta**, **v0.9b**, **FMC**, or **Sandbox** character folder directly. Mod Manager automatically converts them into clean **SSF2 Shell** expansion packs, extracts their real CSS portrait, and lets you choose which bundled alts to keep.

> **Have a `.ssfe`, `.zip`, `.rar`, or `.7z` archive instead?** Simply drag-and-drop it straight onto Mod Manager, or use [Import a Mod Pack](import-mod-pack.md)!

---

## Step-by-Step Guide

:::steps
:::step 1. Open Make Mods → Import a character
![Annotated Make Mods bottom section highlighting Import a character under IMPORT & SHARE](../_images/m-mm-make-bottom.png)

**Do this:** Open **Mod Manager → `Make Mods`**, scroll to **`IMPORT & SHARE`**, and click **`Import a character`** *(or click the **Quick Launch** button above)*.

**You should see:** The **`Import a character`** window opens with **`Browse files…`**, **`Browse folder…`**, and an empty pending queue.

:::stuck Stuck on this step?
Have a `.zip`, `.rar`, `.7z`, or `.ssfe` archive instead of loose `.swf`/`.ssf` files? Just drag and drop it straight onto the Mod Manager window — or use [Import a Mod Pack](import-mod-pack.md)!
:::
:::step 2. Browse Loose `.swf` / `.ssf` Files (or Scan a Folder) & Clean Up Names
![Annotated Import a character window showing Browse files, Browse folder, pending character list with Display Name/Internal ID, and Import characters button](../_images/m-ui-import-character.png)

**Do this:** Pick your fighter files and review their names before importing:
1. Click **`Browse files…`** (**①**) to select one or more loose `.swf` / `.ssf` fighter files — **OR** click **`Browse folder…`** to scan an entire Beta, v0.9b, FMC, or Sandbox folder automatically.
2. In the pending queue (**②**), check each fighter’s **`Display name`** and **`Internal ID`** and replace raw filenames (like `DAT102`) with clean display names.
3. Click **`Import characters`** (**④**).

**You should see:** Mod Manager begins converting each queued fighter into a clean expansion pack inside `<SSF2 Shell>\expansions\character\`, extracting real CSS portraits along the way!

:::stuck Stuck on this step?
Added the wrong folder by mistake? Click **`Clear list`** anytime before importing to empty the pending queue cleanly.
:::
:::step 3. Pick Optional Alts & Frame CSS Icons Inline During Review
![Annotated Manage Mods Characters view showing inline CSS icon pan/zoom and Echo stacking controls](../_images/m-mm-manage-characters.png)

**Do this:** If the **Review Dialog** opens during import:
1. Check only the extra **alts** you want *(bundled alts start **unchecked** by default so your CSS stays uncluttered)*.
2. Hover directly over any fighter’s CSS icon preview to **left-click & drag** (reposition), **scroll** (zoom), or **double-click** (reset).
3. Confirm to finish installing into `<SSF2 Shell>\expansions\character\`.

**You should see:** The **Imported characters** results list displays every newly installed fighter with instant **`Edit CSS icon`** and **`Open folder`** buttons!

:::stuck Stuck on this step?
Imported a classic v0.9b fighter? You don’t need an extra compatibility mod — SSF2 Shell’s built-in `v09b` compatibility bridge is already active by default! See [Playing Legacy SSF2 v0.9b Mods](playing-09b-mods.md).
:::
:::step 4. Refine Nameplates or Stack as an Echo & Play!
![Step guide highlighting portrait drag/zoom, double-space nameplate text, and Save CSS icon](../_images/m-step-edit-css-save.png)

**Do this:** Click **`Edit CSS icon`** on any imported fighter if you want a custom PNG bust or two-line nameplate *(or open **Manage Mods → `Characters`** to check **`Echo`** + pick a **Parent** fighter)*, then click **`Home` → `Play`**!

**You should see:** Your newly imported fighter appears on Character Select (check **Page 2+** with the **`→`** arrow if Page 1 is full) and is ready to play!

:::stuck Stuck on this step?
Don’t see your imported fighter in-game? Restart SSF2 Shell after importing, check **Manage Mods → `Characters`** to confirm **`Enabled`** is checked, and click **`→`** on CSS to view Page 2+!
:::
:::

---

## Complete Visual Reference

### Annotated `Import a character` Window

![Annotated Import a character window showing Browse files, Browse folder, pending character list with Display Name/Internal ID, and Import characters button](../_images/m-ui-import-character.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`Browse files…` & `Browse folder…`** | **`Browse files…`** selects one or more loose `.swf` / `.ssf` fighter files. **`Browse folder…`** scans an entire Beta, v0.9b, FMC, or Sandbox folder and queues every fighter it discovers! *(Click **`Clear list`** anytime to start over.)* |
| **②** | **Pending Character Queue** | Shows every detected character along with editable **`Display name`** and auto-filled **`Internal ID`** fields so you can clean up names before importing. |
| **③** | **Preview & Review Stage** | During import, Mod Manager extracts real CSS portraits, checks for bundled alts (alts start **unchecked** so your roster stays clean unless you opt in), and lets you drag/zoom CSS icons inline! |
| **④** | **`Import characters`** | Soft-installs every queued fighter cleanly into `<SSF2 Shell>\expansions\character\` and gives you instant **`Edit CSS icon`** and **`Open folder`** buttons for each imported character! |

---

## More How-To Guides

### How Do I Stack an Imported Character as an Echo Fighter or Fix Their Icon Later?

- **Quick pan/zoom or Echo stacking:** Open **Manage Mods → `Characters`** to drag/zoom icons inline or check **`Echo`** + pick a **Parent** fighter.
- **Full nameplate & portrait editor:** Open [Edit CSS Icon](edit-css-icon.md).

:::details Troubleshooting Character Imports

- **I imported a classic v0.9b fighter — do I need an extra compatibility mod?** No! SSF2 Shell’s built-in `v09b` compatibility bridge is already active by default. See [Playing Legacy SSF2 v0.9b Mods](playing-09b-mods.md) for v0.9b-specific tips.
- **Want to clone an existing fighter to edit their `.fla` in Adobe Animate?** Use [Create a Character](add-character.md) instead.

:::
