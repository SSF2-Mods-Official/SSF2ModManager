---
title: Porting MUGEN Stages
summary: Follow-along walkthrough and reference to browsing, downloading, converting, and playing MUGEN stages in SSF2 Shell using Mod Manager.
order: 25
experimental: true
---

> **Quick Launch:** [Open Download Mods in Mod Manager](ssf2mm://open/download-mods)

**SSF2 Mod Manager** can automatically port **MUGEN** stages directly into **SSF2 Shell** as an **experimental** converter. Without touching a `.def` file, `.sff` sprite archive, or Adobe Animate, you can browse MUGEN stages inside **Download Mods**, click **`Download`**, and fight on classic fighting-game arenas inside SSF2 in seconds!

---

## Step-by-Step Guide

:::steps

:::step 1. Open `Download Mods` & Filter to `MUGEN Stages`
![Annotated Download Mods filtered to MUGEN Stages showing category dropdown, search, and Download cards](../_images/m-mm-dl-mugen.png)

**Do this:** Click **[Open Download Mods in Mod Manager](ssf2mm://open/download-mods)**, open the **Category** dropdown (**①**), and choose **`MUGEN Stages`**. Use the **Search & Sort Bar** (**②**) to search by game, stage name, or creator (`from:AuthorName`).

**You should see:** Convertible classic fighting-game, anime, and pixel-art MUGEN stages load as preview cards with one-click **`Download`** buttons (**③**).

:::stuck Can Mod Manager port MUGEN characters too?
No — the experimental MUGEN porter converts **MUGEN Stages** specifically. MUGEN characters use a completely different hitbox and animation architecture than Smash platform fighters.
:::

:::step 2. Click `Download` for Automatic `.sff` / `.def` Conversion
![Annotated Download Mods MUGEN card showing preview image, title, author, and one-click Download button](../_images/m-mm-dl-mugen.png)

**Do this:** Pick any MUGEN stage card and click **`Download`** (**③**). Wait a few seconds while Mod Manager downloads the archive, extracts `.sff` (v1 & v2) sprite layers and `.def` parallax/bounds, generates a Smash-safe playable floor and KO blastzones, converts bundled music, and builds `stagepreview.png`.

**You should see:** The card updates to **`Installed`** automatically — zero manual compiling or Flash work needed!

:::stuck Want to queue several MUGEN stages at once?
Click **`Download`** on multiple stage cards — Mod Manager queues and converts them cleanly in order!
:::

:::step 3. Launch SSF2 Shell & Play on Stage Select (Page 2+)
![Annotated Stage Select bottom bar showing the Page arrows to access ported stages](../_images/m-shell-sss-bar.png)

**Do this:** Click **`Home` → `Play`**, enter **Versus** or **Training → Stage Select**, and click **`← PAGE 1 →`** (**②**) on the bottom bar (or press **`SXP`**) to flip to **Page 2+** and select your newly ported MUGEN stage!

**You should see:** Your MUGEN stage loads with authentic parallax art, safe Smash ledges/walk-offs, KO blastzones, and a crisp Stage Select preview thumbnail!

:::stuck My ported MUGEN stage has no music or I want a different track!
Not every MUGEN archive bundles an MP3. Simply hover over the stage on **Stage Select** and press **`Grab`** (or click **`MY JUKEBOX`**) to assign any song from your library or upload your own `.mp3`! See [My Jukebox & Stage Playlists](music-player.md).
:::

:::step 4. Bonus: Reuse Any MUGEN Stage as a Stage BG or Menu Background
![Annotated Stage Select bottom bar highlighting SET STAGE BG and Page arrows](../_images/m-shell-sss-bar.png)

**Do this:** Because every ported MUGEN stage is a real SSF2 Shell expansion stage, you can even reuse its gorgeous backdrop on competitive layouts! On **Stage Select**, click **`SET STAGE BG`** (**①**), pick your MUGEN stage (`FULL STAGE` or `CAM BG`), then pick *Battlefield* or *Final Destination* — or set it behind your Main Menu under **Options → `MOD MENU` → `CHANGE MENU BACKGROUND`**!

**You should see:** Classic fighting-game art animating cleanly behind your favorite competitive Smash layout or Main Menu!

:::stuck Want to move your favorite MUGEN stage onto Stage Select Page 1?
Open [Stage Select Editor](stage-select-editor.md) (`Options → MOD MENU → EDIT STAGE SELECT`) to pin it right onto Page 1!
:::

:::step 5. Manage, Credit, Disable, or Uninstall in `Manage Mods → Stages`
![Annotated Manage Mods Stages view showing search, type filter, Copy Credits, and per-stage card actions](../_images/m-mm-manage-stages.png)

**Do this:** Open **Manage Mods → `Stages`** in Mod Manager and locate your MUGEN stage via **Search** (**①**) or the **Type** filter (**②**). Use the card buttons (**③**) to uncheck **`Enabled`**, click **`Open folder`** (`SSF2 Shell\expansions\stages\`), copy creator attribution via **`Credits` / `Copy Credits`**, or click **`Remove`**.

**You should see:** Every ported MUGEN stage stays organized alongside your other expansion stages with creator credits preserved cleanly!

:::stuck Looking for stable Rivals of Aether or Crusade stage porting?
Check out [Port Rivals of Aether, Crusade & Classic v0.9b Mods](port-roa-crusade-09b.md), [Porting Rivals of Aether](porting-roa.md), and [Porting Super Smash Bros. Crusade Stages](porting-crusade.md)!
:::

:::

---

## Complete Visual Reference

### What Mod Manager Converts Automatically

| MUGEN Component | What Mod Manager Does Automatically |
| --- | --- |
| **`.sff` Sprite Archive (v1 & v2)** | Extracts every background, foreground, and animated sprite layer with accurate palettes and transparency. |
| **`.def` Stage Definition** | Reads camera bounds, layer positions, tiling, and parallax ratios and converts them into an SSF2 stage layout. |
| **Playable Floor & Blast Zones** | Generates a clean Smash-compatible main stage floor, ledges/walk-offs, and safe KO blast zones so fighters never fall infinitely or clip out of bounds. |
| **Bundled Stage Music** | Converts bundled stage audio (when included in the download) and attaches it to your stage in [My Jukebox](music-player.md). |
| **Stage Select Preview** | Automatically generates `stagepreview.png` so the stage has a clean thumbnail in Stage Select. |

---

## More How-To Guides

- **Put a MUGEN backdrop behind Battlefield or your Main Menu:** [Stage & Camera Backgrounds](stage-backgrounds.md) · [Menu Backgrounds](menu-background.md)
- **Port Rivals of Aether Stages & Buddies or Crusade Stages:** [Porting Rivals of Aether](porting-roa.md) · [Porting Super Smash Bros. Crusade Stages](porting-crusade.md)

:::details Troubleshooting MUGEN Stage Porting

- **Can Mod Manager port MUGEN *characters*?** No — Mod Manager’s MUGEN porter is specifically for **MUGEN Stages**.
- **The stage has no music or I want a different track:** Highlight the stage on Stage Select, click **`MY JUKEBOX`** (or press **`Grab`**), and assign any song from your library or upload your own `.mp3`. See [My Jukebox & Stage Playlists](music-player.md).
- **Stage looks slightly unusual on an experimental conversion:** Remember MUGEN stage porting is **Experimental** — try using it as a **`FULL STAGE`** backdrop via [Stage & Camera Backgrounds](stage-backgrounds.md) if its floor layout feels unconventional!

:::
