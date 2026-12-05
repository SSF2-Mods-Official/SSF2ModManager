---
title: Character import
summary: One Import a character entry. Display name sets the folder. Linkage defaults from that name, not the file’s sonic-style id.
order: 70
group: Characters
---

# Character import

## Info

| Character import |
| --- |
| Import | `ShellCharacterCloneService.ImportIntoShellAsync` |
| Identity | `CharacterCloneService.ReadImportIdentity` |
| Preferred linkage | `ShellCharacterCloneService.PreferredLinkage` from the display name |
| Taken linkage | `ShellCharacterCloneService.NextFreeLinkage` |
| Folder | Same as the display name (`ExpansionFolderName`); a numbered id uses that id as the folder |
| Related | [Where things are](where-things-are.md), [Character assets editor](character-assets-editor.md), [Builder import](builder-import.md), [SWF security audit](swf-security-audit.md) |

Make Mods has one **Import a character** control. It accepts files, several files, or a game folder (Beta / 0.9b / FMC 9B / FMC Beta / Sandbox). The display name is editable. The linkage defaults from that name (`Amy`, not the file’s `sonic`). **Import** uses the same soft-install → soft extract → Keep path as a GameBanana download (`SoftInstallAndKeepAsync`). The expansion folder matches the display name when that id is free.

## Contents

