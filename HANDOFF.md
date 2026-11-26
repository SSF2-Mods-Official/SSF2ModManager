# Handoff — soft extract UI freeze / busy bar — 2026-11-26

## Goal
Check install folder busy overlay must not freeze on “Stage Mario Circuit…” with an empty bar during soft extract.

## Done
- Soft extract launched `BuildTrust`/`SSF2.exe` on the UI thread → Progress never painted; bar stayed at 0
- `SoftExtractService.RunJobAsync`: `await Task.Yield()`, `Task.Run(LaunchExtractGame)`, `TryReadProgress` fraction
- `LockForWork` sets `BusyProgress` indeterminate; soft-extract path uses `SetBusyProgress` + fraction
- Wiki soft-extract Fixed entry

## Not Done / Next
- User: force-quit stuck Mod Manager (and close Paint windows that have expansion PNGs open), relaunch, re-run Check install folder
- Confirm log: `[soft_extract] start` then `launch pid=` and busy text `CSS portraits` / `Stage previews n/m`

## How to Verify
- Busy bar animates (indeterminate) during import; fills during soft extract from `extract.progress.json`
- Debug log does not stall forever after `[soft_extract] start` with no `launch pid=`

## Open Questions
- None
