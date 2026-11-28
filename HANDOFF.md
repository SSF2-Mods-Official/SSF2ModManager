# Handoff — stage preview freeze — 2026-11-27

## Goal
After characters, soft extract sat on `phase=stages id=starting…`. Stages should finish or skip without that freeze.

## Done
- pid 65976: characters finished (zora 21:37:41). 21:37:44 `phase=stages id=starting…`. Queue `n=18 via=extract`. Then a burst of `pa_recolor` / `win_stamp` (Gohan 60091 hits). `busyMs` froze at 32031. No stage id until the process was stopped at 21:46.
- Cause: `stampPackIfNeeded` runs `paintChipExactMap` when a late charselect decode finishes, and that blocks the stage pump on `starting…`.
- Fix: `ExpansionSoftExtract.stagePump` is set in `noteStageQueue`. `stampPackIfNeeded` returns with `win_stamp hold id= via=stages` while that flag is set.
- The manager's stages-only retry (pid 44080) then ran the queue: 21:47:18 `battlefield3`, about 7–15s per id, 21:49:54 `distantplanet`, 21:50:04 `done` / `play allowed`. Two folders still missing were skip-filed (`kingdom2`, `hyrulecastle64`).

## Not Done / Next
- Hueco Mundo folder placement.
- Waiting Room placed in kingdom2. `kingdom2` was extract-left this pass because the preview was still missing, not because the pump froze on it.
- Late win stamps that arrive during the stage pump are skipped this boot (`hold`). They are not written after stages exit.

## Key Decisions & Context
- The freeze was not a named stage load. Detail stayed `starting…` while win-stamp remaps owned the frame.
- Do not commit the other dirty trees.

## How to Verify
- debug.log after a char+stage extract: `phase=stages id=starting…` then a stage id within a few seconds, then `done`. A late stamp logs `win_stamp hold id= via=stages` instead of a long `pa_recolor`.

## Open Questions
- None for the starting freeze.
