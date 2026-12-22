| Plug-and-play tester |
| --- |
| Function | `ShellWorkspaceService.SelectShell`, `AppPaths.SelectNext2Flash` |

A tester folder keeps the exe, `SSF2 Shell`, `runtime`, and `Next2Flash` together. An empty saved path uses the sibling `SSF2 Shell` folder.

## Contents

1. [How it works](#how-it-works)
2. [Check](#check)
3. [References](#references)

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `SelectShell(exeDirectory, null)` | Returns `exeDirectory\SSF2 Shell` when that folder has `data` and a game exe. A sibling `Build` is used only when `SSF2 Shell` is absent. | |
| `SelectNext2Flash(exeDirectory, null, null)` | Returns `exeDirectory\Next2Flash` before any parent checkout. | `[setup] status n2f=` |
| `LoadInstallFolder` | With no saved launcher path, stores that `SSF2 Shell` folder. No folder picker. | |
| `play_out()` | Shell Base `build` writes the sibling tester `SSF2 Shell` folder. | |
| `scripts/tester-layout.ps1` | Manager release scripts write that same tester folder instead of `SSF2 Mod Manager Release`. | |
| `Check for Updates.exe` | Fetches the private tester repo with GitHub Desktop's git when the signed-in account can read it. | |

`ffmpeg`, `jre`, and `ffdec` resolve under `runtime` next to the exe.

## Check

`PlugAndPlay_UnsavedPath_UsesSiblingBuild_NotMachineCheckout` fails when the shell or Next2Flash path starts at `C:\Users\glwex\Documents\GitHub`, and when a missing saved path does not select sibling `SSF2 Shell`.

## References

1. [Where things are](where-things-are.md) — exe, shell, and tool folders.
