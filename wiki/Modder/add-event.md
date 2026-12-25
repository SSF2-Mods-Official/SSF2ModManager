---
title: Make a New Event
summary: Copy an existing Event, customize its stage, music, rules, and fighters, compile it, and playtest immediately.
order: 84
---

> **Quick Launch:** [Open "Make a new event" in Mod Manager](ssf2mm://open/make-mods/new-event)

![Make a new event screen](../_images/ui-new-event.png)

Custom Events let you build scripted challenge matches without writing ActionScript from scratch.

## Step 1: Pick a Base & Name It

1. Open **Make Mods** → **Make a new event**.
2. **Clone from:** Pick an existing event whose win/lose structure you want to start from.
3. Fill in **Name** and **Description**, and click **Change preview** to pick a custom `.png` thumbnail if you like.

## Step 2: Customize Match Settings & Fighters

- **Match:** Pick the **Stage**, optional **Stage background** (image/video backdrop or default stage art), **Music** (with **Preview** playback), **Stocks**, **Minutes**, **Hazards**, and **Team damage**.
- **Fighters:** Configure each slot's fighter (listed by Display Name), costume, Human vs CPU, CPU level, and stocks. Check **Player chooses a character** if you want the player to select their own fighter before starting.

## Step 3: Build & Test

1. Click **Create and test** to generate the event pack under `expansions/events/<id>/`, compile its SWF automatically, and launch straight into playing your event!
2. If your event uses custom expansion fighters, stages, or music, Mod Manager automatically detects and records those dependencies so players get a clear warning if a required mod is missing.
3. If you tweak the generated source later, rebuild it anytime with [Compile an Event](compile-event.md).

> **Event not showing up in-game?** Make sure compilation succeeded with no errors, and verify the event is checked under **Events** in [Manage Mods](manage-mods.md).
