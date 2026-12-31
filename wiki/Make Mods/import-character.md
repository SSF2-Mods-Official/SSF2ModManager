---
title: Import a Character
summary: Import loose .swf or .ssf character files (or Beta / 0.9b / FMC / Sandbox folders) with automatic portrait extraction and CSS icon framing.
order: 50
---

> **Quick Launch:** [Open "Import a character" in Mod Manager](ssf2mm://open/make-mods/import-character)

![Import a character screen](../_images/ui-import-character.png)

Use **Import a character** when you have loose **`.swf`** or **`.ssf`** fighter files — or want to scan a Beta, **0.9b**, **FMC**, or **Sandbox** character folder directly. *(For `.ssfe`, `.zip`, `.rar`, `.7z` archives or full modpacks, drag-and-drop them onto Mod Manager or use [Import a Mod Pack](import-mod-pack.md).)*

## Step-by-Step

1. Open **Make Mods → `Import a character`**.
2. Click **`Browse files…`** to select one or more `.swf` / `.ssf` fighter files — *or* click **`Browse folder…`** to scan a Beta, 0.9b, FMC, or Sandbox folder. *(Click **`Clear list`** anytime to start over.)*
3. In the pending list, review or edit each fighter’s **Display name** and **Internal ID** (auto-filled from the display name).
4. Click **`Import characters`**.
5. Mod Manager soft-installs each character into `expansions/character/`, extracts their real CSS portrait, and opens a review dialog if alts or naming need your input:
   - **Pick optional alts** (alts start unchecked so your roster stays clean).
   - **Adjust CSS icons inline:** Hover over any CSS icon to **drag** the portrait, **scroll** to zoom, or **double-click** to reset.
6. When finished, the **Imported characters** results list gives you instant **`Edit CSS icon`** and **`Open folder`** buttons for every fighter imported.

:::details Troubleshooting Character Imports

- **I imported a 0.9b fighter — do I need an extra mod?** No! SSF2 Shell’s built-in `v09b` compatibility mod is enabled by default. See [Porting RoA, Crusade, MUGEN & 0.9b Mods](porting-mods.md).
- **Want to make a brand-new character by cloning an existing one?** Use [Create a Character](add-character.md) instead.

:::
