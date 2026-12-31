---
title: Compile an Event
summary: Complete guide to rebuilding hand-edited custom Event ActionScript packs under expansions/events into playable SWFs and playtesting immediately.
order: 45
---

> **Quick Launch:** [Open "Compile an event" in Mod Manager](ssf2mm://open/make-mods/compile-event)

Use **Compile an event** whenever you edit a custom Event’s generated ActionScript files or assets by hand inside `<SSF2 Shell>\expansions\events\<id>\` and want Mod Manager’s bundled compiler to rebuild its playable `.swf` without needing Adobe Animate.

> **Why is `Compile an event` greyed out?** Mod Manager automatically disables this button until you have at least one custom Event pack in `<SSF2 Shell>\expansions\events\`. Create your first Event using [Make a New Event](add-event.md)!

---

## Part 1: Overview & Complete Visual Breakdown

### Annotated `Compile an event` Screen

![Annotated Compile an event screen showing Event Pack selector dropdown, Compile and Compile and test buttons, and live compiler log output](../_images/m-ui-compile-event.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`Event pack` Dropdown** | Lists every custom Event pack found inside `<SSF2 Shell>\expansions\events\`. Pick the Event you edited. |
| **②** | **`Compile`** | Runs the bundled ActionScript compiler and overwrites the Event’s `.swf` cleanly without launching SSF2 Shell. |
| **③** | **`Compile and test`** | Compiles the `.swf` AND immediately launches SSF2 Shell straight into your Event match for rapid iteration! |
| **④** | **Compiler Status Log** | Prints real-time compiler messages and exact line numbers if an ActionScript syntax error occurs. |

---

## Part 2: Step-by-Step How-To Guides

### How Do I Edit & Rebuild a Custom Event’s ActionScript?

1. First create a base Event with [Make a New Event](add-event.md).
2. Open **Manage Mods → `Events`** and click **`Open folder`** on your Event to open `<SSF2 Shell>\expansions\events\<id>\`.
3. Edit the Event’s ActionScript file(s) in VS Code, Notepad++, or any text editor and save.
4. Open **Make Mods → `Compile an event`** in Mod Manager.
5. Select your Event in the **`Event pack`** dropdown (**①** above).
6. Click **`Compile and test`** (**③**) to build and jump straight into gameplay!
7. If the **Compiler Status Log** (**④**) reports an ActionScript error, fix the reported line in your `.as` file and click **`Compile and test`** again.
8. Once your Event plays cleanly, package it to share via [Package & Share a Mod](package-mods.md)!
