---
title: Porting Super Smash Bros. Crusade Stages
summary: Step-by-step guide to browsing, downloading, auto-converting, and playing Super Smash Bros. Crusade stages inside SSF2 Shell.
order: 24
---

> **Quick Launch:** [Open Download Mods in Mod Manager](ssf2mm://open/download-mods)

**SSF2 Mod Manager** includes a built-in **Super Smash Bros. Crusade (SSBC)** stage converter. You can browse hundreds of Crusade stages directly inside **Download Mods**, download them with one click, and Mod Manager automatically translates their geometry, sprites, backgrounds, and stage audio into native **SSF2 Shell** expansion stages — zero Flash or coding required.

---

## Part 1: Overview & Complete Breakdown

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

### Annotated Crusade Browser Screen

![Annotated Download Mods filtered to Crusade Stages showing category selector, search, and Download buttons](../_images/m-mm-dl-crusade.png)

1. **① Category Dropdown (`Crusade Stages`):** Switches the Download Mods catalog to show only convertible *Super Smash Bros. Crusade* stages.
2. **② Sort & Search Controls:** Filter by stage name, franchise, or creator (`from:AuthorName`), and sort by Popular, Newest, Most Downloaded, or Recently Updated.
3. **③ Stage Card & `Download` Button:** Shows the stage thumbnail, creator name, and one-click **`Download`** button (which turns into **`Installed`** once converted).

---

## Part 2: Step-by-Step How-To Guides

### How Do I Browse & Install a Crusade Stage?

1. Open **Mod Manager** and click **`Download Mods`** on the Home screen.
2. Click the **Category** dropdown at the top-left (**①** above) and select **`Crusade Stages`**.
3. Type a stage name into the **Search** box (for example, `Final Destination`, `Castle`, or a creator name with `from:Name`) or browse the pages.
4. Click **`Download`** (**③**) on the stage you want.
5. Watch the progress indicator while Mod Manager downloads the Crusade archive, converts the stage layout, compiles the SSF2 `.swf`, imports the music, and generates `stagepreview.png`.
6. Once the button changes to **`Installed`**, click **`Home`** → **`Play`** to launch **SSF2 Shell**.
7. Go to **Versus** or **Training** → **Stage Select**, then click **`← PAGE 1 →`** at the bottom bar (**②** below) to flip to Page 2+ and pick your new Crusade stage!

![Annotated Stage Select bottom bar showing the Page arrows to reach expansion and ported stages](../_images/m-shell-sss-bar.png)

---

### How Do I Find, Disable, Credit, or Remove a Ported Crusade Stage?

Ported Crusade stages live alongside all other expansion stages in **Manage Mods → Stages**:

1. Click **`Manage Mods`** on the Mod Manager Home screen, then click the **`Stages`** tile.
2. Use the **Search** bar (**①** below) or the **Type** filter (**②**) to narrow the list to your ported stage.

![Annotated Manage Mods Stages list showing Search, Type filter, Sort, Copy Credits, and per-stage card buttons](../_images/m-mm-manage-stages.png)

3. From the stage card (**③**), you can:
   - **Uncheck `Enabled`** to temporarily hide the stage without deleting it.
   - Click **`Open folder`** to inspect its converted `.swf`, `stagepreview.png`, and `meta.json` inside `SSF2 Shell\expansions\stages\`.
   - Click **`Credits`** (or **`Copy Credits`** at the top) to copy formatted creator attribution for YouTube descriptions or streams.
   - Click **`Remove`** to uninstall the stage cleanly.

---

### How Do I Organize or Move My Crusade Stages onto Page 1 of Stage Select?

1. Launch **SSF2 Shell** and go to **Options → `MOD MENU` → `EDIT STAGE SELECT`** (or click **`Open stage select editor`** inside **Manage Mods**).
2. Navigate to the page holding your Crusade stage, select it, and rearrange or swap it onto Page 1.
3. For a full walkthrough of every editor button, see [Stage Select Editor](stage-select-editor.md).

---

### How Do I Change the Music on a Ported Crusade Stage?

1. On **Stage Select**, highlight your Crusade stage and click **`MY JUKEBOX`** on the bottom bar (or go to **Options → `MY JUKEBOX` → `BY STAGE`**).
2. Toggle existing tracks on/off, upload your own `.mp3` songs, and set song weights.
3. See [My Jukebox & Stage Playlists](music-player.md) for the complete music guide.

:::details Troubleshooting Crusade Stage Porting

- **My Crusade stage downloaded, where is it on Stage Select?** All expansion and ported stages start on **Page 2+** of Stage Select. Click **`← PAGE 1 →`** at the bottom of Stage Select (or use **Edit Stage Select** to move it to Page 1).
- **A Crusade stage’s camera feels zoomed differently than in SSBC:** Crusade and SSF2 use slightly different base stage scales; Mod Manager auto-fits blast zones and camera bounds to match SSF2 proportions cleanly.
- **I want to port a Rivals of Aether or MUGEN stage instead:** See [Porting Rivals of Aether (Stages & Buddies)](porting-roa.md) or [Porting MUGEN Stages](porting-mugen.md).

:::
