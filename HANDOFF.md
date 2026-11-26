# Handoff — mappings.json overlay — 2026-11-26

## Goal
Pack install / names / songs update `mappings.json` only; Shell merges it at boot (FMC + Sandbox). No per-pack `mappings.swf` CommitAsync.

## Done
- `ExpansionMappingsOverlay.as` — apply merge + PassKey retarget; scan write-back for char/stage folders
- Pack install / OneClick / PlaceSong → `SaveDocumentAsync` only
- OOM fix: do not mass-`addResource` every music row from a full JSON export
- Built expansions `mod.swf` into Shell Base Build; boot log `[mappings_overlay] apply chars=50 stages=107 songs=425 passKeys=0` then Title/CSS OK

## Not Done / Next
- Optional: lean overlay file (pack deltas only) so apply does not re-merge full stock export every boot
- Confirm pack song PassKeys in a match after JSON-only install (musicRes path)

## Key Decisions & Context
- Overlay path: `data/misc/mappings.json`
- Music: retarget PassKey on pooled ids; register only non-manifest songs that exist under `data/sound`
- `CommitAsync` remains for pressor / explicit Apply UI

## How to Verify
- Boot: `[mappings_overlay] apply` in `Build/expansions/state/game.log`
- Pack install log: `[pack_install] map save` (not `map commit`)
- No Error #1000 on title / CSS

## Open Questions
- None
