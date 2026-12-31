---
title: Package & Share a Mod
summary: Complete guide to filling in mod metadata and GameBanana dependencies with Edit mod info, exporting FLA-free .ssfe packages or shareable .zip builds (with RoA/Crusade creator references), testing locally, and uploading to GameBanana.
order: 70
---

> **Quick Launch:** [Open "Edit mod info"](ssf2mm://open/make-mods/edit-mod-info) · [Open "Package a mod to share"](ssf2mm://open/make-mods/package-mod) · [Open "Import a mod pack"](ssf2mm://open/make-mods/import-mod-pack)

When you finish creating a fighter, stage, buddy, event, or custom mod, **Mod Manager** packages your work into a clean, self-contained **`.ssfe`** file that any player can install in one click — automatically stripping heavy **`FLA\`** source folders, hiding downloaded community mods so you only package your own original work, and saving ported **RoA / Crusade** items strictly as lightweight **creator download references (`ported-manifest.json`)**!

- **What You Need:** ~10 minutes, **0 external tools** (no Flash, no WinRAR/7-Zip needed!), your finished local mod(s), 2–3 crisp screenshots, and a free [GameBanana](https://gamebanana.com/) account if publishing publicly.

---

## Step-by-Step Guide

:::steps
:::step 1. Review the 4-Step Release Pipeline & Built-In Safeguards
![Visual 4-step release pipeline from Edit mod info to Package .ssfe, Test Import, and Upload to GameBanana with FLA auto-exclude and RoA/Crusade ported-manifest.json callouts](../_images/w-package-flow-diagram.png)

**Do this:** Glance over the 4-step pipeline above before exporting so you know what Mod Manager handles automatically:
1. **`Edit mod info`** writes your credits, version, and GameBanana dependencies into `info.json`.
2. **`Package`** automatically **excludes heavy `FLA\` source folders** from `.ssfe` exports so downloads stay lean.
3. Ported **RoA / Crusade** items are **never bundled as raw files** — Mod Manager records lightweight **creator download references (`ported-manifest.json`)** instead so recipients re-fetch them directly from original creators.

**You should see:** A clear four-stage workflow from metadata to live GameBanana release.

:::stuck Stuck on this step?
Publishing one mod or a small pack to GameBanana? Export a **`.ssfe`**. Sending your entire playable SSF2 setup to friends on Discord? Use **`Export Shareable Build (.zip)`** in Step 5!
:::
:::step 2. Fill In Your Credits, Version & Dependencies (`Edit mod info`)
![Annotated Edit mod info window showing Mod selector, Name/Creator/Type/Version/Description fields, GameBanana Dependencies search, and Save info.json button](../_images/m-ui-edit-mod-info.png)

**Do this:** Select your local mod in **`Edit mod info`**, fill in your credits and optional dependencies, and click **`Save info.json`**:
1. Open **Make Mods → `Edit mod info`** *(or click the **Quick Launch** button above)*.
2. Pick your mod from the top **Mod Selector** dropdown (**①**). *(Downloaded community mods are filtered out automatically.)*
3. Fill in **`Name`**, **`Creator`** *(powers **Copy Credits** and the Credits viewer)*, **`Type`** (`Character`, `Stage` *(called **Map** on GameBanana)*, `Event`, `Buddy`, `Mod`), **`Version`** (e.g., `1.0`), and **`Description`** (**②**).
4. *(Optional)* Add required GameBanana mods under **`Dependencies`** (**③**): type a mod name and **double-click** a result, **OR** paste a GameBanana mod ID / URL and press **Enter**.
5. Click **`Save info.json`** (**④**).

**You should see:** Mod Manager writes a clean `info.json` straight into your mod’s folder.

:::stuck Stuck on this step?
Don’t see your mod in the top dropdown? Confirm it is a locally created mod inside `SSF2 Shell\expansions\` (mods installed via **Download Mods** are intentionally hidden so nobody accidentally re-uploads someone else’s work).
:::
:::step 3. Open `Package a mod to share` & Select Your Mod(s)
![Annotated Package a mod top section showing local mods checkboxes for single-mod or multi-mod .ssfe export](../_images/m-mm-make-package-1.png)

**Do this:** Open **Make Mods → `Package a mod to share`** and check the mod(s) in the top **Local Mods Checklist**: check **one mod** to preserve its exact name & metadata, **OR** check **multiple mods** to bundle them into one combined `.ssfe` pack *(Mod Manager will prompt for a bundle name & description)*.

**You should see:** Your chosen local mod(s) are checked and ready to package.

:::stuck Stuck on this step?
Double-check that your latest `.swf` export, CSS icon (`assets/select.png`), and `info.json` are already saved before checking your mod here!
:::
:::step 4. Click `Package` to Export Your FLA-Free `.ssfe`
![Step guide highlighting checking local mods and clicking Package to export an FLA-free .ssfe](../_images/m-step-package-ssfe.png)

**Do this:** Click **`Package`** and pick where to save your `.ssfe` file (for example, your Desktop or a `Releases` folder).

**You should see:** Mod Manager writes a clean, self-contained **`.ssfe`** file — automatically excluding any heavy **`FLA\`** folders while leaving your local source files untouched!

:::stuck Stuck on this step?
Worried your `.fla` got deleted? It didn’t! Your `FLA\` folder stays right inside `SSF2 Shell\expansions\` — it’s simply skipped during `.ssfe` export so players don’t download huge project files.
:::
:::step 5. (Optional) Export a Shareable Build (`.zip`) for Friends
![Annotated Package a mod bottom section showing Ported RoA/Crusade creator download reference checkboxes, Package (.ssfe), and Export Shareable Build (.zip) buttons](../_images/m-mm-make-package-2.png)

**Do this:** *(Skip this step if you only need an `.ssfe` for GameBanana!)* To share your whole playable build with friends, scroll to the bottom of **`Package a mod to share`**, confirm which ported **RoA / Crusade** items should be listed in **`ported-manifest.json`**, and click **`Export Shareable Build (.zip)`**.

**You should see:** Mod Manager zips your build **without** raw ported RoA/Crusade folders and embeds **`ported-manifest.json`** so friends get the **Ported RoA Workshop Content** prompt on first launch to re-fetch those items directly from original creators!

:::stuck Stuck on this step?
If friends ask about the **Ported RoA Workshop Content** popup on first launch, tell them to follow it — it re-downloads the referenced Workshop items cleanly with full credit to the original authors. See [Porting Rivals of Aether](porting-roa.md).
:::
:::step 6. Self-Test Your `.ssfe` Locally With `Import a mod pack`
![Annotated Import a mod pack window showing Browse archive (.ssfe/.zip/.rar/.7z), Browse folder, automatic detection, and import results log](../_images/m-ui-import-mod-pack.png)

**Do this:** Never upload blind! Open **Make Mods → `Import a mod pack`** → click **`Browse archive…`** (or drag-and-drop your `.ssfe` directly onto Mod Manager) and verify your exported package imports cleanly.

**You should see:** Mod Manager auto-detects your mod type, displays your real preview artwork and Display Name cleanly, passes the SWF Security Audit, and logs a clean install!

:::stuck Stuck on this step?
Testing your `.ssfe` on a fresh second copy of Mod Manager is the best sanity check — it catches any missing file or forgotten dependency before players ever download it.
:::
:::step 7. Run a Final Zero-Error Check in `Debug` Mode
![Annotated Mod Manager Log Window showing Mod Manager, SSF2, SSF2 Errors only, Only latest run, Refresh, Copy all, and Clear](../_images/m-mm-log-window.png)

**Do this:** Click **`Debug`** on the Mod Manager Home screen, playtest your freshly imported mod in Training/Versus, and check the live **Log Window** with **`SSF2 Errors only`** and **`Only latest run`** checked.

**You should see:** Zero ActionScript errors or missing-asset warnings — proof your release is rock-solid!

:::stuck Stuck on this step?
Spotted an error in **`SSF2 Errors only`**? Click **`Copy all`** to read the exact cause, fix it in your mod folder, re-export `.ssfe`, and verify again. See [Debug Mode, Logs & Hitbox Viewer](debug-and-hitboxes.md).
:::
:::step 8. Upload to GameBanana (Download Mods & 1-Click Ready!)
![Annotated Download Mods main screen showing GameBanana search, categories, and one-click Download cards](../_images/m-mm-dl-main.png)

**Do this:** Submit a new mod under **Super Smash Flash 2** on [GameBanana](https://gamebanana.com/) and upload your `.ssfe` file:
1. Sign in to [GameBanana](https://gamebanana.com/) and submit a new mod under **Super Smash Flash 2**.
2. Pick the matching category (**Character**, **Map** for stages, **Event**, or **Mod**).
3. Upload your **`.ssfe`** file, match your title/version/description, attach 2–3 screenshots, and list any dependencies.

**You should see:** Once approved, players can discover and install your mod straight from **Download Mods** or GameBanana **1-Click Install**!

:::stuck Stuck on this step?
Making a showcase video or modpack post? Open **Manage Mods → `Characters`** (or **`Stages`**) and click **`Copy Credits`** to paste a ready-made credits list for every enabled mod!
:::
:::

---

## Complete Visual Reference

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

| Section / Button | What It Does |
| --- | --- |
| **Local Mods Checklist** | Check **one mod** to export an `.ssfe` keeping its exact name & metadata, **OR** check **multiple mods** to bundle them into one combined `.ssfe` pack (prompts for a bundle name & description). |
| **Ported RoA / Crusade Download References** | Respects original creators by **never bundling ported RoA/Crusade files** directly. Instead, checking entries here saves lightweight **creator download references** (`ported-manifest.json`) so recipients re-fetch them cleanly from original creators! |
| **`Package` Button** | Exports a clean, FLA-free **`.ssfe`** file ready for GameBanana or Discord. |
| **`Export Shareable Build (.zip)` Button** | Zips your whole playable build **without** heavy ported RoA/Crusade asset folders, embedding `ported-manifest.json` so friends get the **Ported RoA Workshop Content** prompt on first launch to download those items straight from original creators. |

---

## More How-To Guides

### Copy-Pasteable GameBanana Submission Checklist & Description Template

Before clicking **Submit** on GameBanana, run through this quick 5-point check:

- [ ] `info.json` saved via **Edit mod info** (`Name`, `Creator`, `Type`, `Version`, `Description`, `Dependencies`)
- [ ] Exported via **Package a mod to share** (`.ssfe` verified FLA-free)
- [ ] Self-tested with [Import a Mod Pack](import-mod-pack.md) + **Debug** mode (`SSF2 Errors only` = clean!)
- [ ] Matching GameBanana category selected (**Character**, **Map** for stages, **Event**, or **Mod**)
- [ ] 2–3 clear screenshots attached (CSS icon + in-match action!)

```markdown
## Overview
A brief 2–3 sentence summary of what your mod adds to SSF2 Shell!

## Features
- Feature 1 (e.g., Custom sprites, framed CSS icon & two-line nameplate)
- Feature 2 (e.g., Custom announcer clip / custom music / custom rules)
- Feature 3 (e.g., Tested cleanly in SSF2 Shell with zero Debug Log errors)

## How to Install
1. Click **SSF2 Mod Manager 1-Click Install** on this page — OR search for this mod inside **Download Mods** in SSF2 Mod Manager!
2. Manual option: Download the `.ssfe` file and **drag and drop** it straight onto the SSF2 Mod Manager window.

## Requirements / Dependencies
- SSF2 Mod Manager + SSF2 Shell
- (List any required GameBanana mods here, or write "None!")

## Credits
- **Mod Creator:** YourName
- **Sprites / Audio / Playtesting:** List everyone who helped!

## Changelog
- **v1.0** — Initial release!
```

### Quick Decision Guide: `.ssfe` vs. Shareable Build (`.zip`)

| Export Option | Best For | How It Handles Files & Credits |
| --- | --- | --- |
| **`Package` (`.ssfe`)** | Uploading **your own mod(s)** to GameBanana or sharing a single character/stage/buddy/event on Discord. | Packs only your selected local mod(s) and **auto-excludes `FLA\`** source folders. |
| **`Export Shareable Build (.zip)`** | Sending **your whole playable SSF2 build** to friends for local/online play. | Excludes raw ported RoA/Crusade files and embeds **`ported-manifest.json`** so friends re-fetch them cleanly from original creators. |

:::details Troubleshooting Packaging & Sharing

- **My mod doesn’t appear in `Edit mod info` or `Package a mod to share`:** Only locally created mods appear there; downloaded community mods are filtered out automatically so nobody accidentally re-packages someone else’s upload.
- **Why did my friend see a "Ported RoA Workshop Content" prompt?** Because Shareable Builds intentionally store lightweight `ported-manifest.json` creator references instead of redistributing other creators’ RoA/Crusade files. Follow the prompt to re-fetch those items cleanly.

:::
