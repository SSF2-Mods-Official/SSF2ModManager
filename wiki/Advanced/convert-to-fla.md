---
title: Convert a SSF2 File to FLA
summary: Complete guide to decompiling any built-in SSF2 data file or custom .swf/.ssf into an editable Flash CS6 .fla using the bundled JPEXS FFDec toolchain — plus quick SWF inspection from the sidebar.
order: 10
---

> **Quick Launch:** [Open "Convert a SSF2 file to FLA" in Mod Manager](ssf2mm://open/make-mods/convert-to-fla)

**Convert a SSF2 file to FLA** uses Mod Manager’s bundled **JPEXS FFDec** toolchain to turn any compiled `.swf` or compressed `.ssf` into an editable **Flash CS6 `.fla`** complete with cleaned ActionScript, sounds, and character/stage library structure — with zero manual FFDec setup. All outputs save cleanly into `<SSF2 Shell>\expansions\decompiled\`.

> **Want to make a standalone modded fighter or stage?** Use [Create a Character](add-character.md) or [Create a Stage](add-stage.md) instead — they automatically clone the fighter/stage, generate `info.json` and preview icons, AND decompile the `.fla` all in one step!

---

## Part 1: Overview & Complete Visual Breakdown

### Annotated `Convert a SSF2 file to FLA` Window

![Annotated Convert a SSF2 file to FLA screen showing From game data picker, Custom file on disk (.swf/.ssf) picker, Convert to FLA button, and Open decompiled folder shortcut](../_images/m-ui-convert-to-fla.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`From game data` (`Data folder` + `File`)** | Decompiles built-in SSF2 Shell assets cleanly by category (Characters, Stages, Effects, Menus, etc.) without hunting through cryptic `DAT` filenames. |
| **②** | **`Custom file on disk (.swf / .ssf)` (`Choose file…`)** | Picks any external `.swf` or `.ssf` anywhere on your PC. Mod Manager automatically detects what kind of SSF2 file it is before decompiling. |
| **③** | **`Convert to FLA`** | Runs the bundled JPEXS decompiler and writes a clean Flash CS6 `.fla` into `<SSF2 Shell>\expansions\decompiled\`. |
| **④** | **`Open decompiled folder`** | Opens `<SSF2 Shell>\expansions\decompiled\` directly in Windows File Explorer so you can double-click your new `.fla`. |

---

### Fast Alternative: Inspecting SWFs Directly with the Sidebar JPEXS Button

Need to peek inside a `.swf` for sprites, sounds, or scripts *without* waiting for a full `.fla` conversion? Click the **⚡ JPEXS** icon on Mod Manager’s right sidebar (**③** below) to launch the bundled **JPEXS Free Flash Decompiler** immediately!

![Annotated Mod Manager right sidebar highlighting the built-in JPEXS Decompiler launcher icon](../_images/m-mm-sidebar.png)

---

## Part 2: Step-by-Step How-To Guides

### How Do I Decompile a Built-in SSF2 Character, Stage, Effect, or Menu File?

1. Open **Mod Manager → `Make Mods` → `Convert a SSF2 file to FLA`**.
2. Select **`From game data`** (**①** in the first image above).
3. Choose the category in **`Data folder`** (for example, Characters, Stages, Effects, or Menus) and pick the exact item in **`File`**.
4. Click **`Convert to FLA`** and wait for the progress log to finish.

![Zoomed step highlighting From game data, Custom file picker, Convert to FLA, and Open decompiled folder](../_images/m-step-convert-fla.png)

5. Click **`Open decompiled folder`** and open the generated `.fla` in **Adobe Animate** or **Flash CS6**!

---

### How Do I Decompile a Custom `.swf` or `.ssf` File Saved on My Computer?

1. Open **Make Mods → `Convert a SSF2 file to FLA`**.
2. Choose **`Custom file on disk (.swf / .ssf)`** (**②** above) and click **`Choose file…`**.
3. Pick your `.swf` or `.ssf` file (you don't even need to decompress `.ssf` first!).
4. Click **`Convert to FLA`** (**③**), then click **`Open decompiled folder`** (**④**) to open your `.fla` in **Adobe Animate / Flash CS6**.
5. When done editing in Flash/Animate, use **File → Publish / Export Movie** to export back to `.swf`!
