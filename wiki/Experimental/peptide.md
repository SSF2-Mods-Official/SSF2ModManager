---
title: Visual Editing with Peptide
summary: Install or update Peptide from Make Mods, auto-setup cloned characters and stages as Peptide projects, and export changes back into SSF2.
order: 20
experimental: true
---

> **Quick Launch:** [Open Make Mods in Mod Manager](ssf2mm://open/make-mods)

**Peptide** (an external visual modding editor created by [otsono](https://github.com/otsono/Peptide)) is integrated as an **experimental** workflow inside **Make Mods** so modders can visually edit SSF2 characters and stages without needing Adobe Animate or Flash CS6.

## Step 1: Install or Update Peptide in Mod Manager

1. Open **Make Mods** and scroll to the bottom under **TOOLS → `Peptide (Experimental)`**.
2. Review the **Peptide Installation (Experimental)** status card:
   - **`Download Peptide`** *(or update)* — Downloads/installs Peptide directly into your workspace.
   - **`Check for updates`** — Checks for newer Peptide releases.
   - **`Launch Peptide`** — Opens Peptide directly.
   - **`Open Peptide folder`** — Opens the Peptide installation folder in File Explorer.

---

## Step 2: Set Up a Character or Stage for Peptide

When creating a new fighter or stage inside Mod Manager:

1. Open **Make Mods → [Create a Character](add-character.md)** or **[Create a Stage](add-stage.md)**.
2. Fill in your base character/stage, **Display name**, and **Internal ID** as usual.
3. Check **`Setup for Peptide (Experimental)`** before clicking Create.
4. Mod Manager automatically imports the new character or stage into a Peptide project under `Peptide Projects/` and enables the **`Open in Peptide`** button on the completion screen.

## Step 3: Edit & Export Back into SSF2

1. Open your project in **Peptide** and make your visual/frame/layout edits.
2. Press **`Ctrl + E`** in Peptide to export directly back to your character or stage expansion folder inside `SSF2 Shell\expansions\`.
3. Test your updated fighter or stage in-game using **`Test in-game`** or [Configure](configure.md)!

---

## Reporting Peptide Bugs

Because **Peptide** is a separate open-source project from SSF2 Mod Manager:
- Click **`Report an issue regarding Peptide ↗`** inside **Make Mods → Peptide (Experimental)** to open [github.com/otsono/Peptide/issues](https://github.com/otsono/Peptide/issues).
- For bugs specifically in Mod Manager’s own launcher/importer, use the yellow **GitHub Issues** banner at the top of this wiki.
