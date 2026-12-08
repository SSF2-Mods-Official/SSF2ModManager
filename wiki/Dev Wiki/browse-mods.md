---
title: Browse mods
summary: The launcher's Download Mods page always lists GameBanana and YouTube Archive together, with unsupported GameBanana mods under Other.
order: 10
group: Mods
---

# Browse mods

## Info

| Browse mods |
| --- |
| Page | `Views/DownloadModsPage` |
| Feed | `GameBananaApiClient.BrowseIndexAsync` (game 5789), `SearchCategoryAsync`, `GetModDetailsAsync` |
| Filter | Category (**All**, **Installed**, Characters / Stages / …) + Discord-style search (`from:`, `after:`, `before:`) + pasted GameBanana / YouTube links; unsupported GB → **Other** |
| Sort | `CmbSort`: Newest / Oldest / Creator A–Z / Creator Z–A / Title A–Z / Title Z–A — `SortRows` after `EnumerateVisible` |
| Install | `LauncherWindow.ReceiveOneClickAsync`, the same path as a `ssf2mm:` link |
| Queue | **Queue** adds (no dups); **View queue** → **Start** closes the queue window, downloads all, then one multi-mod `OneClickReceiveWindow` |
| Temp | Page load sweeps leftovers; open the folder from Settings → **Temp folder** ([Manager temp](manager-temp.md)) |
| Author | Click author name → puts that name in the search box (`Author_Click`) |
| Dedupe | Archive rows whose `youtubeId` appears in a GB `_sText` or `_aEmbeddedMedia` are hidden (`YoutubeIdParser`) |
| Installed | `GameBananaInstalls.InstalledModIds` / Archive installs for the page's Shell; see [GameBanana installs](gamebanana-installs.md). Category combo **Installed** lists only those cards (`Visible` filter `installed`). An installed card shows **Installed** and **Uninstall** (`UninstallVisibility`). Queued cards show **Remove from queue**. **Share** copies `PageUrl`. The launcher calls `DownloadModsPage.RefreshInstalled` after a 1-Click import. |
| Related | [One-click install](one-click-install.md), [Launcher and shell](launcher-shell.md) |

Download Mods always merges GameBanana and the YouTube Archive ([Archive mods](archive-mods.md)) — there is no source dropdown. GameBanana mods that mention 0.9b stay hidden; unsupported ones land in **Other**.

## Contents

