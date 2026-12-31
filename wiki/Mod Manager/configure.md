---
title: Quick-Launch & Match Presets (Configure)
summary: Skip the menus and launch directly into Versus, Training, Classic Plus, All-Star, Events, Stadium, Arena, Vault, or Online — with custom rules, Special Smash stacking, and Sandbag swaps.
order: 40
---

> **Quick Launch:** [Open Configure in Mod Manager](ssf2mm://open/configure)

![Configure launch presets screen](../_images/ui-configure.png)

**Configure** lets you skip past the title screen and boot **SSF2 Shell** straight into a specific menu or pre-built match. It is great for instant Training labbing, testing newly installed characters/stages, running stacked Special Smash Chaos matches, or swapping the Sandbag in Stadium/Arena.

## Quick Start

1. Click **Configure** on the Mod Manager home screen.
2. Pick a destination in **Starting menu** (for example, `Versus`, `Training`, `Classic`, `Events`, or `Arena`).
3. Configure your stage, rules, and fighters — check **`Load match immediately`** if you want to skip Character Select and jump straight into gameplay.
4. Click **`Launch`**!

---

## Supported Starting Menus & What Each One Unlocks

| Starting Menu | What you can pre-configure |
| --- | --- |
| **Versus** | Stage, Rules (`Hazards`, `Time`, `Stock` / `Lives`), **stackable Special Smash** modifiers, and **P1–P4** (Character, `Human` vs `CPU` level, `Team`, and `Tag`). |
| **Training** | Stage and fighters — ideal for fast labbing or testing newly imported mods. |
| **Classic** | Fighter, Lives, and Difficulty — including SSF2 Shell’s **Classic Plus** (Peril Roulette) difficulty. |
| **All-Star** | Fighter, Lives, and Difficulty. |
| **Events** | Pick any vanilla or custom Event. For events that lock your fighter, check **`Override character`** to play that event with any fighter you want! |
| **Break the Targets** / **Multi-Man** / **Crystal Smash** / **Race to the Finish** | Jump straight into any Stadium mode with your fighter pre-selected. |
| **Home-Run Contest** & **Arena** *(Soccer / Basketball)* | Pick the mode, score/time rules, and check **`Override sandbag character`** to replace the Sandbag with any fighter in your roster! |
| **Vault** | Jump straight into Vault actions (such as **Vault intro** or **Palette Maker** for a chosen character). |
| **Online** | Boot straight to the Online menu. |

> **Vanilla vs. SSF2 Shell:** Vanilla SSF2 Beta already includes Versus, Training, Classic, All-Star, Events, Stadium, Arena, and Special Smash. **Configure** (powered by Mod Manager + SSF2 Shell) adds direct menu/match skipping, **stacking multiple Special Smash modifiers at once**, **Event fighter overrides**, **Sandbag character swaps**, and **Classic Plus**.

---

## Key Features Inside Configure

### Load Match Immediately
Checking **`Load match immediately`** skips Character Select and Stage Select completely and boots straight into the active match with your chosen fighters, stage, and rules.

### Stackable Special Smash Modifiers (Versus)
In **Versus**, you can check **as many Special Smash modifiers at once** as you want:
`Mini`, `Mega`, `Slow`, `Lightning`, `Vampire`, `Vengeance`, `Freeze`, `Egg`, `Dramatic`, `Turbo`, `Invisible`, `Metal`, `Light`, `Heavy`, and `SSF1`.

### Shared Nametags (`Tag` Column)
Each player row has a **`Tag`** dropdown that shares the exact same nametag list as in-game Controller Profiles:
- **`(none)`** clears the tag for that slot.
- **`Add new…`** creates a new nametag and selects it.
- **`Manage tags…`** deletes tags from the shared list.
- *(CPUs can hold a nametag too — it sets the display name on their HUD/box without changing their AI.)*

### Boot Intro & Music Shortcuts
- **Boot intro:** Shows a quick shortcut button **`Manage game intros…`** that jumps straight to intro setup.
- **Change Music** *(when shown)*: Preview songs (`Play`/`Stop`), override in-game or menu music (`Update in-game music`, `Use as menu music`, `Manage playlist`), or check **`Use this music when launching game`** / **`Use this music everywhere`**.

---

## Bottom Bar Controls

| Control | What it does |
| --- | --- |
| **`Remember`** | Makes the main **`Play`** button on the home screen reuse this Configure preset every time you launch SSF2. *(Uncheck to go back to normal Title Screen launches.)* |
| **`Keep open`** | Leaves the Configure page open after clicking Launch so you can tweak and relaunch quickly. |
| **`Fullscreen`** | Starts SSF2 Shell directly in fullscreen mode. |
| **`Apply to game`** *(visible while SSF2 is running)* | Pushes your current match/rule preset into the already-running game live. |
| **`Goto menu`** *(visible while SSF2 is running)* | Navigates the already-running SSF2 window directly to the selected Starting menu. |
| **`Launch`** | Saves and starts SSF2 Shell into your preset immediately. |
| **`Save & Close`** | Saves your settings without launching the game. |

:::details Troubleshooting Configure

- **My `Play` button keeps skipping the Title Screen!** You left **`Remember`** checked in Configure. Open Configure, uncheck **`Remember`**, and click **`Save & Close`**.
- **My custom fighter or stage isn’t in the dropdown:** Make sure it is enabled in [Manage Mods](manage-mods.md), then reopen Configure to refresh the list.
- **I clicked `Apply to game` / `Goto menu` and got a message saying SSF2 isn’t running:** Launch the game first with **`Launch`** (or **`Play`**), then use those live buttons while SSF2 Shell is open.

:::
