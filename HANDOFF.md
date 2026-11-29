# Handoff — costume Class-cache + vault speed — 2026-11-29

## Goal
Hayven-correct PA+stock recolors under 500ms; Color Vault same speed path.

## Done
- Class cache: `paCls=1` live Pikachu `paintMs=232–243 ok=1`.
- Stock shallow recolor restored (was left natural).
- Color Vault: `paintVaultPreviewsAll` + Packs `ensureVaultTilePreview` Class+shallow (no deep 2/frame drip).
- Fixture PASS. Wiki + store proof updated. SWF in Build.

## Not Done / Next
- George feel-check: local stock recolors + Color Vault open speed.
- Optional: trim `preRevealMs` (~265–300).

## How to Verify
1. Local Pikachu costumes: stocks recolored; `grid paint all … ms=<500 ok=1`.
2. Color Vault for same char: `vault paint all … via=shallow` / `grid paint profile … vault=1`.
