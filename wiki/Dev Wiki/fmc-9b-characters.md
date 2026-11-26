---
title: How FMC makes 0.9b characters
summary: Matter-of-fact walkthrough of how SSF2 Beta FMC registers, validates, transforms, and spawns a 0.9b character SWF.
order: 32
group: Build
---

# How FMC makes 0.9b characters

## Info

| How FMC makes 0.9b characters |
| --- |
| Subject | SSF2 Beta FMC character pipeline for 0.9b timeline SWFs |
| Source tree | `ssf2-fmc-beta-1.4.0x` |
| Live install checked | `SSF2 Beta FMC v1` (`assets/config/mappings.json`, `data/character/*.ssf`) |
| Character flag | `CharacterData.m_v9b` / `CharacterData.V9B` / exported `cData.v9b` |
| Ext pack | Resource id `misc_fmc_ext` (`SSF2Ext9B`) |
| API class | `SSF2API9B` (Adapt API, version 0.56.0) |
| Actor class | `SSF2Character9B` (default Ext) or a per-char class in `apiClasses` |
| Related | [0.9b characters and stages](v09b-compat.md), [Where things are](where-things-are.md) |

FMC does not rewrite a 0.9b character SWF. It loads the SWF as a Resource, detects that it is a 9b asset (no beta `id` / `expansion` props on the root), injects the Adapt API and Ext classes from `misc_fmc_ext`, rewrites the character stats object so `v9b` is true and `classAPI` points at `SSF2Character9B`, then runs the normal Character spawn path with engine branches gated on `CharacterData.V9B`.

## Contents

