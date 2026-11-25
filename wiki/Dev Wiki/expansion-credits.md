---
title: Expansion credits
summary: Pack credits in info.json and credits.txt; packaging asks about art ownership; Manage Mods shows a Credits button.
order: 41
group: Characters
---

# Expansion credits

## Info

| Expansion credits |
| --- |
| Info | `info.json` → `credits` |
| Paste file | `credits.txt` beside the pack |
| Prompt | `PackCreditsWindow` before Package zip / .ssfe |
| Manage | Credits button when `ExpansionPackCredits.HasCredits` |
| Related | [Expansion character folder](expansion-character-folder.md), [Manage Mods](manage-mods.md) |

Packaging asks whether the author made the art. A No answer needs named contributors (and optional links). That block is stored on `info.json` and written as `credits.txt` for GameBanana / YouTube paste. Manage Mods shows **Credits** when a downloaded pack has that block.

## Contents

1. [How it works](#how-it-works)
2. [Check](#check)
3. [References](#references)

## How it works

| Function | What it does | Log |
| --- | --- | --- |
| `ExpansionPackCredits.Apply` | Writes `credits.ownArt` / `credits.entries` on `info.json` and refreshes `credits.txt`. | `[packcredits] write id=` |
| `ExpansionPackCredits.FormatPaste` | Plain text for YouTube / GameBanana descriptions. | — |
| `ExpansionPackCredits.HasCredits` | True when `ownArt` is set or `entries` is non-empty (or `credits.txt` exists). | — |
| `PackCreditsWindow` | Warning + Yes/No art question; No requires at least one name. | — |

`info.json` shape:

```json
"credits": {
  "ownArt": false,
  "entries": [
    { "name": "Alice", "role": "Art", "url": "https://…" }
  ]
}
```

When `ownArt` is true, `entries` may be empty and `credits.txt` says the pack author made the art.

## Check

Package a character → answer the art question → folder has `credits` in `info.json` and `credits.txt`. Install that pack → Manage Mods shows **Credits** → Copy works.

## References

1. [Expansion character folder](expansion-character-folder.md) — `info.json` layout.
2. [Manage Mods](manage-mods.md) — Credits button on the row.
