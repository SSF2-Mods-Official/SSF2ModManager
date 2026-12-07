# Handoff — CSS solo pages and Classic #1010 — 2026-12-06

## Goal
Next-page and hand/chip scale on solo CSS (Home Run Contest matches Versus). Classic `getNextStage` must not split a missing stage pool for a 9b id.

## Done
- `CssShow.accepts` includes Home Run Contest, Target Test, Crystal Smash, and Race to the Finish. `layoutLiveCss` then places the next tile and scales the hand and chip.
- `ClassicMode.getNextStage` in `Build/data/modes/classic_mode.swf` splits a string pool only. Missing series uses `misc`, then `battlefield`. `getRandomTeammate` returns `mario` when the id has no teammate string. Script copy: `patches/modes/ClassicMode.as`.
- `mergeClassicInfoFolder` also writes `seriesList` on `info.json` `id` (`kidnaruto`). Expansions did not compile here (`Resource` missing), so that alias is source-only until the next expansions build.
- Fixture: `CssPagesFixture` OK (Home Run Contest is a CSS menu; `kidnaruto` with no series returns the misc pool).
- Home Run Contest log: `show …HomeRunContestMenu`, `nav=1 … next=271,157`, `cursor page=0 scale=56 handSx=0.568 chipSx=0.568`. Window stayed Responding.

## Not Done / Next
- Classic start with Kid Naruto was not confirmed. A direct `launch.json` menu boots black (`BEFORE_INITIAL_MENU skipped`). Do not use that path until it paints.
- Rebuild `expansions` when the compiler can see `Resource`, so `seriesList["kidnaruto"]` is `fzero`.

## How to Verify
Quit `SSF2.exe`. Start `SSF2 Shell Base\Build\SSF2.exe` from the title (not a direct menu launch). Open Home Run Contest, then Classic, pick Kid Naruto and one other 9b character, and start. Log must have no `#1010`.

## Open Questions
- Why a direct menu deep link leaves a black stage after `BEFORE_INITIAL_MENU skipped`.
