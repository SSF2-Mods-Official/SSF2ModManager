# Handoff — soft extract stage preview leftovers — 2026-11-25

## Goal
Stop Play from running a long `via=boot` stage-preview queue after soft extract claimed the three packs were done.

## Done
- Soft extract no longer deletes `stagepreview.png` before capture (overwrite on success only)
- Job lists folder + resource id; manager retries once for folders still missing PNG (`incomplete stages=`)
- Expansions `mod.swf` rebuilt + copied to Build; unit tests green

## Not Done / Next
- Restart Mod Manager Debug; next Check install folder / pack install should log `incomplete stages=` only when needed, then `done`
- Full quit SSF2 before Play — expect no big `queue n= via=boot` right after Keep

## How to Verify
Log: `[soft_extract] incomplete stages=` (optional retry) then `done`. Next Play: no multi-stage `via=boot` flood for the just-installed packs.
