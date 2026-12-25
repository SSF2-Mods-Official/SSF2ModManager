---
title: Create a Buddy
summary: Create a custom companion buddy that follows players in matches and reacts to taunts, hits, and KOs.
order: 80
---

Buddies are small companion characters that follow Human players in matches and react to taunts, ledges, hits, and KOs.

## Step 1: Scaffold a Buddy Folder

1. Open **Make Mods → Create a buddy**.
2. Mod Manager creates `<SSF2 Shell>/expansions/buddies/my_buddy/` (and opens it in File Explorer) with:
   - `icon.png` — 32×32 icon shown on the Character Select `+` slot and inside the buddy grid.
   - `sprites/idle_strip4.png`, `run_strip4.png`, `taunt_strip4.png` — horizontal sprite strips.
   - `buddy.json` — metadata, scale, movement mode, and animation definitions.
   - `sounds/` — optional `.mp3` clips (`intro.mp3`, `happy.mp3`, `sad.mp3`).

## Step 2: Configure `buddy.json`

```json
{
  "id": "my_buddy",
  "name": "My Buddy",
  "author": "YourName",
  "mode": "ground",
  "scale": 1.0,
  "animations": {
    "idle": { "file": "sprites/idle_strip4.png", "frames": 4, "fw": 32, "fh": 32, "ox": 16, "oy": 28, "start": 0, "end": 4, "ticks": 5 },
    "run":  { "file": "sprites/run_strip4.png",  "frames": 4, "fw": 32, "fh": 32, "ox": 16, "oy": 28, "start": 0, "end": 4, "ticks": 4 },
    "taunt":{ "file": "sprites/taunt_strip4.png","frames": 4, "fw": 32, "fh": 32, "ox": 16, "oy": 28, "start": 0, "end": 4, "ticks": 5 }
  },
  "sounds": {
    "intro": "sounds/intro.mp3",
    "happy": "sounds/happy.mp3",
    "sad": "sounds/sad.mp3"
  }
}
```

### Modes
- `"ground"` — walks on the stage floor and follows the fighter without jumping into the blastzone.
- `"float"` — hovers and flies behind the fighter (e.g. winged/floating buddies).

### Optional Animations
You can also define `"wait"`, `"turn"`, `"ledge"`, `"happy"`, and `"sad"` entries in `animations`.

## Step 3: Test & Share

- Launch SSF2 Shell, click the grey `+` button on a Human player's Character Select card (or press Attack with your hand over it), and pick your buddy using the gamepad.
- To share or install via One-Click, zip the buddy folder (or a basic Rivals of Aether Workshop buddy with `config.ini` `type="1"` and `sprites/idle_strip*.png`).
