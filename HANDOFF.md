# Handoff — Profiles, Special back, 9b logs — 2026-12-07

## Goal
Drop the 9b hitch logs, keep Default on the player who saved it, and make Special leave the three editors without Chip #1009.

## Done
- Removed `[v09b] hitch` timers from `V09bApi`, `V09bActor`, and `V09bApiHost`. `hasProperty` still returns false for `getOwnStats`, `getAttackStats`, `getItemStats`, and `getProjectileStats`. Rebuilt `Build/data/ssf2mm/v09b.swf` (31973 bytes). Engine2 was not rebuilt.
- `ProfileBind.keyboardBlob` reads `profiles.Default.players[pid]`. The shared Default keyboard is not pushed to other ports. `controller_profiles.json` last is P1 `Wex` only.
- Special leaves character select (`CssEditorMod.leaveOnSpecial`), stage select (`StageEditorMod.leaveOnSpecial`), and the menu-background picker (`cancelMenuPick`). `ChipBack.cancelUpdate` cancels `BEFORE_CHIP_UPDATE` when `GameObj` is missing or that menu is hidden.
- Profile fixture result ends in `OK`. Boot of `Build/SSF2.exe` stayed Responding and loaded v09b at 31973 bytes. No hitch line on that boot.

## Not Done / Next
- Press Special on the character select editor, the stage select editor, and the menu background picker. Logs: `[css_editor] special back`, `[stage_editor] special back`, `[menu_background] special back`. No `TypeError #1009` at `Chip/checkControls`.

## Key Decisions & Context
- Do not push. Do not run full `build.ps1`.
- Default is per player. Named profiles still share one keyboard.
- A hidden character-select chip still runs `checkGrab`. Cancelling the update is what keeps `checkControls` off `GameObj`.

## How to Verify
- `Build/data/ssf2mm/v09b.swf`, `controller_profiles.swf`, `menu_editor.swf`, `menu_background.swf`.
- Profile fixture: `ssf2mm-src/mods/controller_profiles/fixture` with `C:\aflex_sdk\bin\adl.exe`.

## Open Questions
- None.
