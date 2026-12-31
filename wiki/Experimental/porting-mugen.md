---
title: Porting MUGEN Stages
summary: Step-by-step guide to browsing, downloading, converting, and playing MUGEN stages in SSF2 Shell using Mod Manager.
order: 25
experimental: true
---

> **Quick Launch:** [Open Download Mods in Mod Manager](ssf2mm://open/download-mods)

**SSF2 Mod Manager** can automatically port **MUGEN** stages directly into **SSF2 Shell**. Without touching a `.def` file, `.sff` sprite archive, or Adobe Animate, you can browse MUGEN stages inside **Download Mods**, click **`Download`**, and immediately fight on them in SSF2.

---

## Part 1: Overview & Complete Breakdown

### What Gets Converted Automatically

MUGEN is a traditional 2D fighting game engine with flat floors, parallax sprite layers (`.sff`), and stage definitions (`.def`). When Mod Manager ports a MUGEN stage, it automatically adapts it for Smash-style platform fighting:

| MUGEN Component | What Mod Manager Does Automatically |
| --- | --- |
| **`.sff` Sprite Archive (v1 & v2)** | Extracts every background, foreground, and animated sprite layer with accurate palettes and transparency. |
| **`.def` Stage Definition** | Reads camera bounds, layer positions, tiling, and parallax ratios and converts them into an SSF2 stage layout. |
| **Playable Floor & Blast Zones** | Generates a clean Smash-compatible main stage floor, ledges/walk-offs, and safe KO blast zones so fighters never fall infinitely or clip out of bounds. |
| **Bundled Stage Music** | Converts bundled stage audio (when included in the download) and attaches it to your stage in [My Jukebox](music-player.md). |
| **Stage Select Preview** | Automatically generates `stagepreview.png` so the stage has a clean thumbnail in Stage Select. |

### Annotated MUGEN Browser Screen

![Annotated Download Mods filtered to MUGEN Stages showing category dropdown, search, and Download cards](../_images/m-mm-dl-mugen.png)

1. **① Category Dropdown (`MUGEN Stages`):** Filters **Download Mods** to show convertible MUGEN stages.
2. **② Search & Sort Bar:** Search by game, stage name, or creator (`from:AuthorName`), and sort by Popular, Newest, or Most Downloaded.
3. **③ Stage Card & `Download` Button:** Displays the preview image, title, author, and one-click **`Download`** button.

---

## Part 2: Step-by-Step How-To Guides

### How Do I Browse & Install a MUGEN Stage?

1. Open **Mod Manager** and click **`Download Mods`** on the Home screen.
2. Click the **Category** dropdown (**①** above) and select **`MUGEN Stages`**.
3. Search for a classic fighting game stage, anime backdrop, or pixel-art arena using the **Search** box (**②**).
4. Click **`Download`** (**③**) on the stage card.
5. Wait a few seconds while Mod Manager downloads the package, unpacks the `.sff` / `.def` assets, compiles the SSF2 stage `.swf`, and builds `stagepreview.png`.
6. Once the card says **`Installed`**, click **`Home`** → **`Play`**.
7. Open **Versus** or **Training** → **Stage Select**, then click **`← PAGE 1 →`** on the bottom bar (**②** below) to flip to Page 2+ and select your MUGEN stage!

![Annotated Stage Select bottom bar showing the Page arrows to access ported stages](../_images/m-shell-sss-bar.png)

---

### How Do I Use a MUGEN Stage as a Stage Background or Menu Background?

Because every ported MUGEN stage becomes a real SSF2 Shell expansion stage, you can also reuse its scenic background art on *any* competitive stage (like Battlefield or Final Destination) or behind your Main Menu:

- **As a Stage Background on another stage:** On Stage Select, click **`SET STAGE BG`** (**①** above), pick your MUGEN stage as the background, then pick Battlefield / Final Destination as the playable layout! See [Stage Backgrounds](stage-backgrounds.md).
- **As your Main Menu Background:** Go to **Options → `MOD MENU` → `CHANGE MENU BACKGROUND`** (or Mod Manager **Settings → Menu background**) and pick your MUGEN stage! See [Menu Background](menu-background.md).

---

### How Do I Disable, Inspect, Credit, or Uninstall a MUGEN Stage?

1. Open **Manage Mods** from the Mod Manager Home screen and click **`Stages`**.
2. Use the **Search** box (**①** below) or **Type** dropdown (**②**) to locate your MUGEN stage.

![Annotated Manage Mods Stages view showing search, type filter, Copy Credits, and per-stage card actions](../_images/m-mm-manage-stages.png)

3. Use the controls on the stage card (**③**):
   - Uncheck **`Enabled`** to disable it without deleting it.
   - Click **`Open folder`** to view the compiled stage folder in `SSF2 Shell\expansions\stages\`.
   - Click **`Credits`** or **`Copy Credits`** to copy creator attribution.
   - Click **`Remove`** to delete it permanently.

:::details Troubleshooting MUGEN Stage Porting

- **Can Mod Manager port MUGEN *characters*?** No — Mod Manager’s MUGEN porter is specifically for **MUGEN Stages**. MUGEN fighters use a completely different hitbox/animation architecture than Smash platform fighters.
- **The stage has no music or I want a different track:** Not every MUGEN stage download bundles an MP3. Highlight the stage on Stage Select, click **`MY JUKEBOX`**, and assign any song from your library (or upload your own `.mp3`). See [My Jukebox & Stage Playlists](music-player.md).
- **Looking for Rivals of Aether or Crusade stages?** See [Porting Rivals of Aether (Stages & Buddies)](porting-roa.md) and [Porting Super Smash Bros. Crusade Stages](porting-crusade.md).

:::
