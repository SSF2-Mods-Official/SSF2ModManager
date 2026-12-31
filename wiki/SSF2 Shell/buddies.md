---
title: In-Game Buddies (RoA & Custom Companions)
summary: Follow-along walkthrough and reference to downloading, equipping, and playing with animated companion Buddies in SSF2 Shell — from Download Mods to the 3x2 Buddy Picker on Character Select.
order: 87
---

> **Quick Launch:** [Open Download Mods (RoA Buddies)](ssf2mm://open/download-mods) · [Open Make Mods (Create a Buddy)](ssf2mm://open/make-mods)

**In-Game Buddies** are animated companion characters — ported from *Rivals of Aether* Steam Workshop or built from scratch in **Make Mods** — that spawn beside Human players during matches and react dynamically to movement, jumping, taunts, getting hit, grabbing ledges, and KOs! *(Buddies are purely visual companions and never interfere with hitboxes or competitive gameplay.)*

---

## Step-by-Step Guide

:::steps

:::step 1. Browse & Download `RoA Buddies` in Download Mods
![Annotated Download Mods filtered to RoA Buddies showing category dropdown, Import RoA buddies button, and one-click Download cards](../_images/m-mm-dl-roa-buddies.png)

**Do this:** Click **[Open Download Mods](ssf2mm://open/download-mods)**, switch the **Category** dropdown (**①**) to **`RoA Buddies`**, and click **`Download`** on any buddy you like! *(Own *Rivals of Aether* on Steam? You can also click **`Import RoA buddies`** to import your local Workshop subscriptions — see [Porting Rivals of Aether](porting-roa.md).)*

**You should see:** Mod Manager downloads and installs the buddy straight into `SSF2 Shell\expansions\buddies\` and updates its card to **`Installed`**.

:::stuck Want to turn your own sprite sheet or pixel art into a custom buddy?
Follow our zero-code walkthrough in [Create a Buddy](create-a-buddy.md)!
:::

:::step 2. Open Character Select & Click the Round `+` Button on Your Player Card
![Annotated Character Select Screen highlighting the round + Buddy button at the bottom-right of P1's card](../_images/m-shell-css.png)

**Do this:** Launch **SSF2 Shell**, go to **Versus** or **Training → Character Select**, and click the round **`+`** button (**③**) at the bottom-right corner of your **Human (`HMN`)** player card (or move your CSS hand over **`+`** and press Attack)!

**You should see:** The **3×2 Buddy Picker Grid** pops open cleanly right over your player card showing **`NONE`**, all your enabled buddies, and page dots if you have more than 5 installed.

:::stuck I don’t see the round `+` button on a player card!
Check three quick things:
1. Only **Human (`HMN`)** slots show the `+` button (CPU slots don’t equip buddies).
2. Open **Manage Mods → `Buddies`** to verify at least one buddy is installed and checked **`Enabled`**.
3. Open **Options → `MOD MENU` → `TURN MODS ON/OFF`** to verify **`ROA BUDDIES`** is **`ON`**.
:::

:::step 3. Pick Your Buddy Inside the 3×2 Buddy Picker Grid
![Step guide highlighting picking a buddy inside the 3x2 Buddy Picker grid or selecting NONE](../_images/m-step-buddy-equip.png)

**Do this:** Click any installed buddy tile with your mouse or gamepad to equip it — flip page dots (**③**) if you have lots of buddies! *(Click **`NONE`** (**①**) anytime to unequip your companion.)*

**You should see:** Your chosen companion locks onto your player card and closes the picker cleanly!

:::stuck Do Buddies ever get in the way of hitboxes or attacks?
Never! Buddies are 100% visual companions — Ground Buddies walk/hop safely without falling into blastzones, Floating Buddies glide beside you even off-stage, and Background Buddies cheer from the stage backdrop!
:::

:::step 4. Pick Your Fighter & Stage — Watch Your Buddy React Live!
![Annotated 3x2 Buddy Picker grid open over P1's card showing NONE, installed buddies, and page dots](../_images/m-shell-buddy-picker.png)

**Do this:** Pick your fighter and stage and jump into the match! Taunt, double-jump, grab ledges, and land KOs to see all of your buddy’s custom reactions.

**You should see:** Your companion spawns beside you immediately and mirrors the flow of the fight across idle, walk, jump, hit, taunt, win, and lose animations!

:::stuck How do I disable a single buddy or turn off Buddies completely?
Uncheck **`Enabled`** (or click **`Remove`**) under **Manage Mods → `Buddies`** for a single buddy, or switch **`ROA BUDDIES`** to **`OFF`** inside **Options → `MOD MENU` → `TURN MODS ON/OFF`** to hide the feature completely.
:::

:::

---

## Complete Visual Reference

### Three Buddy Movement Styles

| Movement Style | How the Buddy Behaves In-Match |
| --- | --- |
| **Ground Buddy** | Walks and hops along stage terrain to keep up with your fighter while smartly avoiding walking off into the blastzone. |
| **Floating Buddy** | Hovers and flies smoothly behind your fighter anywhere on stage, even off-stage during recoveries! |
| **Background Buddy** | Animates right inside the stage backdrop to cheer you on from behind the action. |

---

### The In-Game 3×2 Buddy Picker

![Annotated 3x2 Buddy Picker grid open over P1's card showing NONE, installed buddies, and page dots](../_images/m-shell-buddy-picker.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`NONE` Slot** | Unequips your current buddy so you play without a companion. |
| **②** | **Installed Buddy Tiles (3×2 Grid)** | Displays every enabled buddy from `SSF2 Shell\expansions\buddies\`. Click any buddy with your mouse or gamepad to equip it immediately! |
| **③** | **Page Indicators / Arrows** | Flip through additional pages when you have more than 5 buddies installed. |

---

## More How-To Guides

- **Make your own custom buddy from any pixel-art sprite strip (zero coding!):** [Create a Buddy](create-a-buddy.md)
- **Port Rivals of Aether Stages, Crusade Stages & v0.9b Mods too:** [Port Rivals of Aether, Crusade & Classic v0.9b Mods](port-roa-crusade-09b.md)

:::details Troubleshooting In-Game Buddies

- **I don’t see the round `+` button on a player card:**
  1. Only **Human (`HMN`)** slots can equip buddies (CPU slots don’t show the `+` button).
  2. Check **Manage Mods → `Buddies`** to confirm at least one buddy is installed and checked **`Enabled`**.
  3. Check **Options → `MOD MENU` → `TURN MODS ON/OFF`** to confirm **`ROA BUDDIES`** is **`ON`**.
- **Want to make a custom buddy out of your own character or pet sprite?** Follow our full walkthrough in [Create a Buddy](create-a-buddy.md)!

:::
