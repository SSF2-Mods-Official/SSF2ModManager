---
title: Debug Mode, Logs & Hitbox Viewer
summary: Complete guide to launching SSF2 Shell in one-click Debug Mode, using Mod Manager's live Log Window filters, toggling F5 FPS and the in-game Debug Console (`), inspecting hitboxes, and filing clean bug reports.
order: 40
---

Whether you are troubleshooting a crashing mod, developing your own custom fighter/event, or filing a bug report on GitHub/Discord, **SSF2 Mod Manager** and **SSF2 Shell** ship with complete one-click debugging and live logging tools — zero extra setup required.

---

## Part 1: Overview & Complete Visual Breakdown

### One-Click `Debug` Button on the Home Screen

![Annotated Mod Manager Home screen highlighting the bottom-right Debug launch button and sidebar Log icon](../_images/m-mm-home.png)

Clicking **`Debug`** (bottom-right of the Home screen) automatically performs three clean steps for you:
1. Turns on Adobe AIR debug mode for `SSF2 Shell`.
2. Opens the live **Log Window** automatically alongside the game so you can watch boot steps, mod loading, and uncaught ActionScript 3 errors in real time.
3. The instant you close `SSF2 Shell`, Mod Manager **automatically turns debug mode back off** and closes the live log window so normal `Play` launches stay fast!

*(You can also click the **📄 Log icon** on Mod Manager’s right sidebar anytime to open the Log Window manually.)*

---

### Annotated Mod Manager Log Window (`LauncherLogWindow`)

![Annotated Mod Manager Log Window showing log output area and bottom controls: Mod Manager, SSF2, SSF2 Errors only, Only latest run, Refresh, Copy all, and Clear](../_images/m-mm-log-window.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **Live Log Output View** | Displays timestamped diagnostic messages from Mod Manager and/or SSF2 Shell in real time. |
| **②** | **Source Filter Buttons (`Mod Manager`, `SSF2`, `SSF2 Errors only`)** | Switch views instantly:<br>• **`Mod Manager`** — Launcher, downloader, importer, and compiler logs.<br>• **`SSF2`** — All in-game SSF2 Shell output (mod init, stage/fighter loads, traces).<br>• **`SSF2 Errors only`** — Strips normal info lines and shows **only** ActionScript errors & warnings! |
| **③** | **`Only latest run` Checkbox** | Hides older sessions so you only see logs from the most recent launch. |
| **④** | **`Refresh`, `Copy all`, `Clear`** | **`Refresh`** reloads the log file immediately; **`Copy all`** copies the entire filtered log to your clipboard for Discord/GitHub bug reports; **`Clear`** wipes the display cleanly. |

---

### Built-In In-Game Debug Tools (`SSF2 Shell`)

SSF2 Shell includes the built-in **`Debug Tools`** (`debug.swf`) module and diagnostic hooks:
- **`F5` Key (Anytime In-Game):** Toggles the live **FPS & lazy debug counter overlay** on or off without restarting SSF2.
- **In-Game Debug Console (`` ` `` Backtick/Tilde):** When launched via **`Debug`**, press **`` ` ``** to open or close `ShellDebugConsole` live inside the game; missing hitbox linkage warnings and script errors also log cleanly without silent crashes.
- **Hitbox Test Menu (`HitBoxTestMenu`):** Built-in hitbox inspection menu wired into SSF2 Shell’s `debug_hitbox.menu` patch for inspecting character hitboxes and hurtboxes while testing custom movesets.
- **Frame-Drop Logger:** Automatically logs notable gameplay frame hitches (ignoring pause screens) to help pinpoint laggy custom stages or heavy mods.

---

## Part 2: Step-by-Step How-To Guides

### How Do I Find Out Which Mod Is Crashing or Throwing Errors?

1. Close `SSF2.exe` if it’s open.
2. On the Mod Manager Home screen, click **`Debug`** (bottom-right) instead of `Play`.
3. Reproduce the exact action that froze or broke (e.g., picking a modded fighter or loading a custom stage).
4. Look at the **Log Window** that opened beside the game and click **`SSF2 Errors only`** with **`Only latest run`** checked.

![Zoomed step highlighting SSF2 Errors only, Only latest run, and Copy all buttons in the Log Window](../_images/m-step-debug-copy-errors.png)

5. Read the error line — it usually prints the exact mod ID, fighter/stage name, or ActionScript error right at the bottom!

---

### How Do I File a Helpful Bug Report on GitHub or Discord?

1. Reproduce the bug once using the **`Debug`** button on the Home screen.
2. In the **Log Window**, click **`Copy all`** (**④** above) (check **`Only latest run`** first so the log stays focused).
3. Note your exact version and channel from the bottom-right corner of Mod Manager (for example, `v1.0` or `v1.0 (Exp) Build 30`) and list which mods were active.
4. Paste your log and short reproduction steps into [GitHub Issues](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/issues) or the [SSF2 Mods Official Discord](discord.md)!
