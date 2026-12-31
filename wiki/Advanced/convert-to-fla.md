---
title: Convert a SSF2 File to FLA
summary: Decompile any built-in SSF2 game file or custom .swf/.ssf into an editable CS6 .fla with cleaned scripts, sounds, and library structure.
order: 10
---

> **Quick Launch:** [Open "Convert a SSF2 file to FLA" in Mod Manager](ssf2mm://open/make-mods/convert-to-fla)

![Convert a SSF2 file to FLA screen](../_images/ui-convert-to-fla.png)

**Convert a SSF2 file to FLA** uses the bundled **JPEXS FFDec** toolchain under the hood to turn any compiled `.swf` or `.ssf` into an editable **Flash CS6 `.fla`** (with cleaned ActionScript, sounds, and character/stage library structure). Output is written to `<SSF2 Shell>\expansions\decompiled\`.

## Step 1: Choose Your Source

The panel cleanly separates built-in game files from external files so you never mix them up:

- **`From game data`** — Pick a **`Data folder`** category (Characters, Stages, Effects, Menus, etc.) and select a **`File`** directly from your SSF2 Shell data folder.
- **`Custom file on disk (.swf / .ssf)`** — Click **`Choose file…`** to pick any `.swf` or `.ssf` file anywhere on your computer. Mod Manager automatically detects what kind of SSF2 file it is.

## Step 2: Convert, Inspect & Edit

1. Click **`Convert to FLA`** and wait for decompilation to finish.
2. Click **`Open decompiled folder`** to jump straight to `<SSF2 Shell>\expansions\decompiled\`.
3. Open the resulting `.fla` in **Adobe Animate** or **Flash CS6**, make your edits, and **Publish / Export Movie** back to `.swf`.

### Quick Tip: Inspecting SWFs Directly in JPEXS
Need to browse sprites, sounds, or scripts inside a `.swf` without converting to `.fla`? Click the ⚡ **JPEXS** icon on Mod Manager’s right sidebar to open the bundled copy of **JPEXS Free Flash Decompiler** immediately.

> **Making a standalone character or stage mod?** Use [Create a Character](add-character.md) or [Create a Stage](add-stage.md) instead — they handle cloning, `info.json`, extracted assets, and `.fla` conversion all in one step.
