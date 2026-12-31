---
title: Manage Mods
summary: Enable or disable mods, stack Echo fighters, frame CSS icons inline, edit Voice Alts, copy credits, and launch in-game editors.
order: 30
---

> **Quick Launch:** [Open Manage Mods in Mod Manager](ssf2mm://open/manage-mods)

**Manage Mods** is your central organizer for everything installed in **SSF2 Shell** — turning mods on or off without deleting them, stacking Echo fighters, tweaking character icons, editing Voice Alts, copying credits, and jumping straight into SSF2 Shell's in-game editors.

## Quick Start

1. Open **Manage Mods** from the home screen.
2. Click one of the **3 top buttons** to launch directly into an in-game editor — **or** click any **category tile** (Characters, Stages, Voice Alts, etc.) to manage installed items.
3. Uncheck **Enabled** to disable a mod (changes apply next time SSF2 Shell starts), or click **Remove** to delete it.

---

## Screen Overview

![Annotated Manage Mods screen](../_images/ui-manage-mods-annotated.png)

### ① Quick-Open In-Game Editors (Top Row)

Clicking any of these three buttons launches SSF2 Shell straight into that editor *(closing and relaunching SSF2 automatically if it was already open)*:

- **`Open character select editor`** — Rearrange fighters, add benched characters, or manage CSS pages in-game. See [Character Select & Stage Select Editors](roster-editors.md).
- **`Open stage select editor`** — Rearrange stages, add/remove stages from the grid, or manage pages in-game. See [Character Select & Stage Select Editors](roster-editors.md).
- **`Open my jukebox`** — Upload MP3 songs and edit stage/menu playlists inside SSF2 Shell. See [My Jukebox & Stage Playlists](music-player.md).

### ② Installed Content Categories

Every installed pack is sorted into its own tile with a live item count:

| Category | What lives here |
| --- | --- |
| **Characters** | Expansion fighters (Beta, 0.9b, clones, and Echo fighters). Includes search, type filter, sort, inline CSS icon drag/zoom, and Echo stacking. |
| **Stages** | Expansion stages (Beta, 0.9b, Stage Builder exports, Crusade/MUGEN/RoA ports). Includes search, type filter, and sort. |
| **Voice Alts** | Alternate voice/SFX packs for fighters. Includes an **`Edit`** button to customize costume binding and individual voice clips. |
| **Sounds** | Installed music/sound packs. |
| **Buddies** | Companion buddies (ground, floating, or background). |
| **Events** | Custom Event matches. |
| **Intros** | Custom boot intro videos in `expansions/intros/`. |
| **Mods** | Optional SSF2 Shell mods you can toggle on/off (such as **Menu Background** or **Perhaps Sandbag**). Some cards include inline settings controls with **`Save`** / **`Save and Apply`**. |
| **Essentials** | Core built-in SSF2 Shell packs kept enabled so Shell features work reliably. |

---

## Search, Filter, Sort & Copy Credits

Inside **Characters** and **Stages**, a toolbar appears at the top of the list:

- **Search box:** Instantly filter by character/stage name or creator.
- **Type dropdown:** Filter by `All types` or a specific mod origin/type.
- **Sort dropdown:** Sort alphabetically (`A-Z`, etc.).
- **`Copy Credits` button:** Copies a cleanly formatted credits list of every **enabled** mod in that section (with creator names and links) straight to your clipboard — ideal for YouTube descriptions, streams, and modpacks.

## What Every Button on a Mod Card Does

| Control | What it does |
| --- | --- |
| **`Enabled`** checkbox | Turns the mod on or off without deleting its files. |
| **`Echo`** checkbox + **Parent dropdown** *(Characters)* | Check **Echo** and pick a parent fighter to stack this expansion character inside the parent's CSS slot instead of giving it a separate slot. Uncheck to give it its own CSS slot again. |
| **`Edit`** *(Voice Alts)* | Opens the **Edit alt** window (see below) to bind the voice pack to All costumes or a Specific costume and preview/replace/restore individual sound clips. |
| **`Open folder`** | Opens that mod’s exact folder inside `SSF2 Shell\expansions\` in File Explorer. |
| **`Credits`** *(when available)* | Opens the mod’s credits window so you can view and copy formatted credits for GameBanana or YouTube. |
| **`Page`** / **`Share`** *(when available)* | Opens the mod’s original web page, or copies its link to your clipboard. |
| **`Remove`** | Permanently deletes that installed mod from your SSF2 Shell folder (with confirmation). |

---

## Inline CSS Icon Drag & Zoom (Characters)

You can adjust any expansion fighter’s CSS icon right inside **Manage Mods → Characters** without opening another tool:

1. Hover your mouse over the character’s preview icon on the left of their card.
2. **Left-click & drag** to reposition the portrait inside the CSS mask.
3. **Scroll the mouse wheel** while hovering to zoom in or out.
4. **Double-click** the icon to reset framing back to default.

Changes save automatically to `assets/select.png`. For custom nameplate text, line breaks, replacing the PNG portrait, horizontal flip, or Beta base recolor, use [Edit CSS Icon](edit-css-icon.md).

## Editing Voice Alts (`Voice Alts → Edit`)

Clicking **`Edit`** on any entry in **Voice Alts** opens the **Edit alt** editor:

- **Scope:** Choose **`All costumes`** or **`Specific costume`**.
  - When **`Specific costume`** is selected, enter the costume index (`-1` = base) or click **`Pick in game…`** to pick the costume directly inside SSF2 Shell. *(Pressing Jump on CSS still cycles the alt and picks its costume; choosing that costume alone also applies the voice.)*
- **Sounds:** Pick any sound clip from the dropdown to **`Preview`**, compare **`Original`** vs. **`Current`** playback side-by-side, **`Replace…`** individual clips, or click **`Restore`** / **`Restore all`**.

:::details Troubleshooting Manage Mods

- **I unchecked a mod, why is it still in the game?** Close and relaunch SSF2 Shell — enabling or disabling packs takes effect on the next game launch.
- **I stacked a character as an Echo, how do I switch to it on CSS?** Hover over the parent fighter on Character Select and press the costume/alt cycle button (or Jump for voice/alt slots) to cycle into the stacked Echo fighter.
- **Why can’t I disable items under `Essentials`?** Core SSF2 Shell features (Expansions loader, Menu Editor, Mod Menu, Music Player, Palette Maker, etc.) live in Essentials so you can’t accidentally break the Shell UI. Optional mods like **Menu Background** and **Perhaps Sandbag** live under **Mods** so you can freely toggle them.

:::
