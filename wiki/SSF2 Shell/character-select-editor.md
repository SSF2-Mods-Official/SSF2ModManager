---
title: Character Select Editor
summary: Step-by-step guide to rearranging fighter portraits, navigating Page 2+, adding benched expansion characters, setting total CSS pages, and restoring defaults inside SSF2 Shell.
order: 20
---

> **Quick Launch:** [Open Manage Mods (CSS Editor Shortcut)](ssf2mm://open/manage-mods)

In vanilla SSF2 Beta, the Character Select Screen (CSS) grid is completely fixed and locked to one page. **SSF2 Shell** expands Character Select to support multiple pages for expansion fighters AND includes a built-in **Character Select Editor** so you can drag fighters into any order, hide/bench fighters you don’t use, and control exactly how many CSS pages appear — all visually inside the game.

---

## Part 1: Overview & Complete Visual Breakdown

### Normal Character Select Screen — What SSF2 Shell Adds

![Annotated Character Select Screen showing Page arrows, + Add to Roster button, Buddy + button on P1 card, and Nametag pencil icon](../_images/m-shell-css.png)

| Callout | Element on CSS | Vanilla vs. SSF2 Shell | What It Does |
| --- | --- | --- | --- |
| **①** | **Page Arrow (`→` / `←`)** | **SSF2 Shell** | Switches between **Page 1** and **Page 2+** whenever you have expansion fighters installed. |
| **②** | **`+` Button (Add to Roster)** | **SSF2 Shell** | Opens the **Add to Roster** popup showing benched/unplaced expansion fighters, an **`Add All`** button, and the **Pages (`-` / field / `+`)** control. |
| **③** | **Player Card `+` Button** | **SSF2 Shell** | Opens the 3×2 **Buddies** picker for that Human (`HMN`) player slot. See [In-Game Buddies](buddies.md). |
| **④** | **Nametag Pencil Icon** | **SSF2 Shell** | Opens the **Nametag / Controller Profile** picker for that player slot. See [Controller Profiles, Nametags & Rumble](controls-nametags-rumble.md). |

---

### Two Ways to Open Character Select Editor

1. **From Mod Manager:** Open **Manage Mods** and click **`Open character select editor`** in the top editor bar (**①** below). Mod Manager launches SSF2 Shell straight into CSS Edit Mode!

![Annotated Manage Mods Home screen highlighting the Open character select editor button at top-left](../_images/m-mm-manage-home.png)

2. **From Inside SSF2 Shell:** Go to **Options → `MOD MENU` → `EDIT CHARACTER SELECT`** (**②** in the Mod Menu Hub below).

![Annotated In-Game Mod Menu Hub highlighting EDIT CHARACTER SELECT](../_images/m-shell-mod-menu-hub.png)

### How CSS Edit Mode Works
- **Drag & drop with drop-side indicator:** Grab any fighter tile and drag it to any cell — a bright **drop-side indicator bar** highlights the exact slot where the icon will land.
- **Locked custom layouts:** Once you drag a fighter, your layout locks cleanly so moving an icon on Page 1 or Page 2 never scrambles the rest of your grid.
- **Bench vs. Uninstall:** Removing a fighter in CSS Edit Mode only moves them to the **bench** (accessible anytime via **`+`**) — it does **not** uninstall their mod files.
- **Persistent across updates:** Your custom CSS layout saves inside `SSF2 Shell\expansions\user\`, so updating Mod Manager or SSF2 Shell never erases your roster order.

---

## Part 2: Step-by-Step How-To Guides

### How Do I Rearrange Fighters on My Character Select Screen?

1. Open **Character Select Editor** via **Manage Mods → `Open character select editor`** *or* in-game **Options → `MOD MENU` → `EDIT CHARACTER SELECT`**.
2. Click and hold any fighter portrait you want to move.
3. Drag it over the destination slot — watch for the bright **drop-side indicator bar** showing exactly where it will insert or swap.
4. Release the mouse button to drop the fighter into place.
5. Repeat across Page 1 or flip pages (`→` / `←`) to arrange Page 2+.
6. Exit the editor — your new roster layout saves automatically!

---

### How Do I Find & Add a Newly Downloaded Character That Isn’t Showing on Page 1?

1. On **Character Select**, first click the **`→`** page arrow to check **Page 2+** — new expansion characters normally start on Page 2+.

![Step guide highlighting the Page 2+ arrow and the + Add to Roster button on Character Select](../_images/m-step-css-pages-add.png)

2. If you still don’t see the character:
   - Open **Character Select Editor** (or click the **`+`** button, **②** above).
   - In the **Add to Roster** popup, look for your newly installed character on the bench.
   - Click the character to place them onto the grid — or click **`Add All`** to automatically place every benched fighter at once!
3. *(Still missing? Open **Manage Mods → `Characters`** in Mod Manager and confirm the fighter’s **`Enabled`** box is checked.)*

---

### How Do I Add More CSS Pages (or Shrink Extra Empty Pages)?

1. Open **Character Select Editor** and click the **`+`** button (**②** above) to open the **Add to Roster** popup.
2. Locate the **`Pages`** counter (`-` / number / `+`).
3. Click **`+`** to add extra pages for large rosters, or **`-`** to trim empty trailing pages.
4. Close the popup and save/exit — your page arrows (`←` / `→`) now match your chosen page count!

---

### How Do I Hide (Bench) a Fighter Without Uninstalling Them?

- **Hide from CSS only (keep installed):** Open **Character Select Editor**, switch to **Remove** mode, and click the fighter tile. They move to the bench and can be placed back anytime via **`+`**.
- **Disable completely in-game:** Open **Manage Mods → `Characters`** in Mod Manager and uncheck **`Enabled`** on that fighter’s card.
- **Stack inside another fighter’s slot instead of hiding:** Open **Manage Mods → `Characters`**, check **`Echo`**, and select a **Parent** fighter! See [Manage Mods](manage-mods.md).

:::details Troubleshooting Character Select Editor

- **I accidentally removed a vanilla fighter from CSS — how do I get them back?** Open **Character Select Editor**, click **`+`**, and place the vanilla fighter back from the bench (or reset defaults).
- **My custom character’s portrait looks off-center or zoomed out:** You can pan and zoom any expansion portrait right inside **Manage Mods → `Characters`**, or overhaul the portrait and nameplate in [Edit CSS Icon](edit-css-icon.md).
- **Looking to rearrange Stages instead?** See [Stage Select Editor](stage-select-editor.md).

:::
