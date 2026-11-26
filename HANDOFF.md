# Handoff — soft extract one-at-a-time chars — 2026-11-26

## Goal
Check install folder soft extract must not OOM when baking dozens of CSS stamps.

## Done
- Soft extract was loading all job fighter SWFs in one `ensureResourcesLoaded` → Error #1000
- `ExpansionCssSidecars.loadExtractCharsOneByOne` — load → stamp → unload per id
- Verified: 32-char extract job → `ensure batch id=` through 32/32 → `select_from_head load done` → `extract.done` / `[soft_extract] exit` (no #1000)
- Prior: security unblock for `expansions/ssf2mm`; mappings.json overlay

## Not Done / Next
- User re-run Check install folder (full pack job) once; expect soft-extract HUD then Keep

## How to Verify
- Log: `select_from_head ensure batch id=` advancing; no `Error #1000`
- `[soft_extract] exit` / `extract.done`

## Open Questions
- None