1. [How it works](#how-it-works)
2. [On the roster](#on-the-roster)
3. [Files](#files)
4. [Check](#check)
5. [Fixed](#fixed)
6. [References](#references)

## How it works

Browse picks files and/or a folder. A folder that `BuilderImportService.Detect` recognizes lists that build’s characters for a checkbox pick; sidecars copy with `CopyCharacterSidecars`. Loose files and multi-select go straight to the name list. Each row has display name and linkage. Linkage starts as `PreferredLinkage` (display name → folder sanitize → game id), then `NextFreeLinkage`. The user can edit both. Import may ask which clones keep old assets, then optionally asks for a costume source (`ImportCostumeWindow`) so CSS select can be recolored with base `paletteSwapPA` ([Costume recolor](costume-recolor.md)). Skip leaves select unrecolored when the fighter has no palette in-file. Import calls `ImportIntoShellAsync` with those overrides. When the file’s linkage differs from the assigned id (Amy’s file still says `sonic`), `CloneAsync` always renames before the expansion is written. After import, each row’s **Assets** opens [Character assets editor](character-assets-editor.md).

| Function | What it does | What you see |
| --- | --- | --- |
| `PreferredLinkage` | Game id from the display name via `ExpansionFolderName` and `ExpansionGameId`. | Display `Amy` → linkage `Amy`. |
| `ChooseImportLinkage` | Uses the file linkage when it is free; otherwise `PreferredLinkage` (or an override). | Free `cristiano` stays `cristiano` even if the display name is Captain Cristiano. |
| `NextFreeLinkage` | Returns the linkage when free. When taken, that id plus the next free number from 2. | `Amy` taken → `Amy2`. |
| `ImportFolderName` | Folder equals the display name when the assigned id is that name’s game id. A numbered id uses the id as the folder. | Free `Amy` → folder `Amy`. `Amy2` → folder `Amy2`. |
| `SelectedImportPaths` | Keeps each chosen path once, in dialog order. | A blank path is dropped. The same path twice is kept once. |
| `CollectImportSources` | Files as-is. A Detected game folder → listed character files. A plain folder → `*.swf` / `*.ssf` that are not stages. | One Amy file, or every checked Sandbox character. |
| `BtnRunImportCharacter_Click` | Builds a one-click receipt from the name list (`DisplayName` / `LinkageOverride` / sidecars), then `SoftInstallAndKeepAsync`. Kept list shows the display name only (soft extract uses folder PNGs; no `assets.swf` nag). **Assets** appears only when that pack already has `assets.swf`. | Amy imports as folder `Amy`; Keep shows baked `select.png`. |
| `ImportIntoShellAsync` | Reads the file identity. Assigned id is `ChooseImportLinkage` (file id when free, else display-derived), then `NextFreeLinkage`. Renames with `CloneAsync` only when the file linkage differs. Folder from `ImportFolderName`. Display name stays the override; when that label is still the bare linkage, `ExpansionArtIdentity` / `UpgradePlaceholderNameFromSwf` promote SWF `displayName` (`Gohan` not `gohan`). Stub soft-fails. `skipFla` / `skipAssets` skip FLA export and [Character assets editor](character-assets-editor.md) bootstrap. | Note: `Linkage sonic was renamed to Amy`. Progress: `Assets bootstrap skipped (download install).` when `skipAssets`. |
| `SwfNineBApiStub.ApplyInFileAsync` | `-selectclass` + `-replace` for `com.mcleodgaming.ssf2api.core.SSF2API`, then bare `SSF2API` (default package). Soft-fails. | Note: `Updated embedded SSF2API stub for 0.9b`. |
| `SwfSiteLockStrip.ApplyInFileAsync` | Rewrites `SSF2Asset.initAPI` / root `initAPI` that paints the “Woah there!” black overlay when `LocalConnection.domain` is not on the allow-list. Keeps `SSF2API.init(src)` only. Export/replace budgets scale with fighter SWF size (large beta packs need more than a flat 10s). Soft-fails with progress `Site-lock strip skipped: timed out` when the budget is still short. | Note: `Removed site-lock overlay from initAPI`. |
| `BuildCloneReplacementPlan` | Renames the fighter id and id-prefixed exports in this SWF. | `sonic` → `Amy`. |
| `SwfPackage.DisambiguateDuplicateDocumentSounds` | After a rename, if a Sound and a sprite share one SymbolClass name, renames the Sound to `{name}_snd`. | Progress: `Renamed N Sound export(s)…` |
| `SwfPackage.IsStage` | A file with `backgrounds` is a stage. | Use [Stage import](stage-import.md). |

## On the roster

`RealExpansionsMod.autoRegisterPacks` lists `expansions/character/<folder>` when a fighter file exists. The game id is the folder name with non-alphanumerics turned into `_`. CSS chips prefer folder PNGs from [Soft extract](soft-extract.md); `assets.swf` is optional. Install paths pass `skipAssets: true` so JPEXS does not hang a large fighter. The Kept list after Make Mods import does not warn about a missing `assets.swf`.

| Function | What it does | Log line |
| --- | --- | --- |
| `autoRegisterPacks` | Writes the fighter into `mappings.character`. | `[real_expansions] auto-register <id> -> <path>` |
| `discoverExpansionEntries` | Skips the fighter file in a folder that already has one. | — |
| `captureAndDisposeExpansionCss` | Sidecar then unload. | `[ResourceManager] css capture id=<id> err=<err>` |

## Files

| What | Path |
| --- | --- |
| `ImportIntoShellAsync`, `PreferredLinkage`, `ImportFolderName` | `src/Services/ShellCharacterCloneService.cs` |
| `ReadImportIdentity` | `src/Services/CharacterCloneService.cs` |
| Browse / name list / Assets | `src/Views/MakeModsWindow.xaml` `PanelImportCharacter` |
| Builder detect / list / sidecars | `src/Services/BuilderImportService.cs` |
| Roster scan | `SSF2 Shell Base/ssf2mm-src/mods/expansions/src/RealExpansionsMod.as` `autoRegisterPacks` |
| `SwfNineBApiStub` | `src/Services/SwfNineBApiStub.cs` |

## Fixed

### Kept list said “(no assets.swf)”

Symptom: after soft-install Keep, Make Mods listed `Kung Fu Man (no assets.swf)`. Soft extract already bakes folder PNGs; `assets.swf` is optional. Fix: Kept label is the display name only; **Assets** shows only when `assets.swf` exists.

### Download install waited on assets.swf bootstrap

Symptom: adding a character from Download Mods / one-click stayed on `Filling assets.swf from fighter art…` (JPEXS `RewriteLinkageLabelsBatchAsync`) before the install finished. Function: `ImportIntoShellAsync` always awaited `ExpansionAssetsBootstrap.ApplyAsync`. Fix: `skipAssets` (same pattern as `skipFla`); one-click passes both. Check: progress `Assets bootstrap skipped (download install).`; fighter still registers without waiting on art inject.

### Amy.ssf landed as sonic2 / Sonic’s slot

Symptom: importing `amy.ssf` (display `Amy`, file linkage `sonic`) created `sonic2` with Sonic’s art path. Function: `ImportIntoShellAsync` used `NextFreeLinkage` on the file linkage. Fix: preferred linkage from the display name; always `CloneAsync` when the file linkage differs; folder from `ImportFolderName`. Check: Amy → folder `Amy`, fighter `Amy.swf`, display `Amy`.

### Shadow match is a black screen (`initAPI` site lock)

Symptom: training/VS with Shadow loads hitboxes (`shadowremastered`) then stays black; empty-stack `#1009` may also log. Cause: `SSF2Asset.initAPI` draws a 640×360 black `SSF2CustomMenu` when `LocalConnection.domain` fails `app#com.mcleodgaming.ssf2…`. Match load calls that `initAPI` from `ResourceManager.validateResource`. Fix: `SwfSiteLockStrip` on import / one-click. Check: no black overlay; match reaches `Initialized` / stage quality.

### Shadow dsmash empty-stack `#1009` (site lock still in the SWF)

Symptom: pack id `shadow` registers and hitboxes load (`shadowremastered` / `shadow initialized.`); Sonic VS is clean; Shadow VS throws `TypeError: Error #1009` on dsmash (and other moves). DownSmash frame1 sets `self = SSF2API.getCharacter(this) as shadowExt`; later frames call `self.createTimer` / `attachEffect` with no null check. Cause: live `shadow.swf` still contained `Woah there` because `SwfSiteLockStrip` soft-failed on the ~21MB fighter (flat 10s/20s JPEXS budget). Sonic under `data/character` has no site lock. Fix: size-scaled strip budgets; re-run strip so `Woah there` is gone from the fighter. Check: `MayContain(shadow.swf)` false; Shadow dsmash match has no new empty-stack `#1009` after quality settings.

### 0.9b `#1063` / `#1006` from an unpatched SSF2API stub

Timeline 0.9b files ship a stub that always forwards `addEventListener` / `createTimer` owner-first into `m_api`. Import applies `SwfNineBApiStub.ApplyInFileAsync`. Some packs embed default-package `SSF2API` (not `ssf2api.core`); export tries that name next. Check: fixture `SwfNineBApiStubTests`.

### FFDec `CURLY_OPEN` / `bm_taunt22#1` on Builder "import all"

Stub uses `-replace` only for `SSF2API`; soft-fail. Check: blackmage-style SWF imports without a blocking dialog.

### Mod Manager stuck on "Writing / Checking FMC 9b SSF2API stub"

One-shot `-selectclass` + `-replace`, hard 12s budget. Check: `ApplyInFile_LargeFreddy_FinishesUnderTenSeconds`.

### Boot stuck at ~80% after Amy import (`ui_tpl_Amy`)

Symptom: load bar freezes near 80%. Log ends at `[boot] ensureResourcesLoaded one id=ui_tpl_buu ok=true left=1` and never finishes `ui_tpl_Amy`. Cause: art bootstrap / FFDec xml2swf uniquify NPE wrote a 31-byte `assets.swf`. Function: `MenuSlotService.CommitReplacedSwf` refuses truncated output; `ExpansionAssetsBootstrap` restores `assets.swf.ssf2mm.bak`. Check: `AssetsLooksIntact` rejects &lt;1KB.

### Amy CSS still shows Buu after import

Symptom: boot works but selecting Amy shows Buu PA. Cause: restore left the Buu template; FFDec replace could not inject. Fix: `InjectPngsViaBitmapSwapAsync` (`StageAssetSwap`) fills select / cssp / icon without xml2swf. Check: Amy `assets.swf` hash ≠ buu; CSS portrait is Amy.

### Cristiano match Error #2136 after needless rename

Symptom: Download Mods installed Cristiano as `Captain_Cristiano` (display-derived id). Match threw `Error #2136` in `Captain_Cristiano()` → `Sound()`. JPEXS warned `Duplicate scriptpack path found (Captain_Cristiano#1)!`. The original file has document `cristiano` and Sound `cristiano_` (trailing underscore). Ident rewrite treated `_` as a boundary and `CompactIdent` treated `cristiano_` as the body, so both became `Captain_Cristiano`. Function: `ChooseImportLinkage` keeps free file id `cristiano`; `IsIdentifierRightBoundaryOk` no longer matches through `_`; `IsBodyClassAlias` skips prefixed exports; `DisambiguateDuplicateDocumentSounds` is a safety net. Character display no longer uses IdentRewrite. Check: `[import] linkage file=cristiano chosen=cristiano via=file`; Sound stays `cristiano_` / `{new}_`; match has no `#2136`.

## Check

```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter "NextFreeLinkage|PreferredLinkage|ImportFolderName|SelectedImportPaths|SwfNineBApiStub"
```

`PreferredLinkage` for display `Amy` is `Amy`. `NextFreeLinkage` says `Amy` is `Amy2` when `Amy` is taken. `ImportFolderName` keeps folder `Amy` when the id is `Amy`, and `Amy2` when the id is `Amy2`.

## References

1. [Where things are](where-things-are.md) — the shell folder the import writes into.
2. [Clone old assets](clone-old-assets.md) — keep source stock / PA on a numbered clone.
3. [Character assets editor](character-assets-editor.md) — preview and inject art into `assets.swf`.
4. [Builder import](builder-import.md) — Detect / List / sidecars used when browse picks a game folder.
5. [Stage import](stage-import.md) — a file with `backgrounds`.
6. [Clone a character](clone-character.md) — clone a fighter already in the Shell.
7. [0.9b characters and stages](v09b-compat.md) — load-time transform after import.
