---
title: Create a Buddy
summary: Scaffold a custom companion buddy folder with icon.png, all 8 animation sprite strips, 3 template MP3 sounds, and buddy.json.
order: 35
---

> **Quick Launch:** [Open Make Mods in Mod Manager](ssf2mm://open/make-mods)

**Buddies** are animated companions that follow Human players around during matches and react to taunts, turns, ledges, hits, and KOs. **Create a buddy** builds a complete, ready-to-edit buddy folder from a template (or by cloning an existing buddy).

## Step 1: Create Your Buddy Folder

1. Open **Make Mods → `Create a buddy`**.
2. **Buddy to base yours on:** Pick the starter template or any existing installed buddy you want to clone.
3. **Display name:** Type the buddy’s name shown in the in-game picker.
4. **Internal ID:** Auto-filled from your display name (letters, numbers, and underscores only).
5. **Creator name:** Enter your name for credits.
6. **Movement mode:** Pick how your buddy moves in matches:
   - **`ground`** — Walks on stage floors and follows the fighter without jumping into blastzones.
   - **`float`** — Hovers and flies behind the fighter (ideal for winged or floating characters).
   - **`background`** — Animates in the stage background.
7. Click **`Create buddy`**.

Mod Manager creates `<SSF2 Shell>\expansions\buddies\<Internal_ID>\` (and opens it in File Explorer) with:
- **`icon.png`** — `32×32` icon displayed on the Character Select `+` slot and inside the Buddy Picker grid.
- **All 8 animation sprite strips** inside `sprites/` (`idle`, `run`, `taunt`, `wait`, `turn`, `ledge`, `happy`, `sad`).
- **3 template MP3 sounds** inside `sounds/` (`intro.mp3`, `happy.mp3`, `sad.mp3`).
- **`buddy.json`** — Metadata, scale, movement mode, animation frame settings, and sound paths.

---

## Step 2: Replace Art, Sounds & Tune `buddy.json`

Replace the PNG strips in `sprites/` and `.mp3` clips in `sounds/` with your own art and audio, then update frame counts (`frames`), frame width/height (`fw`, `fh`), origin offsets (`ox`, `oy`), and animation speed (`ticks`) in `buddy.json`:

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

## Step 3: Test In-Game & Share

1. Launch **SSF2 Shell** and go to **Character Select**.
2. Click the round **`+`** button on a Human player’s card (see [Classic Mode Plus & Buddies](classic-plus-and-buddies.md)) and pick your buddy from the 3×2 grid.
3. To share your buddy with others, package it via [Package & Share a Mod](package-mods.md) (or zip the buddy folder so anyone can drag-and-drop it into Mod Manager).
