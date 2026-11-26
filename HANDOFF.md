# Handoff — Gohan display name — 2026-11-25

## Goal
CSS player box showed linkage `gohan`; should be SWF `Gohan`.

## Done
- Cause: `isPlaceholderDisplayName` treated case-only diffs as placeholders → dropped SWF `Gohan`
- Fix: exact `label == packId` only; `Gohan` vs `gohan` kept; `resolveDisplayName` on hue/costume hydrate for stamped packs
- `info.json` name set to `Gohan`; expansions mod rebuilt + relaunched
- Wiki Fixed on css-select-from-head

## Not Done / Next
1. User confirm playerTxt shows `Gohan` (not `gohan`)
2. Metal Sonic select.png stale
3. Zero PA base recolor / weird CSS recolor

## How to Verify
Pick Gohan on CSS. Player box name under PA = `Gohan`. Log may show `label="Gohan"` on select path.
