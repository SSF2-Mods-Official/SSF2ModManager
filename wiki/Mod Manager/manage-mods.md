---
title: Manage Mods
summary: Complete guide to organizing installed mods — enabling/disabling packs, stacking Echo fighters, framing CSS icons inline, editing Voice Alts, copying credits, and launching in-game editors.
order: 30
---

> **Quick Launch:** [Open Manage Mods in Mod Manager](ssf2mm://open/manage-mods)

**Manage Mods** is your control center for everything already installed inside **SSF2 Shell**. Without ever touching a file explorer or deleting mods you want to keep for later, you can toggle mods on/off, stack characters as Echo fighters, center CSS portraits with your mouse, edit Voice Alts clip-by-clip, copy formatted credits for YouTube/streams, and jump straight into SSF2 Shell’s in-game editors.

---

## Part 1: Overview & Complete Visual Breakdown

### Manage Mods Home Screen

![Annotated Manage Mods Home screen showing the three top in-game editor launchers and all nine installed content category tiles](../_images/m-mm-manage-home.png)

#### ① Top Bar — Quick-Launch In-Game Editors
Clicking any of these three buttons opens **SSF2 Shell** directly into that in-game editor *(if SSF2 is already open, Mod Manager cleanly restarts it into that editor)*:

- **`Open character select editor`** — Rearrange fighters, add benched characters, or organize CSS pages in-game. See [Character Select Editor](character-select-editor.md).
- **`Open stage select editor`** — Rearrange stages, move expansion stages onto Page 1, or hide unused stages. See [Stage Select Editor](stage-select-editor.md).
- **`Open my jukebox`** — Upload MP3s and build custom stage and menu playlists inside SSF2 Shell. See [My Jukebox & Stage Playlists](music-player.md).

#### ② Installed Content Category Tiles
Every installed mod is automatically sorted into one of nine category tiles with a live count badge:

| Tile | What Lives Here | Special Tools Inside |
| --- | --- | --- |
| **Characters** | All expansion fighters (Beta, v0.9b, clones, Echoes). | Search, Type filter, Sort, **`Copy Credits`**, **inline CSS icon drag/zoom**, and **`Echo` stacking** (`Parent` dropdown). |
| **Stages** | All expansion stages (Beta, v0.9b, Stage Builder exports, RoA/Crusade/MUGEN ports). | Search, Type filter, Sort, and **`Copy Credits`**. |
| **Voice Alts** | Alternate voice & SFX packs for fighters. | **`Edit`** button to bind costumes (`All costumes` vs `Specific costume`) and preview/replace/restore individual sound clips. |
| **Sounds** | Installed music and audio packs. | Toggle on/off, inspect folder, remove. |
| **Buddies** | Companion buddies (RoA ports and custom-made buddies). | Toggle on/off, inspect folder, remove. |
| **Events** | Custom Event matches. | Toggle on/off, inspect folder, remove. |
| **Intros** | Custom boot intro videos in `SSF2 Shell\expansions\intros\`. | Toggle on/off, inspect folder, remove. |
| **Mods** | Optional SSF2 Shell feature mods (such as **Menu Background** or **Perhaps Sandbag**). | Some cards show inline setting controls with **`Save`** / **`Save and Apply`**. |
| **Essentials** | Core built-in SSF2 Shell framework packs (Expansions loader, Mod Menu, Music Player, Palette Maker, etc.). | Read-only status list kept enabled so Shell features never break. |

---

### Inside Every Category View

#### Characters View
![Annotated Manage Mods Characters view showing Search, Type/Sort filters, Copy Credits, inline portrait framing, Echo stacking, and card actions](../_images/m-mm-manage-characters.png)

1. **① Search, Type Filter, Sort & `Copy Credits`:** Quickly filter large rosters by name/creator, filter by mod type, sort A–Z, or copy a complete formatted credits block of every **enabled** fighter to your clipboard.
2. **② Inline CSS Portrait Preview:** Hover over any fighter’s portrait to **left-click & drag** (reposition), **scroll wheel** (zoom in/out), or **double-click** (reset).
3. **③ `Enabled` & `Echo` Controls:** Check/uncheck **`Enabled`** to toggle the fighter without deleting files. Check **`Echo`** and select a **Parent** fighter to stack this character inside the parent’s Character Select slot.
4. **④ Card Action Buttons:**
   - **`Open folder`** — Opens that exact mod’s folder inside `SSF2 Shell\expansions\` in Windows Explorer.
   - **`Credits`** *(when available)* — Opens the credits popup for that mod.
   - **`Page`** / **`Share`** *(when available)* — Opens the original GameBanana/source page or copies its share link.
   - **`Remove`** — Permanently deletes the mod (asks for confirmation first).

#### Stages View
![Annotated Manage Mods Stages view showing Search, Type filter, Sort, Copy Credits, and per-stage controls](../_images/m-mm-manage-stages.png)

Works just like **Characters** — search by stage name or creator, filter by stage type (Beta, v0.9b, RoA, Crusade, MUGEN, Stage Builder), toggle **`Enabled`**, open the stage folder, copy credits, or **`Remove`**.

#### Voice Alts View
![Annotated Manage Mods Voice Alts view showing installed voice packs, Edit button, Enabled toggle, and folder/remove actions](../_images/m-mm-manage-voice-alts.png)

Shows every installed Voice Alt pack along with the **`Edit`** button (**①**) that opens the full **Edit alt** sound & costume binder.

#### Essentials View
![Annotated Manage Mods Essentials view showing core built-in SSF2 Shell framework packs](../_images/m-mm-manage-essentials.png)

Lists every core SSF2 Shell system pack powering expansions, editors, Mod Menu, Jukebox, and Palette Maker. These are intentionally locked enabled so you never accidentally disable a core Shell system — if you want to toggle individual in-game gameplay mods (like Smart CPU Recovery, Controller Rumble, or RoA Buddies), use **Options → `MOD MENU` → `TURN MODS ON/OFF`** inside SSF2 Shell instead!

---

## Part 2: Step-by-Step How-To Guides

### How Do I Disable a Mod Without Deleting It?

1. Open **Manage Mods** and click the category tile for that mod (for example, **`Characters`** or **`Stages`**).
2. Find the mod using the **Search** box if needed.
3. Uncheck the **`Enabled`** checkbox on its card.
4. Close and relaunch **SSF2 Shell** — the mod is now hidden from the game, while all of its files remain safely stored so you can re-enable it anytime with one click.

---

### How Do I Stack a Character as an Echo Fighter?

Want a second version of Goku, Mario, or Sonic to share the base character’s Character Select slot instead of taking up a separate square?

1. Open **Manage Mods → `Characters`**.
2. Locate the expansion character you want to stack (for example, *Ultra Instinct Goku*).
3. Check the **`Echo`** checkbox on their card and pick the **Parent** fighter in the dropdown right beside it.

![Zoomed step showing inline CSS portrait drag/zoom and Echo + Parent fighter controls](../_images/m-step-echo-and-icon.png)

4. Click the **Parent** dropdown right beside `Echo` and pick the fighter whose slot they should share (for example, `Goku`).
5. Launch **SSF2 Shell**, go to **Character Select**, hover over the parent fighter (`Goku`), and cycle alts to switch into your Echo fighter!
6. *To undo:* Uncheck **`Echo`** in Manage Mods and relaunch — the fighter returns to their own standalone CSS slot.

---

### How Do I Center or Zoom a Character’s CSS Portrait Without Leaving Manage Mods?

1. Open **Manage Mods → `Characters`**.
2. Move your mouse over the character’s portrait thumbnail on the left side of their card (**②** in the Characters image above).
3. **Left-click and drag** to slide the portrait into position inside the frame.
4. **Scroll your mouse wheel** up/down while hovering to zoom in or out.
5. **Double-click** the portrait anytime to snap back to default framing.
6. Changes save automatically to `assets/select.png`! *(Need to replace the image, flip it horizontally, or change the nameplate text? Open [Edit CSS Icon](edit-css-icon.md).)*

---

### How Do I Bind a Voice Alt to a Specific Costume or Swap Individual Voice Clips?

1. Open **Manage Mods → `Voice Alts`**.
2. Click **`Edit`** (**①** in the Voice Alts image above) on the voice pack you want to customize to open the **Edit alt** window.

![Annotated Edit alt window showing Name, All costumes vs Specific costume, Sounds Preview/Replace/Restore, Original vs Current playback, and Save](../_images/m-mm-edit-alt.png)

3. In the **Edit alt** window, choose **Scope**:
   - **`All costumes`** — The voice pack plays on every costume for that character.
   - **`Specific costume`** — Enter the costume index (`-1` = default base costume, `0`, `1`, `2`… = alt costumes) OR click **`Pick in game…`** to select the exact costume visually inside SSF2 Shell. *(Pressing Jump on CSS still cycles the alt and picks its costume; picking that costume normally also activates the voice.)*
4. Under **Sounds**, pick any voice clip from the dropdown:
   - Click **`Preview`** to hear it, and compare **`Original`** vs. **`Current`** side-by-side.
   - Click **`Replace…`** to swap that single clip with your own audio file.
   - Click **`Restore`** (one clip) or **`Restore all`** (entire pack) anytime to revert.
5. Save and relaunch **SSF2 Shell**.

---

### How Do I Copy Credits for All My Installed Mods (YouTube / Streams / Modpacks)?

1. Open **Manage Mods → `Characters`** (or **`Stages`**).
2. Click **`Copy Credits`** in the top toolbar (**①** in the Characters/Stages images above).
3. Paste (`Ctrl + V`) straight into your YouTube description, Twitch panel, or Discord post — Mod Manager automatically generates a clean, credit-complete list of every **enabled** mod in that section along with creator names and links.

:::details Troubleshooting Manage Mods

- **I unchecked `Enabled`, why is the mod still showing in SSF2?** SSF2 Shell loads enabled packs when the game starts. Close `SSF2.exe` and relaunch for enable/disable or Echo changes to take effect.
- **Why can’t I uncheck items in `Essentials`?** Essentials holds core SSF2 Shell infrastructure. To toggle optional gameplay features (Smart CPU Recovery, GPU Upscaler, RoA Buddies, Controller Rumble, Stadium TV, Game Log), open **Options → `MOD MENU` → `TURN MODS ON/OFF`** inside SSF2 Shell.
- **I clicked `Remove` by accident — can I get the mod back?** `Remove` deletes the mod folder from `SSF2 Shell\expansions\`. If you downloaded it from **Download Mods**, just search for it there and click **`Download`** again.

:::
