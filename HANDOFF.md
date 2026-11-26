# Handoff — pack install song commit hang — 2026-11-25

## Goal
Unstick Manage Mods **Check install folder** when it freezes on “Extracting 1 changed DAT(s)…” / first song.

## Done
- Root cause: `PlaceSong` ran full JPEXS `CommitAsync` per BGM (UI blocked on `GetResult`); hung on `bgm_fairyfountain` / DAT134
- Pack music loop upserts into one mappings doc, then one `CommitAsync`; log `[pack_install] songs map commit n=`
- Wiki Fixed on `sandbox-fmc-pack-install.md`; killed stuck manager/JPEXS; Debug build OK

## Not Done / Next
- Relaunch Mod Manager Debug, Check install folder on `matz-sandbox.zip` again
- Confirm log: `extract dats done` → song lines → `songs map commit n=` → `pack_install] done`

## How to Verify
Log `[pack_install] songs map commit n=` then `done` without a multi-minute freeze after one DAT.
