# Handoff — stage preview stock remasters — 2026-11-25

## Goal
Fill missing `stagepreview.png` for pack remasters of stock stages (Battlefield, arkmaxim, …).

## Done
- Discovery **UrlOverride**s stock stage Resources and keeps preferred id (`override stock id=`)
- Soft extract allow matches folder name in `entry.file` when id was bumped
- Replace-before-bump so `innerworld` folder wins over `Hueco Mundo`
- Expansions `mod.swf` rebuilt + copied to Build; soft extract captured all 9 missing → **0 missing** of 43
- Wiki: stage-preview-capture, stage-import, v09b-compat, soft-extract

## Not Done / Next
- None for this bug. Optional: dedupe `Hueco Mundo` vs `innerworld` folders on disk

## Key Decisions & Context
- Bumping `battlefield` → `battlefield3` broke SWF linkage + extract allow; UrlOverride keeps `stage_battlefield`

## How to Verify
- Log: `[ResourceManager] override stock id=battlefield via=expansion` then `[stage_preview] capture id=battlefield via=match bg=1`
- Every `expansions/stages/*/stagepreview.png` exists

## Open Questions
- None
