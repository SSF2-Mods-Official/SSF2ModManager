---
title: Make a New Event
summary: Complete guide to building custom Event matches in SSF2 Shell without writing code from scratch — choosing a base Event, stage, Camera Background, music, rules, fighters, automatic dependency tracking, and one-click testing.
order: 40
---

> **Quick Launch:** [Open "Make a new event" in Mod Manager](ssf2mm://open/make-mods/new-event)

**Make a new event** lets you design your own custom Event matches for **SSF2 Shell** — complete with custom stages, borrowed Stage/Camera Backgrounds, custom music, custom rules, custom fighter rosters, and custom thumbnails — without writing ActionScript from scratch. Mod Manager clones a vanilla Event’s win/lose logic, injects your settings, compiles the `.swf` with the bundled compiler, and launches straight into playtesting!

---

## Part 1: Overview & Complete Visual Breakdown

### Annotated `Make a new event` Builder

![Annotated Make a new event builder showing Clone From base event, Name/Description/Preview, Stage & Stage Background, Music with Preview, Rules, Fighters table, and Create / Create and test buttons](../_images/m-ui-new-event.png)

| Callout | Section / Control | What It Does |
| --- | --- | --- |
| **①** | **`Clone from`, `Name`, `Description`, `Change preview`** | Picks the vanilla Event whose win/lose script you want to remix, sets the Event’s title & flavor text shown on the Event Select screen, and lets you swap in a custom `.png` preview thumbnail. |
| **②** | **`Stage`, `Stage background` & `Music` (`Preview`)** | Pick any vanilla or expansion stage, optionally layer another stage’s Camera Background or custom media backdrop behind it (or keep **`Stage picture`** for default), and pick any stock or uploaded track (click **`Preview`** right beside it to listen!). |
| **③** | **`Rules` (`Stocks`, `Minutes`, `Hazards`, `Team damage`)** | Configure stock counts, time limit, stage hazards, and friendly-fire team damage. |
| **④** | **`Fighters` Table & `Player chooses a character`** | Assign each fighter slot by Display Name, set costume, Human vs. CPU, CPU level, and stocks — or check **`Player chooses a character`** so players can bring any fighter from CSS into your Event! |
| **⑤** | **`Create` & `Create and test`** | **`Create`** builds the Event pack under `<SSF2 Shell>\expansions\events\<id>\` without launching; **`Create and test`** builds AND boots SSF2 Shell straight into your new Event! |

### Automatic Dependency Detection
If your Event uses expansion fighters, expansion stages, or uploaded music, Mod Manager **automatically records those dependencies inside `info.json`**. When you package and share your Event, anyone installing it gets a clear warning if a required mod isn’t installed yet!

---

## Part 2: Step-by-Step How-To Guides

### How Do I Build & Playtest My First Custom Event Match?

1. Open **Mod Manager → `Make Mods` → `Make a new event`**.
2. Pick a base event under **`Clone from`** (**①** above) — for example, pick a 1v1 duel, 1v3 team battle, or timed survival event that matches the objective you want.
3. Type your **`Name`** and **`Description`** (**①**), and optionally click **`Change preview`** to pick a custom `.png` banner.
4. Pick your **`Stage`**, optional **`Stage background`**, and **`Music`** (**②** — click **`Preview`** to hear the song).
5. Set your **`Stocks`**, **`Minutes`**, **`Hazards`**, and **`Team damage`** rules (**③**).
6. Scroll down to configure each fighter row (**Fighter**, **Costume**, **Human**, **Level**, **Stocks**) — or check **`Player chooses a character`** — then click **`Create and test`**!

![Annotated Make a new event bottom section showing Fighter row fields, Player chooses a character, Create, and Create and test buttons](../_images/m-mm-new-event-fighters.png)

7. Mod Manager compiles your Event’s `.swf` and launches SSF2 Shell directly into your Event match!

---

### How Do I Customize My Event’s ActionScript Logic Further?

1. Open **Manage Mods → `Events`** and click **`Open folder`** on your custom Event to inspect its generated source files in `<SSF2 Shell>\expansions\events\<id>\`.
2. Edit the ActionScript code (for custom win conditions, mid-match spawns, custom dialogue, or special triggers).
3. Rebuild and playtest in one click using [Compile an Event](compile-event.md)!
4. When you’re ready to share your Event with the community, export a clean `.ssfe` via [Package & Share a Mod](package-mods.md).

:::details Troubleshooting Custom Events

- **My Event didn’t show up on the in-game Events list:** Check the build log at the bottom of **Make Mods** to confirm compilation succeeded with zero errors, then check **Manage Mods → `Events`** to make sure your Event is **`Enabled`**.
- **`Compile an event` is greyed out:** That button unlocks automatically as soon as you create at least one custom Event here!

:::
