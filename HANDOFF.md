# Handoff — FMC misc art + install issues — 2026-11-26

## Goal
Stop FMC Check-install from soft-extract capturing stage/CSS art; stamp from `misc_fmc_*.ssf`. Track remaining install/CSS/SSS bugs.

## Done
- Cleared `expansions/character` + `expansions/stages` (earlier); partial Check-install E2E ran (pack place + CSS soft extract); killed hung Mario Circuit capture
- **FmcMiscArt.StampFromPack**: peels `{id}_select` / `{id}_charselect` from `misc_fmc_character.ssf` (+ `misc_fmc.ssf`) and `{id}_stage_select` from `misc_fmc_stage.ssf` (+ `menu_stages.ssf`) after FMC pack place
- Soft extract skips folders that already have `assets/select.png` / `stagepreview.png` (`[soft_extract] skip stamped`)
- Builder `FindMenu` prefers richest `_stage_select` source (misc_fmc_stage over stock menu_stages)
- Wiki: sandbox-fmc-pack-install + builder-import; tests `FmcMiscArtTests` green
- Live stamp on current Build: **56 chars / 30 stages** from FMC misc (Mario Circuit preview now on disk)

## Not Done / Next
1. Rebuild/sync **Release** Mod Manager (`scripts/release/sync-release-exe.ps1`) so UI Check-install uses FmcMiscArt
2. Re-run Check install clean (or only SoftExtract for still-missing) — soft extract should skip FMC-stamped rows
3. Work remaining TODO issues below (Manage Mods lag, vanilla stage id, CSS misses, Future Gohan hair, Sandbox stages without misc art)

## Key Decisions & Context
- FMC does **not** need in-game stage preview capture when misc SSFs export the tiles — that was why Mario Circuit hung
- Sandbox stages still need soft extract / workshop previews when not in FMC misc
- `Battlefield` expansion still has `info.id=battlefield` (vanilla conflict) — separate fix

## How to Verify
- `dotnet test … --filter FmcMiscArt` → 3 passed
- Log on next FMC install: `[pack_install] fmc_art chars= stages=` then `[soft_extract] skip stamped …`
- Mario Circuit: `expansions/stages/Mario Circuit/stagepreview.png` exists without soft extract hang

## Open Questions
- Should Sandbox pack also stamp from workshop preview files before soft extract?
- Manage Mods virtualization strategy for 1000 mods (see TODO)
