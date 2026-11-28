# Handoff — extract idle before Play — 2026-11-27

## Goal
Check install must finish its shell process before Play can start. First boot must not keep baking what soft extract owns.

## Done
- `SoftExtractService.IsBusy` is true for the whole `RunAsync`. `ShellDirectLaunchService.Launch` and `ShellConfigureLaunchService.Launch` return without `EnsureNormalBoot` while busy. Play shows "Soft extract is still finishing."
- The next extract launch waits until no SSF2 pid (`WaitForGameExitAsync`, kill once after 6s, give up at 20s). Hue then trophy, then `play allowed`.
- Folders still missing `stagepreview.png` after the retry get `stagepreview.skip` (`reason=extract-left`) so boot does not queue them.
- Proof 20:28 local: `play blocked` during the job, one pid at a time (24684 then 64384), `phase=hue done n=0`, `phase=trophy done n=0`, `idle pids=0`, `done`, `play allowed`, then one Play trust. `game.log` `[stage_preview] queue n=0 via=boot`.

## Not Done / Next
- Hueco Mundo placed in the Inner World folder.
- Stall on one stage (battlefield3 / galaxytours2) still kills that pass. `extract-left` skips the folders that still have no PNG: kingdom2, Mushroom Kingdom II, Planet Namek, Saturn Valley. Galaxy Tours and Battlefield already had stall skips.
- Waiting Room placed in the kingdom2 folder. `ERROR, no matching ID for global kingdom2`.

## Key Decisions & Context
- Not a WPF 1816 fix. The overlap was a second SSF2 while extract still owned stage previews.
- Skip-file is the gate. Those four stages load-timeout, so another Play would only queue them again. Delete `stagepreview.skip` when the capture bug is fixed.
- Do not commit the other dirty tree (news, alts, FMC, changelog).

## How to Verify
- `cmd /c "set SSF2MM_E2E_PLAY_GATE=1&& dotnet test src\tests\SSF2ModManager.Tests\SSF2ModManager.Tests.csproj --nologo --filter Play_Starts_Only_After_Extract_Is_Idle"`
- debug.log order: `phase=hue done`, `phase=trophy done`, `idle pids=0`, `play allowed`, then Play. game.log: `queue n=0 via=boot`.

## Open Questions
- None for this gate. Stage folder ids and the stall kill are the next bugs.
