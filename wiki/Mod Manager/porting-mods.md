---
title: Porting RoA, Crusade, MUGEN & 0.9b Mods
summary: How to browse, locally import, and play Rivals of Aether stages & buddies, SSF2 Crusade stages, MUGEN stages, and SSF2 v0.9b mods.
order: 25
---

> **Quick Launch:** [Open Download Mods in Mod Manager](ssf2mm://open/download-mods)

**SSF2 Mod Manager** and **SSF2 Shell** can automatically convert and run content from four outside formats so you can play thousands of extra stages, buddies, and classic fighters without touching Flash:

| Source Format | Supported Content | Where to Get It |
| --- | --- | --- |
| **Rivals of Aether (RoA)** | Workshop & vanilla **Stages**, Workshop **Buddies** | **Download Mods** (`RoA Stages` / `RoA Buddies` categories or **`Import RoA stages`** / **`Import RoA buddies`** buttons) |
| **Super Smash Bros. Crusade** | **Stages** | **Download Mods** (`Crusade Stages` category or paste a Crusade GameBanana stage URL) |
| **M.U.G.E.N** | **Stages** | **Download Mods** (`MUGEN Stages` category or paste a MUGEN GameBanana stage URL) |
| **SSF2 v0.9b** | Classic **Characters** & **Stages** | **Download Mods**, drag-and-drop, or **Make Mods → [Import a Character](import-character.md) / [Import a Stage](import-stage.md)** |

---

## 1. Porting Rivals of Aether Stages & Buddies

![Download Mods RoA category and import buttons](../_images/ui-download-mods.png)

### Option A: Browse & Download Inside Mod Manager
1. Open **Download Mods**.
2. Switch the **Category** dropdown to **`RoA Stages`** or **`RoA Buddies`**.
3. Search by name or author and click **`Download`**. Mod Manager automatically downloads, parses sprites/geometry/GML scripts/music, compiles the SSF2 stage or buddy folder, and adds it to your game.

### Option B: Import From Your Local Steam Workshop Folder
If you own *Rivals of Aether* on Steam and already subscribed to stages or buddies:
1. Open **Download Mods** and click **`Import RoA stages`** or **`Import RoA buddies`**.
2. Mod Manager automatically scans your local Steam Workshop folder (and vanilla RoA data for stages).
3. Check the stages or buddies you want to port and click **Import**.

### How RoA Buddies Work In-Game
- Imported buddies appear under **Manage Mods → Buddies**.
- In-game on Character Select, click the **`+`** button on a Human player's card to pick a buddy that follows your fighter during matches. See [Classic Mode Plus & Buddies](classic-plus-and-buddies.md).

### About the "Ported RoA Workshop Content" Sharing Notice
When sharing a build or modpack with friends, Mod Manager does **not** redistribute someone else’s ported RoA/Crusade files directly without credit. Instead:
- **Export Shareable Build (`.zip`)** and **Package a mod to share** record lightweight **creator download references** (`ported-manifest.json`).
- When a friend opens a shared build containing references from another PC, the **Ported RoA Workshop Content** dialog appears so they can re-fetch those items directly from the original creators (or remove unavailable ones).

---

## 2. Porting Crusade & MUGEN Stages

1. Open **Download Mods**.
2. Switch the **Category** dropdown to **`Crusade Stages`** or **`MUGEN Stages`** — *or* paste a GameBanana Crusade/MUGEN stage URL directly into the **Search** box.
3. Click **`Download`**. Mod Manager unpacks the stage assets, builds SSF2 collision/spawns/camera bounds, imports stage audio when present, and captures a real preview image (`stagepreview.png`).
4. If the stage had no embedded display name, type a clean name when prompted before finishing.

> **Safety Guards:** Because RoA GML scripts and Crusade/MUGEN stage mechanics were built for different engines, Mod Manager automatically sanitizes spawn points and adds safety guards for unsupported hazards so matches stay playable and don't crash.

---

## 3. Playing Classic SSF2 v0.9b Characters & Stages

SSF2 Shell ships with the built-in **`0.9b characters and stages`** (`v09b`) compatibility mod enabled by default, which translates older SSF2 v0.9b fighter and stage SWFs so they run inside Beta 1.4.0.1.

1. Download a 0.9b mod from **Download Mods** (or grab a `.swf`/`.ssf` file or old 0.9b / FMC / Sandbox folder on your PC).
2. Drag and drop the file/folder onto Mod Manager, or use **Make Mods → [Import a Character](import-character.md)** / **[Import a Stage](import-stage.md)** / **[Import a Mod Pack](import-mod-pack.md)**.
3. Mod Manager detects 0.9b files automatically, wraps them into `expansions/`, extracts portraits/previews (and v0.9b stage audio when available), and adds them to your roster.

:::details Troubleshooting Ported & 0.9b Mods

- **A ported RoA/Crusade/MUGEN stage has missing hazards or different behavior:** Basic terrain, platforms, moving platforms, and many GML hazards (including Dig Dug-style terrain) are supported, but highly custom external-engine scripts may be simplified by safety guards to prevent crashes.
- **A 0.9b fighter acts strangely or throws an error:** Most 0.9b fighters work well through `v09b.swf`, though fighters that rely on niche v0.9b-only engine internals may have quirks. Launch with **Debug** from the home screen if you want to inspect any ActionScript error in the log.
- **`Import RoA stages` / `Import RoA buddies` didn't find my Steam Workshop folder:** Make sure Rivals of Aether is installed and you have subscribed to at least one Workshop stage/buddy in Steam so Steam has downloaded it to disk.

:::
