---
title: Quick-Launch & Match Presets (Configure)
summary: Complete guide to skipping menus and booting straight into Versus, Training, Classic Plus, All-Star, Events, Stadium, Arena, Vault, or Online — with stackable Special Smash modifiers, shared nametags, and Sandbag swaps.
order: 40
---

> **Quick Launch:** [Open Configure in Mod Manager](ssf2mm://open/configure)

**Configure** is Mod Manager’s power-user launch pad. Instead of clicking through the intro, Title Screen, mode menus, Character Select, and Stage Select every time you want to test a mod or jump into Training, **Configure** lets you pre-pick your exact mode, stage, rules, fighters, nametags, and even **stack multiple Special Smash modifiers at once** — then boot **SSF2 Shell** straight into the action.

> **Vanilla vs. SSF2 Shell:** Vanilla SSF2 Beta includes Versus, Training, Classic, All-Star, Events, Stadium, Arena, and single-modifier Special Smash. **Configure** (powered by Mod Manager + SSF2 Shell) adds direct menu/match skipping, **stacking multiple Special Smash modifiers simultaneously**, **Event fighter overrides**, **Sandbag character swaps**, **Classic Mode Plus**, and live **`Apply to game`** / **`Goto menu`** controls while SSF2 is already running.

---

## Step-by-Step Guide

:::steps
:::step 1. Open Configure From the Home Screen
![Annotated Mod Manager home screen highlighting the Configure tile](../_images/m-mm-home.png)
**Do this:** Click **`Configure`** (**⑥**) on the Mod Manager Home screen (or click the **Quick Launch** button above).
**You should see:** The **Configure** screen opens with **`Starting menu`**, **`Load match immediately`**, stage/rule options, and stackable **Special Smash** modifiers at the top.
:::stuck Stuck on this step?
Want to test a brand-new character or stage you just installed? Verify it is checked **`Enabled`** in [Manage Mods](manage-mods.md), then reopen **Configure** to refresh the dropdowns!
:::
:::step 2. Choose Your Starting Menu, Stage, Rules & Special Smash
![Annotated Configure top section showing Starting Menu selector, Load Match Immediately, Stage/Rules controls, and stackable Special Smash checkboxes](../_images/m-mm-configure-top.png)
**Do this:** Pick your **`Starting menu`** (**①** — e.g., **`Training`**, **`Versus`**, **`Classic`**, **`Events`**, **`Home-Run Contest`**, **`Vault`**, or **`Online`**). Check **`Load match immediately`** (**②**) to skip Character Select and Stage Select completely, pick your **Stage** and **Rules** (**③**), and optionally stack as many **Special Smash** modifiers (**④** — e.g., `Mega` + `Turbo` + `Lightning` + `Vampire`) as you want!
**You should see:** All mode-specific controls update cleanly (for example, `Peril Roulette` under `Classic`, `Override character` under `Events`, and `Override sandbag character` under `Home-Run Contest`/`Arena`).
:::stuck Stuck on this step?
Want to land on Character Select instead of jumping straight into `3… 2… 1… GO!`? Simply leave **`Load match immediately`** unchecked!
:::
:::step 3. Assign Players (`P1`–`P4`) & Shared Nametags
![Annotated Configure bottom section showing P1-P4 rows, Character/CPU/Team/Tag columns, Remember/Keep open/Fullscreen options, and Launch bar](../_images/m-mm-configure-players.png)
**Do this:** Scroll down to **Players** (**①**), set each port to **Human** or **CPU** (level `1–9`), pick any installed vanilla or expansion fighter, and pick a synced nametag from the **`Tag`** column (**②** — shares the exact same list as SSF2 Shell's in-game Controller Profiles; even CPU slots can display custom HUD names!).
**You should see:** Your player slots and nametags lock in — and you can use **`Add new…`** or **`Manage tags…`** right from the dropdown without opening the game.
:::stuck Stuck on this step?
Need to bind custom keyboard/gamepad buttons or Rumble for your nametag? Create and bind your profile in-game under **Options → `Controls`** — see [Controller Profiles, Nametags & Rumble](controls-nametags-rumble.md).
:::
:::step 4. Pick Launch Behavior (`Fullscreen`, `Remember`, `Keep open`) & Click `Launch`
![Annotated Configure bottom bar highlighting Remember, Keep open, Fullscreen, and Launch](../_images/m-mm-configure-players.png)
**Do this:** Check **`Fullscreen`** if you want SSF2 Shell to boot straight into fullscreen, check **`Keep open`** if you want to tweak settings between runs, and check **`Remember`** if you want Home's main **`Play`** button to always reuse this preset — then click **`Launch`** (**④**)!
**You should see:** **SSF2 Shell** opens directly into your chosen mode/match in seconds, bypassing intros and menus completely!
:::stuck Stuck on this step?
My main **`Play`** button keeps skipping the Title Screen! You left **`Remember`** checked — open **Configure**, **uncheck `Remember`**, and click **`Save & Close`** to restore normal Title Screen launches.
:::
:::step 5. Live-Control an Already-Running Game (`Apply to game` & `Goto menu`)
![Annotated Classic Mode difficulty screen showing Peril Roulette past Insane](../_images/m-shell-classic-plus.png)
**Do this:** While **SSF2 Shell** (`SSF2.exe`) is running, leave **Configure** open (check **`Keep open`**) to unlock **`Apply to game`** (pushes updated rules/fighters live without restarting!) and **`Goto menu`** (warps the running game straight to your chosen **Starting menu**, like **`Classic`** with **`Peril Roulette`**!).
**You should see:** Instant menu warping and rule updates without ever closing and reopening `SSF2.exe`!
:::stuck Stuck on this step?
Don't see **`Apply to game`** or **`Goto menu`**? Those two live-control buttons appear only while **SSF2 Shell** (`SSF2.exe`) is actively running. Click **`Launch`** first!
:::
:::

---

## Complete Visual Reference

### Top Section — Starting Menu, Stage, Rules & Stackable Special Smash

![Annotated Configure top section showing Starting Menu selector, Load Match Immediately, Stage/Rules controls, and stackable Special Smash checkboxes](../_images/m-mm-configure-top.png)

1. **① `Starting menu` Dropdown:** Picks exactly which screen or mode SSF2 Shell boots into:
   - **`Versus`** — Full match setup: Stage, Rules (`Hazards`, `Time`, `Stock`/`Lives`), stackable **Special Smash**, and **P1–P4** fighters.
   - **`Training`** — Stage + fighters for instant combo labbing or mod testing.
   - **`Classic`** — Pre-select Fighter, Lives, and Difficulty — including SSF2 Shell’s **`Peril Roulette`** (Classic Mode Plus).
   - **`All-Star`** — Pre-select Fighter, Lives, and Difficulty.
   - **`Events`** — Pick any vanilla or custom Event, plus **`Override character`** to play fighter-locked Events with anyone on your roster!
   - **`Break the Targets` / `Multi-Man` / `Crystal Smash` / `Race to the Finish`** — Jump straight into any Stadium mode with your chosen fighter.
   - **`Home-Run Contest` & `Arena` (Soccer / Basketball)** — Pick rules and check **`Override sandbag character`** to replace the Sandbag with any fighter in your roster!
   - **`Vault`** — Boot directly into Vault features (including **Palette Maker** for a chosen character or Vault intros).
   - **`Online`** — Boot directly to the Online menu.
2. **② `Load match immediately` Checkbox:** When checked, SSF2 Shell skips Character Select and Stage Select entirely and drops straight into the live match (`3… 2… 1… GO!`). Leave unchecked if you want to land on the mode’s menu/CSS instead.
3. **③ Stage & Match Rules:** Pick any vanilla or expansion stage, toggle stage hazards, and set Time / Stock rules.
4. **④ Stackable Special Smash Modifiers (Versus):** Check **as many modifiers at once** as you want — `Mini`, `Mega`, `Slow`, `Lightning`, `Vampire`, `Vengeance`, `Freeze`, `Egg`, `Dramatic`, `Turbo`, `Invisible`, `Metal`, `Light`, `Heavy`, and `SSF1`.

### Bottom Section — Players (P1–P4), Shared Nametags, Music & Action Bar

![Annotated Configure bottom section showing P1-P4 rows, Character/CPU/Team/Tag columns, Remember/Keep open/Fullscreen options, and Launch bar](../_images/m-mm-configure-players.png)

1. **① Player Rows (`P1`–`P4`):** Set each port to **Human** or **CPU** (with CPU level `1–9`), pick any installed vanilla or expansion fighter, and optionally assign **Team** colors.
2. **② Shared `Tag` Column:** Shares the exact same nametag list as SSF2 Shell’s in-game Controller Profiles!
   - **`(none)`** — Clears the nametag for that port.
   - **`Add new…`** — Creates a brand-new nametag and assigns it immediately.
   - **`Manage tags…`** — Deletes old nametags from the shared list.
   - *(Even CPU slots can carry a nametag to change the name displayed on their HUD box without changing their AI!)*
3. **③ Boot Intro & Music Shortcuts *(when applicable)*:**
   - **`Manage game intros…`** jumps straight into intro settings.
   - **Change Music** lets you preview tracks (`Play`/`Stop`), override in-game/menu music (`Update in-game music`, `Use as menu music`, `Manage playlist`), or lock a track with **`Use this music when launching game`** / **`Use this music everywhere`**.
4. **④ Bottom Action Bar Controls:**
   - **`Remember`** — Makes the main **`Play`** button on the Mod Manager Home screen reuse this exact Configure preset every time you launch SSF2. *(Uncheck to restore normal Title Screen launches.)*
   - **`Keep open`** — Keeps the Configure screen open after clicking **`Launch`** so you can tweak settings and relaunch fast.
   - **`Fullscreen`** — Boots SSF2 Shell directly into fullscreen.
   - **`Apply to game`** *(visible while SSF2 is running)* — Pushes your updated match/rule preset into the live game window without restarting!
   - **`Goto menu`** *(visible while SSF2 is running)* — Warps the already-running SSF2 Shell straight to your chosen **Starting menu**.
   - **`Launch`** — Saves your preset and starts SSF2 Shell immediately.
   - **`Save & Close`** — Saves settings without launching the game.

---

## More How-To Guides

### How Do I Play a Stacked Special Smash Chaos Match (e.g., Mega + Turbo + Lightning + Heavy)?

1. Open **`Configure`** and set **`Starting menu`** to **`Versus`**.
2. Check **`Load match immediately`**.
3. In the **Special Smash** checkboxes (**④**), check every modifier you want to combine — for example **`Mega`** + **`Turbo`** + **`Lightning`** + **`Vampire`**.
4. Pick your stage and set up **P1–P4** fighters below.
5. Click **`Launch`**!

### How Do I Play an Event Match with Any Fighter (or Swap the Sandbag in Home-Run Contest / Arena)?

- **Event Character Override:**
  1. Set **`Starting menu`** to **`Events`**.
  2. Choose any vanilla or custom Event from the Event dropdown.
  3. Check **`Override character`** and pick any vanilla or expansion fighter you want to use in that Event.
  4. Click **`Launch`**.
- **Sandbag Character Swap (Home-Run Contest / Soccer / Basketball):**
  1. Set **`Starting menu`** to **`Home-Run Contest`** or **`Arena`**.
  2. Check **`Override sandbag character`** and choose any fighter in your roster to stand in for the Sandbag.
  3. Click **`Launch`** and bat your chosen fighter across the stadium!

### How Do I Launch Straight into Classic Mode Plus (`Peril Roulette`)?

1. Open **`Configure`** and set **`Starting menu`** to **`Classic`**.
2. Pick your fighter, Lives, and set **Difficulty** to **`Peril Roulette`**.
3. Click **`Launch`** — SSF2 Shell jumps straight into Classic Mode Plus! *(See [Classic Mode Plus](classic-mode-plus.md) for every rule and reward.)*

### Want the Full Pro Setup Walkthrough?

Follow [Pro Setup: Profiles, Rumble, GPU Fullscreen & Auto-Recording Clips](perfect-setup-and-recording.md) to pair Configure with saved nametag profiles, GPU 2x fullscreen, and zero-OBS match recording!

:::details Troubleshooting Configure

- **My `Play` button keeps skipping the Title Screen!** You left **`Remember`** checked in Configure. Open Configure, uncheck **`Remember`**, and click **`Save & Close`**.
- **My newly downloaded character or stage isn’t in the dropdown:** Verify it is checked **`Enabled`** in [Manage Mods](manage-mods.md), then close and reopen **Configure** to refresh the roster list.
- **`Apply to game` or `Goto menu` isn’t visible:** Those two live-control buttons appear only while **SSF2 Shell** (`SSF2.exe`) is actively running. Launch the game first, then use them to warp menus or push rules live!

:::
