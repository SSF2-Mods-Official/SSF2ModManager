---
title: Porting Rivals of Aether (Stages & Buddies)
summary: Step-by-step guide to browsing, locally importing from Steam Workshop, playing, and sharing Rivals of Aether stages and buddies in SSF2 Shell.
order: 22
---

> **Quick Launch:** [Open Download Mods in Mod Manager](ssf2mm://open/download-mods)

**SSF2 Mod Manager** can automatically port **Rivals of Aether (RoA)** Workshop stages, vanilla RoA stages, and Workshop companion **Buddies** directly into **SSF2 Shell** — parsing sprites, geometry, GML scripts, and music with zero Flash editing required.

---

## Step-by-Step Guide

:::steps
:::step 1. Open Download Mods & Pick `RoA Stages`
![Annotated Download Mods filtered to RoA Stages showing 5,209+ stages and local Steam import button](../_images/m-mm-dl-roa-stages.png)
**Do this:** Open **Mod Manager → `Download Mods`**, click the top-left **Category** dropdown (**①**), and select **`RoA Stages`**. Browse or search by stage name / `from:AuthorName`, then click **`Download`** (**③**) on any stage card.
**You should see:** Mod Manager downloads the stage, parses terrain/platforms/GML hazards, compiles a native SSF2 `.swf`, imports bundled music to My Jukebox, captures `stagepreview.png`, and marks the card **`Installed`**.
:::stuck Stuck on this step?
Already own *Rivals of Aether* on Steam and subscribed to Workshop stages? Click **`Import RoA stages`** (**②**) in the middle action bar to scan and port your local Steam Workshop + vanilla RoA stages straight from disk!
:::
:::step 2. Browse & Install a RoA Companion Buddy
![Annotated Download Mods filtered to RoA Buddies showing Workshop buddies and local import button](../_images/m-mm-dl-roa-buddies.png)
**Do this:** Switch the **Category** dropdown (**①**) to **`RoA Buddies`** *(or click **`Import RoA buddies`** for local Steam Workshop buddies)*, pick a companion buddy you like, and click **`Download`**.
**You should see:** Mod Manager converts the buddy's `config.ini` (`type="1"`) and sprite strips into `SSF2 Shell\expansions\buddies\` and flips the card to **`Installed`**.
:::stuck Stuck on this step?
`Import RoA stages` or `Import RoA buddies` came up empty? Make sure *Rivals of Aether* is installed via Steam and you have subscribed to at least one Workshop stage/buddy so Steam has downloaded it to disk.
:::
:::step 3. Open the Buddy Picker on Character Select
![Annotated Character Select highlighting the round + Buddy button on P1's card](../_images/m-shell-css.png)
**Do this:** Click **`Home`** → **`Play`** to launch **SSF2 Shell**, enter **Versus** or **Training**, and click the round **`+`** button at the bottom-right corner of any **Human (`HMN`)** player card (**③**).
**You should see:** The **3×2 Buddy Picker Grid** pops open right over your player card showing `NONE` and your installed buddies.
:::stuck Stuck on this step?
Don't see the round **`+`** button? Buddies only equip on **Human (`HMN`)** slots (not CPUs), require at least one enabled buddy in **Manage Mods → `Buddies`**, and require **`ROA BUDDIES`** to be **`ON`** inside **Options → `MOD MENU` → `TURN MODS ON/OFF`**.
:::
:::step 4. Equip Your RoA Buddy
![Annotated 3x2 Buddy Picker grid open on Character Select](../_images/m-shell-buddy-picker.png)
**Do this:** Click any buddy icon inside the **3×2 Buddy Grid** (use the page dots to flip pages if you have more than 5 buddies, or pick **`NONE`** anytime to unequip).
**You should see:** Your RoA Buddy equips immediately and will spawn beside your fighter in-match — reacting to movement, taunts, hits, ledges, and KOs without touching hitboxes!
:::stuck Stuck on this step?
Want to make your own custom buddy from any pixel-art sprite sheet? Follow [Create a Buddy](create-a-buddy.md)!
:::
:::step 5. Flip to Page 2+ on Stage Select to Play Your Ported RoA Stage
![Annotated Stage Select bottom bar showing SET STAGE BG, Page navigation arrows, and MY JUKEBOX](../_images/m-shell-sss-bar.png)
**Do this:** Advance to **Stage Select** and click **`← PAGE 1 →`** (**②**) or press **`SXP`** to flip to **Page 2+**, then pick your newly ported RoA stage!
**You should see:** Your ported stage loads with its auto-captured thumbnail, safe spawn/hazard guards, and imported stage music!
:::stuck Stuck on this step?
Want to move your favorite RoA stages onto Page 1? Open **Options → `MOD MENU` → `EDIT STAGE SELECT`** (or **Manage Mods → `Open stage select editor`**) — see [Stage Select Editor](stage-select-editor.md).
:::
:::

---

:::compare RoA Workshop Stages (5,209+ Playable Arenas) | RoA Companion Buddies (In-Match Pets)
![Download Mods filtered to RoA Stages](../_images/m-mm-dl-roa-stages.png)
Converts terrain, platforms, camera bounds, background layers, music, and supported GML hazards into `expansions\stages\`.
===
![Download Mods filtered to RoA Buddies](../_images/m-mm-dl-roa-buddies.png)
Converts Workshop companions (`type="1"` sprite strips) into `expansions\buddies\` equippable right on Character Select!
:::

---

## Complete Visual Reference

### What Gets Ported Automatically

- **RoA Stages (`RoA Stages` category + `Import RoA stages`):** Converts stage terrain, platforms, camera bounds, background layers, stage music (into your Jukebox library), and supported GML scripts/hazards (including dynamic/Dig Dug-style terrain) into a playable expansion stage under `SSF2 Shell\expansions\stages\`.
- **RoA Buddies (`RoA Buddies` category + `Import RoA buddies`):** Converts Workshop companion buddies (`config.ini` `type="1"` and sprite strips) into `SSF2 Shell\expansions\buddies\` so they follow Human players around during matches!
- **Automatic Safety Guards:** Because RoA GML scripts were written for GameMaker, Mod Manager sanitizes spawn points and guards unsupported hazards so matches stay smooth and never crash.

### Sharing Rules & the "Ported RoA Workshop Content" Prompt

To respect original Rivals of Aether Workshop creators, Mod Manager **never bundles someone else’s ported RoA files inside a shared `.ssfe` or shareable build `.zip`**:
- When you use **Make Mods → [Package a mod to share](package-mods.md)** or **`Export Shareable Build (.zip)`**, ported RoA items are saved as lightweight **creator download references** (`ported-manifest.json`).
- When a friend opens that shared build on another PC, Mod Manager displays the **Ported RoA Workshop Content** prompt so they can re-fetch those items directly from the original creators (or remove unavailable entries).

![Annotated Package a Mod bottom section showing RoA Workshop reference checkboxes and Export Shareable Build button](../_images/m-mm-make-package-2.png)

---

## More How-To Guides

### How Do I Import RoA Stages or Buddies Already Downloaded on Steam?

If you own *Rivals of Aether* on Steam and already subscribed to Workshop items:

1. Open **Download Mods**.
2. Click **`Import RoA stages`** (for Steam Workshop + vanilla RoA stages) or **`Import RoA buddies`** (for Steam Workshop buddies) in the middle action bar.
3. Mod Manager automatically scans your local Steam Workshop folder and lists every compatible item.
4. Check the stages or buddies you want to port and click **Import**.

### Want a Full Cross-Game Porting Walkthrough?

See [Cross-Game Roster: Port RoA Stages & Buddies, Crusade Stages & v0.9b Mods](port-roa-crusade-09b.md) to port RoA, Crusade, and classic v0.9b mods together in one session!

:::details Troubleshooting RoA Porting

- **`Import RoA stages` / `Import RoA buddies` came up empty:** Make sure *Rivals of Aether* is installed via Steam and you have subscribed to at least one Workshop stage/buddy so Steam has downloaded it to disk.
- **A stage’s gimmick behaves differently than in RoA:** Terrain, platforms, moving platforms, and many GML hazards are supported, while highly custom GameMaker-only scripts may be safely simplified so the match stays crash-free.
- **Want to make your own custom buddy from scratch?** See [Create a Buddy](create-a-buddy.md).

:::
