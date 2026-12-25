# SSF2 Mod Manager *(Source Code)*

> **Looking to download and play?**
> Grab the ready-to-play Windows build from **[SSF2-Mod-Manager-Build Releases](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/releases/latest)** — just unzip and run `SSF2ModManager.exe`.
>
> **Need guides or help?** Visit the **[SSF2 Mod Manager Wiki](https://ssf2-mods-official.github.io/SSF2ModManager/)**.

This repository contains the **C# / WPF source code** and **Wiki** for **SSF2 Beta Mod Manager**.

![.NET 8](https://img.shields.io/badge/.NET-8.0-blue) ![Platform](https://img.shields.io/badge/platform-Windows%20x64-lightgrey) ![License](https://img.shields.io/badge/license-MIT-green)

## Related Repositories

| Repository | Purpose |
|---|---|
| **[SSF2-Mod-Manager-Build](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build)** | **Plug-and-play Windows release** (Mod Manager + SSF2 Shell + `Check for Updates.exe`). Start here if you want to play! |
| **[SSF2ModManager](https://github.com/SSF2-Mods-Official/SSF2ModManager)** *(this repo)* | C# / WPF launcher, mod browser, RoA/Crusade porters, Make Mods toolkit, updater, and Wiki. |
| **[SSF2-Shell-Base](https://github.com/SSF2-Mods-Official/SSF2-Shell-Base)** | In-game SSF2 Shell `engine2` patches and modular ActionScript 3 `ssf2mm` mods. |

## Contributing & Building from Source

The fastest way to set up all 3 repos is via Mod Manager's built-in **Settings → Advanced → Developer Setup** — see the **[Contributing & Developer Setup Guide](https://ssf2-mods-official.github.io/SSF2ModManager/developer-setup.html)**.

### Manual Build

Requires Windows 10/11 (64-bit) and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/SSF2-Mods-Official/SSF2ModManager.git
cd SSF2ModManager
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj -c Release
dotnet publish src/SSF2ModManager.csproj -c Release -r win-x64 --self-contained true -o out
```

| Folder | Contents |
|---|---|
| `src/` | WPF Mod Manager app, services, tests, and `tools/TesterUpdate` (`Check for Updates.exe`) |
| `wiki/` | Markdown docs and static site generator (`wiki/_static/build-docs.ps1`) |

## Bug Reports

Please report bugs on **[SSF2-Mod-Manager-Build Issues](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/issues)**.

## Disclaimer

SSF2 Mod Manager is a fan project and is not affiliated with McLeodGaming.

## License

MIT. See [LICENSE](LICENSE).

## Credits

Created by **MasterWex**

- **SSF2 IDK** — David (stariwinkle)
- **Palette Maker (original)** — VAL
- **Discord Presence** — Jotardo
- **Voices Plus** — DemoGamerX
- **Command Bag & Milk Bag** — Bedoop
- **Testers** — Berd, Brayxen075, ComicalTNM, Haitam, LHG, MedK, PH || Smash Fan
