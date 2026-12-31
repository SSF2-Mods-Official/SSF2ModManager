---
title: Package & Share a Mod
summary: Complete guide to filling in mod metadata and GameBanana dependencies with Edit mod info, exporting FLA-free .ssfe packages or shareable .zip builds (with RoA/Crusade creator references), testing locally, and uploading to GameBanana.
order: 70
---

> **Quick Launch:** [Open "Edit mod info" in Mod Manager](ssf2mm://open/make-mods/edit-mod-info) · [Open "Package a mod to share" in Mod Manager](ssf2mm://open/make-mods/package-mod)

When you finish creating a fighter, stage, buddy, event, or custom mod, **Mod Manager** packages your work into a clean, self-contained **`.ssfe`** file that any player can install in one click — automatically stripping heavy `FLA\` source folders and keeping downloaded community mods hidden from the list so you only package your own original work!

---

## Part 1: Overview & Complete Visual Breakdown

### Step 1 Screen — `Edit mod info` (`info.json`)

![Annotated Edit mod info window showing Mod selector, Name/Creator/Type/Version/Description fields, GameBanana Dependencies search, and Save info.json button](../_images/m-ui-edit-mod-info.png)

| Callout | Field / Control | What It Does |
| --- | --- | --- |
| **①** | **Mod Selector Dropdown** | Lists your locally created mods (downloaded community mods are automatically filtered out). |
| **②** | **`Name`, `Creator`, `Type`, `Version`, `Description`** | Metadata saved into `info.json` — **`Creator`** powers Mod Manager’s **Copy Credits** and Credits viewer; **`Type`** sets the category (`Character`, `Stage` *(called **Map** on GameBanana)*, `Event`, `Buddy`, `Mod`, etc.). |
| **③** | **`Dependencies` *(Optional)*** | Link required GameBanana mods (for example, if your custom Event requires a specific modded fighter or stage). Type a mod name and **double-click** a search result, **OR** paste a GameBanana mod ID / URL and press **Enter**. |
| **④** | **`Save info.json`** | Writes your clean metadata file straight into the mod’s folder. |

---

### Step 2 Screen — `Package a mod to share` (`.ssfe` & Shareable Build `.zip`)

![Annotated Package a mod top section showing local mods checkboxes for single-mod or multi-mod .ssfe export](../_images/m-mm-make-package-1.png)

![Annotated Package a mod bottom section showing Ported RoA/Crusade creator download reference checkboxes, Package (.ssfe), and Export Shareable Build (.zip) buttons](../_images/m-mm-make-package-2.png)

| Section / Button | What It Does |
| --- | --- |
| **Local Mods Checklist *(Top Image)*** | Check **one mod** to export an `.ssfe` keeping its exact name & metadata, **OR** check **multiple mods** to bundle them into one combined `.ssfe` pack (prompts for a bundle name & description). |
| **Ported RoA / Crusade Download References *(Bottom Image)*** | Respects original creators by **never bundling ported RoA/Crusade files** directly. Instead, checking entries here saves lightweight **creator download references** (`ported-manifest.json`) so recipients re-fetch them cleanly from original creators! |
| **`Package` Button** | Exports a clean, FLA-free **`.ssfe`** file ready for GameBanana or Discord. |
| **`Export Shareable Build (.zip)` Button** | Zips your whole playable build **without** heavy ported RoA/Crusade asset folders, embedding `ported-manifest.json` so friends get the **Ported RoA Workshop Content** prompt on first launch to download those items straight from original creators. |

---

## Part 2: Step-by-Step How-To Guides

### How Do I Package My Mod into a Clean `.ssfe` File?

1. Open **Make Mods → `Edit mod info`**.
2. Pick your mod from the top dropdown (**①** in the first image).
3. Fill in **`Name`**, **`Creator`**, **`Type`**, **`Version`** (e.g., `1.0`), and **`Description`** (**②**).
4. *(Optional)* Add any required GameBanana mods under **`Dependencies`** (**③**).
5. Click **`Save info.json`** (**④**).
6. Now open **Make Mods → `Package a mod to share`**.
7. Check your mod in the top checklist *(check multiple mods if making a bundle)* and click **`Package`** to save your **`.ssfe`** file!

![Step guide highlighting checking local mods and clicking Package to export an FLA-free .ssfe](../_images/m-step-package-ssfe.png)

8. Mod Manager automatically excludes heavy `FLA\` folders so your upload stays small and clean!

---

### How Do I Export My Entire Setup to Share with Friends (`Export Shareable Build`)?

1. Open **Make Mods → `Package a mod to share`**.
2. Scroll to the bottom section (third image above).
3. Confirm which ported RoA / Crusade reference entries should be listed in `ported-manifest.json`.
4. Click **`Export Shareable Build (.zip)`** and choose a save destination.
5. Send the `.zip` to your friends — when they open Mod Manager from that build, Mod Manager automatically prompts them to re-fetch the referenced ported RoA Workshop items directly from original creators!

---

### How Do I Test My `.ssfe` Locally & Upload It to GameBanana?

1. **Test locally first:** Open **Make Mods → [Import a Mod Pack](import-mod-pack.md)** and import your freshly exported `.ssfe` to confirm its preview, name, and assets load cleanly.
2. **Verify zero errors:** Launch **SSF2 Shell** using **`Debug`** on the Mod Manager Home screen, playtest your mod in Training/Versus, and confirm zero errors in the [Log Window](debug-and-hitboxes.md).
3. **Upload to GameBanana:**
   - Sign in to [GameBanana](https://gamebanana.com/) and submit a new mod under **Super Smash Flash 2**.
   - Pick the matching category (**Character**, **Map** for stages, **Event**, or **Mod**).
   - Upload your **`.ssfe`** file, match your title/version/description, and list any dependencies.
   - Once approved, players can install your mod straight from **Download Mods** or GameBanana **1-Click Install**!
