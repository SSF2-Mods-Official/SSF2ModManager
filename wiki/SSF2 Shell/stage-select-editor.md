---
title: Stage Select Editor
summary: Follow-along walkthrough and reference to rearranging stages, moving ported RoA/Crusade/MUGEN/Stage Builder stages onto Page 1, benching unused stages, adding benched stages back, and restoring defaults inside SSF2 Shell.
order: 25
---

> **Quick Launch:** [Open Manage Mods (Stage Editor Shortcut)](ssf2mm://open/manage-mods)

In vanilla SSF2 Beta, the Stage Select Screen (SSS) grid is permanently fixed. **SSF2 Shell** expands Stage Select into multiple pages for expansion stages (Beta, v0.9b, Stage Builder, Rivals of Aether, Crusade, and MUGEN ports) and gives you an interactive **Stage Select Editor** so you can drag your favorite competitive or custom stages right onto Page 1, bench stages you never play, and reset defaults anytime.

---

## Step-by-Step Guide

:::steps

:::step 1. Open Stage Select Editor (Mod Manager or In-Game)
![Annotated In-Game Mod Menu Hub highlighting EDIT STAGE SELECT](../_images/m-shell-mod-menu-hub.png)

**Do this:** Click **[Open Manage Mods](ssf2mm://open/manage-mods)** and click **`Open stage select editor`** in the top bar — *or* inside SSF2 Shell go to **Options → `MOD MENU` → `EDIT STAGE SELECT`** (**③**).

**You should see:** The full Stage Select grid opens with five editor controls along the bottom: **`NEXT PAGE`**, **`RESTORE`**, **`SORT | REMOVE`**, **`BACK`**, and **`ADD`**.

:::stuck Will removing a stage in Stage Select Editor delete its mod files?
No! **`REMOVE`** only moves a stage tile off the grid onto the **bench** — you can place it right back anytime using **`ADD`**.
:::

:::step 2. Reorder Tiles on Any Page Using `SORT`
![Step guide highlighting NEXT PAGE, RESTORE, SORT | REMOVE, BACK, and ADD in Stage Select Editor](../_images/m-step-sss-sort-remove.png)

**Do this:** Verify the bottom toggle (**③**) is highlighted on **`SORT`**, then click and drag any stage thumbnail to a new square — watch the bright **drop-side indicator bar** showing where it will land, and release! Click **`NEXT PAGE`** (**①**) to flip through Page 1, Page 2, and Page 3+.

**You should see:** Stages slide cleanly into your preferred tournament or casual order.

:::stuck I clicked a stage and it disappeared instead of dragging!
Check the **`SORT | REMOVE`** toggle (**③**) — you were in **`REMOVE`** mode! Don’t worry: click **`ADD`** (**⑤**) to place that stage right back from the bench, then click **`SORT`**!
:::

:::step 3. Bench Stages You Never Play Using `REMOVE`
![Annotated Stage Select Editor showing the stage grid and the 5 bottom editor buttons](../_images/m-shell-sss-editor.png)

**Do this:** Click the **`SORT | REMOVE`** toggle (**③**) so **`REMOVE`** is active, then click any stage tiles you want to hide from your active grid (for example, to free up prime Page 1 slots for your favorite ported or Stage Builder stages!).

**You should see:** Each clicked stage moves cleanly off the grid onto the bench, decluttering your Stage Select screen!

:::stuck Can I also bench a custom stage from Page 2 so I can move it onto Page 1?
Yes! Flip to Page 2 with **`NEXT PAGE`**, click your custom stage in **`REMOVE`** mode to put it on the bench, then flip back to Page 1 for Step 4!
:::

:::step 4. Place Benched, Ported, or Stage Builder Stages Onto Page 1 (`ADD`)
![Step guide highlighting NEXT PAGE and ADD to place benched stages onto Page 1](../_images/m-step-sss-sort-remove.png)

**Do this:** Flip to **Page 1** (or any target page) using **`NEXT PAGE`** (**①**), click **`ADD`** (**⑤**), and pick any benched vanilla, expansion, RoA, Crusade, MUGEN, or Stage Builder stage from the popup. Switch back to **`SORT`** to drag it into its exact square!

**You should see:** Your chosen stage drops straight onto Page 1 so you never have to page-flip to play it again!

:::stuck My newly installed stage isn’t showing in ADD either!
Open **[Manage Mods](ssf2mm://open/manage-mods) → `Stages`** in Mod Manager and confirm the stage is checked **`Enabled`**.
:::

:::step 5. Click `BACK` to Save (or `RESTORE` to Reset Defaults)
![Annotated normal Stage Select bottom bar showing SET STAGE BG, Page navigation arrows, and MY JUKEBOX](../_images/m-shell-sss-bar.png)

**Do this:** Click **`BACK`** (**④**) to save your custom Stage Select layout to `SSF2 Shell\expansions\user\`! *(Want to undo everything and return to stock defaults? Click **`RESTORE`** (**②**) before clicking **`BACK`**.)*

**You should see:** Next time you open **Versus** or **Training → Stage Select**, your customized grid is live — with **`SET STAGE BG`**, **`← PAGE 1 →`** (also accessible by pressing **`SXP`**), and **`MY JUKEBOX`** ready along the bottom bar!

:::stuck Will Mod Manager updates wipe my custom Stage Select order?
Never — your layout is saved safely in `SSF2 Shell\expansions\user\`, which updates always preserve.
:::

:::

---

## Complete Visual Reference

### Stage Select Editor Screen — Every Button Explained

![Annotated Stage Select Editor showing the stage grid and the 5 bottom editor buttons: NEXT PAGE, RESTORE, SORT | REMOVE, BACK, ADD](../_images/m-shell-sss-editor.png)

| Callout | Button | What It Does |
| --- | --- | --- |
| **①** | **`NEXT PAGE`** | Flips through Page 1, Page 2, Page 3, etc. of your Stage Select grid. *(During normal Stage Select, press **`SXP`** or click **`← PAGE 1 →`** to flip pages.)* |
| **②** | **`RESTORE`** | Resets the entire Stage Select grid cleanly back to its default vanilla + expansion layout. |
| **③** | **`SORT` \| `REMOVE`** | Two-mode toggle:<br>• **`SORT`:** Drag and drop any stage tile to reorder it (bright drop-side indicator bar shows exact landing slot).<br>• **`REMOVE`:** Click any stage tile to bench it without deleting its mod files. |
| **④** | **`BACK`** | Saves your custom Stage Select layout to `SSF2 Shell\expansions\user\` and exits back to the menu. |
| **⑤** | **`ADD`** | Opens the benched stages popup showing every installed vanilla, expansion, or Stage Builder stage not currently on the grid so you can place them back anywhere. |

---

### Normal Stage Select Bottom Bar (Outside Edit Mode)

![Annotated normal Stage Select bottom bar showing SET STAGE BG, Page navigation arrows, and MY JUKEBOX](../_images/m-shell-sss-bar.png)

- **① `SET STAGE BG`:** Swap the backdrop behind any stage. See [Stage & Camera Backgrounds](stage-backgrounds.md).
- **② `← PAGE 1 →`:** Flip between Page 1 and Page 2+ to reach your expansion and ported stages.
- **③ `MY JUKEBOX`:** Open the in-game music player and edit stage playlists. See [My Jukebox & Stage Playlists](music-player.md).

---

## More How-To Guides

- **Want to port Rivals of Aether, Crusade, or legacy v0.9b stages onto your grid?** Follow [Port Rivals of Aether, Crusade & Classic v0.9b Mods](port-roa-crusade-09b.md).
- **Want to rearrange Fighters instead?** See [Character Select Editor](character-select-editor.md).

:::details Troubleshooting Stage Select Editor

- **I installed a RoA, Crusade, MUGEN, or Stage Builder stage and don’t see it on Page 1:** Expansion stages start on **Page 2+**. Click **`← PAGE 1 →`** on Stage Select (or press **`SXP`**). If it still isn’t on any page, open **Stage Select Editor → `ADD`** to place it from the bench, and verify it is checked **`Enabled`** in [Manage Mods → Stages](manage-mods.md).
- **Will updating Mod Manager erase my custom Stage Select order?** No — your layout is saved in `SSF2 Shell\expansions\user\`, which updates preserve automatically.

:::
