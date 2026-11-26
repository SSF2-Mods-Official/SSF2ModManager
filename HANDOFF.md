# Handoff — mappings.json overlay (no per-pack SWF) — 2026-11-26

## Goal
Pack install / stage names / song guids must **not** rewrite `mappings.swf` each time. Shell reads stock SWF + overlay JSON (FMC-style).

## Done
- Confirmed: FMC already merges plaintext `mappings.json`; Shell today only reads `mappings.swf`
- Wiki: sandbox-fmc-pack-install **Where each client reads mappings** — Shell (target) row

## Not Done / Next
1. Engine: load `data/misc/mappings.json` and `appendMappings` onto stock metadata (ssfpatch / expansions mod — same role as FMC `MappingResource`)
2. Manager: `SandboxFmcPackService` / `NameStage` / `PlaceSong` update JSON + `info.json` only; drop routine `CommitAsync`
3. Keep `CommitAsync` for pressor / explicit Apply mappings UI
4. Verify: install pack → no JPEXS rewrite; game shows pack `name` / song guid from JSON

## Key Decisions & Context
- User ask: fusion is fine; **the main change is no mappings.swf write each time**
- Folder discovery stays; JSON is for names / order / guids overlay, not for finding SWFs
- CSS/SSS order can stay in editor grids; overlay need not own full `character_select_screen` unless we want FMC parity

## How to Verify
- Pack install log has no `CommitAsync` / no long mappings.swf rewrite
- Game shows Training Room (Project M) etc. from overlay + `info.json`

## Open Questions
- Exact overlay path: keep `data/misc/mappings.json` vs FMC `assets/config/mappings.json`
