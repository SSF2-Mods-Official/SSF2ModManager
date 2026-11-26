# TODO — expansion install / Manage Mods — 2026-11-26

## P0 — next
1. Sync Release exe (`scripts/release/sync-release-exe.ps1`) with SoftExtract hue/trophy/fallback + confirm Manage Mods opens cleanly
2. **Vanilla stage id conflict** — Battlefield / Final Destination `info.id` vs stock; remap so Shell stages are not overridden
3. If Characters/Stages section still janks at 1000+ rows — virtualize card list

## P1 — pack / CSS / SSS correctness
4. **Leftover root `PA.png`** — stop writing unused root PA; prefer `assets/charselect.png` only
5. **Future Gohan `assets/select.png` black hair** — select bake / palette remap
6. **Characters “attempted to build” after Check install** — FolderCompile should not rebuild placed pack SWFs

## P2 — stages / SSS
7. Soft-extract stall watchdog still weak when progress file freezes mid-busyMs — verify after stamped path

## Done
- Check install / Soft extract: selectFromHead stamp, charselect→select fallback, AdjustColor costumes, trophy from charselect
- Play boot quiet: `select_from_head queue empty`, trophy n=0, no #1000 (verified 2026-11-26)
- Toon_Link register + mappings upsert; needsHueCostumes disk check; trophy bake no mass SWF load
- FmcMiscArt from misc_fmc_*; Soft extract skips already-stamped select/stagepreview
