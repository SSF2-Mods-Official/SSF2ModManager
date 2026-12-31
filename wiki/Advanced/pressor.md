---
title: Use Pressor (Compress / Decompress)
summary: Complete guide to converting files between plain .swf and SSF2's compressed .ssf format, handling SSF2's garbage header, creating a moddable build copy, or toggling build-wide data compression.
order: 30
---

> **Quick Launch:** [Open "Use Pressor" in Mod Manager](ssf2mm://open/make-mods/pressor)

**Pressor** converts files back and forth between standard uncompressed **`.swf`** Flash files and SSF2’s zlib-compressed **`.ssf`** data format — letting you inspect, hex-edit, decompile, or repack individual files or entire folders cleanly.

---

## Part 1: Overview & Complete Visual Breakdown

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

### Fast Alternative: The Build-Wide `Compress data folder (.ssf)` Toggle

If you simply want your active `SSF2 Shell\data\` folder kept uncompressed as `.swf` while studying or editing files — without running Pressor manually — uncheck **`Compress data folder (.ssf)`** (**①** below) at the very top of [Make Mods](make-mods.md), and re-check it whenever you want it compressed back!

![Annotated Make Mods top section highlighting the Compress data folder (.ssf) checkbox](../_images/m-mm-make-top.png)

---

## Part 2: Step-by-Step How-To Guides

### How Do I Decompress an `.ssf` File into an Editable `.swf`?

1. Open **Mod Manager → `Make Mods` → `Use Pressor (compress / decompress)`**.
2. Leave **`Take care of garbage header`** (**①** above) **checked**.
3. Click **`Uncompress files`** and pick your `.ssf` file(s) — or click **`Uncompress folder`** to convert a whole folder.

![Zoomed step highlighting Take care of garbage header and Uncompress / Compress buttons](../_images/m-step-pressor-convert.png)

4. Your uncompressed `.swf` file(s) are written right beside them — ready to open in JPEXS or [Convert to FLA](convert-to-fla.md)!

---

### How Do I Re-Compress a Modified `.swf` Back into `.ssf`?

1. Open **Make Mods → `Use Pressor (compress / decompress)`**.
2. Leave **`Take care of garbage header`** (**①**) **checked**.
3. Click **`Compress files`** (**③**) (or **`Compress folder`**) and pick your `.swf` file(s).
4. Pressor writes the compressed `.ssf` file(s) with SSF2’s valid header intact!
