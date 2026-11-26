# Handoff — Check install quiet Play — 2026-11-26

## Goal
Check install stamps CSS/previews/costumes/trophies completely; Play hydrate stays quiet (no ensure / via=hue / trophy mass-load) with no errors.

## Done
- Soft extract: `StampFallbackSelectFromCharselect`, `WriteAdjustColorCostumesMissing`, `WriteTrophyFromCharselectMissing` after bake (runs even when job empty)
- Flash: `needsHueCostumes` checks disk; hydrate no series-only force-load; trophy bake copies charselect without SWF mass-load
- `ensureCharacterEntry` always `registerMappedCharacter`; `syncFromDiskScan` re-registers
- Live Build: 67/67 select+stamp, 45/45 stagepreview, costumes+trophy filled; Toon_Link in mappings.json
- Verified boot: `select_from_head queue empty`, `stage_preview queue n=0`, `trophy bake n=0`, `win_stamp done packs=0`, no #1000 / unknown Toon_Link

## Not Done / Next
1. Vanilla stage id conflicts (Battlefield / Final Destination) still in check-install report
2. Leftover root `PA.png` on some packs (report noise only)
3. Sync Release exe when shipping manager SoftExtract changes
4. Optional: classic/allstar for any pack still missing (3 were stamped on prior boot)

## Key Decisions & Context
- FMC stamp skips Flash bake → manager must write hue costumes + trophy from charselect or Play re-runs work
- Trophy Stand mass `ensureResourcesLoaded` OOMs; defer true taunt bake on demand
- Wiki: soft-extract.md, css-select-from-head.md, sandbox-fmc-pack-install.md

## How to Verify
- Quit SSF2 → launch `SSF2 Shell Base\Build\SSF2.exe`
- Log `expansions/state/game.log`: `select_from_head queue empty`, `trophy bake n=0`, no `ensure n=` / `via=hue` / `Error #1000`
- `cmd /c set SSF2MM_E2E_SOFT_EXTRACT_MISSING=1&& dotnet test … --filter Soft_Extract_Missing_Select`

## Open Questions
- Whether Check install should also clear leftover root PA.png
