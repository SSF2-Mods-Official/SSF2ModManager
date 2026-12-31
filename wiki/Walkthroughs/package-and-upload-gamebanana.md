---
title: Package Your Mod (.ssfe / Shareable Build) & Publish to GameBanana
summary: Follow-along release walkthrough to fill in info.json metadata and dependencies, export FLA-free .ssfe packages or shareable .zip builds with creator download references, self-test locally, and publish cleanly to GameBanana.
order: 95
---

> **Quick Launch:** [Open "Edit mod info"](ssf2mm://open/make-mods/edit-mod-info) · [Open "Package a mod to share"](ssf2mm://open/make-mods/package-mod) · [Open "Import a mod pack"](ssf2mm://open/make-mods/import-mod-pack)

You built your character, stage, buddy, or event — now let’s ship it like a pro! Mod Manager packages your work into a clean, lightweight **`.ssfe`** file that anyone can install in one click via **Download Mods**, drag-and-drop, or GameBanana **1-Click Install** — with zero manual zipping required.

- **What You’ll Build:** A verified, FLA-free **`.ssfe`** package ready for GameBanana or Discord — **OR** a full **Shareable Build (`.zip`)** for friends that respects original creators via `ported-manifest.json`.
- **What You Need:** **~10 minutes**, **0 external tools** (no Flash, no WinRAR/7-Zip needed!), your finished local mod(s), 2–3 nice screenshots, and a free [GameBanana](https://gamebanana.com/) account if publishing publicly.

---

## Follow Along Step-by-Step

:::steps
:::step 1. Review the 4-Step Release Pipeline & Built-In Safeguards
![Visual 4-step release pipeline from Edit mod info to Package .ssfe, Test Import, and Upload to GameBanana with FLA auto-exclude and RoA/Crusade ported-manifest.json callouts](../_images/w-package-flow-diagram.png)

**Do this:** Glance over the 4-step pipeline above before exporting so you know what Mod Manager handles for you automatically:
1. **`Edit mod info`** writes clean credits, version, and GameBanana dependencies into `info.json`.
2. **`Package a mod to share`** automatically **excludes heavy `FLA\` source folders** from `.ssfe` files so your download stays lean and fast!
3. Ported **Rivals of Aether / Crusade** items are **never redistributed as raw files** — instead, Mod Manager writes lightweight **creator download references (`ported-manifest.json`)** so recipients re-fetch them cleanly from original creators.

**You should see:** A clear four-stage checklist from metadata to live GameBanana release.

:::stuck Stuck on this step?
Want to share a single mod on GameBanana? Export a **`.ssfe`**. Want to send your entire playable SSF2 setup to friends on Discord? Use **`Export Shareable Build (.zip)`** in Step 5!
:::
:::step 2. Fill In Your Credits, Version & Dependencies (`Edit mod info`)
![Annotated Edit mod info window showing Mod selector, Name/Creator/Type/Version/Description fields, GameBanana Dependencies search, and Save info.json button](../_images/m-ui-edit-mod-info.png)

**Do this:** Select your local mod in **`Edit mod info`**, fill in your credits and optional dependencies, and click **`Save info.json`**:
1. Open **Make Mods → `Edit mod info`** *(or click the **Quick Launch** button at the top)*.
2. Pick your mod from the top **Mod Selector** dropdown (**①**). *(Downloaded community mods are automatically filtered out so only your own locally created mods appear!)*
3. Fill in **`Name`**, **`Creator`** *(powers Mod Manager’s **Copy Credits** and Credits viewer)*, **`Type`** (`Character`, `Stage`, `Event`, `Buddy`, `Mod`), **`Version`** (e.g., `1.0`), and a clear **`Description`** (**②**).
4. *(Optional)* If your mod requires another GameBanana mod (for example, a custom Event using a modded fighter or stage), add it under **`Dependencies`** (**③**): type a mod name and **double-click** a search result, **OR** paste a GameBanana mod ID / URL and press **Enter**.
5. Click **`Save info.json`** (**④**).

**You should see:** Mod Manager writes a clean `info.json` straight into your mod’s folder.

:::stuck Stuck on this step?
Don’t see your mod in the top dropdown? Confirm it is a locally created mod inside `SSF2 Shell\expansions\` (mods downloaded from **Download Mods** are intentionally hidden so nobody accidentally re-packages someone else’s upload).
:::
:::step 3. Open `Package a mod to share` & Check the Mod(s) to Include
![Annotated Package a mod top section showing local mods checkboxes for single-mod or multi-mod .ssfe export](../_images/m-mm-make-package-1.png)

**Do this:** Open **Make Mods → `Package a mod to share`**. In the top **Local Mods Checklist**:
- Check **one mod** to export an `.ssfe` keeping its exact name and `info.json` metadata.
- **OR** check **multiple mods** to bundle them into one combined `.ssfe` pack *(Mod Manager will prompt you for a bundle name and description)*.

**You should see:** Your chosen mod(s) are checked and ready to package.

:::stuck Stuck on this step?
Make sure your latest edits, CSS icon (`assets/select.png`), and `info.json` are already saved before checking your mod here!
:::
:::step 4. Click `Package` to Export Your FLA-Free `.ssfe`
![Step guide highlighting checking local mods and clicking Package to export an FLA-free .ssfe](../_images/m-step-package-ssfe.png)

**Do this:** Click the **`Package`** button and choose a save location (for example, a `Releases` folder or Desktop).

**You should see:** Mod Manager creates a clean, self-contained **`.ssfe`** file — automatically skipping any heavy **`FLA\`** folders so your file size stays compact and upload-ready!

:::stuck Stuck on this step?
Wondering where your `.fla` source file went? Don’t worry — your original `FLA\` folder is still completely untouched inside `SSF2 Shell\expansions\`; it’s only excluded from the exported `.ssfe`!
:::
:::step 5. (Optional) Export a Full Shareable Build (`.zip`) for Friends
![Annotated Package a mod bottom section showing Ported RoA/Crusade creator download reference checkboxes, Package .ssfe, and Export Shareable Build .zip buttons](../_images/m-mm-make-package-2.png)

**Do this:** *(Skip this step if you only need an `.ssfe` for GameBanana!)* To share your entire playable SSF2 build with friends:
1. Scroll to the bottom section of **`Package a mod to share`**.
2. Confirm which ported **RoA / Crusade** items should be saved as lightweight creator download references in **`ported-manifest.json`**.
3. Click **`Export Shareable Build (.zip)`** and pick a save destination.

**You should see:** Mod Manager writes a `.zip` of your build **without** bundling raw ported RoA/Crusade asset folders — embedding `ported-manifest.json` instead so when friends open Mod Manager, they get the **Ported RoA Workshop Content** prompt to re-fetch those items directly from original creators!

:::stuck Stuck on this step?
If a friend asks why the **Ported RoA Workshop Content** popup appeared on first launch, tell them to follow the prompt — it automatically re-downloads the referenced Workshop items cleanly with credit to the original authors. See [Porting Rivals of Aether](porting-roa.md).
:::
:::step 6. Self-Test Your `.ssfe` With `Import a mod pack`
![Annotated Import a mod pack window showing Browse archive .ssfe/.zip/.rar/.7z, Browse folder, automatic detection, and import results log](../_images/m-ui-import-mod-pack.png)

**Do this:** Before uploading anywhere, test your exported file like a real player! Open **Make Mods → `Import a mod pack`** → click **`Browse archive…`** (or drag-and-drop your `.ssfe` directly onto Mod Manager) and select your newly exported `.ssfe`.

**You should see:** Mod Manager detects your mod type automatically, shows your real preview artwork and Display Name cleanly, passes the SWF Security Audit with zero surprises, and logs a clean import!

:::stuck Stuck on this step?
Testing on a clean second copy of Mod Manager is the ultimate sanity check — it catches any missing asset or forgotten dependency immediately before players ever see it.
:::
:::step 7. Run a Final Zero-Error Check in `Debug` Mode
![Annotated Mod Manager Log Window showing Mod Manager, SSF2, SSF2 Errors only, Only latest run, Refresh, Copy all, and Clear](../_images/m-mm-log-window.png)

**Do this:** Click **`Debug`** on the Mod Manager Home screen, play one full match using your imported mod (character select, gameplay, KO, results screen), and inspect the live **Log Window** with **`SSF2 Errors only`** and **`Only latest run`** checked.

**You should see:** Zero ActionScript errors or missing-asset warnings — proof your release is rock-solid!

:::stuck Stuck on this step?
If an error appears, click **`Copy all`** to inspect the exact message, fix the cause in your mod folder, re-export your `.ssfe`, and re-test before uploading. See [Debug Mode, Logs & Hitbox Viewer](debug-and-hitboxes.md).
:::
:::step 8. Upload to GameBanana (Ready for Download Mods & 1-Click Install!)
![Annotated Download Mods main screen showing GameBanana search, categories, and one-click Download cards](../_images/m-mm-dl-main.png)

**Do this:** Submit a new mod under **Super Smash Flash 2** on [GameBanana](https://gamebanana.com/) and upload your `.ssfe` file:
1. Sign in to [GameBanana](https://gamebanana.com/) and submit a new mod under **Super Smash Flash 2**.
2. Pick the matching GameBanana category: **Character**, **Map** *(for stages)*, **Event**, or **Mod** *(for buddies, packs, or Shell mods)*.
3. Upload your **`.ssfe`** file, paste your polished description, attach 2–3 in-game screenshots, and list any required dependencies.

**You should see:** Once approved on GameBanana, players can find your mod inside Mod Manager’s **Download Mods** browser and install it effortlessly via GameBanana **1-Click Install**!

:::stuck Stuck on this step?
Sharing a video or showcase alongside your release? Open **Manage Mods → `Characters`** (or **`Stages`**) and click **`Copy Credits`** to paste a ready-made credits list for every enabled mod into your description!
:::
:::

---

## Copy-Pasteable GameBanana Submission Checklist & Template

Use this quick checklist before clicking **Submit** on GameBanana:

- [ ] `info.json` saved via **Edit mod info** (`Name`, `Creator`, `Type`, `Version`, `Description`, `Dependencies`)
- [ ] Exported via **Package a mod to share** (`.ssfe` verified FLA-free)
- [ ] Self-tested with **Import a mod pack** + **Debug** mode (`SSF2 Errors only` = clean!)
- [ ] Matching GameBanana category selected (**Character**, **Map** for stages, **Event**, or **Mod**)
- [ ] 2–3 clear screenshots attached (CSS icon + in-match action!)

### Starter GameBanana Description Template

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

---

## Quick Decision Guide: `.ssfe` vs. Shareable Build (`.zip`)

| Export Option | Best For | How It Handles Files & Credits |
| --- | --- | --- |
| **`Package` (`.ssfe`)** | Uploading **your own mod(s)** to GameBanana or sharing a single character/stage/buddy/event on Discord. | Packs only your selected local mod(s) and **auto-excludes `FLA\`** source folders. |
| **`Export Shareable Build (.zip)`** | Sending **your whole playable SSF2 build** to friends for local/online play. | Excludes raw ported RoA/Crusade files and embeds **`ported-manifest.json`** so friends re-fetch them cleanly from original creators. |

---

## Where to Go Next

- **Want the full Packaging & Import reference?** Read [Package & Share a Mod](package-mods.md) and [Import a Mod Pack](import-mod-pack.md).
- **Want to browse how your upload looks to players?** See [How to Download & Play Mods](download-mods.md).
