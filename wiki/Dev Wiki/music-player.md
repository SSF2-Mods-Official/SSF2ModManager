---
title: Music player
summary: My Jukebox mod: which class owns which part, what the mod patches, and the log lines.
order: 20
group: Match
---

# Music player

## Info

| Music player |
| --- |
| Mod id | `music_player` |
| Source | `shell/src/mods/music_player/src` in SSF2 Shell Base |
| Entry | `MusicPlayerMod` (coordinator) and `MusicPlayerUi` (jukebox view) |
| Patches | `playMusic`, plus the five pitch-shift calls through `PitchShiftBridge` |
| Log | `[music_player] ...` through `trace` (game log) |

My Jukebox is the built-in music mod: Options > Sounds, the Stage Select button, F3, Taunt while paused, and Taunt+Grab in menus all open the same jukebox view.

## Contents

1. [How it works](#how-it-works)
2. [Fixed](#fixed)
3. [Files](#files)
4. [Rebuild](#rebuild)
5. [Check](#check)
6. [References](#references)

## How it works

`MusicPlayerMod` and `MusicPlayerUi` are thin owners. Each part lives in a helper class that holds a typed back-reference (`mod` or `ui`) and reads shared state through `internal` fields. `MusicCatalog` keeps its public API and forwards per-track metadata and the song cache to two helpers. Hooks are added and removed with the same `helper.method` closure, so `onBootEnd` still detaches everything.

| Function | What it does | Log line |
| --- | --- | --- |
| `MusicPlayerMod.onPatchedPlayMusic` | A menu sound keeps the menu track already playing. `MenuReplay.keepId` returns that track. Menu Music with songs stays on that song, and an empty list stays on the stock track that was chosen. The song loops. It does not pick another one when it ends. An empty song name asks [0.9b characters and stages](v09b-compat.md) `v09b.stageMusic`. `announceSongHud` uses the id after `v09b_stage_music:` when that prefix is present, and otherwise `LevelData.stage`. `bgm_v09b_<id>.mp3` plays when that file is in Uploaded Songs. With no file, `playV09bSong` returns false and `SoundQueue.playMusicStock` plays the name the stage returned | `[music_player] v09b play name=`, `[music_player] song hud title=`, `[music_player] menu playlist id=`, `[music_player] menu playlist default`, `[music_player] playMusic local step failed`, `[music_player] stock play failed`, `[v09b] stage music id=` |
| `MusicPlaylistStore.removeSongFromPlaylist` | Removes a Menu Music song even when it is the only one. An empty list writes `enabled` false and clears `id` in `expansions/user/menu-music.json` | `[music_player] menu playlist default` |
| `MusicPlayerMod.applyBgmVolume` | Writes `SaveData.BGVolumeLevel` and the live music channel. The jukebox slider calls this | `[music_player] volume=` |
| `MusicModLocalPlayback.playLocalTrack` | Opens the file, transcodes non-Flash MP3 first, and loads it into a `Sound` | `[music_player] local load failed (<id>): <err>`, `[music_player] local play failed: <err>` |
| `MusicModMatchMusic.onModeStart` | Resets playback, `chooseMatchTrackId` (replay stamp, claim, override, playlist). `resolvePlayableMatchTrack` drops a frozen `bgm_v09b_*` with no mp3 (or a broken `v09s_*`) and picks another stage song. An adopted SWF class uses `playStageSound`. `MusicOverrideCodec.decode` supplies the track. An empty track leaves the stage song. A write uses `withTrack`, so `|bg=` stays. | `[music_player] match track id=`, `[music_player] match track skip id=`, `[music_player] replay music missing — using stage default (<id>)`, `[music_player] MODE_START ensure failed <id>` |
| `MusicPlaylistStore.save` | Writes the playlist JSON to disk and to `saveExtSet` | `[music_player] playlist save serialize failed`, `... write failed`, `... saveExtSet failed` |
| `MusicUiOnline.installOnlineMod` | Downloads a GameBanana pack, then `MusicPacks.sync` | `[music_player] online install start failed (<modId>)`, `[music_player] online install sync failed` |
| `MusicSongCache.mergeStockList` | Reads the stock `data/ssf2mm/music_player/list.json` (vanilla only: 185 `tracks`, the per-stage `stages` lists, and `other`). Pack songs come from `expansions/songs/packs/<id>/list.json` through `MusicPacks`, never from the stock list | — |
| `MusicPacks.rewriteLegacyIds` / `MusicPlaylistStore.migrateLegacy` | `bgm_legacy_*` ids still rewrite to pack-owned `bgm_*` after PSM moves; keep until all user playlists migrated off frozen legacy rows. | `[music_player] legacy rewrite` |
| `MusicSongCache.mergeDiskCache` | Merges `expansions/user/songcache.json` after the stock list. `MusicCacheFilter.keep(meta, stock)` keeps a cached track when it is stock or its pack `swf` / upload `file` exists. `MusicCacheFilter.listed` is false when that track has no sound file, no library sound, and no pack audio, and `MusicUiSongs.appendUnique` skips it, so a removed song does not stay in the list as `…` | `[music_player] songcache merge dropped=<n> (no stock entry, audio missing)` |
| `MusicModMatchMusic.onSongPicked` | Starts `playTrack` (async load) and claims the pick for the next match. The toast takes its title from `matchPickTitle(trackId)`, because `m_currentTitle` still names the previous song until the load finishes | `Match music: <title>` (MultiplayerManager notify) |
| `MusicModMatchMusic.onCameraBgLocked` | [Camera background](camera-background.md) SHIELD lock: `pickWeightedTrack` (or `bgm_v09b_<stage>`), claim, and `playTrack` | `[music_player] camera bg song stage=` |
| `MusicModMatchMusic.onCameraBgCleared` | Clears the match-music claim when the camera BG lock is cleared | `[music_player] camera bg song clear` |
| `MusicPlayerMod.onBootEnd` | Stops playback, detaches buttons, disarms the pause-Taunt and Taunt+Grab frames, and removes every hook | — |
| `MusicModInput.onKeyEvent` | F3 opens My Jukebox. Ctrl+Shift+M calls `toggleBgmMute` | `[music_player] mute`, `[music_player] unmute vol=` |
| `MusicModTransport.managerPlay` | Manager sync plays `trackId` through `playTrack`. A `positionMs` above 0 is applied with `seekRatio` after the track loads. When the jukebox view is closed, the song HUD shows | `[music_player] managerPlay id= pos=` |
| `MusicModTransport.syncFromSoundQueue` | When SoundQueue's song id changes, the local channel stops and that id becomes the current track, so a menu change is the song the mini player follows. While the mini player is muted for that sync, a track change does not send `previewMusic`. Next, previous, and the song list still send it | `[music_player] sync adopt id=` |
| `MusicModTransport.managerPause` | Pauses through `togglePause` when the jukebox is playing | `[music_player] managerPause` |
| `MusicModTransport.managerResume` | Plays again at `positionMs` through `seekRatio` or `togglePause` | `[music_player] managerResume pos=` |
| `MusicModTransport.managerSeek` | While playing, `seekRatio`. While paused, stores the position | `[music_player] managerSeek pos= paused=` |
| `MusicModTransport.managerState` | Track id, title, position, paused, and duration for `now-playing.json` | — |
| `MusicSeriesResolver.seriesKeyFromEntry` | Non-empty `icon` wins over `stageLogo`. Otherwise `stageLogo` yields `stage:{id}`. Desk uses `chibi_icon`. Jungle Island / Urban Champion / Venus use SSS clips when mapped; Smashville / Steel Diver use `stage:` | Desk → `icon:chibi_icon` |
| `MusicHardcodedLogos.forStage` | Smashville / Steel Diver: embedded PNGs from misc2 chids **843** / **904**. Export with `ffdec -zoom 8` (~304×304 / ~388×218); 1× rasters look soft when fit to icon size | — |
| `MusicStageVisuals.extractLiveLogo` | Clones `stagePreviewer`, peels depth-11 mark for other `stage:` keys | `[music_player] extractLiveLogo id= step=` |
| `MusicStageVisuals.extractSelectLogo` | Fallback peel from `{id}_stage_select` | — |
| `MusicSeriesResolver.attachIcon` | `icon:…` from the library. `stage:…` via `extractLiveLogo` then `extractSelectLogo`. Smash ball last — never tint full `_stage_select` | — |
| `MusicUiGrid.buildExpansionStageCells` | Other Stages and Expansion Stages are the first tiles on By Stage. Expansion Stages lists `ResourceManager.m_stageExpansions` plus uncovered folders. The main By Stage grid skips those expansion ids so a 0.9b stage is not also a top-level tile | `[music_player] expansion stages n=` |
| `MusicCatalog.adoptStageFileSongs` | When an expansion stage has no beta music list, prefer one `bgm_v09b_<id>` upload titled with the stage display name. Otherwise take the SWF Sound classes. `MusicStageSounds.frameSongTitles` pairs export leaves with frame-script `songName` strings when present | `[music_player] stage sounds id=<id> n=<n> via=upload\|swf` |
| `MusicUiSongs.songsForStageCell` | Stage song list is `songsForStage` only. Loose series tracks stay on By Series albums, not on a stage cell | — |
| `MusicModNowPlaying.announceSongHud` | Tries `hud.displayMusicInfo` (`via=hud`). On #1069, never reads `hud["music_info"]` (sealed HudMenu). `mountLibraryMusicInfo` parents a library `menu_hud.music_info` clone onto the hud (`via=hud-mount`) or `Main.Root` (`via=root`). Uses `GameLog`, not `trace` | `[music_player] song hud title=`, `[music_player] song hud via=hud\|hud-err\|hud-mount\|root\|mount-err` |
| `MusicModNowPlaying.restoreSongTitle` | Writes the full title on the clip's text field. Does not set dynamic props on sealed `TextField` | — |
| `MusicUiInput.padDown` | Polls every `SaveData.Controllers` entry with `IsDown(action, true)`. Keyboard Controllers and pads both work. Nav does not use raw `KeyboardEvent` codes. Search still uses Escape only on the text field | — |

## Fixed

### Jukebox nav ignored keyboard Controllers

`padDown` required `GamepadInstance`, so only physical pads worked. Keyboard Controllers also use `IsDown` (bound keys). The gate is gone; `onKey` stays search-Escape only.

### Opening the jukebox loads every pack song SWF

`startPackMetaCache` walked pack tracks missing `durationMs` and called `ensureResourcesLoaded` one-by-one (100+ SWFs). That stalled menus and matches. Titles already come from pack `list.json`. Duration fills when a song is focused or played. `startPackMetaCache` is a no-op; `stopPackMetaCache` runs on jukebox close and `MODE_START`.

### The song HUD drops the first letter

`displayMusicInfo` leaves the text field blank when the name is not a library song, and `restoreSongTitle` writes the full title when the field differs. A 0.9b match logged `name=v09b_stage_music` or a raw `stageMusic` string such as `bomberman_music`. `playV09bSong` used to return before `announceSongHud` unless the name started with `v09b_stage_music:`. It now announces from `LevelData.stage` for any embedded name, plays `bgm_v09b_<id>.mp3` when that file exists, and otherwise returns false so `playMusicStock` plays the name the stage returned. The log lines are `[music_player] v09b play name=<name> stage=<id>` and `[music_player] song hud title=<title>`.

### Song HUD missing on 0.9b match

`displayMusicInfo` can throw `ReferenceError: Error #1069` for non-library titles (`via=hud-err`). Reading `hud["music_info"]` on sealed HudMenu also throws #1069. `announceSongHud` mounts a library `music_info` clone onto the hud (`via=hud-mount`) or Root. Confirmed: Dracula's Castle logged `via=hud` with a visible banner.

### Expansion Stages leaves some stages out

A folder whose id is already a Beta stage was skipped, so it never entered `m_stageExpansions`. `uniqueExpansionId` keeps the Beta file and registers the folder as the next free id (`distantplanet2` when `distantplanet` is Beta). The jukebox folder lists those entries. Grab on stage select used to miss an id that is not on the main grid and open the first cell, Battlefield. `openStageSongs` looks in Expansion Stages, and if the id is still missing it opens that id. The log line is `[music_player] grab stage id=<id> grid=<main or expansion_stages>`.

### 0.9b stages on the main By Stage grid and in Expansion Stages

Expansion discovery injects into `mappings.stage`, and those ids could also become top-level By Stage tiles. `addStageTabCells` skips any id in `m_stageExpansions` (or under `expansions/stages/`). Check: Expansion Stages lists the stage; the main By Stage list does not.

### A 0.9b stage shows 0 songs

Those stages have no beta `music` array, so the jukebox list stayed empty. `adoptStageFileSongs` prefers `bgm_v09b_<id>.mp3` when that file exists, else the stage SWF's exported Sound classes. A name containing `MainTimeline_`, `bgm`, `music`, `medley`, `theme`, or `song` is kept. A file with none of those keeps every Sound. `playStageSound` plays the chosen class. The log line is `[music_player] stage sounds id=<id> n=<n> via=`.

### Match silence on a multi-song 0.9b stage (`v09s_*` / missing extract)

`chaosshrine2` picks one of three frame-script songs (`chaosshrine2`, `herosfanfare`, `roadtohero`). AIR never runs that script, so the jukebox adopts the three SWF Sound classes as `v09s_<id>_N`. `MODE_START` stamped that id into `musicOverride` and called `ensureResourcesLoaded`, which cannot load a synthetic id — log `unknown id v09s_chaosshrine2_2`, then `playMusic empty door=0`. A frozen playlist row `bgm_v09b_<id>` with no mp3 on disk did the same for `mushroomkingdom32`. `onModeStart` now plays `v09bClass` through `playStageSound`, skips missing extracts, and picks another playable stage song. Check: `[music_player] match track id=v09s_…` then `[music_player] stage sound id=` (or a real `bgm_` resource), not `ensureResourcesLoaded: unknown id`.

### A 0.9b stage lists the same song twice and extra series songs

`songsForStageCell` used to append `looseTracksForSeries`, so Mega Man uploads (Castle Wily, Skull Fortress, `bgm_upload_bgm_v09b_*`) appeared under Central Highway next to the adopted SWF class (`centralhighway2`) and the nice `bgm_v09b_*` title. Stage cells use `songsForStage` only. `adoptStageFileSongs` picks the upload with the stage display name when present, so the linkage title is not listed beside it. Upload files already named `bgm_v09b_*.mp3` keep that id instead of `bgm_upload_bgm_v09b_*`.

### Jukebox says missing stage song for a 0.9b upload

`adoptStageFileSongs` marked `bgm_v09b_<id>` with `v09bSound` true and an empty class. `playTrack` then called `playStageSound`, which notifies `missing stage song`. Upload rows play through `playLocalTrack` (`via=local`). Only a non-empty `v09bClass` uses `playStageSound`. Log: `[music_player][mem] playTrack:local id=bgm_v09b_<id>`.

### Mini player replaces the stage song

A 0.9b match logged `playTrack id=bgm_menu prev=v09b_stage_music`, and a later one logged `playTrack id=bgm_menunesmix` after `[v09b] stage music`. The muted mini player's `TrackChanged` called `PushSyncedSong`, and that command is `previewMusic` with `force` true. `previewMusic` starts the jukebox load and returns, so it never reaches the menu-music block. Entering sync pauses the mini player, and a track change from that player does not send `previewMusic`. Next, previous, and the song list still do. While a match is up, `previewMusic` also drops a menu id (`menumusic`, `menumusic1`, `menumusic2`, `meleemenu2`, or a name that starts with `bgm_menu`) and logs `previewMusic skipped — match held menu`.

### White rectangle instead of stage logo

Tinting a full `_stage_select` (or a mis-peeled preview plate) as the album symbol painted a white rectangle. `attachIcon` no longer uses that path; smash ball is the default when the peel misses.

### Smashville / Steel Diver logos

misc2 PlaceObject3 depth 11 uses character id **843** (Animal Crossing leaf) and **904** (Steel Diver cabin). No SymbolSSS / linkage name. `MusicHardcodedLogos` embeds PNGs exported from those chids; `attachIcon` prefers them before peel / smash ball.

### Soft / blurry Smashville and Steel Diver logos

Default ffdec sprite export is ~38×38 / ~49×28. Upscaling into icon slots looks soft. Re-export with `ffdec-cli -zoom 8 -selectid 843,904 -format sprite:png -export sprite <out> misc2.swf`, copy into `music_player/src/assets/logo_*.png`, rebuild.

## Files

| File | Role |
| --- | --- |
| `MusicPlayerMod.as` | Boot/teardown, hooks, `mod_menu.register`, `playMusic` patch |
| `MusicModTransport.as` | Queue, play/prev/next, pause/seek, repeat/shuffle, SoundQueue sync |
| `MusicModMatchMusic.as` | Match music: claim, MODE_START pick, replay stamp, match pause |
| `MusicModLocalPlayback.as` | Upload/folder playback through `flash.media.Sound`, and a stage SWF's Sound class |
| `MusicModTrackLoader.as` | Register uploads/folders/legacy and load/unload bookkeeping |
| `MusicModMenuFlow.as` | Catalog warmup, launch screen, menu show/hide, attract BGM |
| `MusicModButtons.as` | Sounds and Stage Select jukebox buttons |
| `MusicModInput.as` | F3, Taunt while paused, Taunt+Grab chord |
| `MusicModNowPlaying.as` | Now-playing publish, BGM hold flag, song HUD |
| `MusicPlayerUi.as` | Jukebox open/close, chrome, tabs, paint |
| `MusicUiGrid.as`, `MusicUiSongs.as`, `MusicUiSongList.as` | Album grid, song context, song list rows |
| `MusicUiPlaylistEdit.as` | Add/remove songs, rename/delete/save as pack, uploads |
| `MusicUiInput.as` | Per-frame Controller poll (`IsDown` on every entry). Keyboard + pad. Search Escape only on the field |
| `MusicUiTransport.as` | Now-playing bar wiring and backgrounds |
| `MusicUiDialogs.as`, `MusicFilterListPicker.as`, `MusicTilePicker.as` | Modal overlays and pickers |
| `MusicUiTrackSettings.as`, `MusicUiTheme.as`, `MusicUiSearch.as`, `MusicUiScroll.as`, `MusicUiOnline.as` | Settings menus, theme colors, search, scrollbar, online tab |
| `MusicCatalog.as`, `MusicTrackMeta.as`, `MusicSongCache.as`, `MusicStageSounds.as` | Stage roster, per-track metadata, `list.json` / `songcache.json`, expansion-stage Sound names |

## Rebuild

`powershell -NoProfile -ExecutionPolicy Bypass -File "work\mod_build.ps1" -Id music_player` from SSF2 Shell Base prints `[build_mods] OK music_player`. Tests: `node --test` in `music_player\tests`.

## Check

A strict compile (`"strict": true` in a temp copy of `asconfig.json`) has zero errors. That proves every moved call site resolves, because the normal build runs with strict off.

`python -m unittest discover -s tools\tests` in Shell Base runs `test_music_list.py`, which fails when the stock `list.json` names a song or stage missing from the vanilla mappings.

By Stage and By Series: Desk `chibi_icon`; Smashville maple leaf and Steel Diver cabin from previewer depth 11; no white rectangles. Other Stages hub is not a blank tile.


## References

1. [Built-in mods](built-in-mods.md) — the other bundled mods and how they load.
2. [Where things are](where-things-are.md) — repo and folder layout.
3. [Online sync](online-sync.md) — how the hosts match song reaches every player online.
4. [0.9b characters and stages](v09b-compat.md) — `v09b.stageMusic` is the song embedded on a 0.9b stage.
