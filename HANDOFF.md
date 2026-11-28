# Handoff — play-ready select art — 2026-11-27

## Goal
George's check-install list, one issue at a time. Install should leave select art so the first Play does not mass-bake.

## Done
- Soft extract was queuing the folder name (`Black_Len`) and logging `select_from_head miss`. The fighter resource is the `info.json` id (`len`).
- `loadExtractCharsOneByOne` now loads that id. `packFolder` finds the folder by `info.json` id, so the stamp writes `select.png` / `select_src.png` there.
- One-character extract: `select_from_head id Black_Len -> len`, then `chip=352x352`, then `[soft_extract] exit`. `extract.json` was removed and `boot.json` put back to a normal Play.

## Not Done / Next
1. CSS layout / scale for a large roster.
2. CSS fullscreen then a smaller window freezes; Mod Manager `Win32Exception` 1816.
3. George can still hover Black Len to hear the announcer. Log: `[announcer] play name=taunt_len key=len`.

## Key Decisions & Context
- Do not queue `info.json` id when the folder name is the real resource (`Dio_Brando`, not `diojx`). Only switch when the job id is not registered.
- `hasStamp` is still a 352×352 `select.png` plus `selectFromHead`.

## How to Verify
- Soft extract log: `select_from_head id Black_Len -> len` and `chip=352x352`.
- Next Play: `select_from_head queue empty`.

## Open Questions
- Gamer and POLUS still bump from folder case. Not this fix.
