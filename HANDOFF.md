# Handoff — Expansion HUD + costume PA — 2026-11-28

## Goal
Expansion CSS pick shows pack name + series badge; costume change keeps pack PA (not Mario). Stock Mario fallback stays for stock only.

## Done
- Live PASS (`len`): `hud … name=Black Len series=streetfighter_symbol`; `pa_paint … surface=folder via=probe-ready` + `via=costume`; probe OK; nrHits=0.
- AIR fixtures: HUD name/series + costume≠Mario for expansions; stock may Mario.
- Mod: `paintHud`/`resolveHudMeta` from info.json; `CSS_CHANGE_COSTUME_INDEX` → `paintPort`; sprite-preview folder PA first.
- Wiki: `expansion-pick-ready.md` Fixed + How it works.
- Proof: store `docs/expansion-pick-hud-costume-proof.md`.

## Not Done / Next
- George visual confirm on Versus CSS (name badge + costume cycle) if desired.
- `shellbase.py build` when vanilla install available so engine2.swf includes mapped `changePic` (mod path covers live Build).

## Key Decisions & Context
- HUD must read `info.json` in `paintHud` — thin `writeStats` can be wiped when costumes load.
- Costume path calls `changePic` without `CSS_SELECT_CHARACTER`; costume hook re-parks folder PA.
- Do not remove Mario fallback for stock.

## How to Verify
```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/shell/src/mods/expansions/fixture/expansion-pick/run-fixture.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/expansion-pick-probe.ps1 -RosterId len
```
Expect: `hud=1`, `costume=1`, `surface=folder`, `name=Black Len`, `series=streetfighter_symbol`.

## Open Questions
- None for HUD/costume mod path.
