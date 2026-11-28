---
title: CSS grid add
summary: Adding a character fills the shortest CSS row before a new row. A new row starts only when every row is already 14 long.
order: 25
group: Characters
---

# CSS grid add

## Info

| CSS grid add |
| --- |
| Function | `GridRows.insertBeforePinned` |
| Callers | `CssAddPopup`, `CssRosterStore`, `CssPaging` |
| Fixture | `menu_editor/fixture` → `grid-rows-fixture.txt` |
| Related | [Manage character select](manage-character-select.md) |

Versus CSS add places the new id on the shortest row, before `random`. Rows of 10, 10, 10, 10 become 11, 10, 10, 10. A new row starts only when every row is already `maxCols` (14) long.

## Contents

1. [How it works](#how-it-works)
2. [Files](#files)
3. [Check](#check)
4. [Fixed](#fixed)
5. [References](#references)

## How it works

| Function | What it does | Log |
| --- | --- | --- |
| `GridRows.insertBeforePinned` | Puts the id on the first row whose length equals the shortest row, before the first pinned id (`random`). Pushes a new row only when that shortest length is already `maxCols` (default 14). Empty pages become `[[id]]`. | — |
| `GridRows.packEven` | A page whose rows are not full is rebuilt into rows of 14. `random` stays last. `layoutLiveCss` and `bakeFitIntoMappings` do this before fit, so the cell scales to that row count instead of a ragged 15-row pile. | `[css_editor] grid pack rows=` |
| `CssRosterStore.dropFolderAliases` | A folder-name chip (`Queen`, `Black_Len`) is swapped for the SWF id (`queen`, `len`) when both point at the same file. Boot registers the SWF id only | `[css_editor] applySaved` |

Examples: rows `10 / 10 / 10` → `11 / 10 / 10`. Rows `10 / 10 / 12` → `11 / 10 / 12`. A new row appears only after every row is 14 long.

## Files

| What | Path |
| --- | --- |
| Grid helper | `SSF2 Shell Base/shell/src/mods/menu_editor/src/GridRows.as` |
| Add UI | `CssAddPopup.as` |
| Auto place | `CssRosterStore.as`, `CssPaging.as` |
| Fixture | `SSF2 Shell Base/shell/src/mods/menu_editor/fixture` |

## Fixed

### Large CSS stayed a ragged pile

Symptom: After a large install the grid was uneven rows (14, 12, 13, 10, 1, …) and the fit crushed the cell (`fit cell=11` with `rows=15`). Function: `GridRows.packEven`. Cause: add fills the shortest row, but a page that was already ragged stayed that way, so height was split across too many rows. Fix: before fit, the page is repacked into rows of 14 and `random` stays last. Log: `grid pack rows=` then `fit cell=` with fewer rows.

### Two chips for one character

Symptom: Queen (and other packs) showed twice on CSS. Function: `RealExpansionsMod.ensureCharacterEntry` registered the SWF id and the folder name. `CssRosterStore.dropFolderAliases` keeps the SWF id. Log: one `registerMappedCharacter` line for `queen`, and the grid id is `queen`.

## Check

From `menu_editor/fixture`: `run-fixture.ps1`. `%APPDATA%\GridRowsFixture\Local Store\grid-rows-fixture.txt` says `OK`.

## References

1. [Manage character select](manage-character-select.md) — opens Versus CSS for live edit.
2. [Where things are](where-things-are.md) — compile path for `menu_editor`.
