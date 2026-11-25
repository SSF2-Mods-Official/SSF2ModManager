---
title: Manager temp
summary: One AppData folder holds Mod Manager downloads and extracts; it is swept on launch and after each job.
order: 36
group: Mods
---

# Manager temp

## Info

| Manager temp |
| --- |
| Root | `AppPaths.TempDir` → `%AppData%\SSF2ModManager\temp` |
| Jobs | `ManagerTemp.NewJob(kind)` |
| Sweep | `ManagerTemp.Sweep` |
| Open | Settings → **Temp folder** |
| Related | [One-click install](one-click-install.md) |

1-Click downloads and extracts live under one folder, not scattered as `ssf2mm-oneclick-…` under Windows Temp.

## Contents

1. [How it works](#how-it-works)
2. [Files](#files)
3. [Check](#check)
4. [References](#references)

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `AppPaths.TempDir` | Ensures `%AppData%\SSF2ModManager\temp` | — |
| `ManagerTemp.NewJob` | Creates `temp\<kind>-<guid>\` for a download or extract | — |
| `ManagerTemp.Sweep` | Deletes everything under `TempDir`, then best-effort deletes legacy `%TEMP%\ssf2mm-oneclick*` (and other leftover `%TEMP%\ssf2mm*` folders) | `[temp] sweep root=<n> legacy=<n>` |
| `ManagerTemp.Open` | Opens `TempDir` in Explorer | — |
| `OneClickReceive.DownloadAsync` / `ClassifyArchive` | Use `NewJob("oneclick")` instead of `Path.GetTempPath()` | — |

Sweep runs when the launcher opens and when Download Mods opens. Each 1-Click `finally` still deletes that job folder. Cancel deletes the download folder in the same way.

## Files

| File | Role |
| --- | --- |
| `src/Services/AppPaths.cs` | `TempDir` |
| `src/Services/ManagerTemp.cs` | `NewJob`, `Sweep`, `Open` |
| `src/Services/OneClickReceive.cs` | Download / extract under `TempDir` |
| `src/Views/SettingsWindow.xaml` | **Temp folder** button |
| `src/Views/LauncherWindow.xaml.cs` | Sweep on load |

## Check

```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter ManagerTemp
```

After a canceled download, that job folder is gone. **Temp folder** opens `%AppData%\SSF2ModManager\temp`.

## References

1. [One-click install](one-click-install.md) — download cancel and `TempNote`.
2. [Browse mods](browse-mods.md) — Download Mods page hosting the open button.
