# Handoff — megamanx extract reload — 2026-11-27

## Goal
The matz-sandbox/FMC import hung for more than 90s on megamanx during soft extract. That character should finish like the others.

## Done
- Live run pid 44600: `Mega_Man` and `Megaman_X` both resolve to `megamanx`. The first `select_from_head id=megamanx` finished, then `drop settled flashBefore=618 flashSettled=602`, then a second `ensureResourcesLoaded` on the same id never returned (log frozen at 20:45:56).
- `loadExtractCharsOneByOne` remembers the resolved id for the pass and logs `select_from_head skip reload id=` instead of loading the SWF again.
- Proof pid 62048: 20:57:02 `progress phase=characters id=megamanx`, same second `id=mmzero`, 20:57:07 `done`. game.log: `skip reload id=megamanx`, then `ensure batch id=mmzero`, then `chars done`.

## Not Done / Next
- Hueco Mundo is placed in the Inner World folder.
- Waiting Room is placed in the kingdom2 folder.
- Stage stall still skip-files leftovers (`extract-left`).

## Key Decisions & Context
- Not a WPF 1816 fix. Three folders share `info.json` id `megamanx` (Mega Man 2017kb, Megaman X 3518kb, X 2995kb). The hang is the second load after unload.
- Palette write-guard (`keep=palette size=53926`) and the 11385-hit recolor finished on the first pass. They are not the stall.

## How to Verify
- `cmd /c "set SSF2MM_E2E_MEGAMANX=1&& dotnet test src\tests\SSF2ModManager.Tests\SSF2ModManager.Tests.csproj --nologo --filter Megamanx_Extract_Skips_Second_Load"`
- debug.log: `progress phase=characters id=megamanx` then `id=mmzero` in the same second. game.log: `skip reload id=megamanx`.

## Open Questions
- None for this hang.
