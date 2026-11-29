# Expansion pick ready

## Info

| Expansion pick ready |
| --- | --- |
| Where | `ExpansionPickReady.ensureOnPick`; CHIP_SELECT + `_charselect` resolve |
| PA | `assets/charselect.png` via FolderUi (not chip `select.png`) |
| Announcer | Pack `announcer.mp3` or shared `narrator_expansion`; aliased to roster id |
| Roster-scale | Index register does not load fighter/css-cache; pick must arm PA + announcer |
| Log | `[pick_ready] id=<roster> pa=<0\|1> announcer=<0\|1> via=` / `[announcer] alias id=` / `folder UI HIT …_charselect` |

First CSS select of an index-registered expansion must show the player-box PA and play the callout without warming every charselect on CSS open (that Not Responded).

## Contents

1. [How it works](#how-it-works)
2. [Files](#files)
3. [Rebuild](#rebuild)
4. [Check](#check)
5. [Fixed](#fixed)
6. [References](#references)

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `ExpansionPickReady.ensureOnPick(rosterId)` | Folder from index/`notePackFolder`; cheap `writeStats`; load pack announcer or `narrator_expansion`; alias folder key → roster id; kick `charselect` + `whenSlotReady` → refresh | `[pick_ready] id=len pa=0\|1 announcer=1 via=chip-select` |
| `ExpansionAudioResources.ensurePackAnnouncer` / `aliasAnnouncer` | Sound under folder key + copy onto roster id | `[announcer] alias id=len key=Black_Len` / `announcer fallback id=… via=narrator_expansion` |
| `ExpansionPortraitResources.noteLiveCssMenu` + `refreshCssPortraitIfSelected` | MENU_SHOW stores VS/Training menu (never `trainingMenu` getter); COMPLETE re-`changePic` | `[real_expansions] css pa refresh id=len ports=` |
| `ExpansionFolderUi.ensureLoading` / `whenSlotReady` | Async PNG for PA; waiter + COMPLETE refresh live ports | `[real_expansions] css pa refresh id=` |
| `Chip.sayCharacter` | Plays `taunt_<rosterId>` → `tryGetExpansionAnnouncerSound` | `[announcer] play name=taunt_len key=len` |
| AIR `ExpansionPickFixture` | File+loadBytes PA + announcer alias map; fails if either missing | result `OK` / `FAIL` |

## Files

| File | Role |
| --- | --- |
| `ExpansionPickReady.as` | On-pick PA + announcer arm |
| `ExpansionAudioResources.as` | Fallback + alias |
| `ExpansionFolderUi.as` | charselect PNG |
| `RealExpansionsMod.as` | CHIP_SELECT hook; charselect resolve calls ensure |
| Fixture | `shell/src/mods/expansions/fixture/expansion-pick/` |

## Rebuild

```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" expansions
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/shell/src/mods/expansions/fixture/expansion-pick/run-fixture.ps1"
```

## Check

AIR fixture last line `OK`. Live: pick expansion on Versus CSS — PA in player box (not Mario); hear callout. Log: `[pick_ready] … announcer=1`, `[real_expansions] css pa refresh id=<id> ports=`, `[announcer] play name=taunt_<id>`. CSS open still Responding (select-only warm unchanged).

## Fixed

### Index register left PA + announcer cold on first pick

Symptom: After roster-scale index wire, expansion select showed no PA and silent announcer.  
Function: `ExpansionPickReady.ensureOnPick` on CHIP_SELECT and `_charselect` resolve; light register still skips fighter css-cache.  
Log: `[pick_ready] id=… pa=1 announcer=1`

### Announcer played but PA stayed Mario on first pick

Symptom: Callout worked; player box kept default Mario until a second click (or forever).  
Function: Roster-scale limited PA refresh to `CurrentCharacterSelectMenu` only and dropped the live-menu note, so `charselect` COMPLETE never re-`changePic`. `ensureOnPick` now notes the MENU_SHOW menu, writes cheap stats, and `whenSlotReady` refreshes ports.  
Log: `[real_expansions] css pa refresh id=<id> ports=` (not `via=no-menu`)

### Versus CSS froze after pick-ready (mario/null storm)

Symptom: Opening Versus CSS or picking an expansion left the window Not Responding.  
Function: `ensureOnPick` ran on every `_charselect` resolve including stock `mario` / `null`, re-arming PA waiters and refresh. `ExpansionPickReadyRules` gates stock junk and requires a pack folder; PA waiter arms once per id. AIR `ExpansionPickRulesFixture` fails if stock can arm.  
Log: no `[pick_ready] id=mario`; Responding stays true; fixture `pick_rules stock=0 arm=1 once=1` / `OK`

### Mapped expansion pick always showed Mario PA

Symptom: Announcer worked; player box stayed un-recolored Mario for every expansion chip. Probe had lied by checking decode cache only.  
Function: `changePic` for mapped roster ids (`expansionNum &lt; 0`) skipped `getExpansionCharSelectMC` and used `mario_charselect` whenever `getLibraryMC` missed (cold PNG). Fix: try folder/`getExpansionCharSelectMC` first so the pack PA loads; **stock mario/rand fallback remains** for non-expansion misses. `CSS_SELECT_CHARACTER` → `ExpansionCssPaPaint.paintPort` also parks folder charselect when decode completes.  
Log: `[pick_ready] pa_paint id=&lt;id&gt; … surface=folder w= h=`; fixture `mapped_pa_surface` — expansion pending is `empty`, stock miss may still be `mario`.

## References

1. [Expansion announcer](expansion-announcer.md) — alias + narrator_expansion
2. [Character select portrait](character-select-portrait.md) — charselect PA
3. [Roster-scale load](roster-scale-load.md) — index CSS chips without pick hydration
