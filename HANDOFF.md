# Handoff — Roster-scale live wire PASS — 2026-11-28

## Goal
Roster-scale CSS immediate load in Shell; live Build verify Responding + real chips.

## Done
- Live Bangmaster-PC Build **PASS**: cold Play + Versus CSS, nrHits=0; `[roster_index] applied n=75`; defer-icons; hash→101/102; applySaved finishMs≈7.
- Wiki: `wiki/Dev Wiki/roster-scale-load.md`
- Proof: store `docs/roster-scale-wire-proof.md`
- Shell `cursor/duplicate-mode-resources-9db2`: index pump, PNG chips, select-only warm, no lazy CSS menu construct in hide/refresh.
- MM: `RosterIndexService` bake/migrate still on main; index present in Build.

## Not Done / Next
- Optional: engine rebuild to land ModHost `skipCssCache` (light register already avoids that path).
- Hash 101/102 (one slot short) — only if it bothers; not blocking Responding/chips proof.
- Soak / George UX glance at CSS chips in window.

## Key Decisions & Context
- Never touch `MenuController.trainingMenu`/`classicMenu` getters during VS CSS apply — they construct + updateIcons.
- Index `hasStamp` before `ExpansionSelectFromHead.hasStamp` (sync info.json storm).
- Warm select.png only on CSS open (charselect PA later / on pick).

## How to Verify
```
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/roster-scale-probe.ps1 -Label live-verify
```
Expect: `PASS Responding always true`; game.log `roster retry hash=` near need.

## Open Questions
- None for this pass.
