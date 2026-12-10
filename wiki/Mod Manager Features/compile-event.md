---
title: Compile an Event
summary: Rebuild an edited custom event pack under expansions/events into a playable SWF.
order: 92
---

> **Quick Launch:** [Open "Compile an event" in Mod Manager](ssf2mm://open/make-mods/compile-event)

![Compile an event screen](../_images/ui-compile-event.png)

Use **Compile an event** whenever you edit a custom event's ActionScript files or settings by hand and want to rebuild its `.swf`.

> **Button greyed out?** **Compile an event** is automatically disabled when you don't have any custom event packs in `expansions/events/` yet. Start by creating one with [Make a New Event](add-event.md).

## How to Rebuild an Event

1. Open **Make Mods** → **Compile an event**.
2. Pick your event pack from the list.
3. Click **Compile** (or **Compile and test** to rebuild and jump straight into the event in SSF2 Shell).
4. Watch the output log at the bottom for compiler messages. If compilation succeeds, the updated `.swf` is placed right inside `expansions/events/<id>/`.