1. [How to use it](#how-to-use-it)
2. [How it works](#how-it-works)
3. [Check](#check)
4. [References](#references)

## How to use it

Always shows GameBanana + YouTube Archive. Pick a category or **All** (unsupported GameBanana mods land in **Other**). **Installed** (under All) shows only mods already in this Shell build. **Sort** is one combo: Newest, Oldest, Creator A–Z / Z–A, Title A–Z / Z–A. The category combo stays narrow so the search box has room. Search is beside **View queue** and accepts Discord-style filters, comma-separated: `from:Name`, `from:A,B`, `after:YYYY-MM-DD`, `before:YYYY-MM-DD`, or a range `YYYY-MM-DD..YYYY-MM-DD`, plus plain text. Paste a GameBanana mod URL, an `ssf2mm:` link with a Mod id, or a YouTube link to show that mod. Click an author to fill `from:…`. **Download** installs immediately. **Queue** only adds (duplicates ignored); a queued card shows **Remove from queue**. An installed card shows **Uninstall**. **Share** copies the mod page link. **Start queue** closes the queue window, downloads every queued mod, then opens one 1-Click page listing all of them.

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `BrowseIndexAsync(page, 50)` | `Mod/Index?_aFilters[Generic_Game]=5789`, 50 records a page, newest first. On 2026-10-15 the whole game was 160 mods, 76 of them mention 9B, so 84 can show. Records have `_sName`, `_sVersion`, `_aRootCategory`, `_aSubmitter`, `_aPreviewMedia`, likes and views, and no description. The old `Game/5789/Subfeed` returns 15 a page whatever `_nPerpage` says, and its 220 count includes questions, requests and threads. | none |
| `DownloadModsPage.PaintFromCache` | Paints the disk snapshot before any GameBanana call. `WaitForNetworkBeforePaint` is false. Leaving the page and opening it again runs `CheckForNewAsync`. There is no Refresh button. | `[browse] cache paint mods=` |
| `DownloadModsPage.LoadAllAsync` | Background check after the paint. New ids become `added`. Status is `done/total checking`, then `N new`. | `[browse] load pages=<n> shown=<n> added=<n> cache=fresh\|paint\|miss` |
| `OneClickReceive.SaveDownloadAsync` | Writes the download stream. No folder scan and no per-chunk UI update. `ShouldScanFileList` is false, so the file list is not fetched before the save. | `[oneclick] download total=` |
| `BrowseModsCache` | Disk cache under AppData (`BrowseMods/`): catalog snapshot + per-mod details keyed by id + `_tsDateModified` / version. A snapshot inside the 6h TTL is reused and does not hit GameBanana. **Refresh** is the only open-path fetch. Launcher keeps one `DownloadModsPage` per shell so tab switches do not reset feeds. | `[browse] cache hit id=` / `miss id=` |
| `BitmapImageCache` | Local file thumbs: `OnLoad` + freeze, size-capped. Remote card thumbs: `OnDemand` (no freeze) so WPF can download; each `BrowseRow` keeps its own image. | — |
| `DownloadModsPage.ApplyFilter` | Marks Installed first, then filters the rows already loaded. Status is `shown/total · N new` once `LoadAllAsync` finishes (`· 0 new` when nothing was added). Category `installed` keeps only `Installed` rows. | `[browse] shown=<n> …` |
| `BrowseSearchInput` | Search keystrokes wait `DebounceMs` and then call `ApplyFilter`. `RefetchOnKeystroke` is false, so typing does not fetch GameBanana. | — |
| `DownloadModsPage.SelectedFilter` | Combo label → kind: All → `all`, Installed → `installed`, else feed kind. | — |
| `SuppressArchiveDupes` | For each GB row, YouTube ids from `_sText` / `_aEmbeddedMedia` that exist in the Archive index go into `_suppressYoutubeIds`. | `[browse] suppress yt=<id> via=gb-<modId>` |
| `GetModDetailsAsync` | `Mod/<id>?_csvProperties=_sName,_sText,_nDownloadCount,_aFiles,_aPreviewMedia,_aEmbeddedMedia`. `_sText` is the description; `_aEmbeddedMedia` is often a YouTube URL list (not in `_sText`). | `[browse] details mods=<n> failed=<n>` |
| `SearchCategoryAsync` | Category feeds with a real id: Events 49482, Music 49485 (empty on GB today), Characters 16597, Stages/Maps 6672, General/Game files 4259. Tutorials and Intros stay at 0 and filter the game feed. **All** also reads every feed with an id; a mod already listed takes that feed's kind. | none |
| `BrowseModFilter.KindFor` | Maps the root category to a filter kind: Characters → character, Maps → stage, Sounds or Music → music, anything else → mod. | none |
| `BrowseModFilter.MentionsNineB` | True when the name, version or description says `9b` as its own token (`0.9b`, `v0.9B`, `V.9b`, `9B/FMC`). Any mention hides the mod, even next to `Sandbox` or `Beta`. CR7 (720946) is hidden by its description's `(0.9b)`. | none |
| `BrowseSearchQuery.Parse` | Comma/space-separated tokens; `from:` (multi OR), `after:` / `before:`, or `start..end` range; leftover is free text. Pasted GameBanana / YouTube / `ssf2mm` links set `LinkGameBananaModId` / `LinkYoutubeId` via `TryExtractLinks`. | none |
| `BrowseSearchQuery.MatchesLink` | When a link was pasted, keeps only the matching GB mod id or Archive YouTube id. | none |
| `LoadDetailsAsync` | Copies description, files, embeds, and `PreviewMedia` when the index row lacks images. Unsupported → `other`; YT ids suppress Archive. | `[browse] details mods=<n> failed=<n>` |
| `DownloadModsPage.SelectedSort` | Parses the one Sort combo into field + ascending. | — |
| `DownloadModsPage.SortRows` | After the filter: date / creator / title with direction from that choice. | — |
| `BrowseRow.Visible` | Category + `BrowseSearchQuery` (author, date range, free text). Dates use GB `_tsDate*` or Archive `uploaded`. | none |
| `Author_Click` | Sets `TxtSearch` to `from:…` for that card’s author. | none |
| `LauncherWindow.EnqueueOneClick` | Add-only; returns false on duplicate key. Stores `BrowseKey` (`gb:` / `a:`). | `[oneclick] queue add` / `queue skip dup` |
| `LauncherWindow.RemoveOneClickByBrowseKey` | Drops every queued job for that card. | `[oneclick] queue remove key=` |
| `GameBananaInstalls.Uninstall` / `ArchiveInstalls.Uninstall` | Deletes recorded items via `UninstallItems`, clears the install record. | `[gbinstalls] uninstall` / `[archive] uninstall` |
| `DownloadQueueWindow.BtnStart_Click` | Calls `StartOneClickQueue` then closes the window. | none |
| `DrainOneClickQueueAsync` | Downloads all, one `OneClickReceiveWindow(packages)`, then `InstallAsync` per package. | `[oneclick] queue…` |
| `HostUrlResolver.OpenDownloadAsync` | MediaFire/Drive resolve with Referer + one HTML retry. | `[archive] resolve host=…` |


## References

1. [One-click install](one-click-install.md): the `ssf2mm:` link path, which also leaves 0.9b files out.
2. [Launcher and shell](launcher-shell.md): where the Download Mods page opens and which Shell it installs into.
3. [Archive mods](archive-mods.md): YouTube-sourced Character/Stage index, host resolve, and Archive installs.
4. [Manager temp](manager-temp.md): download folder and **Temp folder** button.
