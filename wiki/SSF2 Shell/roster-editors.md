---
title: Character Select & Stage Select Editors
summary: Rearrange fighter and stage icons, manage multiple CSS/SSS pages, bench unused slots, and add installed mods to your roster in-game.
order: 20
---

> **Quick Launch:** [Open Manage Mods (Editor Shortcuts)](ssf2mm://open/manage-mods)

Vanilla SSF2 Beta has a fixed Character Select Screen (CSS) and Stage Select Screen (SSS). **SSF2 Shell’s Menu Editor** lets you drag and reorder fighters and stages, expand onto multiple pages, hide/bench slots you don’t want, and restore defaults anytime — all right inside the game.

## How to Open the Editors

- **From Mod Manager:** Open **Manage Mods** and click **`Open character select editor`** or **`Open stage select editor`** along the top row.
- **From In-Game:** Open **Options → `Mod Menu`** and pick **Character Select Editor** or **Stage Select Editor**.

---

## Character Select Screen (CSS) Features & Editor

![Annotated Character Select Screen with Editor, Pages, Buddies, and Nametag controls](../_images/shell-css-annotated.png)

| # | Control on CSS | What it does |
| --- | --- | --- |
| **1** | **Page Arrow (`→`)** | Switches between **Page 1** and **Page 2+** when you have expansion characters installed. |
| **2** | **`+` Button (Add to Roster)** | Opens the **Add to roster** popup showing installed characters not currently on any page, an **Add All** button, and the **Pages (`-` / field / `+`)** control to set how many CSS pages you want. |
| **3** | **Player Card `+` Button** | Opens the in-game **Buddies** picker for that Human player. See [Classic Mode Plus & Buddies](classic-plus-and-buddies.md). |
| **4** | **Nametag Pencil Bar** | Opens the **Nametag / Controller Profile** selector for that player slot. See [Controller Profiles, Nametags & Rumble](controls-nametags-rumble.md). |

### Rearranging Characters in CSS Edit Mode
1. Launch **Character Select Editor** (from **Manage Mods** or **Options → `Mod Menu`**).
2. **Drag any fighter icon** to a new cell — a bright **drop-side indicator bar** shows exactly where the icon will land.
3. Custom layouts are locked so dragging on Page 1 or Page 2 never reshuffles your other rows unexpectedly.
4. Use **`+`** to add any benched/newly installed fighters onto the grid or adjust total page count.
5. To remove a fighter from the grid without uninstalling it, use the editor’s remove mode — it moves to the bench so you can add it back anytime via **`+`**.

> **Note:** Editing the CSS only changes *where* installed fighters appear. To disable a character completely, uncheck it in [Manage Mods](manage-mods.md). To stack a fighter under another fighter’s slot, check **Echo** in [Manage Mods → Characters](manage-mods.md).

---

## Stage Select Screen (SSS) Editor

![Annotated Stage Select Editor screen](../_images/shell-sss-editor-annotated.png)

When **Stage Select Editor** is active, the edit bar appears along the bottom of the Stage Select grid:

| # | Button | What it does |
| --- | --- | --- |
| **1** | **`NEXT PAGE`** | Cycles through your Stage Select pages *(you can also press **`SXP`** on Stage Select to flip pages)*. |
| **2** | **`RESTORE`** | Resets the Stage Select grid back to its default layout. |
| **3** | **`SORT` \| `REMOVE`** toggle | In **`SORT`** mode, drag any stage tile to reorder it (with a bright drop-side indicator bar). Switch to **`REMOVE`** mode and click a stage tile to take it off the grid (benching it without deleting its files). |
| **4** | **`BACK`** | Saves your layout and exits Stage Select Editor. |
| **5** | **`ADD`** | Opens the benched stages popup so you can place installed stages (or custom stage slots) back onto the grid. |

:::details Troubleshooting CSS & Stage Select Editors

- **I installed a character/stage and it isn't on Page 1:** Click the **`→`** arrow on CSS (or **`NEXT PAGE`** / **`→`** on Stage Select) to check Page 2+. If it still isn't visible, open the editor and click **`+`** / **`ADD`** to place it from the bench.
- **I removed a vanilla fighter or stage by mistake:** Open the editor and click **`+`** / **`ADD`** to place it back, or click **`RESTORE`** to reset the grid layout.
- **Where is my layout saved?** Custom CSS and SSS layouts save inside `SSF2 Shell\expansions\user\`, so updates via `Check for Updates.exe` preserve your arrangement.

:::
