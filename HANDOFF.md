# Handoff — Classic map stock and first fight — 2026-12-06

## Goal
Kid Naruto Classic start: map icon is not random, opponent spawns, no #1010.

## Done
- `ClassicModeMenu.stockLinkage` uses `<id>_stock`, else the first `seriesCharList` id for `seriesList` or `info.json` `classicMode.series` (`fzero` → `captainfalcon_stock`). Log: `[classic] stock id= via=`.
- `ClassicMode.getNextOpponent` only returns a `seriesList` id, else `mario`. Log: `[classic] opponent id=`.
- `ClassicMode1V1EasyMatch.update` skips `getPlayers()[1].getLives()` until that player exists.
- Imported into `Build/data/modes/classic_mode.swf` (5583783 bytes, 10:02 PM PT). Source: `patches/modes/ClassicMode.as`, `ClassicModeMenu.as`, `ClassicMode1V1EasyMatch.as`.
- Wiki: `wiki/Dev Wiki/classic-mode-xp.md`.
- Normal launch reached MainMenu. Window Responding. No `launch.json`. No `#1010` on boot.

## Not Done / Next
- Open Classic, pick Kid Naruto, start the first fight. Confirm `[classic] stock id=kidnaruto via=captainfalcon_stock`, `[classic] opponent id=`, `chars=2`, and no `#1010`.

## Key Decisions & Context
- Do not deep-link (`launch.json` blacks the stage).
- Do not run full `build.ps1`. Do not push.
- Expansions compile is still broken. The icon fix is in the classic mode SWF, which treats a library `random_stock` clip as a miss.

## How to Verify
- Quit `SSF2.exe`, start `SSF2 Shell Base\Build\SSF2.exe`, Solo → Classic → Kid Naruto.
- `Build/expansions/state/game.log` lines above.

## Open Questions
- None.
