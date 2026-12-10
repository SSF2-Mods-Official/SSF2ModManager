---
title: "SSF2 Beta Mod Manager & Shell v0.9.6"
date: "2026-12-09"
author: "SSF2 Mods"
excerpt: "Edit CSS Icon tool, inline drag & zoom icons, Stage Background MEDIA picker, Classic Plus in Configure, reworked Make Mods, readable UI fonts, and 0.9b compatibility updates."
featured_image: "hero.svg"
tags:
  - release
  - shell
draft: false
---

![SSF2 Beta Mod Manager & Shell v0.9.6](hero.svg)

### New CSS Icon Editor & Inline Drag/Zoom

- **Edit CSS Icon:** A brand-new tool under **Make Mods** lets you customize any expansion character's `select.png` with a live pixel-accurate preview alongside the current icon, free portrait dragging and zooming, double-space multi-line nameplates, optional `charselect.png` & `info.json` display name updates, and a Beta base-costume recolor toggle.
- **Inline CSS Icon Adjust:** Hover directly over any character's CSS icon in **Manage Mods** or the import review dialog to drag the portrait inside the mask, scroll the mouse wheel to zoom, or double-click to reset.

### Reworked Make Mods & Stage Backgrounds

- **Stage Backgrounds made effortless:** Drop any `.png`, `.jpg`, `.gif`, `.mp4`, `.flv`, or `.swf` into `expansions/stage_backgrounds` (**Open stage background folder**), then click **MEDIA** inside Stage Select's **Choose Stage BG** bar in-game to pick any file on the fly.
- **Streamlined Workshop:** **Create a stage** always converts to `.fla` and extracts assets automatically; **Compile an event** greys out cleanly when no event packs exist; **Upload a song** is consolidated directly into **My Jukebox**; **Import a mod pack** supports both archives and extracted folders directly (replacing the old install drop folder); **Manage game intros** is now the single home for boot intro playback and the Random pool; and **Convert to FLA** cleanly separates game data files from custom files on disk.
- **Two-Way Wiki Links:** Every Make Mods screen now links straight to its Wiki guide at the bottom, and Wiki pages include **Open in Mod Manager** links that jump directly to the matching tool.

### Configure, Manage Mods, Imports & Logging

- **Classic Plus:** Launch straight into **Classic Plus** from Configure's Classic Mode difficulty dropdown.
- **Display Name Dropdowns & Reliable Sandbag Swaps:** Fighter and stage pickers across Configure and Event creation show clean Display Names while sending exact linkage IDs to SSF2 Shell — fixing Sandbag character swaps in Home-Run Contest.
- **Manage Costumes Direct Launch:** **Make a costume recolor** and **Costume gallery** now open directly into **Vault → Manage Costumes**.
- **Smarter Imports:** Downloads and imports now ask before adding character alts (with alts unchecked by default so you only keep what you want) and always prompt you to name stages that didn't include a built-in display name.
- **Readable Fonts & Complete Debug Logs:** Switched the app-wide UI font to crisp `Segoe UI`, expanded in-memory log capture so no Mod Manager log lines are dropped, and synced the Log window's **Debug** toggle with `META-INF/AIR/DEBUG` in your SSF2 Shell build.

### SSF2 Shell, Performance & 0.9b Compatibility

- **Faster Browse & CSS Loading:** Download Mods stays responsive with a longer browse cache and shared bitmap cache, while character select enters and leaves faster and expansion roster chips warm sooner.
- **Expansion Tools & Trust Checks:** Soft extract, pack credits, and the character assets editor land for expansion packs, and Build Trust no longer treats expansion `mod.swf` files as essential Shell mods.
- **0.9b Specials & HUD Fixes:** 0.9b SWF stubs automatically insert a missing `getCamera` helper for Falcon-base characters, 0.9b specials and items gain broader API coverage (`getCharacter` / `getItem` owner fallbacks, item charge persistence, and 3-argument `destroyTimer`), and the versus health HUD cleanly clips PA portraits.

[v0.9.6 release](https://github.com/SSF2-Mods-Official/SSF2ModManager/releases/tag/v0.9.6)

If you already have the Mod Manager, open **News** and click **Check for updates**, or restart the Mod Manager.
