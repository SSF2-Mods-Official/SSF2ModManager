---
title: Real expansion pack id
summary: Folder and fighter SWF id must match the SWF register("id") string.
order: 40
group: Characters
---

# Real expansion pack id

## Info

| Real expansion pack id |
| --- |
| Scan | `RealExpansionsMod` folder walk under `expansions/character/` |
| Register | `ensureCharacterEntry` → `registerMappedCharacter` |
| Validate | `ResourceManager` `CHARACTER_EXPANSION` → `Stats.writeStatsPatch` (base form) |
| Match API | `SSF2API.getCharacter` / `getItem` return Ext (`.instance`) when present; wrapper-only return flooded Shadow `#1009` on Shell |
| Log | `[ModHost] registerMappedCharacter: <id> ->` / `[ResourceManager] expansion stats id=<id> via=patch` / `[SSF2API] char spawn id=` / `getCharacter miss` / `getCharacter no-ext` / `UNCAUGHT ctx` |
| Reserved | `metal` — Classic metal-match / announcer token. An expansion must not use this id |

The mapped character id is the pack id. The fighter SWF’s `register("id", …)` must be that same string. A mismatch loads the SWF and then fails validation, so the fighter never builds (no `[v09b] characters` / hitbox lines for that id).

## Contents

1. [How it works](#how-it-works)
2. [Reserved ids](#reserved-ids)
3. [Fixed](#fixed)
4. [Check](#check)
5. [References](#references)

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `RealExpansionsMod` scan | Pack id comes from `info.json` `id` when set (normalize keeps that equal to the game id of `name`), else fighter `.swf` basename, else folder name. Folder-casing alias still registered when it differs. Reserved ids are skipped | `[ModHost] registerMappedCharacter: <id> -> expansions/character/<folder>/<file>` / `[real_expansions] skip reserved id=` |
| `CharacterFolderNormalize.AlignFromDisplayName` | Folder / `info.id` / `<id>.swf` all from chip `name` | `[charfolder] rename from= to=` / `[charfolder] align id=` |
| `ResourceManager` expansion validate | Looks up `resource.getProp("id")` as a registered resource id | `ERROR, no matching ID for global <id>` when folder/register disagree |
| `Stats.writeStatsPatch` | Sandbox workshop path: base form (`j === 0`) stores stats under `resource.ID` and sets `cData.statsName` / `power` to that id. Extra forms use plain `writeStats`. Shell matches that for `CHARACTER_EXPANSION` | `[ResourceManager] expansion stats id=<id> via=patch` |
| `SSF2API.getCharacter` | Returns Ext when present. Skips ByUID for `uid <= 0`. Projectile owner / player slot 1–8 / MC walk. Bomb scripts with `uid=0` use `Item.s_spawnOwnerChar` or item holder/owner/pid. | `[SSF2API] getCharacter miss uid=` / `via=item-spawn\|item-holder\|proj-owner\|player-id` |
| `SSF2API.getItem` | Parent walk / ByMC / `MC.contains`. When nested `bomb_held` runs in `Item.Attack` with `parent=null`, use `Item.s_playFrameOwner`. | `[SSF2API] getItem via=attack-ctor\|mc-contains\|uid` / `getItem miss parent=` |
| `Character` ctor | After `new SSF2Character(ClassAPI, …)` | `[SSF2API] char spawn id=<statsName> classAPI=0\|1 ext=0\|1` |
| `StreamCrash.onUncaughtError` | On `#1009`, dump each fighter `getStateInfo` (attack frame, stance, state) | `[ssf2_stream] UNCAUGHT ctx i=0 id=shadow {… attackingFrame:…}` |
| `onAcceptCharacterGuid` | Requires `resource.getProp("id") == mapped.ID` before guid sync | `[real_expansions] synced guid for <id>` |

Same Shadow bytes work in Sandbox. Spawn/`via=patch`/Ext are healthy; empty-stack `#1009` needs `UNCAUGHT ctx` to name the attack/stance frame.

## Reserved ids

| Id | Why |
| --- | --- |
| `metal` | Classic Mode metal match and CSS announcer treat this token as the metal fight / callout. A Metal Sonic pack with id `metal` replaces that and the announcer says “metal” |

Import marks these as taken (`ShellCharacterCloneService.ReservedExpansionIds`) so `NextFreeLinkage` never keeps them. Boot skips registering a reserved pack id.

## Fixed

### Metal Sonic id `metal` stole Classic metal match

Symptom: Classic metal battle showed Metal Sonic; CSS pick announcer said “metal”.

Function: pack id `metal` matched Classic’s metal token. Pack renamed to `metalsonic`; `metal` is reserved.

Log: `[real_expansions] skip reserved id=metal` (if an old folder remains) / `auto-register metalsonic`.

### Shadow folder `Shadow` vs SWF id `shadow`

GameBanana left the folder as `Shadow` while `Main.as` registers `id` `"shadow"` and `statsName` `"shadow"`. Boot registered `Shadow` → `…/Shadow.swf`. Match load never validated; no hitboxes for Shadow; empty-stack `#1009` showed up next to the other fighter. Pack id must be `shadow` (folder rename and/or `css_meta.json` `id`).

### Shadow works in Sandbox, `#1009` on Shell dsmash

Same fighter file (SHA match). Shell has `writeStatsPatch` (`via=patch`); spawn shows `classAPI=1 ext=1`; miss/no-ext absent next to `#1009`. Wrapper-only `getCharacter` made it worse — reverted. Open: empty-stack timeline null; next match logs `UNCAUGHT ctx` with `attackingFrame` / stance per fighter.

### First NSpecial freezes — getCharacter miss uid=1 live=1

Symptom: Eggman / Janemba (Marth-based) neutral special freezes or #1009-spams. Log: `[SSF2API] getCharacter miss uid=1 live=1` then `marth_fla::marth_b3_*/followmarth()`.

Cause: Projectile / attack clips carry a timeline `uid` (often the player slot) that is not `Character.UID`, and they are not parented under the fighter MC — so ByUID and MC walk both miss. `followmarth` then null-derefs every timer tick.

Fix: After ByUID fails, resolve via `getGameObjectByUID` → projectile `getOwner()`, else `getProjectileByMC` → owner, else `getPlayerByID(uid)` when uid is 1–8 (player slot).

Log: `[SSF2API] getCharacter via=proj-owner|player-id uid=` on the recovery path; no `followmarth` #1009 storm.

### Toon Link down-B bomb `#1009` in `bomb_held` frame1

Symptom: Toon Link down-B spams `#1009` from `link_new_bomb_held_*/frame1` (`getItem(this)` null, then unguarded `updateAttackBoxStats`). Bomb never held / explodes immediately.

Cause: `Item.Attack`→`playFrame` runs nested `bomb_held` frame1 while that clip still has `parent=null`, so ByMC / `contains` cannot see it. Log: `getItem miss parent=0 depth=1 uidTry=-1 inUse=30`.

Fix: `Item.s_playFrameOwner` around `Attack`’s `playFrame`; `getItem` falls back to that (`via=attack-ctor`). Keep contains / uid paths for later frames.

Log / check: `[SSF2API] getItem via=attack-ctor` on first down-B spawn; no `bomb_held` `#1009`.

### Toon Link bomb still broken after getItem — getCharacter uid=0

Symptom: `via=attack-ctor` present, no `bomb_held` `#1009`, but bomb still not held / blows up. Log: `[SSF2API] getCharacter miss uid=0 live=1` right after `getItem via=attack-ctor`.

Cause: Bomb scripts call `getCharacter` with timeline `uid=0`. ByUID(0) fails; holder/owner are still null during Item ctor Attack (SetPlayer runs after ctor).

Fix: `Character.generateItem` sets `Item.s_spawnOwnerChar` around `generateItemObj`. `getCharacter` skips ByUID for `uid<=0`, then resolves `via=item-spawn` (or item holder/owner/pid once set).

Log / check: `[SSF2API] getCharacter via=item-spawn` (or `item-holder`) on down-B; bomb held / throwable.

### Toon Link bomb — first down-B no spawn, second wrong

Symptom: First down-B does nothing; second spawns but hold/throw is wrong. `via=attack-ctor` / `via=item-spawn` already appear on a later attempt.

Cause: Unknown until the first press is logged. Not another blind `getCharacter` shim.

Diag: `Character.generateItem` logs `[SSF2API] char generateItem id= hold= ok= pid= held= data=`. `getCharacter` miss adds `spawn=` / `play=` (whether `Item.s_spawnOwnerChar` / `s_playFrameOwner` were set).

Check: First down-B only — was `generateItem` called (`ok=` / `data=`)? Did miss show `spawn=0`? Then one fix from that line.

### Metal Sonic missing in versus after CSS hydrate

Symptom: CSS shows Metal Sonic; versus loads `Started loading Metal_Sonic` then queue flush with no `Loaded: Metal_Sonic` / no init (only the other fighter).

Cause: `captureAndDisposeExpansionCss` → `unloadResource` → `Resource.unload`. Vanilla `Resource.unload` **skips** `CHARACTER_EXPANSION` / `STAGE_EXPANSION`, so the Loader and MC stay. Setting `Loaded = false` alone is not enough: match `load()` hits `loadBytes` on that dead Loader and never reaches `Loaded:`. Multimode then flushes the queue (SoftFail) with only the other fighter.

Fix: `Resource.unload` releases expansions the same way as stock characters (`SwfRelease.release`, new `Loader`, clear MC / error). `unloadResource` still sets `Loaded = false` and keeps the pool entry. Log: `Disposed expansion fighter after CSS capture`.

Log: match `Loaded: Metal_Sonic` then fighter init (not only the opponent).

## Check

Load: `via=patch`. Spawn: `char spawn id=shadow classAPI=1 ext=1`. On `#1009`: `[ssf2_stream] UNCAUGHT ctx i=… id=shadow … attackingFrame=` (or Amy). That frame names the Sandbox gap to copy.

## References

1. [Clone a character](clone-character.md) — `css_meta.json` `id` / `displayName` on a new pack.
2. [0.9b characters and stages](v09b-compat.md) — match load and tolerate `#1009` for 0.9b frame scripts.
