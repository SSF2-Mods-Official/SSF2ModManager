---
title: "Cross-Game Roster: Port RoA Stages & Buddies, Crusade Stages & v0.9b Mods"
summary: Follow-along beginner walkthrough to automatically port Rivals of Aether Workshop stages and companion buddies, convert Super Smash Bros. Crusade stages, import classic SSF2 v0.9b characters and stages, and arrange them in-game.
order: 50
---

> **Quick Launch:** [Open Download Mods](ssf2mm://open/download-mods) · [Open Import a Character](ssf2mm://open/make-mods/import-character) · [Open Import a Stage](ssf2mm://open/make-mods/import-stage) · [Open Manage Mods](ssf2mm://open/manage-mods)

### What You'll Build
A cross-game dream roster running natively inside **SSF2 Shell** — with ported **Rivals of Aether (RoA)** stages, an animated **RoA Companion Buddy** equipped on your Character Select card, converted **Super Smash Bros. Crusade (SSBC)** stages, and classic **SSF2 v0.9b** fighters and stages organized right onto Page 1 of Stage Select!

### What You Need
- **Time:** ~6 minutes
- **External tools:** **0** (all conversion, `.swf` compilation, audio wiring, and thumbnail generation happen automatically inside **SSF2 Mod Manager**!)
- **Build:** **Stable** release *(RoA, Crusade, and v0.9b porting are all built into the Stable build! Looking for **MUGEN** stage porting? That is an **Experimental** build feature — see [Porting MUGEN Stages](porting-mugen.md).)*

---

## Step-by-Step Follow-Along

:::steps
:::step 1. Port a Rivals of Aether Stage in One Click
![Annotated Download Mods filtered to RoA Stages showing 5,209+ stages and local Steam import button](../_images/m-mm-dl-roa-stages.png)
**Do this:** Open **Mod Manager → `Download Mods`**, click the top-left **Category** dropdown, select **`RoA Stages`**, search or browse, and click **`Download`** on any stage card. *(Own Rivals of Aether on Steam? Click **`Import RoA stages`** in the middle action bar to port subscribed Steam Workshop & vanilla RoA stages straight from your hard drive!)*
**You should see:** Mod Manager automatically parses the stage's terrain, platforms, background art, music, and supported GML scripts, compiles a native SSF2 `.swf`, captures `stagepreview.png`, and flips the card to **`Installed`**.
:::stuck Stuck on this step?
Clicked **`Import RoA stages`** and got an empty list? Make sure *Rivals of Aether* is installed via Steam and you have subscribed to at least one Workshop stage so Steam has downloaded it locally.
:::
:::step 2. Download a Rivals of Aether Companion Buddy
![Annotated Download Mods filtered to RoA Buddies showing Workshop buddies and local import button](../_images/m-mm-dl-roa-buddies.png)
**Do this:** Still inside **Download Mods**, switch the **Category** dropdown to **`RoA Buddies`** *(or click **`Import RoA buddies`** for local Steam Workshop buddies)*, pick a companion you like, and click **`Download`**.
**You should see:** Mod Manager converts the buddy's sprite strips into `SSF2 Shell\expansions\buddies\` and marks the card **`Installed`**.
:::stuck Stuck on this step?
Planning to share your setup with friends later? To respect Workshop creators, Mod Manager **never** bundles ported RoA files inside shared `.ssfe` or `.zip` builds — it saves lightweight creator download references (`ported-manifest.json`) so friends re-fetch directly from original creators.
:::
:::step 3. Auto-Convert a Super Smash Bros. Crusade Stage
![Annotated Download Mods filtered to Crusade Stages showing category selector, search, and Download buttons](../_images/m-mm-dl-crusade.png)
**Do this:** Switch the **Category** dropdown to **`Crusade Stages`**, search by stage name or creator (`from:AuthorName`), and click **`Download`** on any stage you want.
**You should see:** Mod Manager automatically translates Crusade's solid floors, pass-through platforms, layered backgrounds, and stage audio into a ready-to-play **SSF2 Shell** expansion stage — zero Flash editing required!
:::stuck Stuck on this step?
Want to try **MUGEN Stages** too? MUGEN stage porting lives in the **Experimental** update channel — see [Porting MUGEN Stages](porting-mugen.md) and [Experimental Update Channel](experimental-channel.md).
:::
:::step 4. Install or Import Classic SSF2 v0.9b Characters
![Annotated Import a Character dialog showing file picker, character name, CSS icon framing, and Import button](../_images/m-ui-import-character.png)
**Do this:** To grab v0.9b fighters straight from the catalog, switch **Category** to **`All`** in **Download Mods** and search `0.9b`. If you already have a classic `.ssf`, `.swf`, `.zip`, `.rar`, or `.7z` v0.9b character file on your PC, open **Make Mods → `Import a character`**, click **`Browse…`**, confirm the **Character Name**, drag/zoom the portrait preview if needed, and click **`Import`**.
**You should see:** Mod Manager detects the v0.9b format automatically, wraps it into `SSF2 Shell\expansions\characters\` for SSF2 Shell's v0.9b compatibility bridge, and confirms the install.
:::stuck Stuck on this step?
Import failed on an old `.rar` or `.zip` containing READMEs and multiple folders? Extract that archive once on your PC, locate the actual `.ssf` or `.swf` character file inside, and pick that file in **Import a character** (or drag-and-drop it onto Mod Manager).
:::
:::step 5. Import Classic SSF2 v0.9b Stages
![Annotated Import a Stage dialog showing stage file picker, stage name, preview thumbnail, and Import button](../_images/m-ui-import-stage.png)
**Do this:** Have a classic v0.9b stage file on your computer? Open **Make Mods → `Import a stage`**, click **`Browse…`** to choose your `.ssf`, `.swf`, or archive, type a clean **Stage Name**, optionally pick a crisp preview image, and click **`Import`**.
**You should see:** Your classic v0.9b stage installs cleanly into `SSF2 Shell\expansions\stages\` ready for Stage Select Page 2+.
:::stuck Stuck on this step?
Got a blurry or tiny CSS icon on an imported v0.9b character? Open **Manage Mods → `Characters`** to drag/zoom their portrait inline (or use [Edit CSS Icon](edit-css-icon.md)), and check **`Echo`** if you want to stack them inside a base fighter's slot!
:::
:::step 6. Equip Your RoA Companion Buddy on Character Select
![Step guide highlighting picking a buddy inside the 3x2 Buddy Picker grid or selecting NONE](../_images/m-step-buddy-equip.png)
**Do this:** Click **`Home`** → **`Play`** to launch **SSF2 Shell**, open **Versus** or **Training**, and on your **Human (`HMN`)** player card click the round **`+`** button at the bottom-right corner. Click your newly ported buddy inside the **3×2 Buddy Grid**!
**You should see:** Your buddy equips immediately (pick **`NONE`** anytime to unequip) and spawns beside your fighter in-match — walking, floating, or cheering along without interfering with hitboxes!
:::stuck Stuck on this step?
Don't see the round **`+`** button on a player card? Only **Human (`HMN`)** slots can equip buddies (not CPUs). Also verify at least one buddy is checked **`Enabled`** in **Manage Mods → `Buddies`**, and that **`ROA BUDDIES`** is **`ON`** inside **Options → `MOD MENU` → `TURN MODS ON/OFF`**.
:::
:::step 7. Flip to Page 2+ on Stage Select to Play Your Ported Stages
![Annotated Stage Select bottom bar showing SET STAGE BG, Page navigation arrows, and MY JUKEBOX](../_images/m-shell-sss-bar.png)
**Do this:** Advance to **Stage Select** and click **`← PAGE 1 →`** at the bottom center (or press **`SXP`**) to flip to **Page 2+**, then pick your newly ported RoA, Crusade, or v0.9b stage!
**You should see:** All of your ported stages appear with auto-captured preview thumbnails and play their converted stage music automatically *(click **`MY JUKEBOX`** or press **`F3`** anytime to customize their tracks!)*.
:::stuck Stuck on this step?
Installed a stage while SSF2 Shell was already running? Close `SSF2.exe` and click **`Play`** again so the game loads the new expansion folder. Also confirm it's checked **`Enabled`** in **Manage Mods → `Stages`**.
:::
:::step 8. Move Your Favorite Cross-Game Stages Onto Page 1
![Step guide highlighting NEXT PAGE, RESTORE, SORT | REMOVE, BACK, and ADD in Stage Select Editor](../_images/m-step-sss-sort-remove.png)
**Do this:** Open **Options → `MOD MENU` → `EDIT STAGE SELECT`** *(or click **`Open stage select editor`** inside **Manage Mods**)*. Switch the toggle to **`REMOVE`** to bench a Page 1 stage you rarely play (it stays installed!), click **`ADD`** on Page 1 to place your favorite RoA, Crusade, or v0.9b stage onto Page 1, switch back to **`SORT`** to drag it into the exact slot you want, and click **`BACK`** to save!
**You should see:** Your favorite ported stages now sit right on Page 1 every time you play — and clicking **`RESTORE`** resets Stage Select back to default anytime.
:::stuck Stuck on this step?
Making a YouTube showcase or stream with ported stages? Open **Manage Mods → `Stages`** (or **`Characters`**) and click **`Copy Credits`** in the top toolbar to copy a clean, formatted credits list of every enabled creator automatically!
:::
:::

---

## Side-by-Side: Rivals of Aether vs. Crusade Porting

:::compare Rivals of Aether (Stages & Companion Buddies) | Super Smash Bros. Crusade (Stages)
![Download Mods filtered to RoA Stages](../_images/m-mm-dl-roa-stages.png)
Browse 5,209+ Workshop stages & buddies or import locally from Steam — converts terrain, GML hazards, music, and companions automatically.
===
![Download Mods filtered to Crusade Stages](../_images/m-mm-dl-crusade.png)
Browse convertible SSBC stages directly in **`Crusade Stages`** — converts solid floors, pass-through platforms, parallax layers, and stage music in 1 click.
:::

---

### Where to Go Next
- Want to make your **own** animated companion buddy from any sprite sheet (zero coding!)? Try [Turn Any Sprite Sheet Into an In-Game Companion Buddy](make-your-first-buddy.md).
- Want to borrow a ported stage's scenic backdrop behind Battlefield or Final Destination? Follow [Put Any Wallpaper, GIF, Video, or Stage Behind Matches & Menus](custom-stage-and-menu-bg.md).
- Looking for deep-dive reference docs? See [Porting Rivals of Aether](porting-roa.md), [Porting Crusade Stages](porting-crusade.md), [Playing Legacy v0.9b Mods](playing-09b-mods.md), and *(Experimental)* [Porting MUGEN Stages](porting-mugen.md).
