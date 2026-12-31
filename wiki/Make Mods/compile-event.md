---
title: Compile an Event
summary: Rebuild an edited custom event pack under expansions/events into a playable SWF and playtest immediately.
order: 45
---

> **Quick Launch:** [Open "Compile an event" in Mod Manager](ssf2mm://open/make-mods/compile-event)

![Compile an event screen](../_images/ui-compile-event.png)

Use **Compile an event** whenever you edit a custom event’s generated ActionScript files or settings by hand and want to rebuild its `.swf`.

> **Button greyed out?** **`Compile an event`** is automatically disabled when you have no custom event packs in `<SSF2 Shell>\expansions\events\` yet. Create one first with [Make a New Event](add-event.md).

## How to Rebuild an Event

1. Open **Make Mods → `Compile an event`**.
2. Pick your event pack from the **`Event pack`** dropdown.
3. Click **`Compile`** (rebuilds the `.swf` only) or **`Compile and test`** (rebuilds and immediately launches straight into that event in SSF2 Shell).
4. Watch the status log at the bottom for compiler output or ActionScript syntax errors. When compilation succeeds, the refreshed `.swf` is saved straight into `expansions/events/<id>/`.
