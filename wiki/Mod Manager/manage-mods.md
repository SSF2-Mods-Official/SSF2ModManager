---
title: Manage Mods
summary: Complete guide to organizing installed mods — enabling/disabling packs, stacking Echo fighters, framing CSS icons inline, editing Voice Alts, copying credits, and launching in-game editors.
order: 30
---

> **Quick Launch:** [Open Manage Mods in Mod Manager](ssf2mm://open/manage-mods)

**Manage Mods** is your control center for everything already installed inside **SSF2 Shell**. Without ever touching File Explorer or deleting mods you want to keep for later, you can toggle mods on/off, stack characters as Echo fighters, center CSS portraits with your mouse, edit Voice Alts clip-by-clip, copy formatted credits for YouTube/streams, and jump straight into SSF2 Shell’s in-game editors.

---

## Step-by-Step Guide

:::steps
:::step 1. Open Manage Mods & Pick a Content Category
![Annotated Manage Mods Home screen showing the three top in-game editor launchers and all nine installed content category tiles](../_images/m-mm-manage-home.png)
**Do this:** Click **`Manage Mods`** on the Mod Manager Home screen (or click the **Quick Launch** button above). Click any of the nine category tiles (**②** — e.g., **`Characters`**, **`Stages`**, **`Voice Alts`**, **`Buddies`**) to organize installed mods, or use the top bar (**①**) to jump straight into an in-game editor.
**You should see:** Live count badges on every installed category tile, plus one-click launchers for **`Open character select editor`**, **`Open stage select editor`**, and **`Open my jukebox`**.
:::stuck Stuck on this step?
If **SSF2 Shell** is already open when you click one of the three top in-game editor launchers, Mod Manager cleanly restarts SSF2 straight into that editor for you!
:::
:::step 2. Toggle Any Mod On/Off Without Deleting Its Files
![Annotated Manage Mods Characters view showing Search, Type/Sort filters, Copy Credits, inline portrait framing, Echo stacking, and card actions](../_images/m-mm-manage-characters.png)
**Do this:** Open **`Characters`** (or **`Stages`** / **`Buddies`** / **`Events`**), find a mod using the **Search** box (**①**), and uncheck **`Enabled`** (**③**) to hide it temporarily — or check **`Enabled`** again whenever you want it back. *(Click **`Remove`** only if you want to permanently delete its files.)*
**You should see:** The mod stays safely preserved inside `SSF2 Shell\expansions\` so you can flip it back on anytime in one click.
:::stuck Stuck on this step?
Unchecked **`Enabled`**, why is the mod still showing in-game? **SSF2 Shell** loads enabled expansion folders at startup — close `SSF2.exe` and click **`Play`** again for changes to take effect.
:::
:::step 3. Center or Zoom Any Character's CSS Icon Inline
![Looping animation of CSS icon pan, scroll-zoom, double-space two-line nameplate, and Save CSS icon workflow](../_images/w-mod-workflow-loop.webp)
**Do this:** Inside **Manage Mods → `Characters`**, hover your mouse directly over any fighter's portrait thumbnail on the left of their card (**②**): **left-click & drag** to slide them into position, **scroll your mouse wheel** to zoom in/out, or **double-click** to snap back to default framing!
**You should see:** Your framing saves automatically straight to `assets/select.png`! *(Need custom PNG art, horizontal flip, or a two-line nameplate? Open [Edit CSS Icon](edit-css-icon.md).)*
:::stuck Stuck on this step?
Need pixel-by-pixel control or want to swap the large bust portrait (`charselect.png`) too? Open **Make Mods → `Edit CSS icon`** for 1px `Shift` nudging and full nameplate controls!
:::
:::step 4. Stack Duplicate Variants as Echo Fighters
![Zoomed step showing inline CSS portrait drag/zoom and Echo + Parent fighter controls](../_images/m-step-echo-and-icon.png)
**Do this:** Find an expansion variant (for example, *Ultra Instinct Goku* or *Super Sonic*), check the **`Echo`** checkbox on their card, and select the base fighter (`Goku`) in the **`Parent`** dropdown right beside it.
**You should see:** Next time you launch **SSF2 Shell**, hovering over the parent fighter on Character Select and cycling alts switches right into your Echo fighter without eating a separate CSS square!
:::stuck Stuck on this step?
Want to separate an Echo back into its own Character Select slot? Just uncheck **`Echo`** in **Manage Mods → `Characters`** and relaunch **SSF2 Shell**.
:::
:::step 5. Customize Voice Alts Clip-by-Clip (Optional)
![Annotated Edit alt window showing Name, All costumes vs Specific costume, Sounds Preview/Replace/Restore, Original vs Current playback, and Save](../_images/m-mm-edit-alt.png)
**Do this:** Open **Manage Mods → `Voice Alts`** and click **`Edit`** on any voice pack. Choose **`All costumes`** or **`Specific costume`** (use index `-1`/`0`/`1`… or **`Pick in game…`**), preview or **`Replace…`** individual voice clips under **Sounds**, compare **`Original`** vs. **`Current`**, and save.
**You should see:** Your customized voice pack plays automatically for the exact costume(s) you bound!
:::stuck Stuck on this step?
Swapped a clip by mistake? Click **`Restore`** for that single clip or **`Restore all`** to revert the entire voice pack back to its original files anytime.
:::
:::step 6. Copy Formatted Credits for Videos, Streams, or Modpacks
![Annotated Manage Mods Stages view showing Search, Type filter, Sort, Copy Credits, and per-stage controls](../_images/m-mm-manage-stages.png)
**Do this:** Inside **Manage Mods → `Characters`** or **`Stages`**, click **`Copy Credits`** in the top toolbar (**①**), then press **`Ctrl + V`** into your YouTube description, Twitch panel, or Discord post.
**You should see:** A clean, complete credits list of every **enabled** mod in that section with creator names and source links!
:::stuck Stuck on this step?
Looking to toggle built-in SSF2 Shell gameplay modules (like Smart CPU Recovery, Controller Rumble, Stadium TV, or RoA Buddies)? Those live inside the game under **Options → `MOD MENU` → `TURN MODS ON/OFF`** — remember: Mod Menu opens only from **Options**, never `F1`!
:::
:::

---

:::compare Before: Unframed, Off-Center CSS Icon | After: Crisp Centered Icon & Two-Line Nameplate
![Off-center cropped CSS icon with cramped nameplate text](../_images/w-cmp-css-bad.png)
Raw downloaded characters sometimes show tiny crops or squeezed single-line names on Character Select.
===
![Crisp centered Sonic CSS icon with two-line ALL-STAR SONIC nameplate](../_images/w-cmp-css-good.png)
Pan/zoom inline right inside **Manage Mods → `Characters`** — or polish nameplates in [Edit CSS Icon](edit-css-icon.md)!
:::

---

## Complete Visual Reference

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

## More How-To Guides

### How Do I Bind a Voice Alt to a Specific Costume or Swap Individual Voice Clips?

1. Open **Manage Mods → `Voice Alts`**.
2. Click **`Edit`** on the voice pack you want to customize to open the **Edit alt** window.
3. Choose **Scope**:
   - **`All costumes`** — The voice pack plays on every costume for that character.
   - **`Specific costume`** — Enter the costume index (`-1` = default base costume, `0`, `1`, `2`… = alt costumes) OR click **`Pick in game…`** to select the exact costume visually inside SSF2 Shell. *(Pressing Jump on CSS still cycles the alt and picks its costume; picking that costume normally also activates the voice.)*
4. Under **Sounds**, pick any voice clip from the dropdown:
   - Click **`Preview`** to hear it, and compare **`Original`** vs. **`Current`** side-by-side.
   - Click **`Replace…`** to swap that single clip with your own audio file.
   - Click **`Restore`** (one clip) or **`Restore all`** (entire pack) anytime to revert.
5. Save and relaunch **SSF2 Shell**.

### Want a Full Zero-to-Modded Setup Walkthrough?

Follow [Zero to Modded SSF2: Download, Fix Icons & Stack Echoes](first-mod-pack.md) to go from downloading a batch of mods to framing icons and stacking Echoes end-to-end!

:::details Troubleshooting Manage Mods

- **I unchecked `Enabled`, why is the mod still showing in SSF2?** SSF2 Shell loads enabled packs when the game starts. Close `SSF2.exe` and relaunch for enable/disable or Echo changes to take effect.
- **Why can’t I uncheck items in `Essentials`?** Essentials holds core SSF2 Shell infrastructure. To toggle optional gameplay features (Smart CPU Recovery, GPU Upscaler, RoA Buddies, Controller Rumble, Stadium TV, Game Log), open **Options → `MOD MENU` → `TURN MODS ON/OFF`** inside SSF2 Shell.
- **I clicked `Remove` by accident — can I get the mod back?** `Remove` deletes the mod folder from `SSF2 Shell\expansions\`. If you downloaded it from **Download Mods**, just search for it there and click **`Download`** again.

:::
