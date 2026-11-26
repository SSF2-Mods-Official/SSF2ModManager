# TODO — expansion install / Manage Mods — 2026-11-26

## P0 — next
1. Confirm Release Mod Manager has FmcMiscArt (re-run Check install or watch `[pack_install] fmc_art` / `[soft_extract] skip stamped`)
2. Soft extract only remaining stages without preview (Sandbox-only / missing symbols): Mushroom Kingdom II, Palutena's Shrine, Planet Namek, Pokémon Colosseum, Saturn Valley, Skull Fortress, Urban Champion, Waiting Room
3. **Manage Mods lag** with many mods — virtualize list / defer thumbnail decode / reuse `BitmapImageCache`; target smooth with ~1000 folders ([mod-manager-performance](wiki/Dev Wiki/mod-manager-performance.md))

## P1 — pack / CSS / SSS correctness
4. **Vanilla stage id conflict** — e.g. `expansions/stages/Battlefield` has `info.id=battlefield` (and Final Destination); remap / namespace so Shell stock stages are not overridden
5. **Characters missing from CSS** or fighter/PA not loading — audit register id vs folder vs mappings after FMC+Sandbox install; fix GUID / `onAcceptCharacterGuid` mismatches
6. **Characters “attempted to build” after Check install** — find what triggers FolderCompile / builder after place; should not rebuild placed pack SWFs
7. **Future Gohan `assets/select.png` black hair** — select bake / palette remap on black pixels ([css-select-from-head](wiki/Dev Wiki/css-select-from-head.md) / costume recolor)
8. **Leftover root `PA.png`** (e.g. Dio Brando) — stop writing unused root PA; prefer `assets/charselect.png` only (FmcMiscArt deletes root PA when charselect stamped; extend to Sandbox sidecars)

## P2 — stages / SSS
9. **Many stages missing from Stage Select** — grid/`stage_editor` / mappings overlay / stock-id collision; confirm after vanilla-id fix
10. Soft-extract stall watchdog still weak when progress file freezes mid-busyMs (Mario Circuit case) — verify stall skip after stamped path avoids it; if Sandbox hangs remain, harden silentMs vs frozen writes

## Done
- FmcMiscArt from `misc_fmc_character.ssf` / `misc_fmc_stage.ssf` / `misc_fmc.ssf`
- Soft extract skips already-stamped select/stagepreview
- Live stamp: Mario Circuit preview without capture hang
