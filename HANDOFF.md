# Handoff — expansion announcer — 2026-11-27

## Goal
Expansion characters announce on CSS: pack-root `announcer.mp3` when present, else shared `narrator_expansion`.

## Done
- Root cause: sidecars loaded announcer under folder sanitize (`Black_Len`, `Gohan`) while CSS `sayCharacter` asks for roster id (`len`, `gohan`). Alias skipped the shared fallback; `soundForAnnouncerKey` refused it.
- Fix (Shell Base branch `cursor/expansion-announcer-silent-cdff`): `ExpansionCostumeResources` aliases after load; `rememberAnnouncerId` / `soundForAnnouncerKey` serve pack and fallback. Rebuilt `expansions/mod.swf`.
- Wiki: `wiki/Dev Wiki/expansion-announcer.md` updated (Fixed + How it works).
- Verified live: Black Len / Dio (`announcer.mp3`) → `[announcer] play name=narrator_len|diojx`. Gohan aliased `id=gohan key=Gohan`. User confirmed clips play.

## Not Done / Next
- Hueco Mundo → Inner World folder.
- Waiting Room → kingdom2 folder.
- Do not push unless asked.

## Key Decisions & Context
- Live packs: `Build/expansions/character/Black Len/announcer.mp3` (has), `…/Gohan/` (no mp3). Fallback file: `Build/data/ssf2mm/expansions/narrator_expansion.mp3`.
- Leave unrelated dirty Shell Base trees alone.

## How to Verify
- Full quit → start `SSF2 Shell Base\Build\SSF2.exe`.
- Select Black Len / Dio: `[announcer] play name=narrator_len key=len` (or `diojx`).
- Select Gohan (no mp3): `[announcer] alias id=gohan key=Gohan` then play `narrator_gohan` / `taunt_gohan`.

## Open Questions
- None for announcer.
