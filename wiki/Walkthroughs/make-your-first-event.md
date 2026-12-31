---
title: Build, Customize & Playtest Your First Custom Event Match
summary: Follow-along walkthrough to remix any vanilla SSF2 Event with custom stages, Stage Backgrounds, music, rules, and modded fighters — compiled automatically with zero Flash required.
order: 85
---

> **Quick Launch:** [Open "Make a new event" in Mod Manager](ssf2mm://open/make-mods/new-event) · [Open "Compile an event"](ssf2mm://open/make-mods/compile-event)

Dreaming up a chaotic 1v3 boss gauntlet, a modded-character dream showdown, or a themed survival match with your own music and stage backdrop? **Make a new event** lets you remix any vanilla Event’s win/lose logic, wire in modded fighters/stages/music, and compile a playable `.swf` in one click — **with zero Flash and zero coding required!**

- **What You’ll Build:** A standalone custom Event pack under `<SSF2 Shell>\expansions\events\<id>\` with its own title, description, optional `.png` banner, custom stage/background/music/rules, custom fighter roster, and automatic dependency tracking in `info.json`.
- **What You Need:** **~10 minutes**, **0 Flash / 0 coding tools** (Mod Manager includes the ActionScript compiler!). *Optional:* a custom `.png` banner image for the Event preview, or VS Code / Notepad++ only if you later want to edit the generated ActionScript code by hand.

---

## Follow Along Step-by-Step

:::steps
:::step 1. Open Make Mods → Make a new event
![Annotated Make Mods top section showing CREATE tools including Make a new event and Compile an event](../_images/m-mm-make-top.png)

**Do this:** Open **Mod Manager**, click **`Make Mods`**, and under **`CREATE`** click **`Make a new event`** *(or click the **Quick Launch** button at the top of this page)*.

**You should see:** The **`Make a new event`** builder window opens showing `Clone from`, Name, Description, Stage, Music, Rules, and Fighters.

:::stuck Stuck on this step?
Noticing that **`Compile an event`** right below it is greyed out? That’s completely normal — **`Compile an event`** unlocks automatically as soon as you create your first custom Event pack here!
:::
:::step 2. Pick a Base Event, Write Your Title & Choose Stage, Background, Music & Rules
![Annotated Make a new event builder showing Clone From base event, Name/Description/Preview, Stage & Stage Background, Music with Preview, and Rules](../_images/m-ui-new-event.png)

**Do this:** Pick a base Event under **`Clone from`**, name your match, and choose your stage, background, music, and rules:
1. Under **`Clone from`** (**①**), pick the vanilla Event whose win/lose objective matches your idea (for example, a 1v1 boss duel, 1v3 team match, or timed survival).
2. Enter your Event’s **`Name`** and **`Description`** (**①**), and optionally click **`Change preview`** to pick a custom `.png` thumbnail banner.
3. Under **Stage & Music** (**②**), pick any vanilla or expansion **`Stage`**, optionally layer a different **`Stage background`** *(or keep **`Stage picture`** for the default backdrop)*, and choose any stock or uploaded **`Music`** track — click **`Preview`** right beside it to listen!
4. Under **`Rules`** (**③**), dial in **`Stocks`**, **`Minutes`**, **`Hazards`**, and **`Team damage`**.

**You should see:** Every section updates cleanly inside the builder, and clicking **`Preview`** plays your chosen track immediately.

:::stuck Stuck on this step?
Want a modded fighter, stage, or uploaded track to show up in the dropdowns? Make sure that mod is installed and checked **`Enabled`** in [Manage Mods](manage-mods.md), then reopen **Make a new event**. Mod Manager automatically records any expansion dependencies in `info.json`!
:::
:::step 3. Build Your Fighter Lineup & Click `Create and test`
![Annotated Make a new event bottom section showing Fighter row fields, Player chooses a character, Create, and Create and test buttons](../_images/m-mm-new-event-fighters.png)

**Do this:** Assign each fighter slot (or let the player choose freely), then click **`Create and test`**:
1. Scroll down to the **`Fighters`** table (**④**) and configure each slot: pick the **Fighter** by Display Name, set their **Costume**, toggle **Human** vs. CPU, and tune CPU **Level** and **Stocks**.
2. Want players to bring *anyone* on their roster into your Event? Check **`Player chooses a character`**!
3. Click **`Create and test`** (**⑤**) *(or click **`Create`** if you only want to compile without launching the game yet)*.

**You should see:** Mod Manager injects your settings, compiles your Event’s `.swf` automatically with the bundled compiler, and boots **SSF2 Shell** straight into your brand-new Event match!

:::stuck Stuck on this step?
If the game didn’t launch or your Event didn’t appear, check the build log at the bottom of **Make Mods** to confirm compilation finished with zero errors.
:::
:::step 4. Playtest & Try Quick Relaunches via Configure
![Annotated Configure top section showing Starting Menu selector including Events and quick launch controls](../_images/m-mm-configure-top.png)

**Do this:** Play through your Event from start to finish to test difficulty, stock counts, music volume, and stage hazards. Anytime you want to jump right back into testing your Event without clicking through menus, open **Mod Manager → `Configure`**, set **`Starting menu`** to **`Events`**, pick your custom Event, and click **`Launch`**!

**You should see:** Your custom Event plays with your exact rules, fighters, stage, and soundtrack — and you can even test **`Override character`** inside **Configure** to see how your Event feels with different fighters.

:::stuck Stuck on this step?
Using expansion fighters, stages, or uploaded music in your Event? Good news: Mod Manager automatically saved those required dependencies inside your Event’s `info.json`, so anyone who installs your packaged Event later gets a helpful heads-up if they’re missing a dependency!
:::
:::step 5. Verify Your Event in Manage Mods & Inspect Its Generated Folder
![Annotated Manage Mods Home screen showing the Events category tile](../_images/m-mm-manage-home.png)

**Do this:** Open **Manage Mods → `Events`** in Mod Manager. Confirm your Event is checked **`Enabled`**. If you ever want to inspect or hand-edit your Event’s generated ActionScript files, click **`Open folder`** on its card to open `<SSF2 Shell>\expansions\events\<id>\`.

**You should see:** Your custom Event appears in the **`Events`** list with **`Enabled`**, **`Open folder`**, and **`Remove`** controls.

:::stuck Stuck on this step?
Can’t find your Event on the in-game Events screen? Check **Manage Mods → `Events`** to make sure **`Enabled`** is checked, then restart SSF2 Shell.
:::
:::step 6. (Optional) Hand-Edit ActionScript & Rebuild With `Compile an event`
![Annotated Compile an event screen showing Event Pack selector dropdown, Compile and Compile and test buttons, and live compiler log output](../_images/m-ui-compile-event.png)

**Do this:** *(Skip this step if you didn’t touch any `.as` code!)* If you customized your Event’s ActionScript logic inside `<SSF2 Shell>\expansions\events\<id>\` (for custom win conditions, mid-match spawns, or dialogue):
1. Open **Make Mods → `Compile an event`** *(now unlocked!)*.
2. Pick your Event in the **`Event pack`** dropdown (**①**).
3. Click **`Compile and test`** (**③**).

**You should see:** The bundled compiler rebuilds your `.swf` (printing real-time output in the **Compiler Status Log** at **④**) and launches SSF2 Shell right into your updated Event!

:::stuck Stuck on this step?
Seeing a red compiler error in the **Compiler Status Log** (**④**)? The log prints the exact `.as` filename and line number — fix that line in VS Code or Notepad++, save, and click **`Compile and test`** again!
:::
:::step 7. Polish Metadata in `Edit mod info` & Share Your Event
![Annotated Edit mod info window showing Mod selector, Name/Creator/Type/Version/Description fields, Dependencies search, and Save info.json button](../_images/m-ui-edit-mod-info.png)

**Do this:** Open **Make Mods → `Edit mod info`**, select your custom Event, confirm your **`Creator`** name, **`Version`**, **`Description`**, and any **`Dependencies`**, and click **`Save info.json`**. Then export a one-click **`.ssfe`** pack using **Make Mods → `Package a mod to share`**!

**You should see:** Your Event’s `info.json` saves cleanly and your Event is ready to package and share on Discord or GameBanana.

:::stuck Stuck on this step?
Need step-by-step help exporting your `.ssfe` and uploading it to GameBanana’s **Event** category? Follow [Package Your Mod & Publish to GameBanana](package-and-upload-gamebanana.md)!
:::
:::

---

## Starter Event Ideas to Try First

| Event Idea | Best Setup Tips |
| --- | --- |
| **Boss Duel (1v1)** | Clone a 1v1 vanilla event, pick a dramatic stage + custom boss music, set the CPU to Level 8–9 with extra stocks, and check **`Player chooses a character`**. |
| **Rival Team Gauntlet (1v2 or 1v3)** | Clone a team battle event, set matching costumes for the CPU team, enable **`Team damage`** if you want chaotic friendly-fire combos! |
| **Stage & Soundtrack Showcase** | Pair an expansion stage with a borrowed **`Stage background`** and your favorite uploaded MP3 track so players experience both together. |

---

## Where to Go Next

- **Ready to release your Event?** Follow [Package Your Mod (.ssfe) & Publish to GameBanana](package-and-upload-gamebanana.md).
- **Want the full reference for every Event field and compiler option?** See [Make a New Event](add-event.md) and [Compile an Event](compile-event.md).
