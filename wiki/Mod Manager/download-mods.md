---
title: How to Download & Play Mods
summary: Complete guide to browsing, searching, pasting links, queueing downloads, 1-Click installing, and understanding every install popup.
order: 20
---

> **Quick Launch:** [Open Download Mods in Mod Manager](ssf2mm://open/download-mods)

**Download Mods** lets you browse thousands of community characters, stages, buddies, voice alts, and packs from GameBanana, the community archive, Crusade, MUGEN, and Rivals of Aether Workshop — and install them in one click.

## Quick Start (3 Steps)

1. Click **Download Mods** on the Mod Manager home screen.
2. Find a mod using the **Category**, **Sort**, or **Search** bar — then click **Download**.
3. Follow any quick review popup (if the mod asks about extra alts or stage names), then click **Play** on the home screen!

---

## Screen Overview — What Every Button Means

![Annotated Download Mods screen](../_images/ui-download-mods-annotated.png)

### ① Category & Sort Dropdowns

- **Category** filters which source/type of mods you see:
  - **`All`** — Shows all SSF2 GameBanana mods and archived community mods together.
  - **`Installed`** — Shows only mods you already have installed so you can check updates, open pages, or uninstall them cleanly.
  - **`Crusade Stages`** — Stages from *Super Smash Bros. Crusade* that Mod Manager automatically ports for SSF2 Shell.
  - **`MUGEN Stages`** — Stages from *M.U.G.E.N* that Mod Manager automatically ports for SSF2 Shell.
  - **`RoA Stages`** — *Rivals of Aether* Workshop stages ported automatically.
  - **`RoA Buddies`** — *Rivals of Aether* Workshop companion buddies ported automatically.
  - *(For a full guide to ported stages & buddies, see [Porting RoA, Crusade, MUGEN & 0.9b Mods](porting-mods.md).)*
- **Sort** changes the listing order: `Newest`, `Oldest`, `Creator A–Z`, `Creator Z–A`, `Title A–Z`, or `Title Z–A`.

### ② Search Box (Keywords, Filters & Direct Link Pasting)

Type directly into the search bar to filter instantly — or paste a direct download URL:

| What you type or paste | What it does |
| --- | --- |
| `Sonic` | Searches mod titles, descriptions, and creators for "Sonic". |
| `from:CreatorName` | Filters to mods by specific creator(s) — separate multiple with commas, e.g. `from:Alice,Bob`. |
| `after:2025-01-01` / `before:2026-06-01` | Filters by upload date (or combine both for a date range). |
| **GameBanana URL** (`gamebanana.com/mods/...`) | Opens and installs that SSF2, Crusade, or MUGEN stage mod directly. |
| **YouTube**, **Google Drive**, **MediaFire**, or **archive.org** link | Downloads and imports the mod package straight from that link. |

> **Tip:** Clicking any blue **Author name** on a mod card automatically filters the list to that creator’s mods.

### ③ Top Action Buttons

- **`Import RoA stages`** — Scans Rivals of Aether Workshop and vanilla stages already downloaded on your PC (via Steam) so you can port them locally without re-downloading.
- **`Import RoA buddies`** — Scans Rivals of Aether Workshop buddies already downloaded on your PC so you can import them directly.
- **`View queue`** — Opens your **Download Queue** window to start, remove, or clear mods you queued for batch downloading.

### ④ Mod Card Badges & Buttons

Each mod card displays its thumbnail, title, category, creator, stats, description snippet, and file summary:

- **`Installed` badge** — Appears on the top-right of the title when that mod is already installed in your SSF2 Shell.
- **`Download`** — Downloads and installs the mod immediately.
- **`Queue` / `Un-queue`** — Adds (or removes) the mod in your batch download queue instead of downloading immediately.
- **`Uninstall`** — Cleanly removes an installed mod from your SSF2 Shell folder.
- **`Page`** — Opens the mod’s original GameBanana, Workshop, or source page in your web browser.
- **`Share`** — Copies the mod’s page link to your clipboard so you can send it to friends.

---

## Batch Downloading with the Download Queue

Want to install 5–10 mods in a row without waiting on each one?

1. Click **`Queue`** on each mod you want (the button changes to **`Un-queue`**).
2. Click **`View queue`** in the top action bar to review your list.
3. Click **`Start queue`** — Mod Manager downloads and installs each mod one by one using the same install dialog as **Download**. Use **`Remove`** on individual rows or **`Clear`** to empty the list.

## GameBanana 1-Click Install (`ssf2mm:`)

When browsing [GameBanana](https://gamebanana.com/) in your web browser:

1. Look for the **SSF2 Mod Manager 1-Click Install** button on a mod’s file list.
2. Click it — your browser will ask to open **SSF2 Beta Mod Manager**. Click **Open** *(check "Always allow" so it doesn't ask every time)*.
3. Mod Manager opens the **1-Click Install** window, downloads the file, and walks you through any review prompts automatically.

---

## What Every Install Popup Means

Most mods install with zero extra clicks. When Mod Manager does pop up a dialog, here is what each one means:

1. **File Picker (Multi-File GameBanana Mods)**
   - If a GameBanana page has several downloadable files (e.g., normal version vs. alt version), Mod Manager asks which file you want to download.
2. **Extra Alts / Costumes Review**
   - If a pack bundles extra character alts or clone variants, Mod Manager lists them so you can check only the ones you want. **Alts start unchecked by default** so your roster doesn't get flooded unintentionally.
3. **Unnamed Stage Prompt**
   - If a stage file didn't include a built-in display name, Mod Manager asks you to type a name before finishing so it doesn't show up on Stage Select as a raw filename.
4. **Inline CSS Icon Adjustment (in Review Dialogs)**
   - Whenever character CSS icons appear in the review popup, hover directly over an icon:
     - **Left-click & drag** to pan/reposition the portrait inside the icon mask.
     - **Scroll mouse wheel** to zoom in or out.
     - **Double-click** to reset back to default framing.
5. **Security Audit Warning**
   - Before installing a `.swf`, Mod Manager scans it for potentially risky ActionScript APIs. If flagged, it lists the exact API names detected: click **Cancel** (recommended) unless you trust the creator and know it is a false positive.
6. **Missing Dependencies Prompt**
   - If a mod lists another required mod in its `info.json`, Mod Manager tells you what’s missing so you can install it cleanly.

---

## Installing Files Already on Your PC

Already downloaded a `.ssfe`, `.zip`, `.rar`, `.7z`, `.swf`, or `.ssf` file (or extracted a mod folder)? You have two fast options:

- **Fastest:** Drag and drop the archive, file, or folder straight onto the **Mod Manager window**.
- **Guided:** Go to **Make Mods → [Import a Mod Pack](import-mod-pack.md)** *(or [Import a Character](import-character.md) / [Import a Stage](import-stage.md) for loose `.swf`/`.ssf` files)*.

## Keeping Downloaded Mods Updated

Open [Settings, Themes & Updates](settings-and-updates.md) and turn on **Auto-update installed GameBanana mods**. Whenever Download Mods sees a newer GameBanana file for an installed mod, it updates it automatically without prompting.

:::details Troubleshooting Download Mods

- **The mod finished downloading, but I don't see it in-game:** If SSF2 Shell was already open while you downloaded the mod, close and relaunch SSF2 Shell. Also check **Page 2+** on Character Select / Stage Select (click the **`→`** arrow) and confirm the mod is checked in [Manage Mods](manage-mods.md).
- **1-Click links on GameBanana don’t trigger Mod Manager:** Launch `SSF2ModManager.exe` once from your extracted folder so it registers `ssf2mm://` in Windows, or simply paste the GameBanana URL into the **Search** box in Download Mods.
- **Download failed or timed out:** Some external hosts (MediaFire / Google Drive) occasionally throttle traffic. Click **`Page`** to download the archive in your browser, then drag-and-drop it onto Mod Manager.

:::
