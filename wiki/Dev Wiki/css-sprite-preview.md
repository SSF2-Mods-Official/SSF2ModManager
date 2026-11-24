---
title: CSS sprite preview
summary: Essential pack — CSS fighter sprites in the player box; hold TAUNT for playground.
order: 44
group: Characters
---

# CSS sprite preview

## Info

| CSS sprite preview |
| --- |
| Pack | `data/ssf2mm/css_sprite_preview` (essential — needs File / loadBytes) |
| Source | `SSF2 Shell Base/shell/src/mods/css_sprite_preview` |
| Entry | `CssSpritePreviewMod` |
| Default | **Disabled** (`info.json` `enabled: false`). Boot logs `disabled via=info`; F1 Display can turn it back on |
| Related | [Classic clear preview](classic-clear-preview.md), [Expansion character folder](expansion-character-folder.md), [Where things are](where-things-are.md) |

Essential ModHost pack (not `expansions/mods`), but **off by default**. Expansion mods fail the security check for `FileStream` / `loadBytes`. When enabled (Manage Mods), Character Select shows an animated fighter in the player box. Hold **TAUNT** ~2s for the moveset playground. Clear-screen / folder PNG positioning is [Classic clear preview](classic-clear-preview.md) on **JUMP2**.

**Decision:** Keep `css_sprite_preview` quarantined (essential, disabled by default, separate from `classic_clear_preview`). Do not merge the two preview mods; folder/map soft path stays on classic clear only.

## Contents

1. [How to use it](#how-to-use-it)
2. [How it works](#how-it-works)
3. [Rebuild](#rebuild)
4. [Check](#check)
5. [References](#references)

## How to use it

1. Full quit so `data/ssf2mm/css_sprite_preview/mod.swf` loads.
2. Character Select → pick a character (fighter appears in the player box).
3. Hold **TAUNT** for playground; START / Esc exits.

F1 → Display → CSS Sprite Preview toggles the feature. Click-and-drag is `info.json` setting `clickDrag`.

## How it works

| Function | What it does | Log |
| --- | --- | --- |
| `CssSpritePreviewMod` | Boots hooks; paints fighter into CSS `pic`. | `[css_sprite_preview]` |
| `pollCssPlaygroundInput` | Hold TAUNT → playground; START / Esc exits. | playground enter/exit lines |

## Rebuild

```
powershell -NoProfile -ExecutionPolicy Bypass -File "SSF2 Shell Base/tools/build-mod.ps1" css_sprite_preview
```

Writes `shell/data/ssf2mm/css_sprite_preview/mod.swf` and copies into Build when that folder exists.

## Check

Boot must not show `expansion mod failed the security check` for this pack. CSS shows the fighter; JUMP must not log `asset overlay miss` (that path was removed).

## References

1. [Where things are](where-things-are.md) — essential packs under `data/ssf2mm`.
2. [Classic clear preview](classic-clear-preview.md) — JUMP clear / asset positioning.
3. [Expansion character folder](expansion-character-folder.md) — assets table.
4. [Win screen stamp](win-screen-stamp.md) — classic / allstar sources.
