---
title: Compile a Mod Folder
summary: Complete guide to compiling ActionScript 3 SSF2 Shell mods under expansions/mods (or a decompiled engine2 folder) into playable .swf files using Mod Manager's bundled Flex/AIR compiler.
order: 20
---

> **Quick Launch:** [Open "Compile a mod folder" in Mod Manager](ssf2mm://open/make-mods/compile-mod-folder)

**Compile a mod folder** turns an ActionScript 3 (`src/`) mod folder into a playable **`.swf`** using Mod Manager’s bundled Flex/AIR compiler (`Next2Flash`) — so you can write custom SSF2 Shell gameplay, UI, or utility mods without manually installing or configuring Flex SDKs on your PC.

> **Contributing to built-in SSF2 Shell mods?** If you are editing built-in mods inside the `SSF2 Shell Base` git repository, use the one-click **`Compile Shell Mod`** tool inside [Contributing & Developer Setup](developer-setup.md) instead!

---

## Part 1: Overview & Complete Visual Breakdown

### Annotated `Compile a mod folder` Window

![Annotated Compile a mod folder screen showing target mod/engine2 dropdown, Compile button, and live Flex/AIR compiler output log](../_images/m-ui-compile-mod-folder.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **Target Mod / `engine2` Dropdown** | Automatically discovers:<br>• Every custom ActionScript mod folder under `<SSF2 Shell>\expansions\mods\` that contains a `src/` folder *(the starter `template` folder is automatically hidden)*.<br>• **`engine2`** (if you have a decompiled `engine2` workspace present). |
| **②** | **`Compile` Button** | Invokes Mod Manager’s bundled **Next2Flash** compiler (`mxmlc`) against the selected folder and outputs the compiled `.swf` straight into that mod folder! |
| **③** | **Compiler Status & Error Log** | Displays build progress and exact ActionScript 3 file/line numbers whenever a compiler error occurs. |

---

## Part 2: Step-by-Step How-To Guides

### How Do I Compile My Custom ActionScript 3 Mod?

1. Place your ActionScript 3 source files inside `<SSF2 Shell>\expansions\mods\<your_mod_name>\src\`.
2. Open **Mod Manager → `Make Mods` → `Compile a mod folder`**.
3. Pick `<your_mod_name>` from the dropdown (**①** above).
4. Click **`Compile`** (**②**).
5. Check the live status log (**③**) — if any AS3 syntax or import errors appear, fix the reported lines and click **`Compile`** again.
6. Once compilation succeeds, launch **SSF2 Shell** using **`Debug`** on the Home screen and watch the [Log Window](debug-and-hitboxes.md) to verify your mod loads cleanly!
7. When your mod is ready for players, fill in `info.json` and export a clean `.ssfe` using [Package & Share a Mod](package-mods.md).
