---
title: Debug Mode, Logs & Hitbox Viewer
summary: Launch SSF2 Shell with live error logging, view launcher logs, toggle the in-game FPS/debug overlay, and use built-in Debug Tools.
order: 40
---

Whether you are testing your own custom fighter/event or helping track down a bug to report on GitHub/Discord, **SSF2 Mod Manager** and **SSF2 Shell** include built-in debugging tools with zero extra setup.

## 1. One-Click Debug Mode (Launcher Home Screen)

Click **`Debug`** on the bottom-right of the Mod Manager home screen (callout **⑧** in [Tour of Mod Manager](launcher-overview.md)):

1. Mod Manager automatically enables Adobe AIR debug mode for `SSF2 Shell`.
2. It opens the live **SSF2** log window right alongside the game so you can watch boot messages, mod loading, and any uncaught ActionScript errors in real time.
3. When you close SSF2 Shell, Mod Manager **automatically turns debug mode back off** and closes the live log window cleanly — so normal launches stay fast!

## 2. Opening Logs Anytime

Click the **📄 Open log** icon on Mod Manager’s right sidebar anytime to open the log viewer window (`LauncherLogWindow`) and review launcher actions, installer steps, or recent game output.

---

## 3. In-Game Debug Tools (`SSF2 Shell`)

SSF2 Shell ships with the built-in **`Debug Tools`** (`debug.swf`) mod and lazy debug hooks:

- **Press `F5` in-game:** Toggles lazy debug / FPS counter overlay on or off without restarting the game.
- **Debug Console (`ShellDebugConsole`):** Press **`` ` ``** (backtick/tilde) while launched in Debug Mode to open or close the in-game debug console; missing hitbox linkage warnings and script alerts also log cleanly without silent crashes.
- **Hitbox Test Menu (`HitBoxTestMenu`):** Built-in hitbox testing menu wired into SSF2 Shell’s `debug_hitbox.menu` patch for inspecting character hitboxes and hurtboxes while developing or testing movesets.
- **Frame-Drop Logger:** Automatically notes significant gameplay hitches in the game log (ignoring pause screens) to help diagnose slow stages or heavy custom mods.

## 4. Reporting a Clean Bug Report

If you hit a crash or bug in Mod Manager or SSF2 Shell:
1. Reproduce the issue once using the **`Debug`** button on the home screen.
2. Copy the relevant error lines from the log window.
3. Note your version & channel from the bottom-right of Mod Manager (e.g., `v1.0` or `v1.0 (Exp) Build 30`) and which mod(s) were active.
4. Post it on [GitHub Issues](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/issues) or in the [SSF2 Mods Official Discord](discord.md).
