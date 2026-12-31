---
title: Compile a Mod Folder
summary: Compile an ActionScript 3 mod src folder under expansions/mods (or a decompiled engine2 folder) into a playable .swf using the bundled compiler.
order: 20
---

> **Quick Launch:** [Open "Compile a mod folder" in Mod Manager](ssf2mm://open/make-mods/compile-mod-folder)

![Compile a mod folder screen](../_images/ui-compile-mod-folder.png)

**Compile a mod folder** builds an ActionScript 3 mod source folder into a ready-to-run **`.swf`** using Mod Manager’s bundled Flex/AIR compiler (`Next2Flash`) — no manual SDK installation required.

## What Appears in the Dropdown

- **`engine2`** — Recompiles the decompiled core game engine if present.
- **Mod folders under `expansions/mods/`** — Every custom ActionScript mod folder that contains a `src/` folder *(the `template` folder is automatically hidden)*.

## How to Compile

1. Open **Make Mods → `Compile a mod folder`**.
2. Pick your mod folder (or `engine2`) from the dropdown.
3. Click **`Compile`**.
4. Read compiler progress and any ActionScript error messages directly in the status log at the bottom of Make Mods.

> **Contributing to built-in SSF2 Shell mods?** For compiling built-in mods from the `SSF2 Shell Base` repo directly into `SSF2 Shell/data/ssf2mm/`, use the one-click **Compile Shell Mod** tool inside [Contributing & Developer Setup](developer-setup.md).
