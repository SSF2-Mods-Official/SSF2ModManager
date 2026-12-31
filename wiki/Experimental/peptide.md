---
title: Visual Editing with Peptide
summary: Complete guide to installing and updating Peptide (by otsono) from Make Mods, setting up cloned characters and stages as Peptide projects, exporting changes back into SSF2 with Ctrl+E, and reporting Peptide bugs.
order: 20
experimental: true
---

> **Quick Launch:** [Open Make Mods in Mod Manager](ssf2mm://open/make-mods)

**Peptide** (an external open-source visual modding editor created by [otsono](https://github.com/otsono/Peptide)) is integrated as an **experimental** workflow inside **Make Mods** so modders can visually edit SSF2 characters and stages without needing Adobe Animate or Flash CS6.

---

## Part 1: Overview & Complete Visual Breakdown

### Where Peptide Lives Inside Mod Manager

1. **Installing, Updating & Launching Peptide (`Make Mods → TOOLS → Peptide (Experimental)`):** Scroll to the bottom of **Make Mods** (**②** below) to manage your Peptide installation:
   - **`Download Peptide`** *(or Update)* — Downloads and installs Peptide cleanly into your workspace.
   - **`Check for updates`** — Checks GitHub for newer Peptide builds.
   - **`Launch Peptide`** — Opens Peptide immediately.
   - **`Open Peptide folder`** — Opens Peptide’s installation folder in Windows File Explorer.
   - **`Report an issue regarding Peptide ↗`** — Opens [github.com/otsono/Peptide/issues](https://github.com/otsono/Peptide/issues).

![Annotated Make Mods bottom section highlighting Peptide (Experimental) under TOOLS](../_images/m-mm-make-bottom.png)

![Annotated Peptide Installation (Experimental) screen showing Download Peptide, Check for updates, Launch Peptide, Open Peptide folder, and Report an issue button](../_images/m-mm-make-peptide.png)

2. **Automatic Project Setup Inside `Create a character` & `Create a stage`:** Both cloning tools include an optional **`Setup for Peptide (Experimental)`** checkbox (**④** in both screenshots below). When checked, Mod Manager automatically imports your cloned character or stage into a ready-to-open project inside `Peptide Projects/` and unlocks an **`Open in Peptide`** button right on the completion screen!

![Annotated Create a character window highlighting the Setup for Peptide (Experimental) checkbox](../_images/m-ui-create-character.png)

![Annotated Create a stage window highlighting the Setup for Peptide (Experimental) checkbox](../_images/m-ui-create-stage.png)

---

## Part 2: Step-by-Step How-To Guides

### How Do I Install Peptide & Set Up My First Peptide Character or Stage?

1. Open **Mod Manager → `Make Mods`**, scroll down to **TOOLS**, and open **`Peptide (Experimental)`**.
2. Click **`Download Peptide`** (**①** below) and wait for installation to finish.

![Annotated Peptide Installation panel showing Download Peptide and Launch Peptide buttons](../_images/m-mm-make-peptide.png)
3. Now open **Make Mods → [Create a Character](add-character.md)** (or **[Create a Stage](add-stage.md)**).
4. Pick your base character/stage and type your **`Display name`** and **`Internal ID`** as usual.
5. **Check `Setup for Peptide (Experimental)`** (**④** above) before clicking **`Create character`** / **`Create stage`**.
6. Wait for setup to finish — on the completion screen, click **`Open in Peptide`**!

---

### How Do I Export My Edits Back into SSF2 Shell & Playtest?

1. Make your sprite, frame, hitbox, or layout edits inside **Peptide**.
2. Press **`Ctrl + E`** in Peptide to export your compiled changes directly back into your fighter or stage folder inside `SSF2 Shell\expansions\`.
3. Click **`Test in-game`** in Mod Manager (or launch straight into Training Mode via [Configure](configure.md)) to playtest your edits immediately!

---

### Where Should I Report Bugs?

Because **Peptide** is an independent open-source project maintained by **otsono**:
- **Bugs inside the Peptide editor itself:** Click **`Report an issue regarding Peptide ↗`** inside **Make Mods → Peptide (Experimental)** → [github.com/otsono/Peptide/issues](https://github.com/otsono/Peptide/issues).
- **Bugs inside Mod Manager’s launcher/importer:** Use the yellow **GitHub Issues** banner at the top of this wiki!
