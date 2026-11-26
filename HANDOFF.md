# Handoff — soft extract unblock + mappings overlay — 2026-11-26

## Goal
Check install folder must launch soft extract before Keep; pack install must not rewrite mappings.swf.

## Done
- Soft extract was failing `ShellSwfGuard` on leftover `expansions/ssf2mm/expansions/mod.swf` (built-in FileStream APIs)
- `BuildTrust` skips `expansions/ssf2mm`; layout ensure deletes stray `mod.swf` there
- Pack progress text: **Saving pack names…** (JSON only)
- Mappings.json overlay (prior): apply at boot, SaveDocumentAsync on pack install

## Not Done / Next
- Re-run Check install folder with SSF2 quit; confirm `[soft_extract] launch pid=` then Keep
- Optional: lean mappings.json deltas

## How to Verify
- `dotnet test … --filter SwfSneakTests` includes `LegacySsf2mmModSwf_IsNotAudited`
- Check install folder → soft extract HUD → Keep; no “Writing pack mappings”
- Debug log: `[soft_extract] launch pid=` (not `launch fail … expansions/ssf2mm`)

## Open Questions
- None
