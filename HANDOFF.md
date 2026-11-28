# Handoff — Play stamp-only boot — 2026-11-28

## Goal
Play boot stamp-only / metadata-light like Sandbox/FMC: no fighter SWF for CSS, no Disclaimer-blocking roster warm, Responding through Disclaimer → home.

## Done
- Play never hydrates/`select_from_head` / fighter ensure for CSS; soft extract only.
- Dropped Disclaimer-blocking warm: empty play-lazy sidecar queue; defer `autoRegisterPacks` to CSS menus; skip Stats sync when n=0; skip Play Color Vault `syncDuringLoad` + bulk `PaletteMakerUtils.init`.
- `css.loadFinish via=stamp-only` skips `prepareLoadRoster` / `CSS_LOAD_BAKE` (no vsMenu construct).
- `CssEditorMod.onBeforeMenu` / `StageEditorMod.onMenusReady` skip `applySaved` on Play (was ~25s NR).
- Announcer alias, Stats already-pooled skip, stagePump win_stamp hold kept.
- Wiki `Dev Wiki/expansion-asset-boot.md` updated + history + docs rebuild.
- Branch `cursor/duplicate-mode-resources-9db2` (Shell Base). Local commits; no push.

## Not Done / Next
- Optional: frame-chunk `autoRegisterPacks` on first CSS open if that menu NRs with 75 packs.
- Soft-extract bake path smoke if not run this turn.
- User may still want CSS chips visual check after Title → VS.

## Key Decisions & Context
- Killer was `BEFORE_INITIAL_MENU` → `applySaved` (~167 ids), not only hydrate.
- Play gates use missing `expansions/state/extract.json` (soft extract keeps full paths).
- Intro3 can sit until stream `openscreen home` / click; Responding stays true during video.

## How to Verify
```
# Rebuild: tools/build-mod.ps1 expansions menu_editor palette_maker → copy to Build/data/ssf2mm
# Cold Play: Process.Responding true; log css.loadFinish via=stamp-only, before menu skip-apply, play-lazy; no select_from_head ensure; Disclaimer then Title.
```

## Open Questions
- None for the Responding pass.