1. [What a 9b character file is](#what-a-9b-character-file-is)
2. [Vanilla 9b file vs FMC 9b file](#vanilla-9b-file-vs-fmc-9b-file)
3. [How FMC lists the character](#how-fmc-lists-the-character)
4. [Where the SWF lives on disk](#where-the-swf-lives-on-disk)
5. [Load and validate](#load-and-validate)
6. [misc_fmc_ext](#misc_fmc_ext)
7. [initAPI and SSF2API9B](#initapi-and-ssf2api9b)
8. [getID, getGUID, getCharN](#getid-getguid-getcharn)
9. [transform9BCharacterData](#transform9bcharacterdata)
10. [Stats and CharacterData.V9B](#stats-and-characterdatav9b)
11. [Spawn and the Ext instance](#spawn-and-the-ext-instance)
12. [What timeline scripts call](#what-timeline-scripts-call)
13. [Engine branches gated on V9B](#engine-branches-gated-on-v9b)
14. [CSS and external bitmaps](#css-and-external-bitmaps)
15. [Files](#files)
16. [Check](#check)
17. [References](#references)

## What a 9b character file is

A 0.9b character is a Flash timeline SWF (often renamed `.ssf`). It is not a beta expansion package with a `characters` array and beta `initAPI(SSF2API)` contract.

The root MovieClip of a 9b character SWF exposes functions the FMC loader calls by name:

| Root function | Role |
| --- | --- |
| `initAPI` | Receives the engine Adapt API class (`SSF2API9B`). The SWF's own stub `SSF2API` is wired to that class. |
| `getID` | Returns the resource id string (must match the mappings key / pool id). |
| `getGUID` | Returns the pass key; must equal `Resource.PassKey` for the matching pool entry. |
| `getChar1`, `getChar2`, … | Each returns a stats object `{ cData, pData, iData, … }` when called with `null`. Stops when a call returns a falsy value. |

The SWF also contains:

- Linkage MovieClips for the fighter body, effects, projectiles, items.
- Frame scripts that call `SSF2API.*` static helpers and methods on the character Ext instance (the object returned as `Character.APIInstance.instance`).
- A stub API surface compiled into the SWF (historical 0.9b `SSF2API` / `SSF2Character` names in the default package). Those stubs are not the engine classes under `com.mcleodgaming.ssf2.api`.

Knuckles is one example: mappings id `knuckles`, file `knuckles.ssf`, guid `9qvb0eda-2ln4-cvpq-t496-pqlxmeo06319`.

## Vanilla 9b file vs FMC 9b file

Compared a stock 0.9b demo character SWF from `SSF2DemoV0_9b1982\data\DAT*.ssf` (e.g. `DAT0.ssf` = Meta Knight, `DAT15.ssf` = Kirby) to FMC’s `data\character\knuckles.ssf`.

**The character file format is the same.** FMC does not ship a different SWF contract for “FMC 9b characters.”

| In the SWF | Vanilla 9b demo (`DAT0` / `DAT15`) | FMC `knuckles.ssf` |
| --- | --- | --- |
| Root `initAPI` / `getID` / `getGUID` / `getChar1` | Present | Present |
| Stats blob shape (`cData`, `aData`, `pData`, `iData`, `statsName`, `displayName`, `linkage_id`, …) | Present | Present |
| Stub package | `com.mcleodgaming.ssf2api.core` | Same |
| Embedded `SSF2API9B` / `SSF2Character9B` / `misc_fmc_ext` | No | No |
| Embedded `v9b` / `classAPI` fields | No | No |

What actually differs:

| Layer | Difference |
| --- | --- |
| Host engine | Vanilla 0.9b demo already speaks the 9b API. FMC Beta is a 1.x engine: it runs `validateResource9B`, passes `SSF2API9B` into `initAPI`, and injects `v9b` + `classAPI` in `transform9BCharacterData`. |
| Packaging | Demo: flat `data\DAT#.ssf` names. FMC: named `data\character\<id>.ssf` plus `character_9b` mappings (id, file, guid, CSS row). |
| Content | Different fighters, art, scripts, Flash SWF version numbers. That is author content, not an FMC file-format fork. |

So “FMC 9b character” means **a normal 0.9b timeline character file loaded by FMC’s Adapt path**, not a second file type.

## How FMC lists the character

Boot builds a Resource pool from mappings metadata.

Live **SSF2 Beta FMC v1** install (`assets/config/mappings.json`):

- Stock roster lives under `character`.
- 0.9b roster lives under `character_9b` (51 entries in the checked install).
- `knuckles` is only under `character_9b`, not under `character`.
- CSS layout marks a row group `"rows_2_name": "9B MODS"` that includes `knuckles`.

The decompiled FMC source tree (`ssf2-fmc-beta-1.4.0x`) still names that map `fmc_character` in `Stats.init`, `MappingResource`, and `CharacterResource`. Same job: every key becomes a pool Resource and a placeholder `Stats.writeStats({ cData: { statsName, displayName, seriesIcon } })` before the SWF is loaded.

| Step | What runs |
| --- | --- |
| Placeholder stats | `Stats.init` writes a minimal `cData` so the id exists in `Stats` before the file loads. |
| Add Resource | `ResourceManager.addResource(new Resource(id, file, file_pub, guid, type))`. |
| Queue | When a match or CSS needs the fighter, `ResourceManager.queueResources([id])` loads that Resource. `FMCCharacter.QueueID` can force another id to load first (alts that share a body file). |

After the SWF validates, `Stats.writeStats` is called again with the full transformed object from `getCharN` (see below). That overwrites the placeholder with real physics, attacks, projectiles, and items.

## Where the SWF lives on disk

| Mapping source | Resource type in decompiled source | `Resource.Location` prefix | Example |
| --- | --- | --- | --- |
| Live install `character_9b` | Treated as a character Resource that loads from `data/character/` | `data/character/` | `data/character/knuckles.ssf` |
| Source tree `fmc_character` | `Resource.FMC_CHARACTER` (const 11) | `assets/character/` | `assets/character/knuckles.ssf` |
| Stock `character` | `Resource.CHARACTER` | `data/character/` | stock beta fighters |
| Beta expansions `character_xp` | `Resource.CHARACTER_EXPANSION` (SoftFail) | `data/character/` | beta-format expansions |

The checked live install has `knuckles.ssf` under `data/character/` and no `assets/character/` folder. The source tree also keeps a copy under `assets/character/`. The file bytes are the same class of 9b timeline SWF either way. What matters for 9b behavior is not the folder name; it is that validation takes the 9b path (no root `id` / `expansion` props) and that `transform9BCharacterData` sets `v9b` and `classAPI`.

`misc_fmc_ext` is a separate misc Resource. In the source tree it is built from `SSF2Ext9B.as` / `assets/misc/SSF2Ext9B.swf` and registers id `misc_fmc_ext`. Related FMC misc packs on the live install include `data/misc/misc_fmc.ssf`, `misc_fmc_character.ssf`, and `misc_fmc_stage.ssf` (CSS art, classic screens, stage helpers). The Ext metadata Resource is the one `validateResource9B` looks up by id `misc_fmc_ext`.

## Load and validate

`ResourceManager.validateResource` is the gate after a SWF finishes loading.

```
if (!resource.getProp("id") && !resource.getProp("expansion") && resource.ID != "menu_disclaimer")
    return validateResource9B(resource);
```

Meaning:

| Root shape | Path |
| --- | --- |
| Has `id` (and usually `expansion` / `characters`) | Beta expansion path: `initAPI(SSF2API)`, version warn, `Stats.writeStats` from the `characters` array. |
| No `id`, no `expansion` | 9b path: `validateResource9B`. |
| Has `initModAPI` | Soft-tried on the beta path as well; unrelated to 9b detection. |

So FMC decides “this is a 9b character file” from the absence of beta Resource props on the loaded root, not from the mappings section name alone.

### validateResource9B

Order inside `ResourceManager.validateResource9B`:

1. If `misc_fmc_ext` is not loaded yet, push this Resource onto `m_revalidateResources` and return true. Later `refreshExpansionLoaded` pops the queue and calls `validateResource` again.
2. Copy Ext metadata onto the Resource:
   - `resource.MetaData.BASE_CLASSES = misc_fmc_ext.metadata.apiBaseClasses`
   - `resource.MetaData.BASE_CLASSES.SSF2Stage = misc_fmc_ext.metadata.apiStage`
3. If the root has `initAPI`, call `initAPI(SSF2API9B)` and keep the returned class reference as `cls` (version / base-class bookkeeping for the SWF stub).
4. If the root has `getID`:
   - Look up `getResourceByID(getID())`.
   - Require `getGUID()` == that Resource’s `PassKey`.
   - Set `resource.Type` from the matched pool Resource.
   - If type is character (`CHARACTER` or `FMC_CHARACTER`):
     - Loop `getChar1`, `getChar2`, … while the function exists.
     - Call each with `null`.
     - Pass the object through `transform9BCharacterData`, then `Stats.writeStats(...)`.
5. Else if the file name starts with `test` and has `getChar1`, push transformed objects into `m_expansionData` (dev / test loader).
6. Otherwise return false.

Failures are traced as missing GUID, mismatched GUID, missing matching id, or missing `getCharN`.

## misc_fmc_ext

`SSF2Ext9B` is a small Asset SWF whose constructor registers:

| Prop | Value |
| --- | --- |
| `id` | `misc_fmc_ext` |
| `guid` | `fmc-ext-1111` |
| `metadata.apiBaseClasses` | `SSF2API.BASE_CLASSES` |
| `metadata.apiCharacter` | `SSF2Character9B` |
| `metadata.apiProjectile` | `SSF2Projectile9B` |
| `metadata.apiItem` | `SSF2Item9B` |
| `metadata.apiClasses` | `classes` object from `ext/include.as` (per-character Ext overrides; empty object by default) |

`transform9BCharacterData` reads that metadata for every 9b character. Without this Resource loaded, 9b validation defers (revalidate list) and cannot assign `classAPI`.

## initAPI and SSF2API9B

On the 9b path, `initAPI` is called with **`SSF2API9B`**, not `SSF2API`.

`SSF2API9B` is the Adapt API interface (commented as such in source). It is a static facade over the live `StageData` (`_api`), initialized with `SSF2API9B.init(stageData)` when a match is ready.

Notable Adapt API shapes that differ from a naive beta stub:

| Static API | Signature / behavior |
| --- | --- |
| Version | `VERSION_MAJOR/MINOR/REVISION` = 0.56.0 |
| `addEventListener` | `(owner, type, func, options=null)`. If `owner` is set, listens on that owner; else on `_api`. |
| `removeEventListener` / `hasEventListener` | Same owner-first pattern. |
| `createTimer` / `destroyTimer` | Owner-first: null owner uses `_api`, else the owner object. |
| `generateItem` | `(id, x, y, forceGenerate=false)` → `StageData.generateItemAPI`, returns the **item Ext instance** (or null). |
| `getCharacter9B` / `getProjectile9B` / `getItem9B` / `getEnemy9B` | Subject resolution helpers for 9b scripts. |
| `spawnCharacter9B` | Spawns by character id string. |
| `print` | Writes to the debug console when `Main.DEBUG` is on. |
| `calculateKnockback` | Forwards into `Utils.calculateKnockback` with the match damage ratio. |

Frame scripts compiled against 0.9b call these static methods by the name `SSF2API` inside the SWF. `initAPI(SSF2API9B)` is what makes those calls hit the Adapt implementation.

FMC Beta also ships `SSF2API update for 9b.txt`: a stub-side null-split of the same owner-first listeners/timers (and `getPlayer`) so authors can run against a host that is not Adapt. Shell [character import](character-import.md) applies that rewrite when the embedded stub still forwards owner-first into `m_api`.

## getID, getGUID, getCharN

After `initAPI`, validation reads identity from the root:

1. `getID()` must match an already-pooled Resource id (from mappings).
2. `getGUID()` must match that Resource’s `PassKey` (mappings `guid`).
3. Character content comes from `getCharN(null)`, not from a beta `characters` array prop.

Each `getCharN(null)` return value is a plain object. FMC does not trust it as-is. It always runs `transform9BCharacterData` first.

## transform9BCharacterData

`ResourceManager.transform9BCharacterData(dataObj)` clones the object and rewrites it:

| Field | What FMC writes |
| --- | --- |
| `cData.v9b` | `true` |
| `cData.classAPI` | `apiClasses[statsName]` if present in Ext metadata, else `apiCharacter` (`SSF2Character9B`) |
| `cData.groundToAirMultiplier` | `0.9` |
| `cData.climb_roll_delay` | Copied from `cData.roll_delay` when that field exists |
| Each `pData[*].classAPI` | `apiProjectile` (`SSF2Projectile9B`) |
| Each `pData[*].limitOverwrite` | `false` if undefined |
| Each `iData[*].classAPI` | `apiItem` (`SSF2Item9B`) |

Then `Stats.writeStats(transformed)` merges into `Stats.m_statObjects[statsName]`.

`CharacterData.importData` assigns each key `k` onto `m_k`. So `v9b` becomes `m_v9b`, and `classAPI` becomes `m_classAPI`. `CharacterData.V9B` is the getter for `m_v9b`. Exporting a character copies `v9b` and `classAPI` back out for transforms / saves.

## Stats and CharacterData.V9B

After a successful 9b validate:

- The character’s `CharacterData` used at spawn has `V9B == true`.
- `ClassAPI` is a Class reference to `SSF2Character9B` (or a per-char Ext from `apiClasses`).
- Projectile and item data rows also carry 9b Ext classes.

`CharacterData.importData` is a strict field map: unknown keys print `You tried to set "m_<key>" but it doesn't exist…` and flip the success flag. FMC’s own `ItemData` / `CharacterData` must already define every key the 9b SWF emits, or those keys fail on import. That is how FMC absorbs 0.9b item/character fields without a separate scrub step in `validateResource9B`.

## Spawn and the Ext instance

Match spawn still constructs a normal engine `Character`:

```
m_apiInstance = new SSF2Character(this.m_characterStats.ClassAPI, this);
```

`SSF2Character` here is the engine wrapper (`com.mcleodgaming.ssf2.api.SSF2Character`). Its base `SSF2BaseAPIObject` does:

```
this._api = api ? new api(this) : null;
```

For a 9b fighter, `ClassAPI` is `SSF2Character9B`, so the live Ext object is:

```
new SSF2Character9B(engineSSF2CharacterWrapper)
```

`Character.APIInstance` is the wrapper. `Character.APIInstance.instance` is the Ext (`SSF2Character9B`). Events and timeline code that need the “self” actor use that Ext instance.

If the player settings did not already supply a character blob, the constructor also pulls stats from the Ext:

- `getOwnStats` / `getAttackStats` / `getProjectileStats` / `getItemStats` on the wrapper forward into `_api` (the Ext / stub API object) when those methods exist.

Each tick, `m_apiInstance.update()` runs the Ext `update` path.

### SSF2Character9B surface

`SSF2Character9B` extends the SWF-side `SSF2Character` helper and adds 9b-era methods. Engine-facing pieces include:

| Method / property | Behavior |
| --- | --- |
| `inFreeState(...11 bools)` | Forwards to `_api.inFreeState9B(...)` (Adapt / owner bridge). |
| `isStandBy` | Alias of `isStandby`. |
| `killAllSpeeds` | `resetMovement`. |
| `stopTime` | Forwards to `_api.stopTime`. |
| `SizeRatio` / `UsingFinalSmash` / `HealthBox` | Property aliases over getter methods. |
| `killCharacter` | Forwards to `_api.killCharacter`. |
| `shakeCamera` | `SSF2API.shakeCamera`. |
| `flipX`, `setLandingLag`, effect list helpers, autolink angle helpers | Ported 9b gameplay helpers that talk to events and knockback. |

Projectiles and items get `SSF2Projectile9B` / `SSF2Item9B` the same way through their `classAPI` fields.

## What timeline scripts call

Inside the character SWF, frame scripts typically:

1. Call static `SSF2API.addEventListener(self, event, fn)` (owner-first).
2. Call Ext methods on the actor (`self.playFrame`, `self.fireProjectile`, `self.inFreeState`, …).
3. Spawn items with `SSF2API.generateItem(id, x, y)` and keep the returned Ext instance.
4. Read opponents through `SSF2API.getCharacter9B` / similar helpers when they need Adapt wrapping.

None of that works unless:

- `initAPI(SSF2API9B)` ran on load.
- `classAPI` is the 9b Ext class so `APIInstance.instance` is `SSF2Character9B`.
- `StageData` has called `SSF2API9B.init` for the match so static API methods see a live `_api`.

## Engine branches gated on V9B

FMC’s `Character.as` (and a few neighbors) contain explicit `m_characterStats.V9B` / `getCharacterStat("v9b")` branches. These are engine behavior changes for 9b fighters, not Resource validation.

| Area | V9B behavior |
| --- | --- |
| Health box attach | Sets `m_healthBoxMC.v9b = true` and adjusts `charHead` scale/offset on first attach. |
| HudMenu layout | If `healthBox.v9b`, repositions children by an offset once (`firstTime`). |
| Final Smash cutscene | Skips assigning `uid` on the cutscene clip; flips cutscene with facing; scales grabbed placeholders ×2 when building holders. |
| FS cutscene auto-trigger | With grab and no grab box, can call `triggerFSCutscene` / kill darkener. |
| Clank priority | For V9B attacker or V9B opponent (or projectile owned by V9B), priority 0–7 remaps charge damage to `8 + 5 * Priority`. |
| Hurt event timing | Dispatches `CHAR_HURT` earlier for V9B; beta path dispatches later. |
| Transform / special | After transform sync, V9B plays frame `"special"`. |
| `playFrame` / `stancePlayFrame` | Uses `Utils.tryToGotoAndStop` and preserves / writes `xframe` differently than beta `gotoAndStop`. |
| Attack air/ground link | Uses `xframe` as the link frame for V9B instead of `xframeLink`. |
| Item toss anim | Skips automatic `toss` / `toss_air` frame forcing for V9B; old toss helper that requires a `toss` label is skipped for V9B. |

`Character.as` also contains a large block of helpers (`flipX`, `setLandingLag`, effect list, autolink) duplicated from Ext “for 9B characters that call them on the Character object.” That is FMC’s safety net when a script hits the engine object instead of the Ext.

Projectile hit logic also reads `getCharacterStat("v9b")` on owners for the same priority remapping.

## CSS and external bitmaps

FMC’s CSS path is separate from SWF validation but part of “making the character playable in FMC”:

1. `MappingResource` loads mappings (including the 9b / fmc character map).
2. `CharacterResource.initByJSON` builds an `FMCCharacter` per key (name, info, costume flags, bitmap URLs).
3. Default bitmap paths are under `assets/character/_icon/`, `_portrait/`, `_fscutin/`, `_classic/`, or a single `_allinone/` sheet when configured.
4. `CharacterSelectMenu` uses `FMCCharacterSelectBox` / chip library clips and `FMCManager.globalResource.Character.getByID` for external fighters.
5. `ResourceManager.getLibraryMC` can synthesize CSS / classic / portrait MovieClips from those bitmaps when a linkage is missing.

A 9b SWF can also ship internal CSS art (`useInternalAsset`). External PNG packing is FMC presentation, not required for `validateResource9B` itself.

## Files

| Path | Role |
| --- | --- |
| Live: `assets/config/mappings.json` → `character_9b` | Roster ids, file names, guids, series icons, CSS rows for 9b. FMC loads this file via `MappingResource` (`loadJSON`), then merges it onto stock `mappings.ssf` metadata — the SWF alone is not the full roster |
| Source: `fmc-resources/mappings.json` → `fmc_character` | Same role under the older key name |
| `MappingResource.as` | `MAPPINGS_PATH = "./assets/mappings.json"`; `appendMappings` into `Resource.getProp("metadata")` for id `mappings` |
| Live: `data/character/<file>.ssf` | 9b character SWFs (e.g. `knuckles.ssf`) |
| Source: `assets/character/<file>.ssf` | Source-tree copies for `FMC_CHARACTER` |
| `assets/misc/SSF2Ext9B.swf` / `fmc-manager/res/SSF2Ext9B.as` | `misc_fmc_ext` metadata + Ext class exports |
| `SSF2_as/.../util/ResourceManager.as` | `validateResource`, `validateResource9B`, `transform9BCharacterData`, revalidate queue |
| `SSF2_as/.../util/Resource.as` | Location prefixes, type constants |
| `SSF2_as/.../engine/Stats.as` | Placeholder + full `writeStats`; pool registration from mappings |
| `SSF2_as/.../engine/CharacterData.as` | `m_v9b`, `m_weight2`, `V9B`, `classAPI` import/export |
| `SSF2_as/.../engine/Character.as` | Spawn Ext, V9B gameplay branches |
| `SSF2_as/.../api/SSF2API9B.as` | Adapt API static facade |
| `SSF2_as/.../api/SSF2BaseAPIObject.as` | `new ClassAPI(wrapper)` → Ext instance |
| `fmc-manager/swc/src/SSF2Character9B.as` | Default character Ext |
| `SSF2_as/.../fmc/data/FMCCharacter.as` | CSS / bitmap metadata object |
| `SSF2_as/.../fmc/resource/CharacterResource.as` | Loads external character bitmaps |
| `SSF2_as/.../menus/HudMenu.as` | Health box offset when `v9b` |

## Check

On FMC Beta, pick a `character_9b` fighter (e.g. Knuckles), enter a match, and confirm:

1. The SWF loads from the mapped file path without SoftFail.
2. `misc_fmc_ext` was available before final validate (no stuck revalidate).
3. Stats for that id include `v9b: true` and a `classAPI` of `SSF2Character9B` (or a named override).
4. Frame scripts that call Adapt listeners and `generateItem` run without `#1009` / `#1063` on ordinary moves.

## References

1. [0.9b characters and stages](v09b-compat.md) — Shell’s v09b mod door for the same file shape; not the FMC pipeline.
2. [Where things are](where-things-are.md) — Engine patches, Build layout, wiki location.
