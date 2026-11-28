# Handoff — stock stage ids — 2026-11-27

## Goal
George's fresh check-install list, one issue at a time. This note is issue 1 only.

## Done
- A pack no longer takes a vanilla stage id when `data/stage/<id>.swf` exists. Final Destination is `finaldestination2`. Battlefield is `battlefield3` (`battlefield2` is Multi-Man Battlefield).
- Install: `SandboxFmcPackService.ParkStockStageId` writes that id. `OneClickReceive.RestoreStockStageFile` puts the vanilla row back to `<id>.swf`.
- Boot: `isUsableExpansionId` rejects that id. `releaseStockStage` points the live resource at `data/stage/<id>.swf`. `syncStageFolders` does not copy the pack path back onto the vanilla row.
- Played files: `info.json` ids and `mappings.json` rows for Final Destination and Battlefield. Same boot also parked Galaxy Tours, Planet Namek, Saturn Valley, and Waiting Room (`kingdom2` → `kingdom3`) because those stock SWFs differ from the packs.

## Not Done / Next
1. Black Len announcer clip does not play on CSS (sound is loaded as `Black_Len`; the chip asks for `taunt_` / `len`).
2. Check install should leave 352 select chips so the first Play is not a `select_from_head` mass bake.
3. CSS layout / scale for a large roster.
4. CSS fullscreen then a smaller window freezes; Mod Manager `Win32Exception` 1816 on `UpdateWindowPos`.

## Key Decisions & Context
- Stock means `data/stage/<id>.swf`, not the mappings `file` path. That path had already been overwritten with the pack.
- The game’s overlay logs `wrote=0` for `mappings.json`. Persist the parked id from the installer (or a disk edit). Do not expect the SWF to save `info.json`.
- Do not park onto an id that already has its own `data/stage` SWF.

## How to Verify
- `dotnet test --filter ParkStockStageId_LeavesVanillaIdAndParksThePack`
- Boot log: `Stage finaldestination2 using Final Destination.swf`. No `override stock id=finaldestination`.
- `mappings.json` `finaldestination.file` is `finaldestination.swf`.

## Open Questions
- Gamer and POLUS bumped to `gamer2` / `polus2` with no `data/stage` SWF. The folder name case (`Gamer` vs `gamer`) fails the “already this folder” check. Not part of this fix.
