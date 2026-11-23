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
| `getRosterSeriesIconMC` | Prefer blit; scale wrap so max edge ≈ 40 | `seriesIcon … -> blit` |

### Fixed: Stats #1009 skipped most icons

Symptom: Soft extract only wrote littlemac/shadow/silverth PNGs; others logged `expansion stats skip … Error #1009` and never captured.

Function: Read `seriesIcon` from pack `info.json` when `Stats.getStats` fails; still write `series_icon.png` without Stats.

## Check

Delete `assets/series_icon.png` on a pack (and any `.svg`). Soft extract / CSS hydrate. Log `Wrote …/series_icon.png`. File is a real PNG (not SVG text); CSS series badge looks sharp when scaled.

## References

1. [Expansion character folder](expansion-character-folder.md) — `assets/` layout.
2. [Soft extract](soft-extract.md) — when hydrate captures icons.
3. [CSS select from head PA](css-select-from-head.md) — same hydrate pass.
