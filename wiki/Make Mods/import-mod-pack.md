---
title: Import a Mod Pack
summary: Complete guide to installing .ssfe, .zip, .rar, or .7z archives — or unpacked mod folders — via drag-and-drop or Browse, with automatic type detection, alt review, inline CSS framing, and SWF security auditing.
order: 60
---

> **Quick Launch:** [Open "Import a mod pack" in Mod Manager](ssf2mm://open/make-mods/import-mod-pack)

**Import a mod pack** is the easiest way to install mods you downloaded outside **Download Mods** (from Discord, MediaFire, Google Drive, GameBanana manual downloads, or friends). It supports **`.ssfe`**, **`.zip`**, **`.rar`**, and **`.7z`** archives as well as already-extracted **mod folders** (including Sandbox/FMC bundles, SSF2 Builder exports, and multi-mod packs). *(This replaces the old manual `expansions/install` drop folder!)*

---

## Step-by-Step Guide

:::steps
:::step 1. Drag & Drop Onto Mod Manager — OR Open `Import a mod pack`
![Annotated Mod Manager Home screen showing drag-and-drop support and Make Mods entry point](../_images/m-mm-home.png)

**Do this:** Grab your downloaded `.ssfe`, `.zip`, `.rar`, `.7z`, `.swf`, or `.ssf` file *(or an unpacked mod folder)* in Windows File Explorer and **drag-and-drop it straight onto the Mod Manager window** — **OR** open **Make Mods → `Import a mod pack`** *(or click the **Quick Launch** button above)*.

**You should see:** Mod Manager immediately begins inspecting the archive or opens the **`Import a mod pack`** picker window!

:::stuck Stuck on this step?
Have a GameBanana, YouTube, Google Drive, MediaFire, or archive.org URL instead of a file on disk? You don’t even need to download it manually — paste the link straight into the **Search** box inside [Download Mods](download-mods.md)!
:::
:::step 2. Pick an Archive (`Browse archive…`) or Extracted Folder (`Browse folder…`)
![Annotated Import a mod pack window showing Browse archive (.ssfe/.zip/.rar/.7z), Browse folder, automatic detection, and import results log](../_images/m-ui-import-mod-pack.png)

**Do this:** Inside **`Import a mod pack`**, click **`Browse archive…`** (**①**) to select any `.ssfe`, `.zip`, `.rar`, or `.7z` archive — **OR** click **`Browse folder…`** (**②**) to install an already-extracted mod folder without re-zipping it!

**You should see:** Mod Manager unpacks the package automatically, detects characters, stages, buddies, voice alts, music, costumes, events, and `.ssfe` seals, extracts real previews, and runs the **SWF Security Audit**.

:::stuck Stuck on this step?
If an archive fails because it contains nested README folders or unrelated downloads, extract the archive once on your PC, inspect the inner folders, and pass the actual mod folder into **`Browse folder…`**!
:::
:::step 3. Complete Any Quick Review Prompts & Security Check
![Annotated Manage Mods Characters view highlighting inline CSS portrait framing and installed cards](../_images/m-mm-manage-characters.png)

**Do this:** If a review dialog appears (**③**), complete the quick checks and confirm:
- **Extra Alts / Costumes:** Alts start **unchecked** by default so your CSS stays tidy — check only the alts you want!
- **Unnamed Stages:** Type a clean display name if a stage lacked an embedded title.
- **Inline CSS Icon Framing:** Hover any character preview to **drag** (pan), **scroll** (zoom), or **double-click** (reset).
- **SWF Security Audit:** If a security warning banner pops up for risky APIs, inspect the flagged APIs and click **`Cancel`** unless you completely trust the creator!

**You should see:** The **Import Results & Status** list (**④**) confirms every mod installed cleanly into `SSF2 Shell\expansions\`.

:::stuck Stuck on this step?
Never blindly bypass a **Security Audit Warning**! Click **`Cancel`** if you aren’t sure where the `.swf` came from.
:::
:::step 4. Launch SSF2 Shell & Verify Your New Mods
![Annotated Manage Mods Home screen showing all nine installed content category tiles](../_images/m-mm-manage-home.png)

**Do this:** Inspect your newly installed mods inside [Manage Mods](manage-mods.md) if you want to organize or toggle anything, then click **`Home` → `Play`** to launch **SSF2 Shell**!

**You should see:** Every mod from the package appears in its proper category (remember to check **Page 2+** on Character Select and Stage Select!).

:::stuck Stuck on this step?
Imported a pack while SSF2 Shell was already running? Close `SSF2.exe` and click **`Play`** again so SSF2 Shell loads the new expansion folders.
:::
:::

---

## Complete Visual Reference

### Two Ways to Import Any Archive or Folder

1. **Drag-and-Drop Anywhere on Mod Manager (Fastest):** Simply drag any `.ssfe`, `.zip`, `.rar`, `.7z`, `.swf`, `.ssf` file — or an unpacked mod folder — from Windows File Explorer directly onto the **Mod Manager** window!
2. **Via `Make Mods → Import a mod pack`:** Use the dedicated picker window to browse for an archive or extracted folder step by step:

![Annotated Import a mod pack window showing Browse archive (.ssfe/.zip/.rar/.7z), Browse folder, automatic detection, and import results log](../_images/m-ui-import-mod-pack.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`Browse archive…`** | Picks any `.ssfe`, `.zip`, `.rar`, or `.7z` mod archive on your PC. |
| **②** | **`Browse folder…`** | Picks an already-extracted mod folder (great for unpacked multi-mod bundles or developer folders). |
| **③** | **Smart Detection & Review Prompts** | Automatically detects characters, stages, buddies, voice alts, music, costumes, events, and `.ssfe` seals — extracts real CSS/stage previews — and opens clean review dialogs when choices are needed. |
| **④** | **Import Results & Status** | Shows every mod installed cleanly from the package so you can verify everything landed in the right category. |

### What Happens During Import Review & Security Audit

- **Extra Alts / Costumes:** If a pack bundles extra alts, they start **unchecked** so your CSS doesn’t get flooded — check only the alts you want!
- **Unnamed Stages:** Prompts you to give a readable display name to any stage that lacks an embedded title.
- **Inline CSS Icon Framing:** Hover any character preview in the review popup to **drag** (pan), **scroll** (zoom), or **double-click** (reset) before finishing.
- **SWF Security Audit:** Mod Manager scans `.swf` files for risky APIs (like launching external commands or arbitrary file writes). If a warning banner pops up, inspect the flagged APIs and click **Cancel** unless you completely trust the creator!

---

## More How-To Guides

### How Do I Install an Already-Unzipped Mod Folder?

1. Open **Mod Manager → `Make Mods` → `Import a mod pack`**.
2. Click **`Browse folder…`** and select the extracted folder (you don’t need to re-zip it!).
3. Follow any review prompts and wait for confirmation — Mod Manager installs every recognized mod inside that folder into `SSF2 Shell\expansions\` automatically!

:::details Troubleshooting Mod Pack Imports

- **An archive failed to import because it contains nested READMEs or multiple unrelated downloads:** Extract the archive once on your PC, inspect the inner folders, and pass the actual mod folder into **`Browse folder…`** (or loose `.swf`/`.ssf` files into [Import a Character](import-character.md) / [Import a Stage](import-stage.md)).
- **I got a Security Audit warning on a `.swf`:** Do not blindly bypass it! Only proceed if you personally know and trust the mod author — otherwise click **Cancel** to keep your PC safe.

:::
