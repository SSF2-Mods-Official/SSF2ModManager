---
title: Sandbox and FMC pack install
summary: Drop a Sandbox or FMC game zip into expansions/install; the manager maps DAT/workshop files once and installs without per-file clone storms.
order: 23
group: Mods
---

# Sandbox and FMC pack install

## Info

| Sandbox and FMC pack install |
| --- |
| Detect | `SandboxFmcPackService.TryDetect` |
| Mappings | `PackMappingsFinder.Find` |
| Install | `SandboxFmcPackService.InstallAsync` |
| Wire | [Expansions install folder](expansions-install.md), [One-click install](one-click-install.md) |
| Map | Pack vs Shell mappings (`guid` / id) → install only unique or changed rows |
| Loose | Top-level `data/*.swf` not named `DAT##` (Sandbox `V9B*` / `SBX*`) classified like 1-Click |
| Related | [Character alts](character-alts.md), [Builder import](builder-import.md) |

A **Sandbox** zip is a full client (`Sandbox.exe` / `SSF2 Sandbox.exe` + `data/DAT*.ssf`) or a `workshop/` tree. **FMC** is `data/character` + `data/stage` (Beta also has `data/modes`). These are not GameBanana Modded/Vanilla trees. One-click must not classify every DAT as its own character import.

## Contents

