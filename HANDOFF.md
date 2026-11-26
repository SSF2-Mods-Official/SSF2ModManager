# Handoff — Display names for all packs — 2026-11-25

## Goal
CSS player box used linkage ids (`gohan`); fix for every installed pack and future imports.

## Done
- Shell: `isPlaceholderDisplayName` keeps case-only SWF labels; `ensureDisplayName` on hydrate + guid sync
- Manager: `UpgradePlaceholderNameFromSwf` in normalize (SWF `displayName`, else title-case all-lowercase ids)
- Import / FMC `PlaceNewCharacter` prefer SWF displayName over bare id
- Disk: Gohan/Sora/Jotaro names upgraded; docs + tests (4 passed)
- Expansions mod rebuilt and game relaunched

## Not Done / Next
1. Eye-check Gohan / Sora / Jotaro playerTxt casing
2. Metal Sonic select.png stale
3. Zero PA base recolor / weird CSS recolor

## How to Verify
Manage Mods load runs `ApplyAll` (upgrades remaining placeholders). New imports get SWF/`TitleCase` names. CSS: pick Gohan → `Gohan`.
