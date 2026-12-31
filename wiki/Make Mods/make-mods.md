---
title: How to Start Making Mods
summary: Pick your first mod project — from zero-tool costumes, music, and CSS icons up to custom buddies, events, stages, and characters.
order: 10
---

> **Quick Launch:** [Open Make Mods in Mod Manager](ssf2mm://open/make-mods)

![Make Mods workshop screen](../_images/ui-make-mods.png)

**Make Mods** is your single scrollable workshop inside Mod Manager — every tool uses plain, verb-first labels, and every tool panel includes a **`?`** / **`Open Wiki ↗`** button to jump straight back to its guide.

## Choose Your Starting Project (Beginner → Advanced)

Not sure where to start? Pick your comfort level:

| Level | Project | External tools needed? | Guide |
| --- | --- | --- | --- |
| **Beginner (Zero Tools)** | Recolor a fighter, upload music, swap stage/menu backgrounds, or add boot intros | **None** — all built into SSF2 Shell | [Custom Colors](costume-recolors.md) · [My Jukebox](music-player.md) · [Stage Backgrounds](stage-backgrounds.md) · [Game Intros](game-intros.md) |
| **Beginner (Image Only)** | Customize an expansion fighter’s CSS icon or scaffold a sprite-strip Buddy | Any image editor (Paint.NET, Aseprite, GIMP, Photoshop) | [Edit CSS Icon](edit-css-icon.md) · [Create a Buddy](create-a-buddy.md) |
| **Intermediate** | Remix an Event match or import/package existing `.swf`/`.ssf` mods to share | **None** — Mod Manager bundles the compiler | [Make a New Event](add-event.md) · [Package & Share a Mod](package-mods.md) |
| **Advanced** | Clone & edit a full Character or Stage `.fla`, or write ActionScript 3 Shell mods | Adobe Animate / Flash CS6 *(or Experimental [Peptide](peptide.md))* | [Create a Character](add-character.md) · [Create a Stage](add-stage.md) · [Compile a Mod Folder](compile-mod-folder.md) |

---

## Top Toggle: `Compress data folder (.ssf)`

At the very top of **Make Mods**, you will see **`Compress data folder (.ssf)`**:
- **Checked (Default):** Keeps your SSF2 Shell `data/` folder compressed as `.ssf` files (smaller disk footprint, normal play format).
- **Unchecked:** Decompresses `data/` files into plain `.swf` files so you can inspect or edit them directly with JPEXS or Flash tools. Re-check anytime to compress them back.

---

## Every Section Inside Make Mods

### CREATE
1. **Create a character** — Clone any fighter into a plug-and-play expansion pack with `.fla`, extracted assets, `costumes.json`, `info.json`, and `announcer.mp3`. → [Create a Character](add-character.md) · [Open](ssf2mm://open/make-mods/create-character)
2. **Edit CSS icon** — Frame portraits, edit multi-line nameplates, replace `charselect.png`, and apply Beta base recolors. → [Edit CSS Icon](edit-css-icon.md) · [Open](ssf2mm://open/make-mods/edit-css-icon)
3. **Create a stage** — Clone any stage into an expansion pack with an editable `.fla` and `stagepreview.png`. → [Create a Stage](add-stage.md) · [Open](ssf2mm://open/make-mods/create-stage)
4. **Create a buddy** — Clone or scaffold a custom companion buddy folder with `icon.png`, all 8 animation strips, 3 template MP3s, and `buddy.json`. → [Create a Buddy](create-a-buddy.md)
5. **Open stage background folder** — Drop `.png`, `.jpg`, `.gif`, `.mp4`, `.flv`, or `.swf` backdrops into `expansions/stage_backgrounds/`. → [Stage Backgrounds](stage-backgrounds.md) · [Open](ssf2mm://open/make-mods/stage-background)
6. **Make a costume recolor** — Launch straight into **Custom Colors** inside SSF2 Shell. → [Custom Colors](costume-recolors.md) · [Open](ssf2mm://open/make-mods/costume-recolor)
7. **Make a new event** — Remix an Event match with custom stage, background, music, rules, and fighters. → [Make a New Event](add-event.md) · [Open](ssf2mm://open/make-mods/new-event)
8. **Compile an event** — Rebuild an existing custom event pack after editing its script *(greyed out until you have at least one custom event pack)*. → [Compile an Event](compile-event.md) · [Open](ssf2mm://open/make-mods/compile-event)

### MUSIC & MENUS
- **Manage music & stage playlists** → [My Jukebox & Stage Playlists](music-player.md) · [Open](ssf2mm://open/make-mods/music)
- **Manage game intros** → [Manage Game Intros](game-intros.md) · [Open](ssf2mm://open/make-mods/intros)
- **Edit the menu background** → [Menu Backgrounds](menu-background.md) · [Open](ssf2mm://open/make-mods/menu-background)

### IMPORT & SHARE
- **Import a character** → [Import a Character](import-character.md) · [Open](ssf2mm://open/make-mods/import-character)
- **Import a stage** → [Import a Stage](import-stage.md) · [Open](ssf2mm://open/make-mods/import-stage)
- **Import a mod pack** → [Import a Mod Pack](import-mod-pack.md) · [Open](ssf2mm://open/make-mods/import-mod-pack)
- **Edit mod info** & **Package a mod to share** → [Package & Share a Mod](package-mods.md) · [Open](ssf2mm://open/make-mods/package-mod)

### TOOLS
- **Convert a SSF2 file to FLA** → [Convert a SSF2 File to FLA](convert-to-fla.md) · [Open](ssf2mm://open/make-mods/convert-to-fla)
- **Compile a mod folder** → [Compile a Mod Folder](compile-mod-folder.md) · [Open](ssf2mm://open/make-mods/compile-mod-folder)
- **Use Pressor (compress / decompress)** → [Use Pressor](pressor.md) · [Open](ssf2mm://open/make-mods/pressor)
- **Peptide (Experimental)** → See the separate [Peptide (Experimental)](peptide.md) guide under **Experimental**.

> **Tip:** Whenever a **Make Mods** button opens an in-game SSF2 Shell screen (Custom Colors, My Jukebox, Game Intros, or Menu Background), Mod Manager automatically closes any already-open game window and relaunches straight into that screen.
