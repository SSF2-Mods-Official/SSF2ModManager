---
title: Series icon
summary: Soft extract / CSS hydrate rasters the fighter seriesIcon clip to assets/series_icon.png (high-res PNG), not SVG.
order: 41
group: Characters
---

# Series icon

## Info

| Series icon |
| --- |
| Output | `assets/series_icon.png` |
| Capture | `VectorIconSvg.captureIcon` → scaled blit (`ICON_SCALE` **8**) |
| Write | `ExpansionCssSidecars.writeExpansionCssSidecars` |
| Load | `ExpansionCssSidecars.loadRosterSeriesIconPng` → `m_rosterSeriesIconBlit` |
| Display | `ExpansionPortraitResources.getRosterSeriesIconMC` (blit first; fit max edge **40**) |
| Registration | Bitmap mid at local **0** (CSS `icon` slot is center-registered like stock) |
| Log | `[real_expansions] series thumb id=… blit= box=` — stock-like box is about `−w/2,−h/2,w,h` |
| Related | [Expansion character folder](expansion-character-folder.md), [Soft extract](soft-extract.md) |

Extraction draws the live `seriesIcon` DisplayObject at 8× into a transparent PNG under `assets/`. Legacy `series_icon.svg` is not written; when an old SVG is the only file, hydrate converts it once (embedded image or vector → blit) then deletes the SVG.

## Contents

1. [How it works](#how-it-works)
2. [Check](#check)
3. [References](#references)

## How it works

| Function | What it does | Log |
| --- | --- | --- |
| `VectorIconSvg.captureIcon` | Walk paths when possible; always attach an 8× `blit` of the clip | — |
| `captureAndDisposeExpansionCss` | `seriesIcon` from Stats, else `info.json`; blit from loaded SWF domain | `series_icon capture id= via=blit\|info\|nolib` |
| `ExpansionCssSidecars.writeExpansionCssSidecars` | PNG-encode blit → `assets/series_icon.png` (even when Stats #1009); drop SVG | `[ResourceManager] Wrote …/series_icon.png` |
| `ExpansionCssSidecars.loadRosterSeriesIconPng` | Disk PNG → blit cache | `[ResourceManager] Loaded series_icon.png for ` |
| `getRosterSeriesIconMC` | Prefer blit; **center** bitmap (`−w/2,−h/2`); scale wrap so max edge ≈ 40 | `series thumb id=… blit= box=` |

### Fixed: Stats #1009 skipped most icons

Symptom: Soft extract only wrote littlemac/shadow/silverth PNGs; others logged `expansion stats skip … Error #1009` and never captured.

Function: Read `seriesIcon` from pack `info.json` when `Stats.getStats` fails; still write `series_icon.png` without Stats.

### Fixed: CSS series badge sat with top-left on the slot center

Symptom: Expansion player-box series icon (e.g. ladydimitrescu) sat down-right of Falco’s badge; user: upper-left of the art is where center should be.

Function: `getRosterSeriesIconMC` — disk PNG blit used `x=0,y=0` (`series thumb … blit=0,0 box=0,0,…`). Stock `icon` MCs are center-registered. Bitmap now at `−w/2,−h/2`.

Log: `series thumb … blit=` negative halves, `box=` ≈ `−w/2,−h/2,w,h`.

## Check

Delete `assets/series_icon.png` on a pack (and any `.svg`). Soft extract / CSS hydrate. Log `Wrote …/series_icon.png`. File is a real PNG (not SVG text); CSS series badge looks sharp when scaled. Pick an expansion — badge lines up with Falco’s; log `series thumb … blit=` not `0,0`.

## References

1. [Expansion character folder](expansion-character-folder.md) — `assets/` layout.
2. [Soft extract](soft-extract.md) — when hydrate captures icons.
3. [CSS select from head PA](css-select-from-head.md) — same hydrate pass.
