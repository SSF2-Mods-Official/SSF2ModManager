---
title: Compile a Mod Folder
summary: Complete guide to compiling ActionScript 3 SSF2 Shell mods under expansions/mods (or a decompiled engine2 folder) into playable .swf files using Mod Manager's bundled Flex/AIR compiler.
order: 20
---

> **Quick Launch:** [Open "Compile a mod folder" in Mod Manager](ssf2mm://open/make-mods/compile-mod-folder)

**Compile a mod folder** turns an ActionScript 3 (`src/`) mod folder into a playable **`.swf`** using Mod Manager’s bundled Flex/AIR compiler (`Next2Flash`) — so you can write custom SSF2 Shell gameplay, UI, or utility mods without manually installing or configuring Flex SDKs on your PC.

> **Contributing to built-in SSF2 Shell mods?** If you are editing built-in mods inside the `SSF2 Shell Base` git repository, use the one-click **`Compile Shell Mod`** tool inside [Contributing & Developer Setup](developer-setup.md) instead!

---

## Step-by-Step Guide

:::steps
:::step 1. Place Your AS3 Source Files in `expansions\mods\<mod>\src\`
![Annotated Make Mods bottom section highlighting Compile a mod folder under TOOLS](../_images/m-mm-make-bottom.png)

**Do this:** Put your ActionScript 3 source files inside `<SSF2 Shell>\expansions\mods\<your_mod_name>\src\`, then open **Mod Manager → `Make Mods` → `TOOLS` → `Compile a mod folder`** *(or click the **Quick Launch** button above)*.

**You should see:** The **`Compile a mod folder`** window opens and automatically detects every mod folder containing a `src/` directory *(plus `engine2` if a decompiled workspace exists)*.

:::stuck Stuck on this step?
Don’t see your mod folder in the dropdown? Confirm it lives inside `<SSF2 Shell>\expansions\mods\<your_mod_name>\` and has a `src\` subfolder (note: the starter `template` folder is automatically hidden from the list).
:::
:::step 2. Select Your Mod & Click `Compile`
![Annotated Compile a mod folder screen showing target mod/engine2 dropdown, Compile button, and live Flex/AIR compiler output log](../_images/m-ui-compile-mod-folder.png)

**Do this:** Pick `<your_mod_name>` *(or `engine2`)* from the top dropdown (**①**), then click **`Compile`** (**②**).

**You should see:** Mod Manager invokes the bundled **Next2Flash** (`mxmlc`) compiler, prints build progress in the **Compiler Status & Error Log** (**③**), and writes your compiled **`.swf`** straight into that mod folder!

:::stuck Stuck on this step?
Got a red compiler error in **③**? Read the exact ActionScript 3 file and line number printed in the log, fix the syntax or import in your editor, save, and click **`Compile`** again.
:::
:::step 3. Playtest in `Debug` Mode & Verify Zero Runtime Errors
![Annotated Mod Manager Log Window showing SSF2, SSF2 Errors only, Only latest run, and Copy all](../_images/m-mm-log-window.png)

**Do this:** Launch **SSF2 Shell** using **`Debug`** on the Mod Manager Home screen, test your mod’s features in-game, and check the live [Log Window](debug-and-hitboxes.md) with **`SSF2 Errors only`** and **`Only latest run`** checked.

**You should see:** Your compiled `.swf` loads cleanly into SSF2 Shell with zero uncaught ActionScript 3 errors!

:::stuck Stuck on this step?
Want to print diagnostic lines from your AS3 mod into the live Log Window? Use standard `trace(...)` calls — they appear live when you select **`SSF2`** in the Log Window!
:::
:::step 4. Fill In Metadata & Package Your Mod as a `.ssfe`
![Step guide highlighting checking local mods and clicking Package to export an FLA-free .ssfe](../_images/m-step-package-ssfe.png)

**Do this:** Once your mod runs cleanly, open **Make Mods → `Edit mod info`** to write your credits, version, and description into `info.json`, then export a one-click **`.ssfe`** in [Package & Share a Mod](package-mods.md)!

**You should see:** A clean, shareable `.ssfe` package ready for players to drag-and-drop or install via GameBanana.

:::stuck Stuck on this step?
Need to verify your `.ssfe` works on a clean install? Test it with [Import a Mod Pack](import-mod-pack.md) before uploading!
:::
:::

---

## Complete Visual Reference

### Annotated `Compile a mod folder` Window

![Annotated Compile a mod folder screen showing target mod/engine2 dropdown, Compile button, and live Flex/AIR compiler output log](../_images/m-ui-compile-mod-folder.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **Target Mod / `engine2` Dropdown** | Automatically discovers:<br>• Every custom ActionScript mod folder under `<SSF2 Shell>\expansions\mods\` that contains a `src/` folder *(the starter `template` folder is automatically hidden)*.<br>• **`engine2`** (if you have a decompiled `engine2` workspace present). |
| **②** | **`Compile` Button** | Invokes Mod Manager’s bundled **Next2Flash** compiler (`mxmlc`) against the selected folder and outputs the compiled `.swf` straight into that mod folder! |
| **③** | **Compiler Status & Error Log** | Displays build progress and exact ActionScript 3 file/line numbers whenever a compiler error occurs. |

---

## More How-To Guides

### Building Built-In SSF2 Shell Mods vs. Standalone Expansion Mods

- **Standalone expansion mods (`expansions/mods/<name>/src/`):** Build right here using **`Compile a mod folder`**.
- **Built-in `SSF2 Shell Base` git repo mods:** Use **`Compile Shell Mod`** inside [Contributing & Developer Setup](developer-setup.md) so the compiled `.swf` auto-copies straight into `SSF2 Shell\data\ssf2mm\`.

:::details Troubleshooting AS3 Mod Compilation

- **My folder isn’t listed in the dropdown:** Confirm it has a `src\` folder inside `<SSF2 Shell>\expansions\mods\<your_mod_name>\` and isn’t named `template`.
- **My mod compiled cleanly, but isn’t running in SSF2 Shell:** Check **Manage Mods → `Mods`** to confirm your mod is checked **`Enabled`**, then restart SSF2 Shell via **`Debug`** to inspect its startup output in the [Log Window](debug-and-hitboxes.md).

:::
