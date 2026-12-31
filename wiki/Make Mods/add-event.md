---
title: Make a New Event
summary: Complete guide to building custom Event matches in SSF2 Shell without writing code from scratch — choosing a base Event, stage, Camera Background, music, rules, fighters, automatic dependency tracking, and one-click testing.
order: 40
---

> **Quick Launch:** [Open "Make a new event" in Mod Manager](ssf2mm://open/make-mods/new-event) · [Open "Compile an event"](ssf2mm://open/make-mods/compile-event)

**Make a new event** lets you design custom Event matches for **SSF2 Shell** — complete with custom stages, borrowed Stage/Camera Backgrounds, custom music, custom rules, custom fighter rosters, and custom thumbnails — **without writing ActionScript or opening Flash**. Mod Manager clones a vanilla Event’s win/lose logic, injects your settings, compiles the `.swf` with the bundled compiler, and launches straight into playtesting!

- **What You Need:** ~10 minutes, **0 Flash / 0 coding tools** (Mod Manager bundles the ActionScript compiler!). *Optional:* any `.png` banner image for a custom thumbnail, or Notepad++/VS Code if you later want to customize the generated `.as` files.

---

## Step-by-Step Guide

:::steps
:::step 1. Open Make Mods → Make a new event
![Annotated Make Mods top section showing CREATE tools including Make a new event and Compile an event](../_images/m-mm-make-top.png)

**Do this:** Open **Mod Manager**, click **`Make Mods`**, and under **`CREATE`** click **`Make a new event`** *(or click the **Quick Launch** button above)*.

**You should see:** The **`Make a new event`** builder window opens showing `Clone from`, Name, Description, Stage, Music, Rules, and Fighters.

:::stuck Stuck on this step?
Notice **`Compile an event`** right below it starts greyed out — that’s normal! It unlocks automatically once you create your first custom Event pack here.
:::
:::step 2. Pick a Base Event, Title, Stage, Background, Music & Rules
![Annotated Make a new event builder showing Clone From base event, Name/Description/Preview, Stage & Stage Background, Music with Preview, Rules, Fighters table, and Create / Create and test buttons](../_images/m-ui-new-event.png)

**Do this:** Pick a base Event under **`Clone from`**, name your match, and choose your stage, background, music, and rules:
1. Under **`Clone from`** (**①**), choose the vanilla Event whose win/lose objective matches your idea (for example, a 1v1 boss duel, 1v3 team match, or timed survival).
2. Type your **`Name`** and **`Description`** (**①**), and optionally click **`Change preview`** to pick a custom `.png` banner.
3. Under **Stage & Music** (**②**), pick any vanilla or expansion **`Stage`**, optionally layer a different **`Stage background`** *(or keep **`Stage picture`** for default)*, and pick any stock or uploaded **`Music`** track — click **`Preview`** right beside it to listen!
4. Under **`Rules`** (**③**), set **`Stocks`**, **`Minutes`**, **`Hazards`**, and **`Team damage`**.

**You should see:** Every section updates cleanly inside the builder, and clicking **`Preview`** plays your selected song immediately.

:::stuck Stuck on this step?
Want an expansion fighter, stage, or uploaded track to appear in the dropdowns? Confirm it is checked **`Enabled`** in [Manage Mods](manage-mods.md), then reopen **Make a new event**. Mod Manager automatically records expansion dependencies in `info.json`!
:::
:::step 3. Build Your Fighter Lineup & Click `Create and test`
![Annotated Make a new event bottom section showing Fighter row fields, Player chooses a character, Create, and Create and test buttons](../_images/m-mm-new-event-fighters.png)

**Do this:** Assign each fighter slot (or let players choose freely), then click **`Create and test`**:
1. Scroll down to the **`Fighters`** table (**④**) and set each slot’s **Fighter** (by Display Name), **Costume**, **Human** vs. CPU toggle, CPU **Level**, and **Stocks**.
2. Check **`Player chooses a character`** if you want players to bring *anyone* from CSS into your Event!
3. Click **`Create and test`** (**⑤**) *(or click **`Create`** to build under `<SSF2 Shell>\expansions\events\<id>\` without launching)*.

**You should see:** Mod Manager compiles your Event’s `.swf` with the bundled compiler and boots **SSF2 Shell** directly into your new Event match!

:::stuck Stuck on this step?
If compilation failed or the game didn’t launch, check the build log at the bottom of **Make Mods** to inspect the exact message.
:::
:::step 4. Playtest & Quick-Launch Anytime via Configure
![Annotated Configure top section showing Starting Menu selector including Events and quick launch controls](../_images/m-mm-configure-top.png)

**Do this:** Play through your Event to test difficulty, stocks, hazards, and music balance. Anytime you want to relaunch straight into your Event without clicking through menus, open **Mod Manager → `Configure`**, set **`Starting menu`** to **`Events`**, pick your custom Event, and click **`Launch`**!

**You should see:** Your custom Event plays with your exact rules, roster, stage, and soundtrack — and you can even test **`Override character`** inside [Configure](configure.md).

:::stuck Stuck on this step?
Any expansion fighters, stages, or uploaded music you picked were automatically recorded as dependencies in `info.json`, so friends installing your Event later get a clear warning if a required mod isn’t installed yet!
:::
:::step 5. Verify Enabled Status & Open Your Event Folder in Manage Mods
![Annotated Manage Mods Home screen showing the Events category tile](../_images/m-mm-manage-home.png)

**Do this:** Open **Manage Mods → `Events`** in Mod Manager to confirm your new Event is checked **`Enabled`**, or click **`Open folder`** on its card to inspect its generated source files in `<SSF2 Shell>\expansions\events\<id>\`.

**You should see:** Your custom Event listed under **Manage Mods → `Events`** with **`Enabled`**, **`Open folder`**, and **`Remove`** actions.

:::stuck Stuck on this step?
My Event didn’t show up on the in-game Events screen? Confirm **`Enabled`** is checked under **Manage Mods → `Events`**, then restart SSF2 Shell.
:::
:::step 6. (Optional) Rebuild Hand-Edited Logic With `Compile an event`
![Annotated Compile an event screen showing Event Pack selector dropdown, Compile and Compile and test buttons, and live compiler log output](../_images/m-ui-compile-event.png)

**Do this:** *(Skip this step if you didn’t hand-edit any ActionScript!)* If you edited `.as` files inside `<SSF2 Shell>\expansions\events\<id>\` for custom win conditions, mid-match spawns, or dialogue, open **Make Mods → `Compile an event`**, pick your pack in **`Event pack`** (**①**), and click **`Compile and test`** (**③**).

**You should see:** The bundled compiler rebuilds your `.swf` (printing live output in the **Compiler Status Log** at **④**) and launches SSF2 Shell directly into your updated Event!

:::stuck Stuck on this step?
Got a syntax error in the **Compiler Status Log**? Fix the exact `.as` filename and line number reported in the log, save, and click **`Compile and test`** again. See [Compile an Event](compile-event.md).
:::
:::step 7. Polish Metadata & Package Your Event to Share
![Annotated Edit mod info window showing Mod selector, Name/Creator/Type/Version/Description fields, Dependencies search, and Save info.json button](../_images/m-ui-edit-mod-info.png)

**Do this:** Open **Make Mods → `Edit mod info`**, pick your Event, polish your **`Creator`** name, **`Version`**, **`Description`**, and **`Dependencies`**, click **`Save info.json`**, and export a one-click **`.ssfe`** pack in [Package & Share a Mod](package-mods.md)!

**You should see:** Your `info.json` updates cleanly and your Event is ready to upload to Discord or GameBanana’s **Event** category.

:::stuck Stuck on this step?
Want the full release checklist and GameBanana upload steps? Follow [Package & Share a Mod](package-mods.md)!
:::
:::

---

## Complete Visual Reference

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

## More How-To Guides

### Starter Event Ideas to Try First

| Event Idea | Best Setup Tips |
| --- | --- |
| **Boss Duel (1v1)** | Clone a 1v1 vanilla event, pick a dramatic stage + custom boss music, set the CPU to Level 8–9 with extra stocks, and check **`Player chooses a character`**. |
| **Rival Team Gauntlet (1v2 or 1v3)** | Clone a team battle event, set matching costumes for the CPU team, and enable **`Team damage`** if you want chaotic friendly-fire combos! |
| **Stage & Soundtrack Showcase** | Pair an expansion stage with a borrowed **`Stage background`** and your favorite uploaded MP3 track so players experience both together. |

### How Do I Customize My Event’s ActionScript Logic Further?

1. Open **Manage Mods → `Events`** and click **`Open folder`** on your custom Event to inspect its generated source files in `<SSF2 Shell>\expansions\events\<id>\`.
2. Edit the ActionScript code (for custom win conditions, mid-match spawns, custom dialogue, or special triggers).
3. Rebuild and playtest in one click using [Compile an Event](compile-event.md)!
4. When you’re ready to share your Event with the community, export a clean `.ssfe` via [Package & Share a Mod](package-mods.md).

:::details Troubleshooting Custom Events

- **My Event didn’t show up on the in-game Events list:** Check the build log at the bottom of **Make Mods** to confirm compilation succeeded with zero errors, then check **Manage Mods → `Events`** to make sure your Event is **`Enabled`**.
- **`Compile an event` is greyed out:** That button unlocks automatically as soon as you create at least one custom Event here!

:::
