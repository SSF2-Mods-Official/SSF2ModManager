---
title: Use Pressor (Compress / Decompress)
summary: Convert between plain .swf files and SSF2's compressed .ssf format, handle garbage headers, or create a moddable copy of a game folder.
order: 30
---

> **Quick Launch:** [Open "Use Pressor" in Mod Manager](ssf2mm://open/make-mods/pressor)

![Use Pressor screen](../_images/ui-pressor.png)

**Pressor** converts between standard uncompressed **`.swf`** files and SSF2’s zlib-compressed **`.ssf`** data files.

## Options & Buttons Explained

- **`Take care of garbage header`** *(checked by default)* — Automatically strips/restores SSF2’s custom file header when uncompressing or compressing `.ssf` files. Leave this checked unless you specifically know a file doesn't use SSF2’s standard header.
- **`Uncompress files`** — Pick one or more `.ssf` files to turn into editable `.swf` files.
- **`Uncompress folder`** — Batch-uncompress all `.ssf` files inside a selected folder.
- **`Compress files`** — Pick one or more `.swf` files to repack into `.ssf` format.
- **`Compress folder`** — Batch-compress all `.swf` files inside a selected folder.
- **`Create moddable build`** — Copies a game folder into `Documents` and sorts/prepares its `data` folder for manual modding.

> **File naming tip:** A filename that already contains a dash (`-`) is written back cleanly to its parent folder.

## Quick Build-Wide Toggle in Make Mods

If you simply want your active SSF2 Shell `data/` folder uncompressed as `.swf` while inspecting or editing files, use the **`Compress data folder (.ssf)`** checkbox at the very top of [Make Mods](make-mods.md) — uncheck it to keep `data/` uncompressed as `.swf`, and re-check it when finished.
