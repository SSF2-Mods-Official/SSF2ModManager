# Handoff — mappings JSON vs SWF research — 2026-11-25

## Goal
Clarify whether FMC/Sandbox use plaintext `mappings.json` (so Shell’s mappings.swf commit looks redundant).

## Done
- Researched: FMC loads `assets/config/mappings.json` via `MappingResource` and merges onto stock `mappings.ssf`
- Sandbox uses DAT-embedded mappings (no loose JSON in the client)
- Shell only reads `mappings.swf` — JSON sidecar must be committed
- Wiki: sandbox-fmc-pack-install **Where each client reads mappings**; fmc-9b-characters MappingResource note

## Not Done / Next
- None unless we want Shell to optionally read a JSON overlay like FMC

## Key Decisions & Context
- Pack install into Shell still needs `CommitAsync` → mappings.swf
- Editing JSON alone is enough only when running **inside FMC**

## How to Verify
- FMC `mappings.ssf` lacks `character_9b` / `Training Room`; JSON has them
- `MappingResource.MAPPINGS_PATH` = `./assets/mappings.json`

## Open Questions
- None
