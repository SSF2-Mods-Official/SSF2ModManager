---
title: Use Pressor (Compress / Decompress)
summary: Complete guide to converting files between plain .swf and SSF2's compressed .ssf format, handling SSF2's garbage header, creating a moddable build copy, or toggling build-wide data compression.
order: 30
---

> **Quick Launch:** [Open "Use Pressor" in Mod Manager](ssf2mm://open/make-mods/pressor)

**Pressor** converts files back and forth between standard uncompressed **`.swf`** Flash files and SSF2’s zlib-compressed **`.ssf`** data format — letting you inspect, hex-edit, decompile, or repack individual files or entire folders cleanly.

---

## Step-by-Step Guide

:::steps
:::step 1. Open Make Mods → Use Pressor (compress / decompress)
![Annotated Make Mods bottom section highlighting Use Pressor under TOOLS](../_images/m-mm-make-bottom.png)

**Do this:** Open **Mod Manager → `Make Mods`**, scroll down to **`TOOLS`**, and click **`Use Pressor (compress / decompress)`** *(or click the **Quick Launch** button above)*.

**You should see:** The **`Use Pressor`** window opens with **`Take care of garbage header`** checked by default and buttons for uncompressing, compressing, and creating a moddable build.

:::stuck Stuck on this step?
Only trying to decompile an `.ssf` into an editable `.fla`? You don’t need Pressor first — [Convert a SSF2 File to FLA](convert-to-fla.md) handles `.ssf` files directly!
:::
:::step 2. Keep `Take care of garbage header` Checked & Uncompress `.ssf` → `.swf`
![Zoomed step highlighting Take care of garbage header and Uncompress / Compress buttons](../_images/m-step-pressor-convert.png)

**Do this:** Leave **`Take care of garbage header`** (**①**) **checked**, then click **`Uncompress files`** (**②**) to pick one or more `.ssf` files — **OR** click **`Uncompress folder`** to batch-convert an entire folder of `.ssf` files at once!

**You should see:** Uncompressed **`.swf`** files are written cleanly beside your inputs *(or into the parent folder if the filename contains a dash `-`)* — ready to open in JPEXS or [Convert to FLA](convert-to-fla.md)!

:::stuck Stuck on this step?
Why leave **`Take care of garbage header`** checked? SSF2 `.ssf` files include a custom header before the compressed SWF payload — leaving this checked strips it cleanly on uncompress and restores it on compress!
:::
:::step 3. Re-Compress Modified `.swf` Back Into `.ssf`
![Annotated Use Pressor screen showing Take care of garbage header checkbox, Uncompress files/folder, Compress files/folder, and Create moddable build buttons](../_images/m-ui-pressor.png)

**Do this:** After editing your `.swf`, keep **`Take care of garbage header`** (**①**) **checked**, click **`Compress files`** (**③**) *(or **`Compress folder`**)*, and pick your modified `.swf` file(s).

**You should see:** Pressor writes valid compressed **`.ssf`** file(s) with SSF2’s standard header restored!

:::stuck Stuck on this step?
Want a safe sandbox copy of your whole game folder to experiment on raw `data/` files without risking your main build? Click **`Create moddable build`** (**④**) — it copies and prepares a clean copy inside `Documents`!
:::
:::step 4. (Fast Alternative) Toggle Build-Wide `Compress data folder (.ssf)`
![Annotated Make Mods top section highlighting the Compress data folder (.ssf) checkbox](../_images/m-mm-make-top.png)

**Do this:** Need your active `SSF2 Shell\data\` folder kept uncompressed as `.swf` while studying files? Simply uncheck **`Compress data folder (.ssf)`** (**①**) at the top of [Make Mods](make-mods.md) — and re-check it whenever you want everything compressed back cleanly!

**You should see:** Mod Manager toggles your entire `data/` folder between `.ssf` and `.swf` automatically with one checkbox.

:::stuck Stuck on this step?
Keep **`Compress data folder (.ssf)`** **checked** when you’re done studying raw files so your game folder stays compact!
:::
:::

---

## Complete Visual Reference

### Annotated `Use Pressor` Window

![Annotated Use Pressor screen showing Take care of garbage header checkbox, Uncompress files/folder, Compress files/folder, and Create moddable build buttons](../_images/m-ui-pressor.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`Take care of garbage header`** *(Checked by default)* | Automatically strips SSF2’s custom header when uncompressing `.ssf` → `.swf` and restores it when compressing `.swf` → `.ssf`. **Leave this checked** unless you specifically know a file does not use SSF2’s standard header! |
| **②** | **`Uncompress files` & `Uncompress folder`** | **`Uncompress files`** picks one or more `.ssf` files to turn into plain editable `.swf` files. **`Uncompress folder`** batch-uncompresses every `.ssf` inside a chosen folder at once. |
| **③** | **`Compress files` & `Compress folder`** | **`Compress files`** packs one or more `.swf` files back into `.ssf`. **`Compress folder`** batch-compresses an entire folder of `.swf` files. |
| **④** | **`Create moddable build`** | Copies a game folder into `Documents` and sorts/prepares its `data/` folder so you can experiment with raw files safely without touching your main installation. |

> **Filename Tip:** If an input filename already contains a dash (`-`), Pressor writes the converted output cleanly back into its parent folder!

---

## More How-To Guides

### Choosing the Right Tool for `.ssf` / `.swf` Work

- **Quickly browse sprites or code inside a `.swf`:** Click the **⚡ JPEXS** button on Mod Manager’s right sidebar.
- **Decompile `.ssf` or `.swf` straight to Flash CS6 `.fla`:** Use [Convert a SSF2 File to FLA](convert-to-fla.md).
- **Manually compress/decompress specific files or folders:** Use **Pressor** right here.

:::details Troubleshooting Pressor

- **JPEXS or Flash refuses to open my uncompressed `.swf`:** Make sure **`Take care of garbage header`** was **checked** when you ran `Uncompress files` / `Uncompress folder`.
- **Where did my converted output file go?** Check the same folder as your input file — or one folder up if the input filename contained a dash (`-`).

:::
