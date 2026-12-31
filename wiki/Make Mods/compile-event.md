---
title: Compile an Event
summary: Complete guide to rebuilding hand-edited custom Event ActionScript packs under expansions/events into playable SWFs and playtesting immediately.
order: 45
---

> **Quick Launch:** [Open "Compile an event" in Mod Manager](ssf2mm://open/make-mods/compile-event)

Use **Compile an event** whenever you edit a custom Event’s generated ActionScript files or assets by hand inside `<SSF2 Shell>\expansions\events\<id>\` and want Mod Manager’s bundled compiler to rebuild its playable `.swf` without needing Adobe Animate.

> **Why is `Compile an event` greyed out?** Mod Manager automatically disables this button until you have at least one custom Event pack in `<SSF2 Shell>\expansions\events\`. Create your first Event using [Make a New Event](add-event.md)!

---

## Step-by-Step Guide

:::steps
:::step 1. Open Your Custom Event Folder From Manage Mods
![Annotated Manage Mods Home screen showing the Events category tile](../_images/m-mm-manage-home.png)

**Do this:** First create a base Event with [Make a New Event](add-event.md). Then open **Manage Mods → `Events`** and click **`Open folder`** on your custom Event to open `<SSF2 Shell>\expansions\events\<id>\`.

**You should see:** Windows File Explorer opens showing your Event’s generated ActionScript (`.as`) files, assets, and `info.json`.

:::stuck Stuck on this step?
Don’t see any Events listed under **Manage Mods → `Events`**? Create one first using [Make a New Event](add-event.md) — that scaffolds the pack and unlocks **`Compile an event`** automatically!
:::
:::step 2. Edit Your Event’s ActionScript & Open `Compile an event`
![Annotated Make Mods top section highlighting Compile an event right under Make a new event](../_images/m-mm-make-top.png)

**Do this:** Edit your Event’s `.as` file(s) in VS Code, Notepad++, or any text editor (for custom win conditions, mid-match spawns, dialogue, or special triggers) and save. Then open **Mod Manager → `Make Mods` → `Compile an event`** *(or click the **Quick Launch** button above)*.

**You should see:** The **`Compile an event`** window opens with your Event pack selectable in the dropdown.

:::stuck Stuck on this step?
Make small incremental edits when learning ActionScript — changing one rule or spawn at a time makes fixing compiler errors effortless!
:::
:::step 3. Select Your Event Pack & Click `Compile and test`
![Annotated Compile an event screen showing Event Pack selector dropdown, Compile and Compile and test buttons, and live compiler log output](../_images/m-ui-compile-event.png)

**Do this:** Choose your Event in the **`Event pack`** dropdown (**①**), then click **`Compile and test`** (**③**) *(or click **`Compile`** at **②** to rebuild `.swf` without launching the game)*.

**You should see:** Mod Manager’s bundled ActionScript compiler rebuilds your Event’s `.swf` cleanly and boots **SSF2 Shell** straight into your updated Event match!

:::stuck Stuck on this step?
If the **Compiler Status Log** (**④**) reports a red ActionScript syntax error, note the exact `.as` filename and line number printed in the log, fix it in your editor, save, and click **`Compile and test`** again!
:::
:::step 4. Verify in Debug Mode & Package Your Finished Event
![Step guide highlighting checking local mods and clicking Package to export an FLA-free .ssfe](../_images/m-step-package-ssfe.png)

**Do this:** Once your custom logic plays cleanly (check **`Debug`** → **`SSF2 Errors only`** if anything behaves oddly at runtime), open [Package & Share a Mod](package-mods.md) to export a one-click **`.ssfe`** pack!

**You should see:** A verified, self-contained `.ssfe` ready to share with friends or upload to GameBanana’s **Event** category.

:::stuck Stuck on this step?
Make sure your `info.json` dependencies are up to date via **Make Mods → `Edit mod info`** if your hand-edited Event references extra modded fighters or stages!
:::
:::

---

## Complete Visual Reference

### Annotated `Compile an event` Screen

![Annotated Compile an event screen showing Event Pack selector dropdown, Compile and Compile and test buttons, and live compiler log output](../_images/m-ui-compile-event.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`Event pack` Dropdown** | Lists every custom Event pack found inside `<SSF2 Shell>\expansions\events\`. Pick the Event you edited. |
| **②** | **`Compile`** | Runs the bundled ActionScript compiler and overwrites the Event’s `.swf` cleanly without launching SSF2 Shell. |
| **③** | **`Compile and test`** | Compiles the `.swf` AND immediately launches SSF2 Shell straight into your Event match for rapid iteration! |
| **④** | **Compiler Status Log** | Prints real-time compiler messages and exact line numbers if an ActionScript syntax error occurs. |

---

## More How-To Guides

### Rapid Edit-and-Test Loop

Keep your `.as` file open in VS Code beside **Compile an event**: save (`Ctrl + S`) → click **`Compile and test`** → test in-game → close SSF2 Shell → repeat!

:::details Troubleshooting Event Compilation

- **`Compile an event` is greyed out:** Create at least one custom Event first via [Make a New Event](add-event.md) so `<SSF2 Shell>\expansions\events\` has a compilable pack.
- **Compiled cleanly, but throws an error during gameplay:** Close SSF2 Shell, launch via **`Debug`** on the Mod Manager Home screen, run your Event, and inspect **`SSF2 Errors only`** in the [Log Window](debug-and-hitboxes.md).

:::
