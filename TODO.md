# TODO — George's check-install list — 2026-11-27

## P0 — next
- Hueco Mundo is placed in the Inner World folder.
- Waiting Room is placed in the kingdom2 folder.
- Soft extract still stalls on one stage id, then skip-files the rest (`extract-left`).

## Done
- megamanx no longer reloads after its own drop. Log: `skip reload id=megamanx`, then the next character. Timestamps 20:57:02 megamanx and mmzero, done at 20:57:07.
- Play cannot start until soft extract is idle. Log: `play blocked`, then `idle pids=0`, `play allowed`, and `[stage_preview] queue n=0 via=boot`.
- Stock stage ids stay vanilla. Final Destination pack is `finaldestination2`. Battlefield pack is `battlefield3`.
- Stage preview name uses the display name.
- Black Len announcer path is in. Hover check still open.
- Large CSS is repacked into rows of 14 before fit.
- Leaving fullscreen stays on the smaller window.
