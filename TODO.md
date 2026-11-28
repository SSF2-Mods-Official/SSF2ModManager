# TODO — George's check-install list — 2026-11-27

## P0 — next
- Hueco Mundo is placed in the Inner World folder.
- Soft extract still stalls on one stage id, then skip-files the rest (`extract-left`: kingdom2, Mushroom Kingdom II, Planet Namek, Saturn Valley).
- Waiting Room is placed in the kingdom2 folder (`no matching ID for global kingdom2`).

## Done
- Play cannot start until soft extract is idle. Log: `play blocked`, then `idle pids=0`, `play allowed`, and `[stage_preview] queue n=0 via=boot`.
- Stock stage ids stay vanilla. Final Destination pack is `finaldestination2`. Battlefield pack is `battlefield3`.
- Stage preview name uses the display name. Log: `stage name id=finaldestination name=Final Destination`.
- Black Len announcer: `taunt_len` resolves to the `Black_Len` mp3. Hover check still open.
- Soft extract loads `info.json` id when the folder name is not a resource (`Black_Len` → `len`).
- Large CSS is repacked into rows of 14 before fit. Log: `grid pack rows=8` and `fit cell=20`.
- Leaving fullscreen stays on the smaller window. Log: `fullscreen guard`, one `fullscreen arm`, then `fullscreen off`.
