---
title: CSS grid add
summary: Adding a character to Versus CSS appends before Random, or starts a new row when the last row is already as long as the longest.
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

Versus CSS add places the new id on the current page. The last row grows only while it is shorter than every other row. When the last row matches or beats the longest row, the id starts a new row.

## Contents

1. [How it works](#how-it-works)
2. [Files](#files)
3. [Check](#check)
4. [References](#references)

## How it works

| Function | What it does | Log |
| --- | --- | --- |
| `GridRows.insertBeforePinned` | Counts each row length. If the last row length is 0, or less than the longest row, inserts before the first pinned id (`random`) on that row (or appends). If the last row length is greater than 0 and `>=` the longest row length, pushes a new row `[id]`. Empty pages become `[[id]]`. | — |

Examples: rows `10 / 10 / 12` → new row. Rows `10 / 10 / 10` → new row. Rows `10 / 10 / 5` → append on the last row before `random`.

## Files

| What | Path |
| --- | --- |
| Grid helper | `SSF2 Shell Base/shell/src/mods/menu_editor/src/GridRows.as` |
| Add UI | `CssAddPopup.as` |
| Auto place | `CssRosterStore.as`, `CssPaging.as` |
| Fixture | `SSF2 Shell Base/shell/src/mods/menu_editor/fixture` |

## Check

From `menu_editor/fixture`: `run-fixture.ps1`. `%APPDATA%\GridRowsFixture\Local Store\grid-rows-fixture.txt` says `OK`.

## References

1. [Manage character select](manage-character-select.md) — opens Versus CSS for live edit.
2. [Where things are](where-things-are.md) — compile path for `menu_editor`.
