---
title: Camera background
summary: Stage Select SHIELD locks another stage's camera art. Hold SHIELD one second to also claim a song from that stage.
order: 35
group: Stages
---

# Camera background

## Info

| Camera background |
| --- |
| Mod | `camera_background` |
| Flag | `backgroundStage` (session) |
| Online | `musicOverride` via [Music player](music-player.md) `MusicOverrideCodec` (`track\|bg=stageId`) |
| Related | [Menu background](menu-background.md), [Stage background](stage-background.md) |

SHIELD on a hovered stage locks that stage's camera backgrounds for the next match. The menu paints a preview. Hold SHIELD for one second to also claim and preview a song from that stage.

## Contents

1. [How to use it](#how-to-use-it)
2. [How it works](#how-it-works)
3. [Files](#files)
4. [Check](#check)
5. [Fixed](#fixed)
6. [References](#references)

## How to use it

On Stage Select, hover a stage and press **SHIELD** (not with Taunt). The menu backdrop becomes that stage's camera art. Keep holding SHIELD for **one second** to claim a song from that stage's list (weighted pick) and start playing it. Release earlier for BG only. Press SHIELD again, or SPECIAL when a BG is locked, to clear. **Space BG** on the edit bar locks `menu_space` instead. The lock clears on every finished match (`MODE_END` — `MATCH_END` also runs on exit, so it must not mean “keep”). Main Menu / events menu also clear.

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `CameraBackgroundMod.onGesture` | SHIELD + hovered stage sets `backgroundStage` and menu preview, then starts a 1s hold timer for the song. | `[camera_background] song hold start id=` |
| `CameraBackgroundMod.onSongHoldFrame` | While SHIELD stays down for 1000ms, emits `camera_background.locked`. Release early cancels the song only. | `[camera_background] song hold fire id=`, `[camera_background] song hold cancel id=` |
| `CameraBackgroundMod.clearPick` | Clears the flag and preview, emits `camera_background.cleared`. | `[camera_background] menu clear` / `match end clear` |
| `CameraBackgroundMod.onMatchEnd` | `MODE_END`: dispose overlay and `clearPick` (always — lock must not stick). | `[camera_background] match end clear id=` |
| `CameraBackgroundMod.onMatchRetry` | `MATCH_END` (also fires on normal exit): dispose overlay only. | — |
| `MenuBackgroundMod.onPreviewEvent` | Paints the locked stage behind Stage Select while the preview id is set. Beta uses `camera.backgrounds`; 0.9b uses `v09b.backgroundClips`. | `[menu_background] stage id ` / `via=v09b` |
| `MusicModMatchMusic.onCameraBgLocked` | `pickWeightedTrack(stageId)`, then `claimMatchMusic` + `playTrack` so the match and the SSS hear that song. | `[music_player] camera bg song stage=<id> track=<id>` |
| `MusicModMatchMusic.onCameraBgCleared` | Drops the match-music claim when the camera BG lock is cleared. | `[music_player] camera bg song clear` |

## Files

| What | Path |
| --- | --- |
| Shield lock / overlay | `SSF2 Shell Base/shell/src/mods/camera_background/src/CameraBackgroundMod.as` |
| Menu paint | `SSF2 Shell Base/shell/src/mods/menu_background/src/MenuBackgroundMod.as` |
| Song claim | `SSF2 Shell Base/shell/src/mods/music_player/src/MusicModMatchMusic.as` |

## Check

Press SHIELD briefly: menu camera art only (no song line). Hold one second: `[camera_background] song hold fire id=` then `[music_player] camera bg song stage=<id> track=<id>`. Clear with SHIELD again: claim clears. After a finished match: `[camera_background] match end clear id=`; next match must not log `9b bg id=` / overlay for that lock.

## Fixed

### Camera BG sticks after the match

Symptom: SHIELD lock still applied on the next match (`9b bg id=<locked>`). Treating `MATCH_END` as rematch set a keep flag, then `MODE_END` skipped `clearPick` — but `MATCH_END` fires on every `endMatch`.

Function: `onMatchEnd` (`MODE_END`) always `clearPick`. `MATCH_END` only disposes the overlay.

Log line: `[camera_background] match end clear id=`

## References

1. [Menu background](menu-background.md) — paints the preview behind menus.
2. [Music player](music-player.md) — claim, playlist pick, `MusicOverrideCodec`.
3. [Stage background](stage-background.md) — file-based stage BG packs (separate from camera SWF art).
