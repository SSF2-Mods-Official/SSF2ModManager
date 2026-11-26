# Handoff — Keep lists pack contents — 2026-11-25

## Goal
After Check install folder / Sandbox·FMC pack install, Keep should list every character, stage, and alt — not bare pack rows.

## Done
- `ExpandKeepItemsFromPlaced` rebuilds Keep from placed Character/Stage/Alt folders
- Pack install tracks `PlacedAlts`; soft-keep / 1-click / queue use expand + cancel removes real folders
- Alt Keep rows can show select.png; unit test green
- Wiki: expansions-install Fixed, one-click SoftInstall, sandbox PlacedAlts

## Not Done / Next
- Relaunch Debug manager → Check install folder → confirm Keep shows Character/Stage/Alt rows with thumbs
- Log: `[oneclick] keep expand chars= stages= alts=`

## How to Verify
`dotnet test --filter ExpandKeepItemsFromPlaced` → Passed. In-app: Keep is not three `Pack: sandbox-pack` lines.
