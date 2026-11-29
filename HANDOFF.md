# Handoff — Expansion pick shows pack PA — 2026-11-28

## Goal
First Versus CSS pick of an expansion shows that pack’s charselect PA (not Mario). Keep stock Mario/rand fallback. Keep CSS Responding + announcer.

## Done
- Live PASS: `pa_paint id=len … w=199 h=255 surface=folder`; probe OK; nrHits=0; no mario storm.
- AIR fixtures: rules (`mapped_pa_surface` — expansion never Mario; stock may Mario) + PA/announcer.
- Mod: `ExpansionCssPaPaint` on `CSS_SELECT_CHARACTER`; `getExpansionCharSelectMC` path for packs.
- Engine patch + `work/build` `changePic`: try folder PA first; Mario only if `!isManifestExpansionCharacter`.
- Proof: store `docs/expansion-pick-pa-proof.md`.

## Not Done / Next
- Run `shellbase.py build` when vanilla install is available so `Build/data/engine/engine2.swf` includes the `changePic` edit (mod paint already covers live Build).
- George visual confirm on Versus CSS (Black Len / Eggman).

## Key Decisions & Context
- **Do not remove Mario fallback** — only stop expansions from hitting it.
- Probe must require `surface=folder` (port paint), not decode-cache alone.
- Never arm pick-ready on stock `mario`/`null` `_charselect` (freeze).

## How to Verify
```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/shell/src/mods/expansions/fixture/expansion-pick/run-fixture.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/expansion-pick-probe.ps1 -RosterId len
```
Expect: `surface=folder`, `pa_paint … w=… h=…`, nrHits=0.

## Open Questions
- None for the mod path; engine2.swf rebuild pending vanilla.
