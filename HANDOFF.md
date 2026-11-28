# Handoff — expansion announcer restored — 2026-11-27

## Goal
Keep announcer + duplicate-mode Stats fix on one shared Shell Base play branch.

## Done
- Overwrite cause: play switched to `cursor/duplicate-mode-resources-9db2` @ `57c65c2` without announcer `6e98091`; live `mod.swf` was 133860 (pre-alias).
- Restored on same play branch (no new `cursor/…` branch): cherry-pick `6e98091` → `8538557`, rebuilt mod → `e371420`.
- Branch tip: `cursor/duplicate-mode-resources-9db2` = announcer + `57c65c2` already-pooled. Engine `Build/data/engine/engine2.swf` still Stats fix; expansions `mod.swf` 133857 redeployed.
- User confirmed fixed (Pacific / America/Los_Angeles).

## Not Done / Next
- Hueco Mundo → Inner World; Waiting Room → kingdom2.
- Prefer one shared play branch going forward (do not ship a task branch that drops prior live fixes).

## Key Decisions & Context
- Announcer is expansions mod only; Stats already-pooled is engine2. Both must stay on the active play branch when rebuilding.

## How to Verify
- `git log -3` on Shell Base shows `e371420` / `8538557` / `57c65c2`.
- Select Black Len/Dio → `[announcer] play name=narrator_len|diojx`; Gohan → `narrator_gohan`. No `classic_mode`/`allstar_mode` already-added Errors.

## Open Questions
- None for announcer restore.
