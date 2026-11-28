# Expansion asset boot

## Info

| Expansion asset boot |
| --- |
| Where | Expansions mod: `hydrateAndExtractExpansionCss`, `onCssLoadFinish`, sidecar / classic helpers |
| Play rule | Stamp-only / metadata-light — never load a fighter SWF for CSS; no Disclaimer-blocking roster warm |
| Soft extract | Only place that loads fighter SWFs to bake `select.png` / related stamps |
| Log | `[real_expansions] css.loadFinish via=stamp-only` / `select_from_head play skip-swf` / `[sidecar_pump] queue folders n=0 via=play-lazy` |

Play boot matches Sandbox/FMC: roster metadata + stamped PNG chips. Fighter SWFs load on CSS pick / match `queueResources`, not during Disclaimer.

## Contents

1. [How it works](#how-it-works)
2. [Files](#files)
3. [Check](#check)
4. [Fixed](#fixed)
5. [References](#references)

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `hydrateAndExtractExpansionCss` (Play) | No disk stamp scan, no fighter ensure, no mass series_icon enqueue | `select_from_head play skip-swf via=stamp-only` then `queue empty` |
| `hydrateAndExtractExpansionCss` (soft extract) | Job ids only; one SWF at a time to bake stamps | `select_from_head ensure batch id=` |
| `RealExpansionsMod.onCssLoadFinish` (Play) | Fast path — no `prepareLoadRoster` / `CSS_LOAD_BAKE` / `warmCssRosterAwait` | `[real_expansions] css.loadFinish via=stamp-only` |
| `CssEditorMod.onBeforeMenu` (Play) | Skip `applySaved` before Disclaimer (~160 ids Not Responded) | `[css_editor] before menu skip-apply via=play-stamp-only` |
| `PaletteMakerUtils.syncDuringLoad` / `init` (Play) | Skip Color Vault preload and bulk costume import at boot | returns false / `init skip-bulk via=play-stamp-only` |
| `appendExpansionCostumes` (Play, n=0) | Skip `Stats.syncExpansionsFromResources` | `[ResourceManager] appendExpansionCostumes skip-sync via=play-stamp-only` |
| `autoRegisterPacks` | Deferred to CSS/Classic `MENU_SHOW` — not Disclaimer | `[real_expansions] boot defer register via=play-stamp-only` |
| `ExpansionFolderUi.warmCssRoster*` | CSS open only (not load-bar gate) | `[real_expansions] css warm sync` on CSS `MENU_SHOW` |
| `loadRealExpansionCostumesSidecars` (Play) | No folder enqueue; costumes/announcer FileStream on need | `[sidecar_pump] queue folders n=0 via=play-lazy` |
| `ExpansionCostumeResources.ensureExpansionCostumesLoaded` | Lazy sync load when CSS/select needs a pack | `[sidecar_pump] ensure id=` |
| `bindExpansionStatsToResource` | Roster map + announcer alias stay sync (play-ready) | `[announcer] alias id=` |
| `applyClassicJsonPacks` / Classic entry | Arm without boot folder walk; merge on Classic menu | `[xp_classic] pump armed via=defer-classic` |
| `ExpansionWinStamp.stampFromBootFlag` (Play) | Skip mass walk unless force flag | `[win_stamp] boot skip via=play-stamp-only` |

Soft extract still uses `css.loadFinish via=fast` and may load fighter SWFs for bake. Announcer alias, Stats already-pooled, and stagePump `win_stamp` hold stay.

## Files

| File | Role |
| --- | --- |
| `ExpansionCssSidecars.as` | Play hydrate stamp-only / finish shrink |
| `RealExpansionsMod.as` | Play css.loadFinish stamp-only; defer register; Classic-only classic pump |
| `CssEditorMod.as` / `StageEditorMod.as` | Play skip before-menu `applySaved` |
| `PaletteMakerUtils.as` | Play skip vault preload + bulk init |
| `ExpansionCostumeResources.as` | Play-lazy sidecar queue; skip-sync when n=0 |
| `ExpansionCharacterPacks.as` | Classic arm without boot listing |
| `ExpansionWinStamp.as` | Play skip mass stamp walk |
| `ExpansionSidecarPump.as` | releaseAfterMenu does not start classic merge |
| Rebuild | `tools/build-mod.ps1 expansions menu_editor palette_maker` |

## Check

Cold Play with stamps already on disk (~75 packs). Log: `css.loadFinish via=stamp-only`, `select_from_head play skip-swf`, `queue folders n=0 via=play-lazy`, no `select_from_head ensure n=` / `ensure batch`. Windows `Responding` stays true through Disclaimer → home. CSS chips come from `assets/select.png`. Soft extract still bakes when stamps are missing.

## Fixed

### Play boot Not Responding while “loading assets”

Symptom: After ModHost ready, Play froze ~20s (Not Responding) before Disclaimer while hydrating CSS, warming 120+ PNGs, and/or walking expansion folders.
Function: Play path in `hydrateAndExtractExpansionCss` / `onCssLoadFinish` / `loadRealExpansionCostumesSidecars`.
Log line: `[real_expansions] css.loadFinish via=stamp-only` with Responding true; no Play-time `select_from_head ensure n=`.

### BEFORE_INITIAL_MENU applySaved Not Responding

Symptom: After stamp-only `css.loadFinish`, Play still Not Responded ~25s before Disclaimer while `CssEditorMod.onBeforeMenu` ran `applySaved` for ~167 saved CSS ids (and stage grid apply).
Function: `CssEditorMod.onBeforeMenu` / `StageEditorMod.onMenusReady` (Play skip); also skip Play `prepareLoadRoster`, `CSS_LOAD_BAKE` vsMenu construct, `palette.syncDuringLoad`, `PaletteMakerUtils.init` bulk.
Log line: `[css_editor] before menu skip-apply via=play-stamp-only`; `finish cbs done ms=` under ~100; Responding true Disclaimer→Title.

### Boot freezes while loading all assets (earlier)

Symptom: Sync costumes.json + announcer + series_icon for every pack on one frame.
Function: frame-budget sidecar pump (superseded for Play by play-lazy empty queue).
Log line: historical `[sidecar_pump] queue folders n=` / `tick`.

## References

1. [Soft extract](soft-extract.md) — install-time bake; only SWF CSS path.
2. [Sandbox and FMC pack install](sandbox-fmc-pack-install.md) — DAT / misc peel vs folder expansions.
3. [Resource cache](resource-cache.md) — pool / append costumes / already-pooled modes.
4. [Expansion announcer](expansion-announcer.md) — roster-id alias must stay play-ready.
5. [Win screen stamp](win-screen-stamp.md) — `win_stamp` hold while stages pump.
