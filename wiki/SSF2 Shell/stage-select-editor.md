---
title: Stage Select Editor
summary: Step-by-step guide to rearranging stages, moving ported RoA/Crusade/MUGEN stages onto Page 1, benching unused stages, adding benched stages back, and restoring defaults inside SSF2 Shell.
order: 25
---

> **Quick Launch:** [Open Manage Mods (Stage Editor Shortcut)](ssf2mm://open/manage-mods)

In vanilla SSF2 Beta, the Stage Select Screen (SSS) grid is permanently fixed. **SSF2 Shell** expands Stage Select into multiple pages for expansion stages (Beta, v0.9b, Stage Builder, Rivals of Aether, Crusade, and MUGEN ports) and gives you an interactive **Stage Select Editor** so you can drag your favorite competitive or custom stages right onto Page 1, bench stages you never play, and reset defaults anytime.

---

## Part 1: Overview & Complete Visual Breakdown

### Two Ways to Open Stage Select Editor

1. **From Mod Manager:** Open **Manage Mods** and click **`Open stage select editor`** in the top editor bar. Mod Manager boots SSF2 Shell straight into Stage Select Editor!
2. **From Inside SSF2 Shell:** Go to **Options → `MOD MENU` → `EDIT STAGE SELECT`** (**③** below).

![Annotated In-Game Mod Menu Hub highlighting EDIT STAGE SELECT](../_images/m-shell-mod-menu-hub.png)

---

### Stage Select Editor Screen — Every Button Explained

![Annotated Stage Select Editor showing the stage grid and the 5 bottom editor buttons: NEXT PAGE, RESTORE, SORT | REMOVE, BACK, ADD](../_images/m-shell-sss-editor.png)

When **Stage Select Editor** is open, five control buttons sit along the bottom of the stage grid:

| Callout | Button | What It Does |
| --- | --- | --- |
| **①** | **`NEXT PAGE`** | Flips through Page 1, Page 2, Page 3, etc. of your Stage Select grid. *(During normal Stage Select, you can also press **`SXP`** or click **`← PAGE 1 →`** to flip pages.)* |
| **②** | **`RESTORE`** | Resets the entire Stage Select grid cleanly back to its default vanilla + expansion layout. |
| **③** | **`SORT` \| `REMOVE`** | Two-mode toggle:<br>• **`SORT`:** Drag and drop any stage tile to reorder it (a bright drop-side indicator bar shows exactly where it will land).<br>• **`REMOVE`:** Click any stage tile to take it off the grid and move it to the **bench** (without deleting its mod files!). |
| **④** | **`BACK`** | Saves your custom Stage Select layout to `SSF2 Shell\expansions\user\` and exits back to the menu. |
| **⑤** | **`ADD`** | Opens the benched stages popup showing every installed vanilla, expansion, or Stage Builder stage not currently on the grid so you can place them back anywhere. |

---

### Normal Stage Select Bottom Bar (Outside Edit Mode)

![Annotated normal Stage Select bottom bar showing SET STAGE BG, Page navigation arrows, and MY JUKEBOX](../_images/m-shell-sss-bar.png)

During regular Versus / Training play, the Stage Select bottom bar gives you quick access to three SSF2 Shell upgrades:
- **① `SET STAGE BG`:** Swap the backdrop behind any stage. See [Stage & Camera Backgrounds](stage-backgrounds.md).
- **② `← PAGE 1 →`:** Flip between Page 1 and Page 2+ to reach your expansion and ported stages.
- **③ `MY JUKEBOX`:** Open the in-game music player and edit stage playlists. See [My Jukebox & Stage Playlists](music-player.md).

---

## Part 2: Step-by-Step How-To Guides

### How Do I Reorder Stages (e.g., Put My Favorite Stages on Page 1)?

1. Open **Stage Select Editor** (**Manage Mods → `Open stage select editor`** *or* in-game **Options → `MOD MENU` → `EDIT STAGE SELECT`**).
2. Make sure the bottom toggle is set to **`SORT`** to drag stages, **`REMOVE`** to bench stages, or click **`ADD`** to place benched stages onto Page 1.

![Step guide highlighting NEXT PAGE, RESTORE, SORT | REMOVE, BACK, and ADD in Stage Select Editor](../_images/m-step-sss-sort-remove.png)

3. **Click and drag** any stage thumbnail to a new slot — watch the bright drop-side indicator bar showing where it will land, then release.
4. To bring a stage from Page 2+ onto Page 1:
   - First switch to **`REMOVE`** mode, click a stage on Page 1 you don't play often (or move to Page 2 and click **`REMOVE`** on your custom stage to put it on the bench).
   - Flip back to Page 1 with **`NEXT PAGE`** (**①**), click **`ADD`** (**⑤**), and pick your custom stage to place it onto Page 1!
   - Switch back to **`SORT`** to drag it into the exact square you want.
5. Click **`BACK`** (**④**) to save your layout!

---

### How Do I Hide Stages I Never Play (Without Uninstalling Them)?

1. Open **Stage Select Editor**.
2. Click the **`SORT` | `REMOVE`** toggle (**③**) so **`REMOVE`** is highlighted.
3. Click every stage tile you want to hide from Stage Select — each clicked tile moves off the grid onto the bench.
4. Click **`BACK`** (**④**) to save. Your grid is now clean and uncluttered, and none of the stage files were deleted!

---

### How Do I Add a Benched, Newly Installed, or Stage Builder Stage to the Grid?

1. Open **Stage Select Editor** and flip to the page where you want the stage using **`NEXT PAGE`** (**①**).
2. Click **`ADD`** (**⑤**).
3. Select the stage from the bench popup to place it onto the current page.
4. Drag it into position in **`SORT`** mode, then click **`BACK`** (**④**) to save.

---

### How Do I Reset Stage Select Back to Default?

1. Open **Stage Select Editor**.
2. Click **`RESTORE`** (**②**).
3. Click **`BACK`** (**④**) — your Stage Select grid is immediately back to its stock layout!

:::details Troubleshooting Stage Select Editor

- **I installed a RoA, Crusade, MUGEN, or Stage Builder stage and don’t see it on Page 1:** Expansion stages start on **Page 2+**. Click **`← PAGE 1 →`** on Stage Select (or press **`SXP`**). If it still isn't on any page, open **Stage Select Editor → `ADD`** to place it from the bench, and verify it is checked **`Enabled`** in [Manage Mods → Stages](manage-mods.md).
- **Will updating Mod Manager erase my custom Stage Select order?** No — your layout is saved in `SSF2 Shell\expansions\user\`, which updates preserve automatically.
- **Looking to rearrange Characters instead?** See [Character Select Editor](character-select-editor.md).

:::
