---
title: Package & Share a Mod
summary: Fill in your mod's metadata, export a clean .ssfe or .zip package, test it, and share it on GameBanana.
order: 100
---

> **Quick Launch:** [Open "Edit mod info" in Mod Manager](ssf2mm://open/make-mods/edit-mod-info) · [Open "Package a mod to share" in Mod Manager](ssf2mm://open/make-mods/package-mod)

![Package a mod to share screen](../_images/ui-package-mod.png)

Mod Manager builds a clean, self-contained **`.ssfe`** (or `.zip`) package that anyone can install in one click. *(Only mods you created on your PC appear here — downloaded mods are hidden.)*

## Step 1: Fill in Your Mod Info

1. Open **Make Mods** → **Edit mod info** and choose your mod.
2. Fill in **Name**, **Creator**, **Type** (`Character`, `Stage` — GameBanana calls stages *Maps* — `Event`, etc.), **Version** (e.g. `1.0`), and **Description**.
3. **Dependencies (Optional):** If your mod requires another GameBanana mod, search for it, double-click to add it (or paste a `gamebanana.com/mods/...` URL), and click **Save info.json**.

## Step 2: Export an `.ssfe` Package

1. Open **Make Mods** → **Package a mod to share**.
2. Check the mod pack(s) you want to include. *(Selecting multiple packs lets you set a bundle name and description.)*
3. Click **Package** and save as **`.ssfe`** (recommended — automatically excludes heavy `FLA/` source files so downloads stay small and clean).

## Step 3: Verify Before Uploading

1. Open **Make Mods** → [Import a Mod Pack](import-mod-pack.md) and install your freshly exported `.ssfe` to confirm it imports cleanly with its preview, name, and assets intact.
2. Launch the game and test your character, stage, or event once more.

## Step 4: Upload to GameBanana

1. Sign in on [GameBanana](https://gamebanana.com/) and submit a mod for **Super Smash Flash 2**.
2. Pick the matching category (**Character**, **Map** for a stage, **Event**, or **Mod**).
3. Upload your **`.ssfe`** file, match your name/version/description, and list any dependencies. Once live, players can install it straight from **Download Mods** or 1-Click Install!
