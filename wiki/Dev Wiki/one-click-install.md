---
title: One-click install
summary: A GameBanana ssf2mm link opens the launcher, then imports a 2.0 pack or loose beta files into the shell.
order: 20
group: Mods
---

# One-click install

## Info

| One-click install |
| --- |
| Receive | `LauncherWindow.ReceiveOneClick` |
| Classify | `OneClickReceive.ClassifyDirectory` |
| Document class | `SwfPackage.DocumentClass` |
| Song ids | `OneClickReceive.PlanSongIds` |
| Related | Launcher shell |

`IsOneClickLaunch` is a `ssf2mm:` argument. `ParseCliOptions` does not put that argument in Install, so startup opens the launcher only.

## Contents

1. [How it works](#how-it-works)
2. [Files](#files)
3. [Fixed](#fixed)
4. [Check](#check)
5. [References](#references)

## How it works

The link is `ssf2mm:https://gamebanana.com/mmdl/{fileId},Mod,{modId}`. `ClassifyDirectory` reads the archive.

A zip or an `.ssfe` with `ssf2mm-pack.json` `"format": "ssf2mm-pack"` is a Mod Manager 2.0 pack. `ClassifyArchive` reads it. `InstallAsync` calls `ModPackageService.DeployExtracted`, which copies each folder into the expansions folder for that mod's type.

Any other archive is loose files. `SwfPackage.DocumentClass` is the SymbolClass name stored for character id 0. `Main` is a beta file. `MainTimeline`, and a name that ends with `.MainTimeline`, is 0.9b and is left off the list. Olympus Coliseum is `chaosshrine_fla.MainTimeline`.

A path folder `9b`, `0.9b`, or `v.9b` is left off the list. When the archive has a `sandbox` folder, only files under that folder are listed. `Own Slot` starts checked. A folder whose name starts with `Over` is the same mod written over a stock stage, and it starts unchecked.

A song is a beta file whose id starts with `bgm` (`bgm_…` or compact `bgm…`). `PlanSongIds` keeps that id when neither `data/sound` nor mappings `music` already has it. When the id is taken, the assigned id prefers a free `bgm_*` from the file's id3 `songName` (`PreferredSongLinkage`); without a usable `songName` it becomes that id plus the next free number, starting at 2. `CharacterCloneService.RewritePairsAsync` writes the new id into the stage playlist and into the song SWF itself. `PlaceSongAsync` refuses to overwrite an existing sound file and writes the song file's `guid` into mappings under the assigned id. Keep labels a song with `songName` when present. Companion songs stay selected with their stage.

| Function | What it does | Log line |
| --- | --- | --- |
| `IsOneClickLaunch` | A `ssf2mm:` argument is a 1-click launch. | — |
| `ProtocolService.TryParse` | `ssf2mm:` GameBanana links, or a pasted Drive / MediaFire / Dropbox / archive.org / direct zip-swf URL | — |
| `HostUrlResolver.UnwrapRedirectTarget` | YouTube description `redirect?q=` → real file URL before host detect / resolve | Paste of a YT redirect 1-clicks MediaFire | |
| `HostUrlResolver.HostName` | Uses the URL **host** only (not `?q=` text) after unwrap | `youtube.com/redirect?…mediafire…` is not “mediafire” until unwrapped | |
| `DirectDownloadUrl` | `/mmdl/{fileId}` becomes `https://gamebanana.com/dl/{fileId}`. | — |
| `DownloadAsync` | Reads that file and reports bytes received. | `[oneclick] download total=9211095` |
| `FormatDownload` | The overlay text for those bytes. | — |
| `ReceiveOneClick` | Download → soft-install every default-selected item → [Soft extract](soft-extract.md) → **Keep** dialog with real `select.png` / `stagepreview.png` and pack display names. Unchecked rows are removed. Cancel undoes the soft install. | `[oneclick] receive` / `[oneclick] soft-install` / `[oneclick] keep` |
| `SoftInstallAndKeepAsync` | Soft-install → soft extract → naming dialog (only packs without a proper `info.name`) unless Settings **Choose what mods to keep**. | `[oneclick] soft-keep` / `keep naming n=` / `keep skip-dialog` |
| `ExpandKeepItemsFromPlaced` | Replace pack-only receipt rows with placed character / stage / alt folders. | `[oneclick] keep expand chars= stages= alts=` |
| `FilterKeepNeedsNaming` | Drops rows that already have a real display name (not empty / exact pack id). | `[oneclick] keep naming n=` |
| `BtnDownload_Click` / `DrainOneClickQueueAsync` | Multi-file Download Mods: soft-install every package, soft extract once, then one Keep dialog for all. | `[browse] download batch mod=<id> queued=<n>` |
| `ReceiptIntro` / `KeepIntro` | Soft-install uses `KeepIntro`: "Imported. Uncheck anything you do not want to keep." Name boxes use the pack `info.name` / file display name. | — |
| `NothingToInstallMessage` | When a download is not a pack and has no listed item, the launcher shows this error instead of an empty confirm list. It counts the 0.9b files and the unrecognized files and says the Shell needs a Beta 1.4.0.1 version of the mod. | `[oneclick] nothing to install nineb=<n> unknown=<n>` |
| `TempNote` | Names [Manager temp](manager-temp.md) (`%AppData%\SSF2ModManager\temp`) and says the download and anything left unchecked are deleted. The download overlay, `ReceiptIntro`, `NothingToInstallMessage` ("has been deleted"), and the canceled status all show it. `DownloadAsync` deletes the folder on cancel or error; `ReceiveOneClick` deletes it in `finally`. | `[oneclick] canceled file=<id>` |
| `DocumentClass` | SymbolClass character id 0. | — |
| `SwfPackage.RegisterCalls` | Reads the DoABC constant pool and returns each `register("<key>", "<value>")` the document class makes (value null when it is not a string). A stage has `register("stage", …)`, a song `register("music", "bgm_…")`, and `register("id", …)` is the real id. Fountain of Dreams' `DAT212.ssf` is `MenuStages` with `register("id","menu_stages")` and a `stage_txt` clip. | — |
| `ClassifyFile` | A beta file with a non-`Main` document class (`MenuStages`, `Misc2`, `Mappings`) replaces a game file and is not listed. Otherwise `register("stage")` is a stage, `register("music")` a song, `register("characters")` a character, and the id is `register("id")`; the old string heuristics run only when a file has no `register` calls. See [One-click identity](one-click-identity.md). | `[oneclick] kind=stage id=draculascastle selected=1` |
| `DecodeDisplayLabel` / `DefaultDisplayName` | Turns URL-encoded labels (`Captain%20Chris`) into spaces for the confirm name box. A lone character/stage still prefers a short GameBanana name; a YouTube Archive listing title (`[SSF2 Mods v0.9b]: … Mod Release!`) is cleaned or replaced by the SWF `OriginalName`. | — |
| `ClassifyAlts` | After `ClassifyArchive`, the launcher passes the build's character ids (`TakenCharacterIdsAsync`). Files for a character the build already has become one **Alt** item per folder; `Vanilla` and `Announcer` folders are left out. See [Character alts](character-alts.md). | `[oneclick] alts groups=<n> vanilla=<n> announcer=<n>` |
| Alt install | `IsFullCharacterAlt` → full `Install` under `expansions/character` + `info.json` `alts`. Else voice `InstallVoicePackAsync` (SWF copy only). See [Character alts](character-alts.md). | `[oneclick] alt kind=full\|voice` |
| `ClassifyDirectory` | Pack, stage, character, or song. Leaves out a 9b folder and prefers sandbox. | `[oneclick] kind=stage id=triplebaka selected=1` |
| `ClassifyArchive` | Zip/rar/7z extract, nested archives unwrapped, or a bare Flash file (`FWS`/`CWS`/`ZWS`) copied as `mod.swf` then classified | `[oneclick] classify bare-swf name=mod.swf` / `[oneclick] nested archive=` |
| `AttachCostumeSidecars` / Costume install | `register("misc")` or nearby `costume.as` / `costumes.json` / `misc.swf` → `costumes.json` on the character pack | `[oneclick] kind=costume` / `costume place id=` |
| `IsSwfOrSsfFile` / `ExtensionFromMagic` | Detects SWF magic so Drive lone-stage downloads are not opened as SharpCompress archives | — |
| `SaveYoutubeThumbAsync` | For YouTube Archive stage installs, downloads `hqdefault.jpg` into `_youtube/` so the confirm list can show a listing shot (reference only) | `[oneclick] youtube thumb id=<id> bytes=<n>` |
| `PreviewCandidates` | PNGs/JPGs in the extract: pack files, then `_youtube`, then `_gamebanana` — shown as reference next to a stage row; never written as `stagepreview.png` | — |
| `PreferredSongLinkage` | From id3 `songName` → sanitized `bgm_*`; empty name falls back to the file id. | — |
| `PlanSongIds` | Taken = sound file or mappings music key. Free id stays. Taken id → `PreferredSongLinkage` then `NextFreeLinkage`. | `[oneclick] song map from=bgm_x to=bgm_y via=songName\|suffix` |
| `PlaceSongAsync` | Rewrites the song SWF when the assigned id differs, then writes `data/sound/{id}.swf`. Does not overwrite an existing file. | — |
| `InstallAsync` | A pack calls `ModPackageService.DeployExtracted` ([Pack file allowlist](pack-file-allowlist.md) gates what lands). A stage calls [Stage import](stage-import.md) `ImportIntoShellAsync` with `skipFla`. A character calls [Character import](character-import.md) `ImportIntoShellAsync` with `skipFla` and `skipAssets` so art bootstrap does not gate the download. A song is copied to `data/sound`. Returns the placed character and stage ids for [Soft extract](soft-extract.md). | `[oneclick] installed stages=1 characters=0 songs=2` |
| Classic pickers | Character rows without `classicMode.series` / `teammates` show Universe + Partners. Stage rows without `classicUniverse` show Universe (+ New…). Fields already in the pack’s `info.json` are hidden. Writes [Classic Mode XP](classic-mode-xp.md) shapes on Import. | `[oneclick] classic char=` / `classic stage=` |
| `SoftExtractService.RunAsync` | Quiet boot that stamps CSS select and captures `stagepreview.png` for those ids, then quits | `[soft_extract] start` / `done` |
| `IsTimelineDocument` | `MainTimeline` or a name ending in `.MainTimeline` is left out. | `[oneclick]` does not list Olympus Coliseum. |
| `ReadSongGuid` | Prefer `Main_bgm_*$&lt;key&gt;` (Sandbox/FMC); else last ABC `guid` pool string. | — |
| `RunFfdecAsync` | Starts the FFDec worker with `n2f ffdec -- --worker`. | Without `--`, n2f logs `unrecognized arguments: --worker`. |

## Files

| What | Path |
| --- | --- |
| `IsOneClickLaunch` | `src/Services/ProtocolService.cs` |
| `DirectDownloadUrl`, `FormatDownload`, `DownloadAsync` | `src/Services/OneClickReceive.cs` |
| `ReceiveOneClick` | `src/Views/LauncherWindow.xaml.cs` |
| `ClassifyDirectory`, `PlanSongIds`, `InstallAsync`, `NothingToInstallMessage` | `src/Services/OneClickReceive.cs` |
| `DocumentClass`, `IsTimelineDocument` | `src/Services/SwfPackage.cs` |
| `RunFfdecAsync` | `src/Services/JpexsCliService.cs` |
| `RewritePairsAsync` | `src/Services/CharacterCloneService.cs` |
| Confirm list | `src/Views/OneClickReceiveWindow.xaml` |

## Fixed

### Multi-file Download only installed one archive
Symptom: Halloween Pack (and other multi-file GameBanana mods) showed a separate 1-click window per file; often only one character landed in the shell. Function: `BtnDownload_Click` / `DrainOneClickQueueAsync`. Cause: each file called `ReceiveOneClick` in parallel. Fix: when `jobs.Count > 1`, enqueue and run one queue drain so one confirm lists every package. Log: `[browse] download batch mod=<id> queued=<n>`.

### Display name showed `Captain%20Chris`
Symptom: Download Mods / 1-Click name box kept URL encoding from the SWF or mod title. Function: `DecodeDisplayLabel` / `DefaultDisplayName`. Fix: `Uri.UnescapeDataString` before showing or storing `OriginalName`. Check: `DefaultDisplayName_DecodesUrlEncodedSpaces`.

### Pack song reused a vanilla `bgm_` id
Symptom: Beta stage packs ship companion songs under stock linkages; install replaced `data/sound/bgm_*.swf` and Keep showed `Song: bgm_…`. Function: `PlanSongIds` / `PreferredSongLinkage` / `PlaceSongAsync`. Fix: taken ids remap from id3 `songName`, rewrite song + stage SWFs, Keep label uses `songName`. Log: `[oneclick] song map from=… to=… via=songName`.

### YouTube redirect paste failed MediaFire resolve
Symptom: paste `youtube.com/redirect?…&q=https%3A%2F%2Fwww.mediafire.com%2F…` logged `host=mediafire` then `MediaFire page has no download button`. Cause: `HostName` matched `mediafire` inside the query and fetched the YouTube HTML. Fix: `UnwrapRedirectTarget` reads `q=`; `HostName` uses URI host only. Check: `UnwrapRedirectTarget_youtube_q_to_mediafire`.

### Riku's folder was the download filename

Symptom: GameBanana file `riku_f0240_17e72` installed as folder `riku f0240 17e72`. The character name is `Riku`.

Function: `DownloadJobLabel` ignores a filename that is a word plus hex chunks and uses the mod title. `ChipLabel` drops a trailing `(v0.9b)`.

Log line: `[charfolder] rename from=rikuSBox to=Riku`

### Name in game used YouTube Archive title
Symptom: Super Janemba (and other Archive rows) filled **Name in game** with `[SSF2 Mods v0.9b]: Super Janemba Mod Release!` and baked that into `select.png`. Function: `DefaultDisplayName` took the lone-item `modName` (Archive `name` = video title). Fix: treat listing titles as bad; prefer SWF `OriginalName`, else `CleanListingTitle` (strip `[…]` / `Mod Release`). Check: `DefaultDisplayName_YoutubeListingTitle_UsesCleanName`.

## Check

```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter OneClickReceive
```

`IsOneClickLaunch` is true for `ssf2mm://https//gamebanana.com/mmdl/1768124,Mod,698679`. `DirectDownloadUrl` for that file is `https://gamebanana.com/dl/1768124`. `FormatDownload` at half of 9 MB says `Downloading… 50% (4.3 MB / 8.6 MB)`. `DocumentClass` says `Main` and `MainTimeline`. `ClassifyDirectory` checks Own Slot and leaves Over unchecked, and it lists the sandbox file when a `v.9b` folder is also present. `PlanSongIds` says `bgm_joggingcountdown2` when `bgm_joggingcountdown` is taken and there is no `songName`. With `songName` `Bomberman Theme` and a taken stock id it assigns a free `bgm_bombermantheme`. `NothingToInstallMessage` is null when an item is listed and names the 0.9b count when only 0.9b files were found.

`OneClickRealArchiveTests.FountainOfDreams_149685` classifies `%TEMP%\gbprobe\149685\fod.rar` (GameBanana file 387381) when it is present. The items are exactly `Song bgm_bloodytears` and `Stage draculascastle`.


## References

1. Launcher shell — the window that receives the link.
2. [Stage import](stage-import.md) — a taken stage id becomes the next free id.
3. [Character import](character-import.md) — a taken linkage is renamed and the display name stays.
4. [Where things are](where-things-are.md) — the shell folder the import writes into.
5. [Character alts](character-alts.md) — files for a character the build already has.
6. [GameBanana installs](gamebanana-installs.md) — names, previews, and the per-build install record.
7. [Pack file allowlist](pack-file-allowlist.md) — only SSF2 extensions are copied from a pack into expansions.
8. [Manager temp](manager-temp.md) — one AppData folder for downloads; **Temp folder** on Download Mods.
9. [One-click identity](one-click-identity.md) — how each mod type is identified (9b/beta character, stage, music, event).
10. [Soft extract](soft-extract.md) — quiet bake of CSS select and stage previews after import.
11. [One-click identity](one-click-identity.md) — register() kinds including costumes.
12. [Expansions install folder](expansions-install.md) — drop-folder scan.
