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
| Character | Folded into [Character import](character-import.md) browse (Detect any build) |
| Stage buttons | Make Mods → Stage. Four build buttons |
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
5. [Fixed](#fixed)
6. [References](#references)

## How to use it

Character import browse can point at a game folder; `Detect` picks the build and lists characters. For stages, open Stage and pick Import from 0.9b, Import from FMC 9B, Import from FMC Beta, or Import from Sandbox. Point at the game folder, or at `data` or `workshop` inside it. Check the rows to import.

## How it works

`Match` looks at the folder, its parents, and its immediate children. FMC Beta is `data/modes` plus `data/character`. FMC 9B is `data/character` plus `data/stage` and no `data/modes`. Sandbox is `SSF2 Sandbox.exe` or `workshop/character` or `workshop/stage`. 0.9b is `SSF2.exe` plus `data/DAT*.ssf`. A folder that is a different build is refused with that build's name.

`List` reads characters or stages for the page that opened the button. A 0.9b character file contains `getChar1`. A 0.9b stage file contains a `stage_` clip and no `getChar1`. FMC rows are the loose files in `data/character` or `data/stage`. Sandbox characters are `workshop/character`. Sandbox stages are `workshop/stage`. `PreferStages` keeps a beta file when the same id also has a timeline file, and keeps a named file when the same id also has a `DAT*` file. Files under `data/modes` are not listed.

The import does not write an FLA. After a character import, `CopyCharacterSidecars` copies `portrait.png`, `PA.png`, or `pa.png` to `PA.png`, copies `stock.png`, copies `costumes.json` or `costumes.as` under its own name, and copies `announcer.mp3` or `annuncer.mp3` to `announcer.mp3`. `render.png` stays in the source folder.

A stage's display name comes from `assets/config/stages.xml` (`name` on `<stages id>`), then from `assets/config/mappings.json` `stage[id].name`. A 0.9b folder has neither file. Its menu SWF exports `BattlefieldSlot_210` and `KonohaVillageRandomStage_btn_313`. The name is those words. FMC 9b's portrait symbol is `{id}_stage_select` in `data/menu/menu_modes.swf`. FMC Beta's is the same symbol in `data/menu/menu_stages.ssf`. The portrait is the bitmap fill on that symbol's own shape. One picture is saved whole. That includes a DefineBits JPEG, which needs the file's JPEG tables. Several fills, as on Bomb Factory, are drawn together without the button frame, at the bitmap's own size. A `<preview url>` in `stages.xml` is copied instead. `WriteStagePortrait` saves that picture as `stagepreview.png`. The name is written to `info.json` and to mappings `stage[id].name`. `StageSongStore.Write` saves the longest MP3 in the stage file as `expansions/songs/Uploaded Songs/bgm_v09b_<id>.mp3` and lists that track on the stage, so the song HUD shows the stage name.

| Function | What it does | What you see |
| --- | --- | --- |
| `BuilderImportService.Match` | Returns the build root when the folder is the button's build | A Sandbox folder on the 0.9b button says the folder is Sandbox |
| `BuilderImportService.List` | The character or stage files in that build. A stage row uses the config name, or the menu symbol's words | The checkbox list shows Battlefield, not battlefield |
| `BuilderImportService.PreferStages` | Drops a timeline file when a beta file has the same id. Drops a `DAT*` file when a named file has the same id | One row per stage id |
| `BuilderImportService.CopyCharacterSidecars` | Copies the portrait, stock icon, costumes, and announcer into the expansion folder | The portrait file in the expansion is `PA.png` |
| `BuilderImportService.WriteStagePortrait` | Copies the config preview, or saves the symbol's picture, to `stagepreview.png` | The stage tile shows that picture |
| `StageSongStore.Write` | Saves the stage MP3 as an uploaded song and puts it first on that stage's list | The song HUD shows the stage name |
| `BtnBuilderImport_Click` | Opens the folder picker, the checkbox list, then `ImportIntoShellAsync` for each checked row. A stage name that is not the id is saved with `NameStage`. A stage MP3 is saved with `StageSongStore.Write` | The log names each imported file and says `Stage song` |

## Files

| What | Path |
| --- | --- |
| `Match`, `List`, `PreferStages`, `CopyCharacterSidecars`, `WriteStagePortrait` | `src/Services/BuilderImportService.cs` |
| `StageSongStore.Write` | `src/Services/StageSongStore.cs` |
| Checkbox list | `src/Views/BuilderPickWindow.xaml` |
| Buttons | `src/Views/MakeModsWindow.xaml` `BtnBuilderImport_Click` |

## Check

```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter "BuilderImport"
```

`Match` accepts a folder with `SSF2.exe` and `data/DAT0.ssf` as 0.9b, and refuses that folder on the Sandbox button. `PreferStages` keeps the beta file and the named file. `CopyCharacterSidecars` writes `PA.png` from `portrait.png` and `announcer.mp3` from `annuncer.mp3`. When the 0.9b demo and FMC 9b folders are on this PC, Battlefield's row is named Battlefield and `WriteStagePortrait` writes a png. `Portrait_Keeps_The_Stage_Picture` checks that Bomb Factory and the Fortnite bus are wider than 300 pixels.

## Fixed

### Blurry stage picture with a black box

Bomb Factory's preview was a small tile with a black rectangle. `ComposeSymbol` saved a JPEG from the button frame, or drew the shape at icon size. The picture is the shape's own bitmap fill. One fill is saved whole, including DefineBits. Several fills are drawn at the bitmap's size, without the button frame.

## References

1. [Character import](character-import.md) — `ImportIntoShellAsync` writes the character expansion.
2. [Stage import](stage-import.md) — `ImportIntoShellAsync` writes the stage expansion.
3. [0.9b characters and stages](v09b-compat.md) — a 0.9b file plays after it is imported.
4. [0.9b engine and hazards](v09b-engine.md) — hazard port during import (Stage Class, not engine copy).
