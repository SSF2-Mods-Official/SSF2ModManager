---
title: How to Start Making Mods
summary: Pick your first mod project — from easy costumes and music up to custom events, stages, and characters.
order: 60
---

**Make Mods** is your workshop. If you've never modded SSF2 before, start from the top of this list and work your way down:

1. **Make a Custom Costume (Easiest — 2 minutes):** Open **Costume** (Palette Maker) to recolor any fighter with zero external tools. See [How to Add Custom Music & Costumes](music-player.md).
2. **Add Custom Music or Boot Intros:** Upload MP3s under **Music**, or add a custom intro video under **Intros** (then pick it in [Configure](configure.md)).
3. **Make a Custom Event:** Remix an existing Event match with your own stage, music, rules, and fighters. See [How to Make a Custom Event](add-event.md).
4. **Add a Stage or Stage Background:** Put any PNG, GIF, or MP4 behind a stage, or clone/import a full stage. See [How to Add a Stage or Background](add-stage.md).
5. **Clone or Import a Character:** Duplicate a fighter into your own custom slot or import an existing `.swf`/`.ssf` fighter. See [How to Add or Clone a Character](add-character.md).
6. **Package & Share:** Bundle your mod into an `.ssfe` file and upload it to GameBanana. See [How to Package & Upload to GameBanana](package-mods.md).

## Editing `.fla` Files & Using Modding Tools

- When you clone a character or stage (with **Also convert to FLA** checked), Mod Manager generates an **`.fla`** file inside your mod's `FLA/` folder.
- Open that `.fla` in **Adobe Animate** or **Flash CS6**, make your edits, and **export it back to `.swf`** so you can play your changes in-game.
- Under **Modding Tools**, you also have:
  - **Convert to FLA** — turns an existing `.swf` or `.ssf` into an editable `.fla`.
  - **Compile folder** — compiles a folder of ActionScript source back into a `.swf`.
  - **Pressor** — converts between `.swf` and compressed `.ssf` files. *(Checked **Compress data folder (.ssf)** in **Settings** makes your build use `.ssf`; unchecked uses `.swf`.)*
