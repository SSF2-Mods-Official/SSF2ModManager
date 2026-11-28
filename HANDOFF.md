# Handoff — stage preview names — 2026-11-27

## Goal
George's check-install list, one issue at a time. Stock stage preview names, then Black Len's announcer.

## Done
- Stock stage ids stay vanilla. Final Destination pack is `finaldestination2`. Battlefield pack is `battlefield3`.
- Stage Select preview name is `mappings.stage[id].name`. `applyStageDisplayName` replaces a linkage-only stock name with the pack display name (`finaldestination` → `Final Destination`, `battlefield` → `Battlefield`).
- Boot log: `stage name id=finaldestination name=Final Destination` and `stage name id=battlefield name=Battlefield`.
- `mappings.json` stock rows for those ids now store the display name.

## Not Done / Next
1. Confirm Black Len by hovering the character on CSS. `aliasAnnouncer` copies the mp3 from `Black_Len` onto info id `len`. `tryGetExpansionAnnouncerSound` accepts `taunt_len`. This boot reached CSS without loading character SWFs, so the alias line has not printed yet. Log: `[announcer] alias id=len key=Black_Len`, then `[announcer] play name=taunt_len key=len`.
2. Check install should leave 352 select chips so the first Play is not a mass bake.
3. CSS layout / scale for a large roster.
4. CSS fullscreen then a smaller window freezes; Mod Manager `Win32Exception` 1816.

## Key Decisions & Context
- Stock means `data/stage/<id>.swf`. The overlay logs `wrote=0` for `mappings.json`. The display name is applied in memory after the disk merge, and the installer writes it on the next pack install.
- Do not rename a stock row whose display name is a different stage (`Waiting Room` must not rename `kingdom2`).
- `Battlefield` matches the id once case is ignored. A capital letter is still the display name.

## How to Verify
- Boot log: `stage name id=finaldestination name=Final Destination`.
- Hover stock Final Destination on Stage Select. The preview label reads Final Destination.
- `dotnet test --filter ParkStockStageId_LeavesVanillaIdAndParksThePack`

## Open Questions
- Gamer and POLUS bumped to `gamer2` / `polus2` with no stock SWF (folder case). Not part of this fix.
