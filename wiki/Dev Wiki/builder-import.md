---
title: Builder import
summary: Make Mods lists characters or stages from a 0.9b, FMC 9B, FMC Beta, or Sandbox folder and imports the ones that are checked.
order: 71
group: Characters
---

# Builder import

## Info

| Builder import |
| --- |
| Buttons | Make Mods, Character and Stage. Four buttons on each |
| Match | `BuilderImportService.Match` |
| List | `BuilderImportService.List` |
| Import | [Character import](character-import.md) `ImportIntoShellAsync`, [Stage import](stage-import.md) `ImportIntoShellAsync` |
| Sidecars | `BuilderImportService.CopyCharacterSidecars` |
| Related | [0.9b characters and stages](v09b-compat.md) |

Each button asks for a folder. A folder that is that build shows a checkbox list. Checked rows are copied into the Shell as expansions, so versus and the other modes can load them.

## Contents

1. [How to use it](#how-to-use-it)
2. [How it works](#how-it-works)
3. [Files](#files)
4. [Check](#check)
5. [References](#references)

## How to use it

On Make Mods, open Character or Stage and pick Import from 0.9b, Import from FMC 9B, Import from FMC Beta, or Import from Sandbox. Point at the game folder, or at `data` or `workshop` inside it. Check the rows to import.

## How it works

`Match` looks at the folder, its parents, and its immediate children. FMC Beta is `data/modes` plus `data/character`. FMC 9B is `data/character` plus `data/stage` and no `data/modes`. Sandbox is `SSF2 Sandbox.exe` or `workshop/character` or `workshop/stage`. 0.9b is `SSF2.exe` plus `data/DAT*.ssf`. A folder that is a different build is refused with that build's name.

`List` reads characters or stages for the page that opened the button. A 0.9b character file contains `getChar1`. A 0.9b stage file contains a `stage_` clip and no `getChar1`. FMC rows are the loose files in `data/character` or `data/stage`. Sandbox characters are `workshop/character`. Sandbox stages are `workshop/stage`. `PreferStages` keeps a beta file when the same id also has a timeline file, and keeps a named file when the same id also has a `DAT*` file. Files under `data/modes` are not listed.

The import does not write an FLA. After a character import, `CopyCharacterSidecars` copies `portrait.png`, `PA.png`, or `pa.png` to `PA.png`, copies `stock.png`, copies `costumes.json` or `costumes.as` under its own name, and copies `announcer.mp3` or `annuncer.mp3` to `announcer.mp3`. `render.png` stays in the source folder.

| Function | What it does | What you see |
| --- | --- | --- |
| `BuilderImportService.Match` | Returns the build root when the folder is the button's build | A Sandbox folder on the 0.9b button says the folder is Sandbox |
| `BuilderImportService.List` | The character or stage files in that build | The checkbox list |
| `BuilderImportService.PreferStages` | Drops a timeline file when a beta file has the same id. Drops a `DAT*` file when a named file has the same id | One row per stage id |
| `BuilderImportService.CopyCharacterSidecars` | Copies the portrait, stock icon, costumes, and announcer into the expansion folder | The portrait file in the expansion is `PA.png` |
| `BtnBuilderImport_Click` | Opens the folder picker, the checkbox list, then `ImportIntoShellAsync` for each checked row | The log names each imported file |

## Files

| What | Path |
| --- | --- |
| `Match`, `List`, `PreferStages`, `CopyCharacterSidecars` | `src/Services/BuilderImportService.cs` |
| Checkbox list | `src/Views/BuilderPickWindow.xaml` |
| Buttons | `src/Views/MakeModsWindow.xaml` `BtnBuilderImport_Click` |

## Check

```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter "BuilderImport"
```

`Match` accepts a folder with `SSF2.exe` and `data/DAT0.ssf` as 0.9b, and refuses that folder on the Sandbox button. `PreferStages` keeps the beta file and the named file. `CopyCharacterSidecars` writes `PA.png` from `portrait.png` and `announcer.mp3` from `annuncer.mp3`.

## References

1. [Character import](character-import.md) — `ImportIntoShellAsync` writes the character expansion.
2. [Stage import](stage-import.md) — `ImportIntoShellAsync` writes the stage expansion.
3. [0.9b characters and stages](v09b-compat.md) — a 0.9b file plays after it is imported.
