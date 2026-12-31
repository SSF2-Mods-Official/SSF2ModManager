---
title: Visual Editing with Peptide
summary: Follow-along walkthrough and reference to installing and updating Peptide (by otsono) from Make Mods, setting up cloned characters and stages as Peptide projects, exporting changes back into SSF2 with Ctrl+E, and reporting Peptide bugs.
order: 20
experimental: true
---

> **Quick Launch:** [Open Make Mods in Mod Manager](ssf2mm://open/make-mods)

**Peptide** (an external open-source visual modding editor created by [otsono](https://github.com/otsono/Peptide)) is integrated as an **experimental** workflow inside **Make Mods** so aspiring modders can visually edit SSF2 characters and stages without needing Adobe Animate or Flash CS6.

---

## Step-by-Step Guide

:::steps

:::step 1. Open `Peptide (Experimental)` Under `Make Mods → TOOLS`
![Annotated Make Mods bottom section highlighting Peptide (Experimental) under TOOLS](../_images/m-mm-make-bottom.png)

**Do this:** Click **[Open Make Mods in Mod Manager](ssf2mm://open/make-mods)**, scroll down to the **`TOOLS`** section, and click **`Peptide (Experimental)`** (**②**).

**You should see:** The **Peptide Installation (Experimental)** panel opens showing **`Download Peptide`**, **`Check for updates`**, **`Launch Peptide`**, **`Open Peptide folder`**, and **`Report an issue regarding Peptide ↗`**.

:::stuck Do I still need Adobe Animate or Flash CS6 if I use Peptide?
No — Peptide gives you a free, open-source visual editing path for cloned characters and stages! *(Traditional `.fla` editing in Adobe Animate / Flash CS6 remains supported side-by-side too.)*
:::

:::step 2. Download & Install Peptide in One Click
![Annotated Peptide Installation (Experimental) screen showing Download Peptide, Check for updates, Launch Peptide, Open Peptide folder, and Report an issue button](../_images/m-mm-make-peptide.png)

**Do this:** Click **`Download Peptide`** (**①**) and wait for Mod Manager to fetch and set up Peptide cleanly inside your workspace. *(Come back anytime and click **`Check for updates`** to grab newer Peptide releases from GitHub!)*

**You should see:** Peptide finishes installing and unlocks **`Launch Peptide`** and **`Open Peptide folder`**!

:::stuck Where do I report a bug inside the Peptide editor itself?
Peptide is maintained independently by **otsono** — click **`Report an issue regarding Peptide ↗`** to open [github.com/otsono/Peptide/issues](https://github.com/otsono/Peptide/issues). *(For Mod Manager launcher/importer bugs, use the yellow GitHub Issues banner at the top of this wiki!)*
:::

:::step 3. Clone a Character or Stage With `Setup for Peptide (Experimental)` Checked
![Annotated Create a character window highlighting the Setup for Peptide (Experimental) checkbox](../_images/m-ui-create-character.png)

**Do this:** Open **Make Mods → [Create a Character](add-character.md)** (or **[Create a Stage](add-stage.md)**), choose your base character or stage, type your **`Display name`** and **`Internal ID`**, **check `Setup for Peptide (Experimental)`** (**④**), and click **`Create character`** / **`Create stage`**!

**You should see:** Mod Manager clones your mod AND automatically imports it into a ready-to-open project inside `Peptide Projects/`, unlocking an **`Open in Peptide`** button right on the completion screen!

:::stuck Can I use Peptide for Stages too, not just Characters?
Yes! **[Create a Stage](add-stage.md)** has the exact same **`Setup for Peptide (Experimental)`** checkbox!
:::

:::step 4. Edit Visually in Peptide, Export With `Ctrl + E` & Playtest!
![Annotated Create a stage window highlighting the Setup for Peptide (Experimental) checkbox](../_images/m-ui-create-stage.png)

**Do this:** Click **`Open in Peptide`**, make your sprite, frame, hitbox, or layout edits inside **Peptide**, and press **`Ctrl + E`** in Peptide to export your compiled changes directly back into `SSF2 Shell\expansions\`! Then click **`Test in-game`** in Mod Manager (or launch straight into Training Mode via [Configure](configure.md)) to playtest immediately!

**You should see:** Your freshly edited character or stage compiles cleanly into `SSF2 Shell\expansions\` and loads live in-game!

:::stuck My changes didn’t show up in-game after editing in Peptide!
Make sure you pressed **`Ctrl + E`** inside Peptide to export the compiled SWF back into your expansion folder before launching SSF2 Shell (and verify the mod is checked **`Enabled`** in [Manage Mods](manage-mods.md)).
:::

:::

---

## Complete Visual Reference

### `Peptide (Experimental)` Control Breakdown

![Annotated Peptide Installation (Experimental) screen showing Download Peptide, Check for updates, Launch Peptide, Open Peptide folder, and Report an issue button](../_images/m-mm-make-peptide.png)

| Control | What It Does |
| --- | --- |
| **`Download Peptide`** *(or Update)* | Downloads and installs Peptide cleanly into your workspace. |
| **`Check for updates`** | Checks GitHub for newer Peptide builds. |
| **`Launch Peptide`** | Opens Peptide immediately. |
| **`Open Peptide folder`** | Opens Peptide’s installation folder in Windows File Explorer. |
| **`Report an issue regarding Peptide ↗`** | Opens [github.com/otsono/Peptide/issues](https://github.com/otsono/Peptide/issues) for editor-specific bugs. |
| **`Setup for Peptide (Experimental)`** *(in Create a Character / Create a Stage)* | Automatically creates a ready-to-open project inside `Peptide Projects/` and enables **`Open in Peptide`** when cloning completes. |

---

## More How-To Guides

- **Full character cloning, portrait framing, and playtesting guide:** [Create a Character](add-character.md)
- **Want to build 2D/3D stages right inside SSF2 Shell with zero external editors?** Try [2D & 3D Stage Builder](stage-builder.md).

:::details Troubleshooting Peptide

- **Bugs inside the Peptide editor itself:** Report directly at [github.com/otsono/Peptide/issues](https://github.com/otsono/Peptide/issues).
- **Bugs inside Mod Manager’s launcher/importer:** Use the yellow **GitHub Issues** banner at the top of this wiki!
- **Need to inspect an existing compiled mod’s `.fla` instead?** See [Convert SWF/SSF to FLA](convert-to-fla.md).

:::
