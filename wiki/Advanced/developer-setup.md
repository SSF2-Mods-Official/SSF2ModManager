---
title: Contributing & Developer Setup
summary: Complete guide to setting up the 3-repo contributor workspace (SSF2ModManager, SSF2 Shell Base, Next2Flash) using Mod Manager's built-in Developer Setup window — prerequisites, golden rules, one-click builds, and PR workflow.
order: 50
---

> **Quick Launch:** [Open Developer Setup in Mod Manager](ssf2mm://open/settings/developer-setup)

Want to contribute features, bug fixes, porting improvements, or new built-in mods to **SSF2 Beta Mod Manager** and **SSF2 Shell**? Mod Manager ships with a built-in **Developer Setup** window that checks your installed tools, clones all three repositories, decompiles `engine2`, and gives you one-click compile buttons for Mod Manager, individual Shell mods, and `engine2.swf`.

---

## Part 1: Overview & Complete Visual Breakdown

### Architecture — How the Project Is Split Across 3 Repositories

| Repository | Tech Stack | What Lives Here |
| --- | --- | --- |
| **`SSF2ModManager`** | C# / WPF (.NET 8) | The desktop launcher, GameBanana browser/installer, Manage Mods, Make Mods, Configure, Settings, and RoA/Crusade/MUGEN stage/buddy porters (`SSF2ModManager/src/`). |
| **`SSF2 Shell Base`** | ActionScript 3 / Python | Everything inside the modded game:<br>• `ssf2mm-src/mods/<mod>/` — Standalone AS3 Shell mods (`perf_boost`, `mod_menu`, `menu_editor`, `palette_maker`, `controller_profiles`, `music_player`, `stage_builder`, `expansions`, etc.).<br>• `patches/` & `tools/shellbase.py` — Minimal patches applied on top of vanilla SSF2 Beta 1.4.0.1 (`engine2.swf`). |
| **`Next2Flash`** | Toolchain (Flex/AIR + JPEXS) | Bundled compiler (`mxmlc`), JPEXS, and SWF tooling used to compile mods and `engine2`. |

---

### Where to Find Developer Setup & What Every Button Does

Open **Mod Manager → ⚙️ Settings → `▸ Advanced`** (**④** below) and click **`Developer Setup`**:

![Annotated Settings Advanced section highlighting the Developer Setup button at the bottom](../_images/m-mm-settings-advanced.png)

![Annotated Developer Setup window showing Repo paths, Tool prerequisite checks (git/dotnet/python/java), Run Developer Setup, and one-click Compile Mod Manager / Compile Shell Mod / Compile Engine2 / Pull latest buttons](../_images/m-ui-developer-setup.png)

| Callout | Section / Button | What It Does |
| --- | --- | --- |
| **①** | **Repository Paths (`SSF2ModManager`, `SSF2 Shell Base`, `Next2Flash`)** | Displays or lets you customize where each of the 3 repos lives on disk. |
| **②** | **Prerequisites Tool Check (`git`, `dotnet`, `python`, `java`)** | Verifies all 4 required CLI tools are installed and on your Windows `PATH` (`OK`). |
| **③** | **`Run Developer Setup` / `Re-run Developer Setup`** | Clones any missing repositories and runs `shellbase.py engine` to decompile `engine2` into `SSF2 Shell Base/work/build/engine2/src/`. |
| **④** | **One-Click Build & Pull Bar** | • **`Compile Mod Manager`** — Builds a fresh `SSF2ModManager.exe` into `SSF2ModManager/out/` (click **`Launch Dev Build`** to test!).<br>• **`Compile Shell Mod`** — Pick any built-in mod from the dropdown to compile and auto-copy its `.swf` straight into `SSF2 Shell/data/ssf2mm/`.<br>• **`Compile Engine2`** — Rebuilds `engine2.swf` directly into `SSF2 Shell/data/engine/`.<br>• **`Pull latest repos`** — Runs `git pull --ff-only` across all three repos. |

---

### Golden Rules for Contributors

1. **Launcher / installer / porting / UI features** → Edit `SSF2ModManager/src/`.
2. **In-game features** → **Always prefer an `ssf2mm` mod** under `SSF2 Shell Base/ssf2mm-src/mods/<mod>/src/` using `ModHost` hooks, patches, and events rather than modifying `engine2` directly.
3. **Core engine edits *(only when no hook exists)*** → Keep `engine2` changes minimal and expose a clean reusable `ModHost` hook so future mods never have to touch `engine2` again.
4. **Inspecting raw game SWFs:** Uncheck **`Compress data folder (.ssf)`** at the top of [Make Mods](make-mods.md) while inspecting raw `.swf` files, and re-check when done.

---

## Part 2: Step-by-Step How-To Guides

### How Do I Set Up My Dev Environment From Scratch?

1. Install these 4 prerequisites and make sure they are on your `PATH`:
   - **Git** (`git`) — [git-scm.com](https://git-scm.com/)
   - **.NET 8 SDK** (`dotnet`) — [dotnet.microsoft.com/download/dotnet/8.0](https://dotnet.microsoft.com/download/dotnet/8.0)
   - **Python 3** (`python`) — [python.org/downloads](https://www.python.org/downloads/)
   - **Java (JDK 11+)** (`java`) — [adoptium.net](https://adoptium.net/)
2. Open **Mod Manager → ⚙️ Settings → `▸ Advanced` → `Developer Setup`** (or [Open Developer Setup](ssf2mm://open/settings/developer-setup)).
3. Confirm the **Tools** status bar (**②** above) shows **`OK`** for `git`, `dotnet`, `python`, and `java`.
4. Review the 3 repository folder paths (**①**) or leave the defaults.
5. Click **`Run Developer Setup`** (**③**) and wait for repo cloning and `engine2` decompilation to finish!

---

### How Do I Build, Test & Submit a Pull Request?

1. **Fork** the target repo (`SSF2ModManager` or `SSF2-Shell-Base`) on GitHub and add your fork as a git remote.
2. Create a focused feature branch (`git checkout -b fix/my-change`).
3. Make your edits in VS Code, Cursor, or Rider.
4. Use **Developer Setup’s** one-click buttons — **`Compile Mod Manager`** + **`Launch Dev Build`**, **`Compile Shell Mod`**, or **`Compile Engine2`** — to build with zero errors.

![Zoomed step highlighting Run Setup and one-click Compile Mod Manager, Compile Shell Mod, and Compile Engine2 buttons](../_images/m-step-dev-build-loop.png)

5. Launch **SSF2 Shell** with **`Debug`** on the Home screen and verify **0 uncaught AS3 errors** in the [Log Window](debug-and-hitboxes.md).
6. Push your branch to your fork and open a Pull Request referencing the GitHub issue with a concise summary of what changed and how you tested it!

### Great First Areas to Contribute
- **GitHub Issues** — Bug fixes and small QoL improvements in `SSF2ModManager` or `SSF2 Shell Base`.
- **In-game `ssf2mm` mods** — Enhancing `mod_menu`, `menu_editor`, `music_player`, `palette_maker`, `controller_profiles`, or `stage_builder`.
- **RoA / Crusade / MUGEN porting** — Expanding GML compatibility and stage/buddy edge cases in `SSF2ModManager/src/Services/StagePorting/`.
