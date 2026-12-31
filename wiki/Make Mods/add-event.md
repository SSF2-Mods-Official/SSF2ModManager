---
title: Make a New Event
summary: Clone and remix an Event match with custom stage, stage background, music, rules, and fighters — then compile and playtest in one click.
order: 40
---

> **Quick Launch:** [Open "Make a new event" in Mod Manager](ssf2mm://open/make-mods/new-event)

![Make a new event screen](../_images/ui-new-event.png)

Custom Events let you build scripted challenge matches inside SSF2 Shell without writing ActionScript from scratch — Mod Manager clones an existing Event’s win/lose script, applies your custom match settings, compiles the `.swf` automatically, and lets you test it right away.

## Step 1: Pick a Base Event & Details

1. Open **Make Mods → `Make a new event`**.
2. **Clone from:** Pick an existing vanilla Event whose win/lose structure you want to base yours on.
3. Fill in **`Name`** and **`Description`**.
4. Click **`Change preview`** if you want to choose a custom `.png` thumbnail for the Event select list.

## Step 2: Customize Match Settings

- **Stage:** Choose any vanilla or expansion stage.
- **Stage background:** Optionally borrow another stage’s Camera Background (or custom media backdrop) behind your chosen stage. Pick **Stage picture** to keep the stage’s default backdrop.
- **Music:** Pick any stock or uploaded song — click **`Preview`** right beside the dropdown to listen before building.
- **Rules:** Toggle **`Stocks`** (and count), **`Minutes`** (and timer length), **`Hazards`**, and **`Team damage`**.

## Step 3: Configure Fighters

- Each row under **Fighters** lets you customize that slot’s **fighter** (by Display Name), **costume**, **Human vs. CPU**, **CPU level**, and **stocks**.
- Check **`Player chooses a character`** if you want players to pick their own fighter on CSS before the event starts.

## Step 4: Build & Playtest

1. Click **`Create`** (builds without launching) or **`Create and test`** (builds and boots straight into your Event in SSF2 Shell!).
2. Mod Manager generates the pack under `<SSF2 Shell>\expansions\events\<id>\` and compiles its `.swf` using the bundled compiler.
3. **Automatic Dependency Detection:** If your event uses expansion characters, stages, or music, Mod Manager automatically records those dependencies in `info.json` so anyone installing your event gets a clear warning if a required mod is missing.
4. Want to edit the generated ActionScript code for custom win conditions or special behaviors later? Edit the files inside your event folder and rebuild anytime with [Compile an Event](compile-event.md).

:::details Troubleshooting Custom Events

- **My event isn’t showing up on the Events screen:** Check the build log at the bottom of Make Mods to make sure compilation succeeded with zero errors, then verify the event is checked under **Manage Mods → Events**.

:::
