---
title: Package & Share a Mod
summary: Fill in your mod's metadata and dependencies, export a clean .ssfe or shareable build .zip, test it, and upload to GameBanana.
order: 70
---

> **Quick Launch:** [Open "Edit mod info" in Mod Manager](ssf2mm://open/make-mods/edit-mod-info) · [Open "Package a mod to share" in Mod Manager](ssf2mm://open/make-mods/package-mod)

Mod Manager packages your locally created mods into a clean, self-contained **`.ssfe`** package that anyone can install in one click. *(Downloaded community mods are automatically hidden from these lists so you only package your own work.)*

## Step 1: Fill in Your Mod Info (`Edit mod info`)

![Edit mod info screen](../_images/ui-edit-mod-info.png)

1. Open **Make Mods → `Edit mod info`** and pick your mod from the top dropdown.
2. Fill in the metadata fields written to `info.json`:
   - **`Name`** — Display name shown in Mod Manager and in-game.
   - **`Creator`** — Your name / handle (used by **Copy Credits** and the Credits screen).
   - **`Type`** — Category (`Character`, `Stage` — GameBanana calls stages *Maps* — `Event`, `Buddy`, `Mod`, etc.).
   - **`Version`** — Version number such as `1.0`.
   - **`Description`** — Short summary of what your mod does.
3. **`Dependencies` *(Optional)*:** If your mod requires another GameBanana mod (e.g., an event requiring a custom character or stage), type a GameBanana mod name and **double-click** a search hit — *or* paste a GameBanana mod ID / URL and press **Enter**.
4. Click **`Save info.json`**.

---

## Step 2: Export an `.ssfe` Package (`Package a mod to share`)

![Package a mod to share screen](../_images/ui-package-mod.png)

1. Open **Make Mods → `Package a mod to share`**.
2. Check the local mod(s) you want to include:
   - **One mod:** Keeps its own name and metadata.
   - **Multiple mods:** Prompts you for a bundle name and description and writes one combined **`.ssfe`** pack.
3. **Optional — Ported RoA / Crusade Download References:** If your pack references ported Rivals of Aether or Crusade items, check them under the ported-references list. **Their files are NOT bundled** — instead, lightweight creator links are saved so recipients re-fetch them cleanly from the original creators.
4. Click **`Package`** and save your **`.ssfe`** file. *(Packaging automatically excludes heavy `FLA/` source folders so your download stays small and clean.)*

### Exporting a Whole Shareable Build (`.zip`)
Need to share your entire setup with friends? Click **`Export Shareable Build (.zip)`** beside **`Package`**:
- Zips your build **without** heavy ported RoA/Crusade asset folders to save space and respect original creators.
- Writes a **`ported-manifest.json`** inside the build so when a friend launches it, Mod Manager shows the **Ported RoA Workshop Content** prompt letting them re-fetch those items directly from original creators.

---

## Step 3: Verify Locally Before Uploading

1. Open **Make Mods → [Import a Mod Pack](import-mod-pack.md)** and test-install your freshly exported `.ssfe` to confirm its preview, name, and assets import cleanly.
2. Launch SSF2 Shell (ideally with **Debug** from the home screen) and verify your character, stage, buddy, or event plays with zero errors.

## Step 4: Upload to GameBanana

1. Sign in to [GameBanana](https://gamebanana.com/) and submit a mod under **Super Smash Flash 2**.
2. Pick the matching category (**Character**, **Map** for a stage, **Event**, or **Mod**).
3. Upload your **`.ssfe`** file, match your title/version/description, and list any dependencies. Once approved, players can install your mod straight from **Download Mods** or GameBanana **1-Click Install**!
