---
title: Convert a SSF2 File to FLA
summary: Complete guide to decompiling any built-in SSF2 data file or custom .swf/.ssf into an editable Flash CS6 .fla using the bundled JPEXS FFDec toolchain — plus quick SWF inspection from the sidebar.
order: 10
---

> **Quick Launch:** [Open "Convert a SSF2 file to FLA" in Mod Manager](ssf2mm://open/make-mods/convert-to-fla)

**Convert a SSF2 file to FLA** uses Mod Manager’s bundled **JPEXS FFDec** toolchain to turn any compiled `.swf` or compressed `.ssf` into an editable **Flash CS6 `.fla`** complete with cleaned ActionScript, sounds, and character/stage library structure — with zero manual FFDec setup. All outputs save cleanly into `<SSF2 Shell>\expansions\decompiled\`.

> **Want to make a standalone modded fighter or stage?** Use [Create a Character](add-character.md) or [Create a Stage](add-stage.md) instead — they automatically clone the fighter/stage, generate `info.json` and preview icons, AND decompile the `.fla` all in one step!

---

## Step-by-Step Guide

:::steps
:::step 1. Open Make Mods → Convert a SSF2 file to FLA
![Annotated Make Mods bottom section highlighting Convert a SSF2 file to FLA under TOOLS](../_images/m-mm-make-bottom.png)

**Do this:** Open **Mod Manager → `Make Mods`**, scroll down to **`TOOLS`**, and click **`Convert a SSF2 file to FLA`** *(or click the **Quick Launch** button above)*.

**You should see:** The **`Convert a SSF2 file to FLA`** window opens with two source modes: **`From game data`** and **`Custom file on disk (.swf / .ssf)`**.

:::stuck Stuck on this step?
Only need to quickly inspect sprites, sounds, or ActionScript inside a `.swf` *without* exporting a full `.fla`? Click the **⚡ JPEXS** icon on Mod Manager’s right sidebar to launch JPEXS directly!
:::
:::step 2. Pick a Built-In SSF2 Asset — OR Choose a `.swf` / `.ssf` on Disk
![Annotated Convert a SSF2 file to FLA screen showing From game data picker, Custom file on disk (.swf/.ssf) picker, Convert to FLA button, and Open decompiled folder shortcut](../_images/m-ui-convert-to-fla.png)

**Do this:** Choose which file you want to decompile:
- **Built-in SSF2 file:** Select **`From game data`** (**①**), choose the category in **`Data folder`** (Characters, Stages, Effects, Menus, etc.), and pick the exact item in **`File`**.
- **External file:** Select **`Custom file on disk (.swf / .ssf)`** (**②**), click **`Choose file…`**, and pick any `.swf` or `.ssf` file *(no need to decompress `.ssf` first!)*.

**You should see:** Your chosen asset is selected and ready for decompilation.

:::stuck Stuck on this step?
Decompiling a built-in character or stage just to make your own standalone mod? Switch to [Create a Character](add-character.md) or [Create a Stage](add-stage.md) — they set up the entire expansion folder for you automatically!
:::
:::step 3. Click `Convert to FLA` & Open the Decompiled Folder
![Zoomed step highlighting From game data, Custom file picker, Convert to FLA, and Open decompiled folder](../_images/m-step-convert-fla.png)

**Do this:** Click **`Convert to FLA`** (**③**), wait for the bundled JPEXS decompiler progress log to finish, then click **`Open decompiled folder`** (**④**).

**You should see:** Windows File Explorer opens `<SSF2 Shell>\expansions\decompiled\` showing your freshly generated Flash CS6 **`.fla`** file ready to open in **Adobe Animate** or **Flash CS6**!

:::stuck Stuck on this step?
When you finish editing your `.fla` in Adobe Animate or Flash CS6, use **File → Publish / Export Movie** to export back to `.swf` (or use [Use Pressor](pressor.md) if you need to re-compress back into `.ssf`).
:::
:::step 4. (Fast Alternative) Peek Inside Any SWF With the Sidebar JPEXS Button
![Annotated Mod Manager right sidebar highlighting the built-in JPEXS Decompiler launcher icon](../_images/m-mm-sidebar.png)

**Do this:** Whenever you just want to browse symbols, sprites, audio clips, or ActionScript without waiting for a `.fla` export, click the **⚡ JPEXS** icon on Mod Manager’s right sidebar (**③** above)!

**You should see:** The bundled **JPEXS Free Flash Decompiler** opens immediately with zero extra installation needed.

:::stuck Stuck on this step?
Want to browse raw built-in SSF2 `data/` files as `.swf` inside JPEXS? Uncheck **`Compress data folder (.ssf)`** at the top of [Make Mods](make-mods.md) while inspecting, then re-check it when finished!
:::
:::

---

## Complete Visual Reference

### Annotated `Convert a SSF2 file to FLA` Window

![Annotated Convert a SSF2 file to FLA screen showing From game data picker, Custom file on disk (.swf/.ssf) picker, Convert to FLA button, and Open decompiled folder shortcut](../_images/m-ui-convert-to-fla.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`From game data` (`Data folder` + `File`)** | Decompiles built-in SSF2 Shell assets cleanly by category (Characters, Stages, Effects, Menus, etc.) without hunting through cryptic `DAT` filenames. |
| **②** | **`Custom file on disk (.swf / .ssf)` (`Choose file…`)** | Picks any external `.swf` or `.ssf` anywhere on your PC. Mod Manager automatically detects what kind of SSF2 file it is before decompiling. |
| **③** | **`Convert to FLA`** | Runs the bundled JPEXS decompiler and writes a clean Flash CS6 `.fla` into `<SSF2 Shell>\expansions\decompiled\`. |
| **④** | **`Open decompiled folder`** | Opens `<SSF2 Shell>\expansions\decompiled\` directly in Windows File Explorer so you can double-click your new `.fla`. |

---

## More How-To Guides

### Working With Your Exported `.fla`

1. Double-click your generated `.fla` inside `<SSF2 Shell>\expansions\decompiled\` to open it in **Adobe Animate** or **Flash CS6**.
2. Inspect timelines, hitboxes, sprites, sounds, or ActionScript.
3. Use **File → Publish / Export Movie** to build back to `.swf` when testing changes.

:::details Troubleshooting Convert to FLA

- **Where did my decompiled `.fla` save?** Every output goes cleanly into `<SSF2 Shell>\expansions\decompiled\` — click **`Open decompiled folder`** anytime to jump straight there.
- **Do I need to uncompress `.ssf` files with Pressor before converting?** No! **`Convert a SSF2 file to FLA`** handles both `.swf` and compressed `.ssf` files directly.

:::
