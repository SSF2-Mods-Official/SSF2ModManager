---
title: How to Download & Play Mods
summary: Complete start-to-finish walkthrough of Download Mods — every category, search filter, URL paste, Download Queue, 1-Click install, and every install popup explained.
order: 20
---

> **Quick Launch:** [Open Download Mods in Mod Manager](ssf2mm://open/download-mods)

**Download Mods** is the easiest way to add new characters, stages, buddies, voice alts, and mod packs to **SSF2 Shell**. It searches **GameBanana**, the **YouTube Community Archive**, **Crusade Stages**, **MUGEN Stages**, and **Rivals of Aether Workshop** all from one screen — and handles unpacking, preview extraction, and installation automatically.

---

## Part 1: Overview & Complete Screen Breakdown

![Annotated Download Mods main screen showing callouts 1 through 4](../_images/m-mm-dl-main.png)

### ① Category & Sort Dropdowns (Top-Left)

- **Category dropdown** switches which mod library you are browsing:
  - **`All`** — Shows SSF2 GameBanana mods and archived community mods together.
  - **`Installed`** — Shows only mods already installed on your PC so you can check updates, visit their pages, or uninstall cleanly.
  - **`Crusade Stages`** — *Super Smash Bros. Crusade* stages ported automatically. See [Porting Crusade Stages](porting-crusade.md).
  - **`MUGEN Stages`** *(Experimental build)* — *M.U.G.E.N* stages ported automatically. See [Porting MUGEN Stages](porting-mugen.md).
  - **`RoA Stages`** — *Rivals of Aether* Workshop stages ported automatically. See [Porting Rivals of Aether](porting-roa.md).
  - **`RoA Buddies`** — *Rivals of Aether* Workshop companion buddies ported automatically. See [Porting Rivals of Aether](porting-roa.md).
- **Sort dropdown** changes ordering: **`Newest`**, **`Oldest`**, **`Creator A–Z`**, **`Creator Z–A`**, **`Title A–Z`**, or **`Title Z–A`**.

---

### ② Search & Direct Link Box (Top-Right)

The search bar accepts both **plain search filters** and **direct download links**:

| What you type or paste | What happens |
| --- | --- |
| `Sonic` | Searches titles, creators, and descriptions for "Sonic". |
| `from:CreatorName` | Shows only mods by that creator. Separate multiple creators with commas: `from:Alice,Bob`. |
| `after:2025-01-01` | Shows only mods uploaded after that date. |
| `before:2026-06-01` | Shows only mods uploaded before that date (combine with `after:` for a date range). |
| **GameBanana URL** (`gamebanana.com/mods/...`) | Opens and installs that SSF2, Crusade, or MUGEN stage mod directly! |
| **YouTube**, **Google Drive**, **MediaFire**, or **archive.org** link | Downloads and imports the mod package straight from that link! |

> **Tip:** Clicking any blue **Author name** on a mod card automatically filters the list to that creator.

---

### ③ Action Bar (Middle Row)

- **`Import RoA stages`** — Scans Rivals of Aether Workshop & vanilla stages already downloaded via Steam on your PC. See [Porting Rivals of Aether](porting-roa.md).
- **`Import RoA buddies`** — Scans Rivals of Aether Workshop buddies already downloaded via Steam on your PC.
- **`View queue`** *(shows count like `View queue (1)`)* — Opens your batch download queue so you can install multiple mods one after another.

---

### ④ Mod Card Badges & Buttons

![Annotated mod cards showing Installed badge, Uninstall, Download, Queue, Page, and Share buttons](../_images/m-mm-dl-crusade.png)

| Element on Card | What it means |
| --- | --- |
| **`Installed` badge** | Appears beside the mod’s title when it is already installed in your SSF2 Shell. |
| **`Download`** | Downloads and installs this mod right now. |
| **`Queue` / `Un-queue`** | Adds (or removes) this mod in your batch queue instead of downloading immediately. |
| **`Uninstall`** | Cleanly deletes an installed mod’s files from your SSF2 Shell folder. |
| **`Page`** | Opens the mod’s original GameBanana, Workshop, or source page in your web browser. |
| **`Share`** | Copies the mod’s page URL to your clipboard to send to friends. |
| **`Load more`** *(at bottom of list)* | Loads the next batch of search results. |

---

### What Every Install Popup Means

Most mods finish with zero extra clicks. If Mod Manager pops up a review dialog during install, here is exactly what each one means:

| Popup | Why it appeared & what to do |
| --- | --- |
| **File Picker** | That GameBanana page has multiple downloadable files (e.g. normal vs. alt version). Pick the file you want and continue. |
| **Extra Alts / Costumes Review** | The pack bundles extra character alts or clones. **Alts start unchecked by default** so your roster stays clean — check only the ones you want to keep. |
| **Unnamed Stage Prompt** | The stage file had no built-in title. Type a clean display name so it doesn't show up as a raw filename on Stage Select. |
| **Inline CSS Icon Framing** | Whenever character icons appear in the review popup, hover directly over an icon: **drag** to move, **scroll** to zoom, or **double-click** to reset! |
| **Security Audit Warning** | Mod Manager scanned the `.swf` and spotted potentially risky ActionScript API names. Click **`Cancel`** (recommended) unless you trust the creator and know it is a false positive. |
| **Missing Dependencies** | The mod lists another required mod in `info.json` — install the listed dependency so everything works properly. |

---

## Part 2: Step-by-Step How-To Guides

### How Do I Download and Play My First Mod?

1. From the Home screen, click the green **`Download Mods`** tile.
2. Leave **Category** on **`All`**, then type a character or stage name into the **Search** box (**②** in the first image) — or scroll down to browse newest uploads.
3. Click **`Download`** on the right side of the mod card.
4. Wait for the progress bar to finish. If a review popup appears (extra alts, unnamed stage, or CSS icon framing), check what you want and confirm.
5. Click **`Home`** in the top-left breadcrumb bar, then click **`Play`**!
6. On Character Select or Stage Select, check **Page 2+** (click the **`→`** arrow) if your Page 1 grid is full.

---

### How Do I Batch-Download Multiple Mods with the Queue?

Want to grab 10 characters or stages without waiting on each download one by one?

1. Browse or search inside **Download Mods** and click **`Queue`** on every mod you want (each button turns into **`Un-queue`**, and the counter on **`View queue`** increments — e.g. `View queue (1)`).

![Annotated Download Mods showing a queued card switched to Un-queue and the View queue (1) button](../_images/m-mm-dl-queued-card.png)

2. Click **`View queue`** in the top-right action bar to open the **Download queue** dialog.

![Annotated Download queue dialog showing Remove per item, Start queue, Clear, and Close buttons](../_images/m-mm-dl-queue-dlg.png)

3. Review your queued list (click **`Remove`** on any row you changed your mind about, or **`Clear`** to empty the list).
4. Click **`Start queue`** — Mod Manager downloads and installs each queued mod one by one automatically!

---

### How Do I Install a Mod From a Link (YouTube, Google Drive, MediaFire, GameBanana, or archive.org)?

1. Copy the mod’s URL from your browser (for example, a `gamebanana.com/mods/...` page, a YouTube showcase with a download link, or a direct Google Drive / MediaFire / archive.org link).
2. Open **Download Mods** and paste the URL straight into the **Search** box (**②**).
3. Mod Manager resolves the link and starts the same clean download & review flow automatically.

---

### How Do I Use GameBanana 1-Click Install (`ssf2mm:`)?

1. Make sure you have opened `SSF2ModManager.exe` at least once so Windows knows how to open `ssf2mm://` links.
2. On [GameBanana](https://gamebanana.com/), open any Super Smash Flash 2 mod and click the **SSF2 Mod Manager 1-Click Install** button next to the file.
3. When your web browser asks **"Open SSF2 Beta Mod Manager?"**, check **Always allow** and click **Open**.
4. Mod Manager pops up the **1-Click Install** receiver, downloads the file, and installs it directly into `SSF2 Shell\expansions\`.

---

### How Do I Keep Downloaded GameBanana Mods Updated Automatically?

1. Open **Settings** (⚙️ icon on the right sidebar) → scroll to **Updates & Music**.
2. Check **`Auto-update installed GameBanana mods`**. Whenever Download Mods sees a newer file for a mod you already installed, it updates it automatically without asking!

:::details Troubleshooting Download Mods

- **Installed a mod while SSF2 Shell was open:** Close SSF2 Shell and click **`Play`** again so the game loads the new expansion folder.
- **External link (MediaFire/Drive) timed out or hit a quota:** Click **`Page`** on the mod card to download the archive in your browser, then **drag and drop** the downloaded `.zip`/`.rar`/`.7z`/`.ssfe` directly onto the Mod Manager window!
- **Want to install files already on your PC?** Drag and drop them onto Mod Manager, or use **Make Mods → [Import a Mod Pack](import-mod-pack.md)**.

:::
