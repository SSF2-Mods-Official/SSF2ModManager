---
title: Character Select Editor
summary: Follow-along walkthrough and reference to rearranging fighter portraits, navigating Page 2+, adding benched expansion characters, setting total CSS pages, and restoring defaults inside SSF2 Shell.
order: 20
---

> **Quick Launch:** [Open Manage Mods (CSS Editor Shortcut)](ssf2mm://open/manage-mods)

In vanilla SSF2 Beta, the Character Select Screen (CSS) grid is permanently fixed and locked to one page. **SSF2 Shell** expands Character Select to multiple pages for expansion fighters AND includes an interactive **Character Select Editor** so you can drag fighters into any order, bench fighters you don’t use, and control how many CSS pages appear — all visually inside the game.

---

## Step-by-Step Guide

:::steps

:::step 1. Open Character Select Editor (From Mod Manager or In-Game)
![Annotated Manage Mods Home screen highlighting the Open character select editor button at top-left](../_images/m-mm-manage-home.png)

**Do this:** Click **[Open Manage Mods](ssf2mm://open/manage-mods)** and click **`Open character select editor`** (**①** at top-left) — *or* inside SSF2 Shell go to **Options → `MOD MENU` → `EDIT CHARACTER SELECT`**!

**You should see:** SSF2 Shell opens directly into **Character Select Edit Mode**, displaying your full roster grid with page arrows (`←` / `→`) and the **`+`** (Add to Roster) control.

:::stuck Will editing my CSS break or uninstall any mods?
Never! Removing a fighter in CSS Edit Mode only moves them onto the **bench** (still installed and restorable anytime via **`+`**), and your custom layout saves safely inside `SSF2 Shell\expansions\user\`.
:::

:::step 2. Check Page 2+ & Add Any Benched Expansion Fighters (`+`)
![Step guide highlighting the Page 2+ arrow and the + Add to Roster button on Character Select](../_images/m-step-css-pages-add.png)

**Do this:** Click the **`→`** page arrow (**①**) to check **Page 2+** where new expansion fighters normally start. If a newly installed character isn’t on the grid yet, click the **`+`** button (**②**) to open the **Add to Roster** popup and click individual benched fighters — or click **`Add All`** to place every benched fighter at once!

**You should see:** Every installed, enabled expansion character appears cleanly as a draggable portrait tile on your CSS grid.

:::stuck A downloaded character still isn’t on the bench!
Open **[Manage Mods](ssf2mm://open/manage-mods) → `Characters`** in Mod Manager and confirm that fighter’s **`Enabled`** checkbox is checked.
:::

:::step 3. Drag & Drop Portraits Into Your Dream Order
![Annotated Character Select Screen showing Page arrows, + Add to Roster button, Buddy + button on P1 card, and Nametag pencil icon](../_images/m-shell-css.png)

**Do this:** Click and hold any fighter portrait you want to move, drag it over your target slot, watch for the bright **drop-side indicator bar** showing exactly where it will insert or swap, and release! Flip pages (`←` / `→`) to organize Page 1 and Page 2+ cleanly.

**You should see:** Your portrait snaps cleanly into the exact cell you chose, and your locked custom layout keeps the rest of the grid from scrambling!

:::stuck Want to stack an Echo / alt fighter inside another fighter’s slot instead?
Close CSS Edit Mode, open **Manage Mods → `Characters`** in Mod Manager, check **`Echo`** on that fighter’s card, and pick a **Parent** fighter! See [Manage Mods](manage-mods.md).
:::

:::step 4. Adjust Your Total Page Count (`Pages: - / +`)
![Step guide highlighting the Page arrows and + Add to Roster popup controls on Character Select](../_images/m-step-css-pages-add.png)

**Do this:** Click the **`+`** button (**②**) to open **Add to Roster**, find the **`Pages`** counter (**`-` / number / `+`**), and click **`+`** to add more pages for huge mod packs or **`-`** to trim empty trailing pages.

**You should see:** Your CSS page arrows (`←` / `→`) immediately match your chosen number of pages!

:::stuck I accidentally hid a vanilla fighter — how do I bring them back?
Click **`+`** inside **Character Select Editor** to open the bench and place that vanilla fighter right back onto your grid (or reset defaults anytime).
:::

:::step 5. Exit & Save Automatically
![Annotated In-Game Mod Menu Hub highlighting EDIT CHARACTER SELECT](../_images/m-shell-mod-menu-hub.png)

**Do this:** Exit **Character Select Editor** back to the menu, then open **Versus** or **Training** to enjoy your customized roster!

**You should see:** Your custom portrait order and page count persist permanently across restarts and Mod Manager updates (stored in `SSF2 Shell\expansions\user\`).

:::stuck My custom fighter’s portrait looks off-center or zoomed out!
You can pan and scroll-zoom any expansion portrait directly inside **Manage Mods → `Characters`**, or customize both the portrait crop and two-line nameplate in [Edit CSS Icon](edit-css-icon.md)!
:::

:::

---

## Complete Visual Reference

### Normal Character Select Screen — What SSF2 Shell Adds

![Annotated Character Select Screen showing Page arrows, + Add to Roster button, Buddy + button on P1 card, and Nametag pencil icon](../_images/m-shell-css.png)

| Callout | Element on CSS | Vanilla vs. SSF2 Shell | What It Does |
| --- | --- | --- | --- |
| **①** | **Page Arrow (`→` / `←`)** | **SSF2 Shell** | Switches between **Page 1** and **Page 2+** whenever you have expansion fighters installed. |
| **②** | **`+` Button (Add to Roster)** | **SSF2 Shell** | Opens the **Add to Roster** popup showing benched/unplaced expansion fighters, an **`Add All`** button, and the **Pages (`-` / field / `+`)** control. |
| **③** | **Player Card `+` Button** | **SSF2 Shell** | Opens the 3×2 **Buddies** picker for that Human (`HMN`) player slot. See [In-Game Buddies](buddies.md). |
| **④** | **Nametag Pencil Icon** | **SSF2 Shell** | Opens the **Nametag / Controller Profile** picker for that player slot. See [Controller Profiles, Nametags & Rumble](controls-nametags-rumble.md). |

---

### How CSS Edit Mode Works
- **Two ways to open:** **Manage Mods → `Open character select editor`** in Mod Manager, *or* in-game **Options → `MOD MENU` → `EDIT CHARACTER SELECT`**.
- **Drag & drop with drop-side indicator:** Grab any fighter tile and drag it to any cell — a bright **drop-side indicator bar** highlights the exact landing slot.
- **Locked custom layouts:** Once you drag a fighter, your layout locks cleanly so moving an icon on Page 1 or Page 2 never scrambles the rest of your grid.
- **Bench vs. Uninstall:** Removing a fighter in CSS Edit Mode moves them to the **bench** (restorable via **`+`**) without deleting their mod files.
- **Persistent across updates:** Saved inside `SSF2 Shell\expansions\user\`, so updates never erase your roster order.

---

## More How-To Guides

### Hide (Bench) a Fighter Without Uninstalling Them
- **Hide from CSS only (keep installed):** Open **Character Select Editor**, switch to **Remove** mode, and click the fighter tile. They move to the bench and can be placed back anytime via **`+`**.
- **Disable completely in-game:** Open **Manage Mods → `Characters`** in Mod Manager and uncheck **`Enabled`** on that fighter’s card.
- **Stack inside another fighter’s slot instead of hiding:** Open **Manage Mods → `Characters`**, check **`Echo`**, and select a **Parent** fighter! See [Manage Mods](manage-mods.md).

:::details Troubleshooting Character Select Editor

- **I accidentally removed a vanilla fighter from CSS — how do I get them back?** Open **Character Select Editor**, click **`+`**, and place the vanilla fighter back from the bench (or reset defaults).
- **My custom character’s portrait looks off-center or zoomed out:** Pan and zoom any expansion portrait right inside **Manage Mods → `Characters`**, or overhaul the portrait and nameplate in [Edit CSS Icon](edit-css-icon.md).
- **Looking to rearrange Stages instead?** See [Stage Select Editor](stage-select-editor.md).

:::
