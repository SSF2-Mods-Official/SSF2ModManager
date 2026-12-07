# Handoff — CSS mic click — 2026-12-07

## Goal
`voicesplus.json` is the list the Alternate Voices Plus creator can ship. A zip that contains it installs from that file. A zip that does not still uses the known list.

## Done
- Mouse: `nextCostume_CLICK` uses `hitVoiceMark`. Hand: `Chip` uses `handOnVoiceMark` against `m_hand.hitBox`, because the hand click has no stage point.
- Mic stays at 128.9, 51.55. It is not draggable. `mouseEnabled` is false so the portrait receives the click.
- Engine compiled to `SSF2 Shell Base\Build\data\engine\engine2.swf` (606508 bytes). Shell commit `2b2f206` on master. Game launched.

## Not Done / Next
- Confirm in `game.log`: `[alts] mic click p=` and the CSS name changes. A click off the mic still opens costumes.
- Menu music after a match is compiled and not play-tested.

## How to Verify
Pick Mario. Click the mic with the mouse and with the hand. Log line is `[alts] mic click p=`.

## Open Questions
- None.
