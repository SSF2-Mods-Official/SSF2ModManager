# Handoff — Expansion pick PA + announcer — 2026-11-28

## Goal
First Versus CSS pick of an expansion shows charselect PA (not Mario) and plays announcer, without freezing CSS.

## Done
- AIR fixtures green: rules gate (`stock` must not arm) + PA/announcer alias (`run-fixture.ps1`).
- Live Bangmaster PASS: `pick_probe id=len pa=1 announcer=1`, `css pa refresh id=len ports=1`, **nrHits=0**, no `pick_ready id=mario`.
- Shell `cursor/duplicate-mode-resources-9db2`: `ExpansionPickReady` + `ExpansionPickReadyRules`, `noteLiveCssMenu`, lib resolve gated to pack folders.
- Wiki: `expansion-pick-ready.md`, `character-select-portrait.md`.
- Store proof: `docs/expansion-pick-pa-proof.md`.

## Not Done / Next
- Optional human glance: click Black Len on Versus CSS and confirm head PA visually.
- Engine rebuild for ModHost `skipCssCache` still optional (light register already skips).

## Key Decisions & Context
- Never call `trainingMenu`/`classicMenu` getters from PA refresh (construct → NR).
- Never arm pick-ready on stock `mario`/`null` `_charselect` (freeze storm).
- Light index register skips fighter css-cache; pick writes cheap stats + arms charselect once.

## How to Verify
```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/shell/src/mods/expansions/fixture/expansion-pick/run-fixture.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/expansion-pick-probe.ps1 -RosterId len
```

## Open Questions
- None for this pass.
