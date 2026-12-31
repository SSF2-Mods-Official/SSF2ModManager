---
title: Debug Mode, Logs & Hitbox Viewer
summary: Complete guide to launching SSF2 Shell in one-click Debug Mode, using Mod Manager's live Log Window filters, toggling F5 FPS and the in-game Debug Console (`), inspecting hitboxes, and filing clean GitHub bug reports.
order: 40
---

Whether you are troubleshooting a crashing mod, developing your own custom fighter/event, or filing a bug report on **GitHub Issues**, **SSF2 Mod Manager** and **SSF2 Shell** ship with complete one-click debugging and live logging tools — zero extra setup required.

---

## Step-by-Step Guide

:::steps
:::step 1. Launch SSF2 Shell Using the `Debug` Button on the Home Screen
![Annotated Mod Manager Home screen highlighting the bottom-right Debug launch button and sidebar Log icon](../_images/m-mm-home.png)

**Do this:** Close `SSF2.exe` if it’s already running, then click **`Debug`** in the bottom-right corner of Mod Manager’s Home screen *(instead of `Play`)*.

**You should see:** Mod Manager turns on Adobe AIR debug mode, launches **SSF2 Shell**, and opens the live **Log Window** beside the game automatically — and when you close `SSF2 Shell`, Mod Manager turns debug mode back off cleanly!

:::stuck Stuck on this step?
Need to read launcher logs without booting the game? Click the **📄 Log icon** on Mod Manager’s right sidebar anytime to open the Log Window manually!
:::
:::step 2. Reproduce the Issue or Inspect Live In-Game Debug Overlays
![Annotated Mod Manager Log Window showing log output area and bottom controls: Mod Manager, SSF2, SSF2 Errors only, Only latest run, Refresh, Copy all, and Clear](../_images/m-mm-log-window.png)

**Do this:** Reproduce the exact action that crashed or behaved unexpectedly (for example, picking a modded fighter, loading a custom stage, or testing hitboxes). While in-game you can also use built-in diagnostic shortcuts:
- Press **`F5`** anytime in-game to toggle the live **FPS & lazy debug counter overlay**.
- Press **`` ` ``** *(backtick/tilde)* while in **`Debug`** mode to open or close the in-game **`ShellDebugConsole`**.

**You should see:** Timestamped boot steps, mod init lines, frame-drop warnings, missing hitbox linkage warnings, and any uncaught ActionScript 3 errors stream live into the **Log Window**!

:::stuck Stuck on this step?
Remember that **`` ` ``** (`ShellDebugConsole`) only activates when you launched via **`Debug`** (normal `Play` launches keep debug mode off for maximum speed).
:::
:::step 3. Filter to `SSF2 Errors only` & Pinpoint the Exact Mod or Error
![Zoomed step highlighting SSF2 Errors only, Only latest run, and Copy all buttons in the Log Window](../_images/m-step-debug-copy-errors.png)

**Do this:** Inside the **Log Window**, click **`SSF2 Errors only`** (**②**) and check **`Only latest run`** (**③**) to strip out normal info chatter and reveal only errors from your latest launch!

**You should see:** Any ActionScript error, missing linkage, or broken mod ID jumps straight to the bottom of the window so you can identify the culprit in seconds.

:::stuck Stuck on this step?
Seeing an error inside a specific downloaded fighter or stage? Open [Manage Mods](manage-mods.md), uncheck **`Enabled`** on that mod to confirm the crash stops, and check for a newer version in **Download Mods**!
:::
:::step 4. Copy Logs & File a Clean Bug Report on GitHub Issues
![Annotated Settings Advanced and version/channel area showing where to check your exact Mod Manager version and channel](../_images/m-mm-settings-channel.png)

**Do this:** If you found a bug in **SSF2 Mod Manager** or **SSF2 Shell**:
1. In the **Log Window** with **`Only latest run`** checked, click **`Copy all`** (**④**).
2. Note your exact **version & channel** from the bottom-right corner of Mod Manager (for example, `v1.0` or `v1.0 (Exp) Build 30`) and list which mods were active.
3. Open a new issue on **[GitHub Issues](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/issues)** with your copied log and short reproduction steps! *(For bugs inside the external Peptide editor itself, report them on [otsono/Peptide Issues](https://github.com/otsono/Peptide/issues).)*

**You should see:** A clean, reproducible GitHub issue that developers can diagnose and fix right away!

:::stuck Stuck on this step?
Always file bug and crash reports on **[GitHub Issues](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/issues)** (not in chat) so every log, version number, and fix stays tracked cleanly!
:::
:::

---

## Complete Visual Reference

### One-Click `Debug` Button on the Home Screen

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
| **④** | **`Refresh`, `Copy all`, `Clear`** | **`Refresh`** reloads the log file immediately; **`Copy all`** copies the entire filtered log to your clipboard for GitHub bug reports; **`Clear`** wipes the display cleanly. |

---

### Built-In In-Game Debug Tools (`SSF2 Shell`)

SSF2 Shell includes the built-in **`Debug Tools`** (`debug.swf`) module and diagnostic hooks:
- **`F5` Key (Anytime In-Game):** Toggles the live **FPS & lazy debug counter overlay** on or off without restarting SSF2.
- **In-Game Debug Console (`` ` `` Backtick/Tilde):** When launched via **`Debug`**, press **`` ` ``** to open or close `ShellDebugConsole` live inside the game; missing hitbox linkage warnings and script errors also log cleanly without silent crashes.
- **Hitbox Test Menu (`HitBoxTestMenu`):** Built-in hitbox inspection menu wired into SSF2 Shell’s `debug_hitbox.menu` patch for inspecting character hitboxes and hurtboxes while testing custom movesets.
- **Frame-Drop Logger:** Automatically logs notable gameplay frame hitches (ignoring pause screens) to help pinpoint laggy custom stages or heavy mods.

---

## More How-To Guides

### Quick Bug-Report Checklist for GitHub Issues

When opening an issue at [SSF2-Mod-Manager-Build Issues](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/issues), include:
1. Your exact **Mod Manager version & channel** from the bottom-right corner (e.g., `v1.0` or `v1.0 (Exp)`).
2. The filtered output from **`Copy all`** in the **Log Window** (`Only latest run` checked).
3. Which **mods** were enabled and the exact 2–3 steps to trigger the bug.

:::details Troubleshooting Debug Mode

- **The Log Window didn’t show any `SSF2` lines:** Make sure you closed any already-running `SSF2.exe` first and launched via **`Debug`** (not `Play`), then click **`Refresh`** in the Log Window.
- **Where do I report a bug inside the Peptide visual editor?** Peptide is maintained independently by otsono — report Peptide-editor bugs directly at [github.com/otsono/Peptide/issues](https://github.com/otsono/Peptide/issues).

:::
