---
title: Contributing & Developer Setup
summary: Set up the 3-repo dev workspace (SSF2ModManager, SSF2 Shell Base, Next2Flash) to build Mod Manager, Engine2, and Shell mods.
order: 50
---

> **Quick Launch:** [Open Developer Setup in Mod Manager](ssf2mm://open/settings/developer-setup)

![SSF2 Beta Mod Manager Developer Setup window](../_images/ui-developer-setup.png)

Want to help build features or fix bugs for **SSF2 Beta Mod Manager** and **SSF2 Shell**? Mod Manager includes a built-in **Developer Setup** window that clones the repos, decompiles `engine2`, and gives you one-click build buttons.

## 1. How the Project is Split (3 Repos)

- **`SSF2ModManager`** *(C# / WPF)* — The desktop launcher, GameBanana browser/installer, Manage Mods, Make Mods, RoA/Crusade/MUGEN porters, and roster indexer.
- **`SSF2 Shell Base`** *(ActionScript 3 / Python)* — Everything inside the modded game:
  - `ssf2mm-src/mods/<mod>/` — Standalone AS3 mods (`perf_boost`, `mod_menu`, `menu_editor`, `palette_maker`, `controller_profiles`, `music_player`, `stage_builder`, `expansions`, etc.).
  - `patches/` & `tools/shellbase.py` — Minimal patches applied on top of vanilla SSF2 Beta 1.4.0.1 (`engine2.swf`).
- **`Next2Flash`** *(Toolchain)* — Bundled Flex/AIR compiler (`mxmlc`), JPEXS, and SWF tooling used to compile mods and `engine2`.

## 2. Prerequisites

Install these tools and make sure they are on your `PATH`:

- **Git** (`git`) — [git-scm.com](https://git-scm.com/)
- **.NET 8 SDK** (`dotnet`) — [dotnet.microsoft.com/download/dotnet/8.0](https://dotnet.microsoft.com/download/dotnet/8.0) *(for compiling `SSF2ModManager`)*
- **Python 3** (`python`) — [python.org/downloads](https://www.python.org/downloads/) *(for `shellbase.py`)*
- **Java (JDK 11+)** (`java`) — [adoptium.net](https://adoptium.net/) *(for Next2Flash / Flex / JPEXS)*
- Any code editor you like (VS Code, Cursor, Rider, etc.)

## 3. One-Click Developer Setup

1. [Open Developer Setup in Mod Manager](ssf2mm://open/settings/developer-setup) *(or go to **Settings → Advanced → Developer Setup**)*.
2. Review or pick the folder paths for **SSF2ModManager**, **SSF2 Shell Base**, and **Next2Flash** (or leave the defaults).
3. Verify the **Tools** status bar shows `OK` for `git`, `dotnet`, `python`, and `java`.
4. Click **`Run Developer Setup`** *(or **`Re-run Developer Setup`**)*. This clones any missing repos and runs `shellbase.py engine` to decompile `engine2` into `SSF2 Shell Base/work/build/engine2/src/`.

## 4. Where to Make Changes (Golden Rules)

- **Launcher / installer / porting / UI features** → edit `SSF2ModManager/src/`.
- **In-game features** → **always prefer an `ssf2mm` mod** under `SSF2 Shell Base/ssf2mm-src/mods/<mod>/src/` using `ModHost` hooks, patches, and events instead of modifying `engine2` directly.
- **Core engine changes** *(only when no hook exists)* → keep `engine2` edits minimal and add a reusable `ModHost` hook so future mods can use it without touching `engine2` again.
- **Uncompressed `.swf` editing:** In **Make Mods** (top toggle), uncheck **`Compress data folder (.ssf)`** while inspecting or editing raw game SWFs, and re-check when done.

## 5. Build, Run & Debug Loop

Open **Settings → Advanced → Developer Setup** anytime for one-click builds:

- **`Compile Mod Manager`** — Builds a fresh `SSF2ModManager.exe` into `SSF2ModManager/out/`. Click **`Launch Dev Build`** to test it.
- **`Compile Shell Mod`** — Pick any mod from the dropdown and click **`Compile Shell Mod`** to compile and auto-copy the `.swf` straight into `SSF2 Shell/data/ssf2mm/`.
- **`Compile Engine2`** — Rebuilds `engine2.swf` straight into `SSF2 Shell/data/engine/`.
- **`Pull latest repos`** — Runs `git pull --ff-only` across all three repos.
- **Debugging in-game:** Click **`Debug`** on the Mod Manager home screen — it launches SSF2 in AIR debug mode, opens the live **SSF2** log window automatically, and exits debug mode + closes the log when you close SSF2.

## 6. Submitting Changes (PR Checklist)

1. **Fork** the repo you want to change (`SSF2ModManager` or `SSF2-Shell-Base`) and add your fork as a remote (or clone your fork into the repo path in Developer Setup).
2. Create a focused feature branch (`git checkout -b fix/my-change`).
3. Test in-game using **`Debug`** (verify zero uncaught AS3 errors in the SSF2 log) and confirm builds pass with 0 errors.
4. Open a pull request linking the relevant GitHub issue, with a short summary of what changed and how you tested it.

## Good First Areas to Contribute

- **GitHub Issues** — Bug fixes and small QoL improvements in `SSF2ModManager` or `SSF2 Shell Base`.
- **In-game `ssf2mm` mods** — New quality-of-life mods or improvements to existing ones (`mod_menu`, `menu_editor`, `music_player`, `palette_maker`, `controller_profiles`, `stage_builder`).
- **RoA / Crusade / MUGEN porting** — Expanding GML compatibility and stage/buddy import edge cases in `SSF2ModManager/src/Services/StagePorting/`.
