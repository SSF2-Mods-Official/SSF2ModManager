# Handoff — fast costume paint-all — 2026-11-28

## Goal
All recolors at once under hundreds of ms (Hayven speed), not ~5s.

## Done
- Profile: N× getLibraryMC + replacePalette was the cost.
- `beginGridArtCache` + BMD clone/threshold per tile; budget 500ms.
- Fixture fails if paintMs high (rejects 4863).
- Live Pikachu: `paintMs=341 ok=1` (was ~4863). SWF in Build; SSF2 stopped.

## Not Done / Next
- George feel-check vs Hayven.
- Optional: trim preRevealMs (~300 ensure+list) if still noticeable.

## How to Verify
1. `build-mod.ps1 palette_maker` → costume_open PASS.
2. Log `grid paint all … ms=<500 drip=0 ok=1`.
