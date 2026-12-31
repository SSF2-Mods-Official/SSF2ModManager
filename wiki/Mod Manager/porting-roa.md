---
title: Porting Rivals of Aether (Stages & Buddies)
summary: Step-by-step guide to browsing, locally importing from Steam Workshop, playing, and sharing Rivals of Aether stages and buddies in SSF2 Shell.
order: 22
---

> **Quick Launch:** [Open Download Mods in Mod Manager](ssf2mm://open/download-mods)

**SSF2 Mod Manager** can automatically port **Rivals of Aether (RoA)** Workshop stages, vanilla RoA stages, and Workshop companion **Buddies** directly into **SSF2 Shell** — parsing sprites, geometry, GML scripts, and music with zero Flash editing required.

---

## Part 1: Overview & How RoA Porting Works

### What Gets Ported Automatically
- **RoA Stages (`RoA Stages` category + `Import RoA stages`):** Converts stage terrain, platforms, camera bounds, background layers, stage music (into your Jukebox library), and supported GML scripts/hazards (including dynamic/Dig Dug-style terrain) into a playable expansion stage under `SSF2 Shell\expansions\stages\`.
- **RoA Buddies (`RoA Buddies` category + `Import RoA buddies`):** Converts Workshop companion buddies (`config.ini` `type="1"` and sprite strips) into `SSF2 Shell\expansions\buddies\` so they follow Human players around during matches!
- **Automatic Safety Guards:** Because RoA GML scripts were written for GameMaker, Mod Manager sanitizes spawn points and guards unsupported hazards so matches stay smooth and never crash.

![Annotated Download Mods filtered to RoA Stages showing 5,209+ stages and local Steam import button](../_images/m-mm-dl-roa-stages.png)

![Annotated Download Mods filtered to RoA Buddies showing Workshop buddies and local import button](../_images/m-mm-dl-roa-buddies.png)

### Sharing Rules & the "Ported RoA Workshop Content" Prompt
To respect original Rivals of Aether Workshop creators, Mod Manager **never bundles someone else’s ported RoA files inside a shared `.ssfe` or shareable build `.zip`**:
- When you use **Make Mods → [Package a mod to share](package-mods.md)** or **`Export Shareable Build (.zip)`**, ported RoA items are saved as lightweight **creator download references** (`ported-manifest.json`).
- When a friend opens that shared build on another PC, Mod Manager displays the **Ported RoA Workshop Content** prompt so they can re-fetch those items directly from the original creators (or remove unavailable entries).

![Annotated Package a Mod bottom section showing RoA Workshop reference checkboxes and Export Shareable Build button](../_images/m-mm-make-package-2.png)

---

## Part 2: Step-by-Step How-To Guides

### How Do I Browse & Install a RoA Stage Inside Mod Manager?

1. Open **Download Mods** from the Home screen.
2. Click the **Category** dropdown (**①** in the first image above) and select **`RoA Stages`**.
3. Browse or type a stage name into the **Search** box (you can also filter by creator with `from:AuthorName`).
4. Click **`Download`** (**③**) on the stage card.
5. Wait while Mod Manager downloads, parses the RoA stage, compiles the SSF2 stage `.swf`, imports audio, and captures `stagepreview.png`.
6. Click **`Home`** → **`Play`**, go to **Stage Select**, and flip to **Page 2+** (`← PAGE 1 →`) to pick your newly ported stage!

---

### How Do I Browse & Equip a RoA Buddy?

1. Open **Download Mods**, switch **Category** to **`RoA Buddies`** (**①** in the second image above), and click **`Download`** on any buddy you like.
2. Launch **SSF2 Shell** and go to **Character Select**.
3. On any **Human (`HMN`)** player card, click the round **`+`** button at the bottom-right of the card (**③** below).

![Annotated Character Select highlighting the round + Buddy button on P1's card](../_images/m-shell-css.png)

4. The **3×2 Buddy Grid** opens right over your player card — click any buddy icon to equip it (click page dots to see more, or pick **`NONE`** to unequip).

![Annotated 3x2 Buddy Picker grid open on Character Select](../_images/m-shell-buddy-picker.png)

5. Start your match — your RoA Buddy spawns beside your fighter and reacts to movement, taunts, hits, ledges, and KOs!

---

### How Do I Import RoA Stages or Buddies Already Downloaded on Steam?

If you own *Rivals of Aether* on Steam and already subscribed to Workshop items:

1. Open **Download Mods**.
2. Click **`Import RoA stages`** (for Steam Workshop + vanilla RoA stages) or **`Import RoA buddies`** (for Steam Workshop buddies) in the middle action bar (**②** above).
3. Mod Manager automatically scans your local Steam Workshop folder and lists every compatible item.
4. Check the stages or buddies you want to port and click **Import**.

:::details Troubleshooting RoA Porting

- **`Import RoA stages` / `Import RoA buddies` came up empty:** Make sure *Rivals of Aether* is installed via Steam and you have subscribed to at least one Workshop stage/buddy so Steam has downloaded it to disk.
- **A stage’s gimmick behaves differently than in RoA:** Terrain, platforms, moving platforms, and many GML hazards are supported, while highly custom GameMaker-only scripts may be safely simplified so the match stays crash-free.
- **Want to make your own custom buddy from scratch?** See [Create a Buddy](create-a-buddy.md).

:::
