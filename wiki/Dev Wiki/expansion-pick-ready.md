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
| `ExpansionPickReady.ensureOnPick(rosterId)` | Folder from index/`notePackFolder`; `writeStats` from `info.json` (name + seriesIcon); load pack announcer or `narrator_expansion`; alias folder key → roster id; kick `charselect` + `whenSlotReady` → refresh | `[pick_ready] id=len pa=0\|1 announcer=1 via=chip-select` / `stats id=len name=… series=` |
| `ExpansionCssPaPaint.paintHud` | After pick/costume: set `playerTxt` + series badge (blit / live / safe UI — never `smash_symbol` for packs) | `[pick_ready] hud id=len name=Black Len series=streetfighter_symbol` |
| `ExpansionCssPaPaint.paintPort` / `applyPortCostume` | Park folder `charselect` on the port; `RM["getCostume"](id, null, costumeId)` then `ExpansionSelectBake.paintCostumeOntoBd` on the Bitmap (int team skips non-team costumes) | `[pick_ready] pa_paint … surface=folder` / `costume_apply … costume=N applied=1 hits= hs= via=` |
| `ExpansionPickReadyRules.costumeApplyOk` | Expansion with costume&gt;0 must apply recolor and must not be Mario; stock may Mario | fixture `costume_apply ok` / `costume_bitmap_recolor ok` |
| `ExpansionAudioResources.ensurePackAnnouncer` / `aliasAnnouncer` | Sound under folder key + copy onto roster id | `[announcer] alias id=len key=Black_Len` / `announcer fallback id=… via=narrator_expansion` |
| `ExpansionPortraitResources.noteLiveCssMenu` + `refreshCssPortraitIfSelected` | MENU_SHOW stores VS/Training menu (never `trainingMenu` getter); COMPLETE re-`changePic` | `[real_expansions] css pa refresh id=len ports=` |
| `ExpansionFolderUi.ensureLoading` / `whenSlotReady` | Async PNG for PA; waiter + COMPLETE refresh live ports | `[real_expansions] css pa refresh id=` |
| `Chip.sayCharacter` | Plays `taunt_<rosterId>` → `tryGetExpansionAnnouncerSound` | `[announcer] play name=taunt_len key=len` |
| AIR `ExpansionPickFixture` / `ExpansionPickRulesFixture` | PA + announcer; HUD name/series from `info.json`; costume must not accept Mario for expansions (stock may) | result `OK` / `FAIL` |

## Files

| File | Role |
| --- | --- |
| `ExpansionPickReady.as` | On-pick PA + announcer arm |
| `ExpansionAudioResources.as` | Fallback + alias |
| `ExpansionFolderUi.as` | charselect PNG |
| `RealExpansionsMod.as` | CHIP_SELECT / CSS_SELECT_CHARACTER / CSS_CHANGE_COSTUME_INDEX |
| `ExpansionCssPaPaint.as` | Folder PA + HUD name/series paint |
| Fixture | `shell/src/mods/expansions/fixture/expansion-pick/` |

## Rebuild

```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" expansions
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/shell/src/mods/expansions/fixture/expansion-pick/run-fixture.ps1"
```

## Check

AIR fixture last line `OK` (includes `hud=1 costume=1`). Live: pick expansion on Versus CSS — PA not Mario; character name + series badge (not `smash_symbol`); costume step keeps pack PA. Log: `[pick_ready] hud id=… name=… series=`, `pa_paint … surface=folder`, `via=costume` after costume. CSS open still Responding.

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

### Expansion pick HUD name empty and series badge default

Symptom: Black Len (and other packs) showed blank `playerTxt` and `smash_symbol` instead of pack name / `seriesIcon`.  
Function: `ensurePickStats` early-returned when any stats row existed (with `seriesIcon:null`); `CSS_SELECT` painted PA only. Fix: rewrite stats from `info.json` name + seriesIcon, load `series_icon.png` blit, `paintHud` after pick.  
Log: `[pick_ready] stats id=… name=… series=` / `[pick_ready] hud id=… name=… series=`

### Costume change put Mario PA back on expansions

Symptom: After cycling costume (palette grid or nextCostume), player-box PA became stock Mario.  
Function: `applyCssCostumePick` / `changePic` without `CSS_SELECT_CHARACTER`; sprite preview `createPortraitMC` skipped folder PA when `expansionNum &lt; 0`. Fix: `CSS_CHANGE_COSTUME_INDEX` → `paintPort` (`via=costume`); `createPortraitMC` always tries `getExpansionCharSelectMC` first. Stock may still use Mario.  
Log: `[pick_ready] pa_paint id=… surface=folder via=costume`; fixture `costume_pa` — expansion + mario fails.

### Expansion costumes did not recolor on select/switch

Symptom: Pack PA parked, but costume index from select or costume strip left natural art (no palette). `css_sprite_preview` is disabled, so its recolor hook never ran; `paintPort` replaced PA without applying costume.  
Function: `ExpansionCssPaPaint.applyPortCostume` remaps the folder Bitmap via `ExpansionSelectBake.paintCostumeOntoBd` (exact-RGB + AdjustColor); vector fallback `setColorFilterCharacter`. `costumeApplyOk` fails when expansion costume&gt;0 and `applied=0`.  
Log: `[pick_ready] costume_apply id=… costume=N applied=1 hits= hs= via=`; fixture `costume_bitmap_recolor ok`.

### Costume pick left HUD PA natural (`hits=0`)

Symptom: Expansion costume strip / pick-probe set `costume=6` but player-box PA stayed natural (`costume_apply … applied=0 hits=0`).  
Function: `applyPortCostume` must call `ResourceManager["getCostume"]` (Class static — `"getCostume" in RM` is false) with **team `null`** for strip index; passing the int `settings.team` makes `param2 != null` and skips every non-team costume.  
Log: `[pick_ready] costume_apply id=rosy … costume=6 applied=1 hits=&lt;n&gt; via=costume`; live `scripts/expansion-pick-probe.ps1 -RosterId rosy` → `costume=1` / OK.

## References

1. [Expansion announcer](expansion-announcer.md) — alias + narrator_expansion
2. [Character select portrait](character-select-portrait.md) — charselect PA
3. [Roster-scale load](roster-scale-load.md) — index CSS chips without pick hydration
