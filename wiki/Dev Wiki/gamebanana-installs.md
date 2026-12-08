---
title: GameBanana installs
summary: Each 1-Click import records its GameBanana mod id in the build it went into, and Browse Mods marks those mods Installed.
order: 30
group: Mods
---

# GameBanana installs

## Info

| GameBanana installs |
| --- |
| Record | `GameBananaInstalls` (`src/Services/GameBananaInstalls.cs`) |
| File | `<shell>/expansions/user/gamebanana-installs.json` |
| Confirm | `OneClickReceiveWindow` (name box, stage preview picker) |
| File list | `GameBananaApiClient.GetRawFileListAsync` (`apiv13/File/<fileId>/RawFileList`) |
| Related | [One-click install](one-click-install.md), [Browse mods](browse-mods.md), [Soft extract](soft-extract.md) |

A 1-Click import remembers which GameBanana mod it came from, per Shell build. After Keep, the record lists only what you kept.

## Contents

1. [How to use it](#how-to-use-it)
2. [How it works](#how-it-works)
3. [In-place update](#in-place-update)
4. [Multiple files](#multiple-files)
5. [Fixed](#fixed)
6. [Files](#files)
7. [Check](#check)
8. [References](#references)

## How to use it

Download a mod from Browse Mods or a `ssf2mm:` link. When the GameBanana mod has **more than one file** (e.g. Halloween Pack with Eleven and Lady Dimitrescu), Browse Mods opens a file picker — check the archives to install (all checked by default), then Download or Queue runs one job per file. Loose beta files (not a Mod Manager pack) show a **Name** box per item. A single stage starts with the GameBanana mod name (Fountain of Dreams, not the prettified id of `draculascastle`). A stage also shows a **Preview** list: the PNGs in the archive and the GameBanana screenshots. After the import, Browse Mods shows **Installed** on that mod for the loaded build. Another build has its own record.

On launch or Check Updates, the manager offers updates when GameBanana has a newer file than any recorded `fileId`. Saying Yes runs an **in-place** SWF overwrite for ids you still have — not a full reinstall. Download Mods **Download** on an Installed card still does a full 1-Click if you want to change what you keep.

## How it works

A downloaded character folder and its SWF use the display name (`expansions/character/Riku/Riku.swf`). `info.id` stays the linkage. `CharacterInstallName` refuses a hash filename such as `riku f0240 17e72`. The GameBanana id goes into that folder's `info.json` as `gamebanana` and into the install record.

Soft-install calls `Record` with a provisional `files[]` slice. After Keep (or Cancel), `RecordKept` / `Clear` rewrites the truth: only surviving items, or the mod entry is removed.

| Function | What it does | Log line |
| --- | --- | --- |
| `GetRawFileListAsync` | Reads the plain-text path list for a GameBanana file before download. | `[oneclick] rawlist file=<id> files=<n> game=<n>` |
| `OneClickReceive.RawListHasGameFiles` | False when the list is non-empty and has no `.ssf`, `.swf`, `.zip`, `.rar`, `.7z`, or `ssf2mm-pack.json`. The launcher then shows "Can't install this mod" without downloading. | — |
| `OneClickReceive.DefaultDisplayName` | The name box's start value. One stage or one character in the download takes the GameBanana mod name; otherwise the name the file stores; a song keeps its id. | — |
| `OneClickReceive.PreviewCandidates` | PNGs in the archive, then the GameBanana screenshots (`_aPreviewMedia`). A chosen screenshot is downloaded and saved as `stagepreview.png`. | `[oneclick] preview stage=<id> from=<archive|gamebanana|none>` |
| `OneClickReceive.NameStage` | The in-game stage name is `StageSelectMenu.displayName(id)`: remembered name, then mappings `metadata.stage[id].name`, then the prettified id. So the confirmed name goes into `stage[id].name`. A new entry points at `expansions/stages/<id>/<id>.swf` with the `guid` the stage registers. `info.json` `name` gets it too (the manager's stage list). | `[oneclick] stage name id=<id> entry=existing|new guid=<0|1>` |
| `OneClickReceive.NamePair` | Stages only for IdentRewrite. A character's confirmed name goes through `ImportIntoShellAsync(displayNameOverride)` so IdentRewrite cannot collide Sound vs document. | `[oneclick] rename skip Character id=<id> reason=display-via-import`, `[oneclick] rename skip … reason=no-display-name-in-file` |
| `InstallAsync` | After each import, `StampInfo` / `ExpansionInfo.FillMissing` fills blank `info.json` fields. `GameBananaInstalls.Record` writes a provisional `files[{fileId,items}]` slice (merged for multi-file). | `[expinfo] fill id=` / `[oneclick] installed stages=1 characters=0 songs=1` |
| `GameBananaInstalls.Record` | Upserts one `files[]` slice for `fileId` under `mods[modId]`. Legacy `fileId` / flat `items` still written for older readers. | `[gbinstalls] record mod=<id> file=<id> items=<n>` |
| `GameBananaInstalls.RecordKept` | After Keep: replaces the mod entry with only kept items (per fileId). Empty keep removes the mod. | `[gbinstalls] kept mod=<id> files=<n> items=<n>` |
| `GameBananaInstalls.Clear` | Cancel undo: drop the mod entry (disk already removed). | `[gbinstalls] clear mod=<id>` |
| `GameBananaInstalls.InstalledModIds` | Mod ids that still have at least one kept item on disk. | `[gbinstalls] installed=<n> shell=<path>` |
| `GameBananaInstalls.ItemExists` / `ExpansionInfo.FindFolderById` | Folder named as the recorded id, or any sibling whose `info.json` `id` matches (display-name folders after [Stage import](stage-import.md) normalize). | — |
| `GameBananaInstalls.List` | Install entries with `Files[]` (each `fileId` + surviving items). | — |
| `GameBananaInstalls.KeptItems` | Surviving `(kind,id)` for a mod (optionally one fileId). | — |
| `GameBananaInstallUpdates.FindAsync` | Newest GB file id not among recorded file ids → update hit. | `[gbinstalls] updates n=<n>` |
| `OneClickReceive.ApplyInPlaceUpdateAsync` | Overwrite SWFs for kept ids present in the new archive; skip scrapped; return new ids for optional full install. | `[gbinstalls] inplace mod=<id> chars=<n> stages=<n> new=<n> skip=<n>` |
| `LauncherWindow.OfferInstalledModUpdatesAsync` | Notifies; auto or Yes runs in-place (not full soft-install). Soft extract only for newly kept ids. | `[gbinstalls] update offer n=<n> auto=<0\|1>` |
| `GameBananaInstalls.Uninstall` | Deletes every recorded item across `files[]`, then removes the JSON entry. | `[gbinstalls] uninstall mod=` |
| `DownloadModsPage` | Marks a card **Installed** when its mod id is in `InstalledModIds`. **Uninstall** calls this. | — |
| `BuildOneClickJobsAsync` | One GameBanana file → one job. Several files → `GameBananaFilePickWindow`, then one job per checked file. | `[browse] pick files mod=` |
| `DrainOneClickQueueAsync` | Soft-install, soft extract, Keep, then `RecordKept` / `Clear`. | `[oneclick] queue add` |
| `SanitizeExpansionFolderName` | `Uri.UnescapeDataString` before stripping illegal chars so `Captain%20Eleven` becomes `Captain Eleven`. | — |

## In-place update

When GameBanana has a newer file than any recorded `fileId`:

1. Download and classify that archive.
2. **Kept** = recorded items that still exist on disk.
3. Classified id in kept → overwrite `<id>.swf` (or song SWF) in the existing folder; leave `info.json`, costumes, CSS PNGs, `stagepreview.png`, names alone. No soft extract for those ids.
4. Classified id not kept and not on disk → skip (scrapped stay gone).
5. Classified id new (not in record) → optional full install + soft extract + Keep for those only.
6. `RecordKept` writes the new fileId and surviving items.

## Multiple files

A GameBanana mod can ship several archives under `_aFiles`. The picker lists every file. Each install records its own `files[{fileId, items}]` slice. Keep rewrites each slice to what you left. Updating downloads the newest GB file and in-place updates matching kept ids from any slice; it does not reinstall scrapped items from another file.

## Fixed

### Mod update offer queued profile URLs

Symptom: after Yes on “installed mods have a newer file”, queue said Nothing downloaded / Could not read 1-click link. Function: `OfferInstalledModUpdatesAsync` passed `https://gamebanana.com/mods/{id}` into `EnqueueOneClick`. Fix: enqueue `OneClickUrl` (`ssf2mm:…/mmdl/{latestFileId},Mod,{modId}`). Log: `[gbinstalls] update offer n=` then `[oneclick] queue add` with a parseable `ssf2mm:` URL.

### Record wrote before Keep

Symptom: update path could treat unchecked items as still installed. Function: `InstallAsync` → `Record` before Keep; `RemoveInstalled` deleted folders only. Fix: `RecordKept` after Keep; `Clear` on Cancel. In-place update uses surviving disk ids only.

### Multi-file download NullReferenceException

Download / Queue on a mod with more than one GameBanana file showed "Object reference not set to an instance of an object" and never opened the picker.

- Symptom: MessageBox from `BtnDownload_Click` / `BtnQueue_Click` with that NRE text (e.g. Halloween Pack 734823).
- Function: `GameBananaFilePickWindow` ctor — `ChkAll` `IsChecked="True"` in XAML fired `ChkAll_Changed` during `InitializeComponent` before `ListHost` existed.
- Log line: `ERROR: Download Mods file lookup failed | NullReferenceException` (now also `ERROR stack:`). Fixed by leaving ChkAll unchecked in XAML and setting it after the file rows are built; `RowBoxes` no-ops when `ListHost` is null.

### Multi-file Download opened one confirm per archive

`BtnDownload_Click` fired `ReceiveOneClick` for each file at once. Each async path showed its own confirm, and the second often lost the race so only one character installed (Halloween Pack). Download now uses the queue batch when `jobs.Count > 1`.

### Installed badge missed display-name stage folders

Symptom: Aquarium Park (and other stages renamed to their display name) still showed **Download** even though `gamebanana-installs.json` listed them. Function: `ItemExists` only checked `expansions/stages/<recordedId>`. Cause: [Stage import](stage-import.md) `StageFolderNormalize` moves the folder to `info.json` `name` while the record keeps the linkage id. Fix: `ExpansionInfo.FindFolderById` — folder name or matching `info.json` `id`. Same resolve for Uninstall and in-place `LiveSwfPath`. Check: record `dataquariumpark` with folder `Aquarium Park` → `InstalledModIds` contains the mod id.

## Files

| What | Path |
| --- | --- |
| Install record | `src/Services/GameBananaInstalls.cs` |
| Update detect / apply | `src/Services/GameBananaInstallUpdates.cs`, `OneClickReceive.ApplyInPlaceUpdateAsync` |
| Name, preview, raw list | `src/Services/OneClickReceive.cs`, `src/Services/GameBananaApiClient.cs` |
| Confirm window | `src/Views/OneClickReceiveWindow.xaml(.cs)` |
| Multi-file picker | `src/Views/GameBananaFilePickWindow.xaml(.cs)` |
| Installed badge / download | `src/Views/DownloadModsPage.xaml(.cs)` |

## Check

```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter "GameBananaInstalls|ApplyInPlace"
```

`Record` then `InstalledModIds` returns the mod id while the stage/character folder exists under that name **or** under a display name with matching `info.json` `id`, and drops it once that folder is deleted. `RecordKept` drops unchecked ids. In-place overwrite leaves `select.png` / `stagepreview.png` untouched.

## References

1. [One-click install](one-click-install.md) — download, classify, and import.
2. [Browse mods](browse-mods.md) — the page that shows Installed.
3. [Soft extract](soft-extract.md) — CSS / stagepreview bake (skipped for in-place kept ids).
4. [Where things are](where-things-are.md) — `expansions/user` and the build folders.
