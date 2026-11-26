# Handoff — pack mappings stage/char names — 2026-11-25

## Goal
Use pack `mappings.json` row `name` (and `character` / `character_9b` buckets) for Keep / SSS labels instead of the resource id.

## Done
- Pack install reads `character` + `character_9b` + `stage`; `PackRowDisplayName` → `info.json` + `NameStage`
- Stage folder stays linkage id (`preferredFolder`); live `trainingroompm` info/mappings name repaired to `Training Room (Project M)`
- Wiki `sandbox-fmc-pack-install` + unit test; SandboxFmcPack tests green

## Not Done / Next
- Missing `stagepreview.png` still on ~9 folders (`Battlefield`, `Final Destination`, `arkmaxim`, …) — separate from names
- In-game SSS may still need a mappings.swf commit (next Check install / pack install `map commit stages=`)

## Key Decisions & Context
- Pack mappings already split beta vs 0.9b; do not invent labels when `name` is on the row
- Soft extract preview gaps are a different bug (id/folder collisions + load-timeouts)

## How to Verify
- Keep / stage list: `trainingroompm` shows **Training Room (Project M)**
- Log on next pack pass: `[pack_install] stage id=… name=…` / `[oneclick] stage name id=`

## Open Questions
- Whether missing previews are leftover duplicate folders vs real capture failures
