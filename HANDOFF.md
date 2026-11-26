# Handoff — Keep = name-needed only — 2026-11-26

## Goal
Keep list is for naming packs that still need a display name (not a keep-everything checklist). Stage/character folders use pack display names.

## Done
- `PlaceNewStage` folder + SWF leaf from display name (`Chunin Exams Stage`), `info.id` stays linkage
- `FilterKeepNeedsNaming` / `NameIntro`; soft-install skips dialog when nothing needs a name (`keep skip-dialog`)
- Manage Mods home checkbox **Choose what mods to keep** → `Settings.ChooseWhatModsToKeep` (full Keep list when on)
- Keep preview resolve: `assets/select.png`, charselect/select_src, stagepreview + beside-SWF fallbacks
- Wiki: expansions-install, one-click-install, manage-mods; unit test `FilterKeepNeedsNaming_Drops_Proper_Display_Names`

## Not Done / Next
- User: reinstall a Sandbox/FMC pack (or Check install folder) — expect few/no “Name imported mods” rows; stage folder = display name; optional checkbox for full Keep
- Existing id-named stage folders (`chunin`) are not auto-renamed; new installs get display-name folders

## Key Decisions & Context
- Naming-mode cancel leaves imports (does not undo). Choose-keep cancel still undoes soft-install.
- Auto-kept packs stay out of the dialog; GB install records still commit the full placed set.

## How to Verify
- Unit: `FilterKeepNeedsNaming|ExpandKeepItemsFromPlaced` (2 passed)
- Log: `[oneclick] keep naming n=` or `keep skip-dialog`; pack install `folder=Chunin Exams Stage` (not `chunin`)
- Manage Mods → checkbox toggles full Keep vs naming-only

## Open Questions
- None
