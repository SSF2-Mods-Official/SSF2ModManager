---
title: Import a Mod Pack
summary: Complete guide to installing .ssfe, .zip, .rar, or .7z archives — or unpacked mod folders — via drag-and-drop or Browse, with automatic type detection, alt review, inline CSS framing, and SWF security auditing.
order: 60
---

> **Quick Launch:** [Open "Import a mod pack" in Mod Manager](ssf2mm://open/make-mods/import-mod-pack)

**Import a mod pack** is the easiest way to install mods you downloaded outside **Download Mods** (from Discord, MediaFire, Google Drive, GameBanana manual downloads, or friends). It supports **`.ssfe`**, **`.zip`**, **`.rar`**, and **`.7z`** archives as well as already-extracted **mod folders** (including Sandbox/FMC bundles, SSF2 Builder exports, and multi-mod packs). *(This replaces the old manual `expansions/install` drop folder!)*

---

## Part 1: Overview & Complete Visual Breakdown

### Two Ways to Import Any Archive or Folder

1. **Drag-and-Drop Anywhere on Mod Manager (Fastest):** Simply drag any `.ssfe`, `.zip`, `.rar`, `.7z`, `.swf`, `.ssf` file — or an unpacked mod folder — from Windows File Explorer directly onto the **Mod Manager** window!

![Annotated Mod Manager Home screen showing drag-and-drop support and Make Mods entry point](../_images/m-mm-home.png)

2. **Via `Make Mods → Import a mod pack`:** Use the dedicated picker window to browse for an archive or extracted folder step by step:

![Annotated Import a mod pack window showing Browse archive (.ssfe/.zip/.rar/.7z), Browse folder, automatic detection, and import results log](../_images/m-ui-import-mod-pack.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`Browse archive…`** | Picks any `.ssfe`, `.zip`, `.rar`, or `.7z` mod archive on your PC. |
| **②** | **`Browse folder…`** | Picks an already-extracted mod folder (great for unpacked multi-mod bundles or developer folders). |
| **③** | **Smart Detection & Review Prompts** | Automatically detects characters, stages, buddies, voice alts, music, costumes, events, and `.ssfe` seals — extracts real CSS/stage previews — and opens clean review dialogs when choices are needed. |
| **④** | **Import Results & Status** | Shows every mod installed cleanly from the package so you can verify everything landed in the right category. |

---

### What Happens During Import Review & Security Audit

- **Extra Alts / Costumes:** If a pack bundles extra alts, they start **unchecked** so your CSS doesn’t get flooded — check only the alts you want!
- **Unnamed Stages:** Prompts you to give a readable display name to any stage that lacks an embedded title.
- **Inline CSS Icon Framing:** Hover any character preview in the review popup to **drag** (pan), **scroll** (zoom), or **double-click** (reset) before finishing.
- **SWF Security Audit:** Mod Manager scans `.swf` files for risky APIs (like launching external commands or arbitrary file writes). If a warning banner pops up, inspect the flagged APIs and click **Cancel** unless you completely trust the creator!

---

## Part 2: Step-by-Step How-To Guides

### How Do I Install a `.ssfe`, `.zip`, `.rar`, or `.7z` Mod I Downloaded from Discord or Google Drive?

1. Download the file to your PC (for example, to your `Downloads` folder).
2. **Option A (Drag-and-Drop):** Open **Mod Manager**, grab the `.ssfe` / `.zip` / `.rar` / `.7z` file in File Explorer, and drop it anywhere onto the Mod Manager window!
3. **Option B (Browse):** Click **`Make Mods` → `Import a mod pack`** → **`Browse archive…`** (**①** above) and select the file.
4. Wait a few seconds while Mod Manager inspects the package and runs the SWF Security Audit.
5. Complete any quick review prompts (pick optional alts, name any unnamed stages, tweak CSS icon framing if desired) and confirm.
6. Check the import results list (**④**), then click **`Home` → `Play`** (or inspect your newly installed mods in [Manage Mods](manage-mods.md))!

---

### How Do I Install an Already-Unzipped Mod Folder?

1. Open **Mod Manager → `Make Mods` → `Import a mod pack`**.
2. Click **`Browse folder…`** (**②** above) and select the extracted folder (you don't need to re-zip it!).
3. Follow any review prompts and wait for confirmation — Mod Manager installs every recognized mod inside that folder into `SSF2 Shell\expansions\` automatically!

:::details Troubleshooting Mod Pack Imports

- **An archive failed to import because it contains nested READMEs or multiple unrelated downloads:** Extract the archive once on your PC, inspect the inner folders, and pass the actual mod folder into **`Browse folder…`** (or loose `.swf`/`.ssf` files into [Import a Character](import-character.md) / [Import a Stage](import-stage.md)).
- **I got a Security Audit warning on a `.swf`:** Do not blindly bypass it! Only proceed if you personally know and trust the mod author — otherwise click **Cancel** to keep your PC safe.

:::