1. [How to use it](#how-to-use-it)
2. [How it works](#how-it-works)
3. [Where each client reads mappings](#where-each-client-reads-mappings)
4. [Shell mappings overlay](#shell-mappings-overlay)
5. [Files](#files)
6. [Check](#check)
7. [Fixed](#fixed)
8. [References](#references)

## How to use it

1. Drop `matz-sandbox.zip` (or an FMC / Sandbox folder) into `expansions/install/`.
2. Manage Mods → **Check install folder** (or open the zip via 1-Click).
3. Confirm one **Sandbox pack** / **FMC pack** row.
4. Install finishes in minutes: stock-id fighters become **default full alts**, new ids become expansions, stages/songs place once. AIR / `.exe` / `.dll` are skipped.

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `PackMappingsFinder.Find` | Folder/zip → character/stage/music map (JSON, mappings.ssf, or main SWF → DAT) | `[pack_map] via=` |
| `EnsureAirMainSwfAlias` | AIR Sandbox hides main SWF as `META-INF/AIR/version.xml` (CWS); copy to `SSF2.swf` for key lookup | `[pack_map] air main alias` |
| `FindMappingsDatName` | Manifest `misc.mappings.file_pub`, or constant-pool `mappings.ssf` + `DAT###.ssf` (matz → `DAT326.ssf`) | (feeds `via=manifest+DAT…`) |
| `SandboxFmcPackService.TryDetect` | Zip/folder → `Sandbox` / `FmcNineB` / `FmcBeta` / null | `[pack_install] detect kind=` |
| `SandboxFmcPackService.InstallAsync` | Compare pack vs Shell mappings (`character` + `character_9b`, `stage`, `music`); install unique/changed only; skip runtime junk. Pack row `name` is the Keep / SSS label. Returns `PlacedCharacters` / `PlacedStages` / `PlacedAlts` so [Soft extract](soft-extract.md) and Keep list each folder. Map edits save JSON only | `[pack_install] start` / `done chars= stages= songs= ms=` / `map save stages=` |
| `InstallCharactersFromDats` | Pack map row → DAT; stock id with new guid → default full alt; FMC-only / `character_9b` new id → expansion with pack `name`. Sandbox skips vanilla roster gaps (`sora`) and non-roster (`masterhand`, `dummies`) | `[pack_install] alt id= name=` / `char id= name=` / `skip vanilla-gap` / `skip non-roster` |
| `InstallFmcCharacters` / `InstallTreeCharacters` | `workshop/character` → fighter SWF + **usable** sidecars via `InstallUsableCharacterSidecars`. Pack id = SWF `register("id")` (e.g. Black Len → `len`); never invent `Black_Len` from the folder when the SWF still says `len` | `[pack_install] char id=` / `sidecars n=` |
| `GuessId` | Prefer non-generic `info.id`, else SWF `ReadImportIdentity` linkage, else `ExpansionGameId(folder)`; ignore stems `data` / `character` / `main` / `fighter` | (feeds `PlaceNewCharacter`) |
| `InstallUsableCharacterSidecars` | Optional root `PA.png` / `portrait.png` (not select art). Sandbox `render.png` → trimmed `assets/charselect.png` only ([CSS select from head PA](css-select-from-head.md); select/select_src stay SWF). `costumes.as` + `metal.as`→one `costumes.json` with `metal`; `announcer.mp3`. Do **not** seed select from `PA.png` | `[pack_install] sidecars` / `[render_pa] id=` |
| `InstallFmcCharCostume` | After every FMC character place: `assets/char_costume/<id>.as` (or `<id>_*.as`, e.g. `gohan_chickenz.as`) → pack `costumes.json`; optional `!MetalPalette.as` → `metal`. Prefer this over hue backfill | `[pack_install] costumes id= via=char_costume file=` |
| `PlaceNewStage` | Pack stage place: copy SWF + `info.json` + optional `stagepreview.png`. Folder stays the linkage id; `info.json` `name` and Shell [mappings](gamebanana-installs.md) `stage[id].name` come from the pack row `name` (e.g. `Training Room (Project M)`), not the id. No `CloneAsync` rename / `SwfApiScan` | `[pack_install] stage id= via=place` / `[oneclick] stage name id=` |
| `PlaceSong` | Copy song SWF to `data/sound`, upsert mappings `guid` from the SWF (or pack row), register music pack. Pack install loads mappings once and **one** `CommitAsync` after all songs (not per DAT) | `[pack_install] song id=` / `songs map commit n=` |
| `InstallWorkshopMusic` | `workshop/music/<Stage Name>/*.mp3` → Uploaded Songs + stage playlist (`playlists.json` / `songcache.json`) | `[pack_install] music stage= tracks=` |
| `InstallLooseDataSwfs` | Sandbox extras sitting beside DATs (`V9BKnuckles.swf`, `SBXWindyHill.swf`, …): classify SWF → char/stage/song; skip unmapped / non-roster | `[pack_install] loose kind= id=` |
| Soft extract wire | `OneClickReceive.InstallAsync` pack branch adds each placed character/stage folder to the install list (not only `sandbox-pack`). Soft extract skips folders that already have `assets/select.png` / `stagepreview.png` | `[soft_extract] start chars= stages=` / `skip stamped` |
| `FmcMiscArt.StampFromPack` | FMC only: peel `{id}_select` / `{id}_charselect` from `data/misc/misc_fmc_character.ssf` (then `misc_fmc.ssf`). `{id}_charselect` → `assets/charselect.png`. `{id}_select` → `assets/select.png` only when it is exactly 352×352 (CSS plate). Any other size (Knuckles 134×205, Frieza 715×959) is deleted and [CSS select from head](css-select-from-head.md) bakes the plate. Stamp `selectFromHead` only for that plate. Peel `{id}_stage_select` into `stagepreview.png`. | `[pack_install] fmc_art chars=` / `select skip portrait` |
| `CharacterAlts.apply` | `default:true` alt is active when Jump has not picked stock | `[alts] apply mode=full … via=default` |
| Classify short-circuit | `ClassifyArchive` / install-folder scan emits one pack item, not hundreds of DATs | `[oneclick] pack kind=Sandbox` |

Stock CSS chips stay; sandbox art/moves show because the default full alt UrlOverrides the stock SWF. Jump still returns to stock.

### Where each client reads mappings

| Client | On-disk source the **running game** uses | Notes |
| --- | --- | --- |
| **FMC Beta** | Plaintext `assets/config/mappings.json` (source path `./assets/mappings.json`) **plus** stock `data/misc/mappings.ssf` | `MappingResource.loadData` → `loadJSON`. `Resource.getProp(metadata)` for id `mappings` merges: stock SWF → `misc_fmc` → external JSON (`appendMappings`). Live `mappings.ssf` does **not** contain `character_9b` or pack stage names like `Training Room (Project M)` — those live only in the JSON. |
| **Sandbox** | Embedded `mappingsJSON` inside a DAT (`mappings.ssf` / e.g. `DAT326.ssf`) | Same shape as stock Beta; no loose `mappings.json` in the client tree. [PackMappingsFinder](sandbox-fmc-pack-install.md) prefers JSON when a zip ships one, else decrypts the DAT. |
| **SSF2 Shell** | Stock `mappings.swf` **plus** overlay `data/misc/mappings.json` | `ExpansionMappingsOverlay.apply` merges JSON onto live metadata (FMC-style). Folder scan under `expansions/character` / `expansions/stages` still registers SWFs; scan **write-back** upserts names/files/guids into the JSON. Pack install / `NameStage` / `PlaceSong` call `SaveDocumentAsync` only — no `CommitAsync`. Pressor / explicit Apply mappings UI may still rewrite the SWF. |

### Shell mappings overlay

| Function | What it does | Log line |
| --- | --- | --- |
| `ExpansionMappingsOverlay.apply` | Read `data/misc/mappings.json`; merge `character` / `character_9b` / `stage` / `music` onto `mappings` metadata; retarget PassKeys on pooled songs; register only pack songs that exist under `data/sound` and are absent from the stock manifest (never mass-add the whole export) | `[mappings_overlay] apply chars= stages= songs= passKeys=` |
| `ExpansionMappingsOverlay.syncFromDiskScan` | After character/stage folder scan, upsert expansion ids/names/files into the JSON; re-register expansion characters on ModHost (covers packs auto-register missed) | `[mappings_overlay] sync chars= stages= wrote=1` |
| `SandboxFmcPackService.InstallAsync` | Stage names + song guids → JSON only (`SaveDocumentAsync`) | `[pack_install] map save stages= songs=` |

## Files

| What | Path |
| --- | --- |
| Mappings finder | `src/Services/PackMappingsFinder.cs` |
| Pack install | `src/Services/SandboxFmcPackService.cs` |
| Alts default | `CharacterAltsService.WriteAltInfo` (`default`), `CharacterAlts.as` |
| Overlay | `ExpansionMappingsOverlay.as` (`data/misc/mappings.json`) |
| Drop folder | `expansions/install/` |

## Check

```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter "PackMappingsFinder|SandboxFmcPack"
```

FMC folder → `[pack_map] via=json:…`; Sandbox overhaul → `[pack_map] via=` with roster counts; `matz-sandbox.zip` → `[pack_map] air main alias` then `via=manifest+DAT326` (or scan) with `chars≥10`. Install → `[pack_install] done …`; CSS Mario Jump → `[alts] apply mode=full via=default`.

## Fixed

### Sandbox zip installed every DAT as an expansion
Symptom: Check install folder on a Sandbox client zip created dozens of stock-named packs (`Fox`, `fps`, `gotoAndStop`) and often crashed mid-import. Cause: `ClassifyArchive` listed every `data/DAT*.ssf`. Fix: detect Sandbox/FMC packs and run `SandboxFmcPackService.InstallAsync`. Log: `[pack_install] detect kind=Sandbox`.

### Matz Sandbox zip had no SSF2.swf for mappings
Symptom: `PackMappingsFinder.Find` returned null on `matz-sandbox.zip`. Cause: main SWF is `META-INF/AIR/version.xml` (CWS), not `Sandbox.exe` or a top-level `SSF2.swf`; mappings live in `DAT326.ssf` named next to `mappings.ssf` in the constant pool. Fix: `EnsureAirMainSwfAlias` + pool `FindMappingsDatName`. Log: `[pack_map] air main alias META-INF/AIR/version.xml -> SSF2.swf`.

### Matz V9B/SBX SWFs skipped as “nothing new”
Symptom: `data/V9B*.swf` and `data/SBX*.swf` never installed; pack reported `chars=0`. Cause: those files are not mapping `file` / `file_pub` targets, so the DAT delta ignored them. Fix: `InstallLooseDataSwfs` classifies every non-`DAT##` top-level `data` SWF. Log: `[pack_install] loose kind=Character id=knuckles`.

### Pack install skipped soft extract / hung on stage rename
Symptom: Install folder finished Keep with three pack rows and never launched SSF2 for CSS/`stagepreview.png`; FMC spent minutes on `mariocircuit` (`mushroomkingdom3` → rename clone). Cause: pack branch only returned `sandbox-pack` / `fmc-beta-pack` ids (Soft extract early-out), and stages called `ImportIntoShellAsync` (scan + linkage rewrite). Fix: return placed character/stage folders; `PlaceNewStage` copies without rename. Log: `[soft_extract] start chars=` / `[pack_install] stage id= via=place`.

### FMC needed soft-extract stage capture (misc SSFs ignored)
Symptom: After Check install on FMC Beta, soft extract hung capturing stage previews (e.g. Mario Circuit) and CSS chips; Keep thumbs were blank. Cause: pack install never read `data/misc/misc_fmc_character.ssf` / `misc_fmc_stage.ssf` / `misc_fmc.ssf`, which already export `{id}_select`, `{id}_charselect`, and `{id}_stage_select`. Fix: `FmcMiscArt.StampFromPack` after place; soft extract skips stamped PNGs. Log: `[pack_install] fmc_art chars= stages=`.

### FMC select.png still rebaked every Play
Symptom: After Check install, Play logged `select_from_head ensure n=60` and force-loaded every expansion fighter. Cause: `StampFromPack` wrote `assets/select.png` but not `info.json` `selectFromHead`, so `hasStamp` stayed false. Fix: write `selectFromHead` whenever select.png is stamped (and Soft extract stamps existing PNGs). Log: boot `select_from_head queue empty` / no `ensure n=`.

### Pack songs drop with ERROR in validation / guid
Symptom: Soft extract / boot logs `ERROR in validation for bgm_… with key …` then `[ResourceManager] drop id=bgm_…`. Cause: `PlaceSong` / repair took the stock ABC `guid` string (e.g. cellgames `7b4bbeec-…`) while the game validates the document-class PassKey (`Main.as$28$ce603df1-…cell` or `Main_bgm_*$key`). Fix: `ReadSongGuid` prefers `Main.as$N$key` then `Main_bgm_*$key`; write that `guid` into `mappings.json`. `ExpansionMappingsOverlay.apply` registers the music Resource with that PassKey (no `mappings.swf` rewrite). Stage preview also sets `DISABLE_MUSIC_AUTO_LOAD` when the engine build includes that flag. Log: `[pack_install] song id= … guid=1` / `[mappings_overlay] apply … songs=` / no `ERROR in validation for bgm_cellgames`.

### Workshop costumes.as became hue swaps
Symptom: Dio (and other Sandbox workshop chars) showed AdjustColor hue alts; `costumes.json` was ~1.5KB empty-palette slots. Cause: `InstallUsableCharacterSidecars` did write palette `costumes.json` + `assets/select_src.png`, then soft extract `ensureHueCostumesBackfill` keyed memory as `Dio_Brando` while the file was for `diobrando`, decided `needsHueCostumes`, and overwrote. Fix: skip hue backfill when on-disk `costumes.json` already has `paletteSwap.colors`; load under info `id` alias too. Log: `costumes id= keep=palette` (not `via=adjust-beta`).

### Workshop `data.swf` / folder rename broke GUID (Black Len missing)
Symptom: CSS never showed Black Len after folder/id rename to `Black_Len`; `onAcceptCharacterGuid` requires `register("id") == mapped.ID`. Cause: `GuessId` / `AlignFromDisplayName` invented `Black_Len` from the folder while the SWF still registers `len`. Fix: pack id follows SWF linkage (`len`); folder/`name` keep `Black Len`; ignore generic stems only. Log: `[pack_install] char id=len` / `[charfolder] align id=len via=swf`.

### FMC characters got hue-only costumes (Gohan)
Symptom: Gohan (and other FMC packs) only had AdjustColor alts; real palettes lived in `assets/char_costume/gohan_chickenz.as`. Cause: pack install never read `char_costume`. Fix: `InstallFmcCharCostume` after each character place. Log: `[pack_install] costumes id=gohan via=char_costume file=gohan_chickenz.as`.

### Check install folder stuck on one DAT / song
Symptom: Manage Mods **Check install folder** on `matz-sandbox.zip` froze after `Extracting 1 changed DAT(s)…` (or the first song); `ffdec`/`javaw` sat idle and the manager never reached `[pack_install] done`. Cause: `PlaceSong` called `CommitAsync` (full JPEXS mappings.swf rewrite) **per song**, often from the UI thread via `GetResult`, so one BGM DAT blocked the whole pack. Fix: upsert every song into one mappings document, then one `SaveDocumentAsync` (JSON only; game overlay loads it). Log: `[pack_install] map save stages= songs=`.

### Pack stage Keep / SSS showed the id, not the mappings name
Symptom: pack `mappings.json` had `trainingroompm.name` = `Training Room (Project M)`, but Keep and Stage Select still showed `trainingroompm`. Cause: pack install called `PlaceNewStage(..., row.Id)` and never wrote Shell `stage[id].name`; `character_9b` was ignored for the delta. Fix: read `character` + `character_9b` + `stage` from pack mappings; row `name` → `info.json` + `OneClickReceive.NameStage` (folder stays the linkage). Log: `[pack_install] stage id= name=` / `[oneclick] stage name id=trainingroompm`.

### Overlay boot OOM (Error #1000)
Symptom: first boot after overlay merge showed `SSF2 Error #1000 Out of memory` during stage preview / `MODE_START`. Cause: `apply` treated the full manager `mappings.json` export like a lean delta and `addResource`’d every missing `music` row into the pool; preview then loaded those SWFs. Fix: merge metadata + PassKey retarget only; register music only when the id is absent from stock `manifestJSONData.music` and `data/sound/<file>` exists. Log: `[mappings_overlay] apply … passKeys=` / `musicRes=` (small).

## References

1. [Expansions install folder](expansions-install.md)
2. [One-click install](one-click-install.md) — `NameStage` / Stage Select display name
3. [GameBanana installs](gamebanana-installs.md) — `StageSelectMenu.displayName` reads mappings `stage[id].name`
4. [Character alts](character-alts.md)
5. [Builder import](builder-import.md)
