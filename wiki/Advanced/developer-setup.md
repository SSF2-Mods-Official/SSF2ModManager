---
title: Contributing & Developer Setup
summary: Complete guide to setting up the 3-repo contributor workspace (SSF2ModManager, SSF2 Shell Base, Next2Flash) using Mod Manager's built-in Developer Setup window — prerequisites, golden rules, one-click builds, and PR workflow.
order: 50
---

> **Quick Launch:** [Open Developer Setup in Mod Manager](ssf2mm://open/settings/developer-setup)

Want to contribute features, bug fixes, porting improvements, or new built-in mods to **SSF2 Beta Mod Manager** and **SSF2 Shell**? Mod Manager ships with a built-in **Developer Setup** window that checks your installed tools, clones all three repositories, decompiles `engine2`, and gives you one-click compile buttons for Mod Manager, individual Shell mods, and `engine2.swf`.

---

## Step-by-Step Guide

:::steps
:::step 1. Install Prerequisites & Open Settings → Advanced → Developer Setup
![Annotated Settings Advanced section highlighting the Developer Setup button at the bottom](../_images/m-mm-settings-advanced.png)

**Do this:** Make sure all 4 prerequisites are installed and on your Windows `PATH` (**Git** `git`, **.NET 8 SDK** `dotnet`, **Python 3** `python`, and **Java JDK 11+** `java`). Then open **Mod Manager → ⚙️ Settings → `▸ Advanced` → `Developer Setup`** *(or click the **Quick Launch** button above)*.

**You should see:** The **`Developer Setup`** window opens showing repository paths and live tool status checks.

:::stuck Stuck on this step?
Just installed `git`, `dotnet`, `python`, or `java` while Mod Manager was already open? Close and reopen Mod Manager so it picks up your updated Windows `PATH`!
:::
:::step 2. Verify All 4 Tools Show `OK` & Click `Run Developer Setup`
![Annotated Developer Setup window showing Repo paths, Tool prerequisite checks (git/dotnet/python/java), Run Developer Setup, and one-click Compile Mod Manager / Compile Shell Mod / Compile Engine2 / Pull latest buttons](../_images/m-ui-developer-setup.png)

**Do this:** Confirm the **Prerequisites Tool Check** bar (**②**) displays **`OK`** for `git`, `dotnet`, `python`, and `java`, review the 3 repository paths (**①**) or leave defaults, and click **`Run Developer Setup`** (**③**).

**You should see:** Mod Manager clones any missing repositories (`SSF2ModManager`, `SSF2 Shell Base`, `Next2Flash`) and runs `shellbase.py engine` to decompile `engine2` into `SSF2 Shell Base/work/build/engine2/src/`!

:::stuck Stuck on this step?
Need to update your workspace later? Click **`Pull latest repos`** (**④**) anytime to run `git pull --ff-only` across all three repositories!
:::
:::step 3. Edit Code & Use the One-Click Build Buttons
![Zoomed step highlighting Run Setup and one-click Compile Mod Manager, Compile Shell Mod, and Compile Engine2 buttons](../_images/m-step-dev-build-loop.png)

**Do this:** Fork the target repo on GitHub, create a focused feature branch (`git checkout -b fix/my-change`), make your edits in VS Code, Cursor, or Rider, and click the matching one-click build button (**④**):
- **`Compile Mod Manager`** + **`Launch Dev Build`** — Builds `SSF2ModManager.exe` into `SSF2ModManager/out/`.
- **`Compile Shell Mod`** — Compiles your chosen built-in `ssf2mm` mod and auto-copies its `.swf` into `SSF2 Shell/data/ssf2mm/`.
- **`Compile Engine2`** — Rebuilds `engine2.swf` directly into `SSF2 Shell/data/engine/`.

**You should see:** Your build compiles cleanly with zero errors and drops right into your test build!

:::stuck Stuck on this step?
Follow the Golden Rule for in-game features: **always prefer a standalone `ssf2mm` mod** under `SSF2 Shell Base/ssf2mm-src/mods/<mod>/src/` using `ModHost` hooks instead of editing `engine2` directly!
:::
:::step 4. Verify Zero AS3 Errors in `Debug` Mode & Open Your Pull Request
![Zoomed step highlighting SSF2 Errors only, Only latest run, and Copy all buttons in the Log Window](../_images/m-step-debug-copy-errors.png)

**Do this:** Launch **SSF2 Shell** with **`Debug`** on the Home screen, test your changes, verify **0 uncaught AS3 errors** in **`SSF2 Errors only`**, then push your branch to your fork and open a Pull Request referencing the GitHub issue!

**You should see:** Clean gameplay, zero runtime errors in the [Log Window](debug-and-hitboxes.md), and a focused PR ready for review.

:::stuck Stuck on this step?
Need to inspect raw built-in game SWFs while debugging? Uncheck **`Compress data folder (.ssf)`** at the top of [Make Mods](make-mods.md), and re-check it when done!
:::
:::

---

## Complete Visual Reference

### Architecture — How the Project Is Split Across 3 Repositories

| Repository | Tech Stack | What Lives Here |
| --- | --- | --- |
| **`SSF2ModManager`** | C# / WPF (.NET 8) | The desktop launcher, GameBanana browser/installer, Manage Mods, Make Mods, Configure, Settings, and RoA/Crusade/MUGEN stage/buddy porters (`SSF2ModManager/src/`). |
| **`SSF2 Shell Base`** | ActionScript 3 / Python | Everything inside the modded game:<br>• `ssf2mm-src/mods/<mod>/` — Standalone AS3 Shell mods (`perf_boost`, `mod_menu`, `menu_editor`, `palette_maker`, `controller_profiles`, `music_player`, `stage_builder`, `expansions`, etc.).<br>• `patches/` & `tools/shellbase.py` — Minimal patches applied on top of vanilla SSF2 Beta 1.4.0.1 (`engine2.swf`). |
| **`Next2Flash`** | Toolchain (Flex/AIR + JPEXS) | Bundled compiler (`mxmlc`), JPEXS, and SWF tooling used to compile mods and `engine2`. |

### Annotated `Developer Setup` Controls

![Annotated Developer Setup window showing Repo paths, Tool prerequisite checks (git/dotnet/python/java), Run Developer Setup, and one-click Compile Mod Manager / Compile Shell Mod / Compile Engine2 / Pull latest buttons](../_images/m-ui-developer-setup.png)

| Callout | Section / Button | What It Does |
| --- | --- | --- |
| **①** | **Repository Paths (`SSF2ModManager`, `SSF2 Shell Base`, `Next2Flash`)** | Displays or lets you customize where each of the 3 repos lives on disk. |
| **②** | **Prerequisites Tool Check (`git`, `dotnet`, `python`, `java`)** | Verifies all 4 required CLI tools are installed and on your Windows `PATH` (`OK`). |
| **③** | **`Run Developer Setup` / `Re-run Developer Setup`** | Clones any missing repositories and runs `shellbase.py engine` to decompile `engine2` into `SSF2 Shell Base/work/build/engine2/src/`. |
| **④** | **One-Click Build & Pull Bar** | • **`Compile Mod Manager`** — Builds a fresh `SSF2ModManager.exe` into `SSF2ModManager/out/` (click **`Launch Dev Build`** to test!).<br>• **`Compile Shell Mod`** — Pick any built-in mod from the dropdown to compile and auto-copy its `.swf` straight into `SSF2 Shell/data/ssf2mm/`.<br>• **`Compile Engine2`** — Rebuilds `engine2.swf` directly into `SSF2 Shell/data/engine/`.<br>• **`Pull latest repos`** — Runs `git pull --ff-only` across all three repos. |

### Golden Rules for Contributors

1. **Launcher / installer / porting / UI features** → Edit `SSF2ModManager/src/`.
2. **In-game features** → **Always prefer an `ssf2mm` mod** under `SSF2 Shell Base/ssf2mm-src/mods/<mod>/src/` using `ModHost` hooks, patches, and events rather than modifying `engine2` directly.
3. **Core engine edits *(only when no hook exists)*** → Keep `engine2` changes minimal and expose a clean reusable `ModHost` hook so future mods never have to touch `engine2` again.
4. **Inspecting raw game SWFs:** Uncheck **`Compress data folder (.ssf)`** at the top of [Make Mods](make-mods.md) while inspecting raw `.swf` files, and re-check when done.

---

## More How-To Guides

### Prerequisite Download Links

- **Git** (`git`) — [git-scm.com](https://git-scm.com/)
- **.NET 8 SDK** (`dotnet`) — [dotnet.microsoft.com/download/dotnet/8.0](https://dotnet.microsoft.com/download/dotnet/8.0)
- **Python 3** (`python`) — [python.org/downloads](https://www.python.org/downloads/)
- **Java (JDK 11+)** (`java`) — [adoptium.net](https://adoptium.net/)

### Great First Areas to Contribute

- **GitHub Issues** — Bug fixes and small QoL improvements in `SSF2ModManager` or `SSF2 Shell Base` at [GitHub Issues](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/issues).
- **In-game `ssf2mm` mods** — Enhancing `mod_menu`, `menu_editor`, `music_player`, `palette_maker`, `controller_profiles`, or `stage_builder`.
- **RoA / Crusade / MUGEN porting** — Expanding GML compatibility and stage/buddy edge cases in `SSF2ModManager/src/Services/StagePorting/`.

:::details Troubleshooting Developer Setup

- **One of the 4 prerequisites still doesn’t show `OK`:** Confirm its `bin` folder is on your Windows `PATH`, then restart Mod Manager so it re-scans environment variables.
- **`Pull latest repos` failed due to local changes:** Commit or stash your work on your feature branch first, then re-run `git pull --ff-only`.

:::
