---
title: Porting Super Smash Bros. Crusade Stages
summary: Step-by-step guide to browsing, downloading, auto-converting, and playing Super Smash Bros. Crusade stages inside SSF2 Shell.
order: 24
---

> **Quick Launch:** [Open Download Mods in Mod Manager](ssf2mm://open/download-mods)

**SSF2 Mod Manager** includes a built-in **Super Smash Bros. Crusade (SSBC)** stage converter. You can browse hundreds of Crusade stages directly inside **Download Mods**, download them with one click, and Mod Manager automatically translates their geometry, sprites, backgrounds, and stage audio into native **SSF2 Shell** expansion stages — zero Flash or coding required.

---

## Step-by-Step Guide

:::steps
:::step 1. Open Download Mods & Switch Category to `Crusade Stages`
![Annotated Download Mods filtered to Crusade Stages showing category selector, search, and Download buttons](../_images/m-mm-dl-crusade.png)
**Do this:** Open **Mod Manager → `Download Mods`**, click the top-left **Category** dropdown (**①**), and select **`Crusade Stages`**.
**You should see:** The catalog switches to convertible *Super Smash Bros. Crusade* stages with thumbnails, creator names, and **`Download`** buttons.
:::stuck Stuck on this step?
Looking for a specific stage or creator? Type a keyword or `from:CreatorName` in the **Search** box (**②**) — or paste a direct Crusade stage GameBanana URL straight into Search!
:::
:::step 2. Click `Download` to Auto-Convert the Stage
![Annotated Download Mods showing a queued card switched to Un-queue and the View queue (1) button](../_images/m-mm-dl-queued-card.png)
**Do this:** Click **`Download`** on the Crusade stage you want *(or click **`Queue`** on multiple stages and run **`View queue`** → **`Start queue`** to convert several back-to-back)*.
**You should see:** Mod Manager downloads the archive, converts floors/platforms/parallax art, compiles the SSF2 `.swf`, imports bundled music to My Jukebox, captures `stagepreview.png`, and marks the card **`Installed`**.
:::stuck Stuck on this step?
Installed while **SSF2 Shell** was already open? Close `SSF2.exe` and click **`Play`** again so the game loads the newly compiled stage folder.
:::
:::step 3. Launch SSF2 Shell & Flip to Page 2+ on Stage Select
![Annotated Stage Select bottom bar showing the Page arrows to reach expansion and ported stages](../_images/m-shell-sss-bar.png)
**Do this:** Click **`Home`** → **`Play`**, open **Versus** or **Training** → **Stage Select**, and click **`← PAGE 1 →`** (**②**) or press **`SXP`** to flip to **Page 2+**.
**You should see:** Your converted Crusade stage sits ready on Page 2+ with its generated thumbnail and converted music!
:::stuck Stuck on this step?
Still don't see your stage on Page 2+? Open **Manage Mods → `Stages`** to verify **`Enabled`** is checked, or open **Stage Select Editor → `ADD`** to place it from the bench.
:::
:::step 4. Move Your Favorite Crusade Stages Onto Page 1 (Optional)
![Step guide highlighting NEXT PAGE, RESTORE, SORT | REMOVE, BACK, and ADD in Stage Select Editor](../_images/m-step-sss-sort-remove.png)
**Do this:** Open **Options → `MOD MENU` → `EDIT STAGE SELECT`** *(or **Manage Mods → `Open stage select editor`**)*. Bench an unused Page 1 stage in **`REMOVE`** mode, click **`ADD`** on Page 1 to place your Crusade stage, switch to **`SORT`** to drag it into position, and click **`BACK`** to save!
**You should see:** Your favorite Crusade stages now appear right on Page 1 every time you launch SSF2 Shell.
:::stuck Stuck on this step?
Want to customize the music on your ported Crusade stage? Hover over it on Stage Select and press **`Grab`** (or press **`F3`**) to open **My Jukebox** straight to its playlist!
:::
:::step 5. Manage, Disable, or Copy Creator Credits Anytime
![Annotated Manage Mods Stages list showing Search, Type filter, Sort, Copy Credits, and per-stage card buttons](../_images/m-mm-manage-stages.png)
**Do this:** Open **Manage Mods → `Stages`** to search or filter by **Type** (**②**), uncheck **`Enabled`** to temporarily hide a stage without deleting it, click **`Open folder`** to inspect its `.swf`/`meta.json`, or click **`Copy Credits`** for YouTube/stream attribution!
**You should see:** Every converted Crusade stage preserves its original creator's name and source link cleanly inside `meta.json`.
:::stuck Stuck on this step?
Want to port **Rivals of Aether** stages/buddies or classic **v0.9b** mods too? Follow [Cross-Game Roster: Port RoA Stages & Buddies, Crusade Stages & v0.9b Mods](port-roa-crusade-09b.md)!
:::
:::

---

## Complete Visual Reference

### What Gets Converted Automatically

When you click **`Download`** on a Crusade stage in **Download Mods**, Mod Manager runs its Crusade converter pipeline behind the scenes:

| Crusade Element | What Mod Manager Does Automatically |
| --- | --- |
| **Main ground & walk-offs** | Converts Crusade solid floor geometry into SSF2 solid stage terrain with accurate ledges and blast zones. |
| **Pass-through platforms** | Converts soft/jump-through platforms so fighters can drop through or land on them naturally. |
| **Sprites & background art** | Packs the stage artwork, layered backgrounds, and parallax imagery directly into the compiled stage `.swf`. |
| **Stage music (`.mp3` / `.ogg`)** | Extracts bundled stage music and wires it into your stage playlist so it plays automatically on that stage and shows up in [My Jukebox](music-player.md). |
| **Stage Select preview (`stagepreview.png`)** | Captures a crisp Stage Select thumbnail so the stage looks clean on Page 2+ of Stage Select. |
| **Stage metadata & credits** | Saves the original Crusade creator’s name and source link into `meta.json` so **Manage Mods → Copy Credits** always credits them properly. |

### Annotated Crusade Browser Controls

![Annotated Download Mods filtered to Crusade Stages showing category selector, search, and Download buttons](../_images/m-mm-dl-crusade.png)

1. **① Category Dropdown (`Crusade Stages`):** Switches the Download Mods catalog to show only convertible *Super Smash Bros. Crusade* stages.
2. **② Sort & Search Controls:** Filter by stage name, franchise, or creator (`from:AuthorName`), and sort by Popular, Newest, Most Downloaded, or Recently Updated.
3. **③ Stage Card & `Download` Button:** Shows the stage thumbnail, creator name, and one-click **`Download`** button (which turns into **`Installed`** once converted).

---

## More How-To Guides

### How Do I Organize or Move My Crusade Stages onto Page 1 of Stage Select?

1. Launch **SSF2 Shell** and go to **Options → `MOD MENU` → `EDIT STAGE SELECT`** (or click **`Open stage select editor`** inside **Manage Mods**).
2. Navigate to the page holding your Crusade stage, select it, and rearrange or swap it onto Page 1.
3. For a full walkthrough of every editor button, see [Stage Select Editor](stage-select-editor.md).

### How Do I Change the Music on a Ported Crusade Stage?

1. On **Stage Select**, highlight your Crusade stage and click **`MY JUKEBOX`** on the bottom bar (or go to **Options → `MY JUKEBOX` → `BY STAGE`**).
2. Toggle existing tracks on/off, upload your own `.mp3` songs, and set song weights.
3. See [My Jukebox & Stage Playlists](music-player.md) for the complete music guide.

:::details Troubleshooting Crusade Stage Porting

- **My Crusade stage downloaded, where is it on Stage Select?** All expansion and ported stages start on **Page 2+** of Stage Select. Click **`← PAGE 1 →`** at the bottom of Stage Select (or use **Edit Stage Select** to move it to Page 1).
- **A Crusade stage’s camera feels zoomed differently than in SSBC:** Crusade and SSF2 use slightly different base stage scales; Mod Manager auto-fits blast zones and camera bounds to match SSF2 proportions cleanly.
- **I want to port a Rivals of Aether or MUGEN stage instead:** See [Porting Rivals of Aether (Stages & Buddies)](porting-roa.md) or *(Experimental)* [Porting MUGEN Stages](porting-mugen.md).

:::
