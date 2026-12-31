---
title: Create a Buddy
summary: Complete guide to creating your own custom companion Buddy — scaffolding icon.png, all 8 animation sprite strips, 3 template MP3 sounds, and buddy.json, then equipping and sharing it.
order: 35
---

> **Quick Launch:** [Open Make Mods in Mod Manager](ssf2mm://open/make-mods)

**Create a buddy** lets anyone with basic pixel art or PNG sprites build a fully animated companion Buddy for **SSF2 Shell** — no Flash or ActionScript coding required! Mod Manager scaffolds a complete, ready-to-edit buddy folder with `icon.png`, all 8 animation sprite strips, 3 template `.mp3` sound effects, and a clean `buddy.json` config file.

---

## Part 1: Overview & Complete Visual Breakdown

### Annotated `Create a buddy` Window

![Annotated Create a buddy screen showing Base Buddy template, Display Name, Internal ID, Creator Name, Movement Mode (ground/float/background), and Create Buddy button](../_images/m-mm-make-create-buddy.png)

| Callout | Field / Control | What It Does |
| --- | --- | --- |
| **①** | **`Buddy to base yours on`** | Pick the clean starter template or clone any already-installed buddy as a starting point. |
| **②** | **`Display name` & `Internal ID`** | **`Display name`** appears inside the in-game Buddy Picker; **`Internal ID`** is auto-generated for the folder name (`expansions/buddies/<Internal_ID>/`). |
| **③** | **`Creator name`** | Your handle/name written into `buddy.json` for proper credits. |
| **④** | **`Movement mode`** | Controls how your companion behaves during matches:<br>• **`ground`** — Walks/hops on stage terrain while avoiding blastzones.<br>• **`float`** — Hovers and flies behind your fighter anywhere on screen.<br>• **`background`** — Animates in the stage backdrop. |
| **⑤** | **`Create buddy`** | Generates the complete buddy folder inside `SSF2 Shell\expansions\buddies\` and opens it in File Explorer! |

---

### Complete Folder Anatomy (`<SSF2 Shell>\expansions\buddies\<Internal_ID>\`)

| File / Folder | What It Controls |
| --- | --- |
| **`icon.png`** | `32×32` thumbnail shown inside the Character Select **`+`** button and the 3×2 Buddy Picker grid. |
| **`sprites/` (8 Horizontal Sprite Strips)** | Animation strips for every reaction state: **`idle`**, **`run`**, **`taunt`**, **`wait`**, **`turn`**, **`ledge`**, **`happy`** (KO/taunt celebration), and **`sad`** (when player gets hit/KO’d). |
| **`sounds/` (3 Template MP3s)** | **`intro.mp3`** (match start), **`happy.mp3`** (celebration), **`sad.mp3`** (hurt/KO). |
| **`buddy.json`** | Connects your sprite strips, frame dimensions (`fw`, `fh`), frame counts (`frames`), anchor point (`ox`, `oy`), playback speed (`ticks`), scale, movement `mode`, and sounds. |

#### Example `buddy.json` Reference
```json
{
  "id": "my_buddy",
  "name": "My Buddy",
  "author": "YourName",
  "mode": "ground",
  "scale": 1.0,
  "animations": {
    "idle":  { "file": "sprites/idle_strip4.png",  "frames": 4, "fw": 32, "fh": 32, "ox": 16, "oy": 28, "start": 0, "end": 4, "ticks": 5 },
    "run":   { "file": "sprites/run_strip4.png",   "frames": 4, "fw": 32, "fh": 32, "ox": 16, "oy": 28, "start": 0, "end": 4, "ticks": 4 },
    "taunt": { "file": "sprites/taunt_strip4.png", "frames": 4, "fw": 32, "fh": 32, "ox": 16, "oy": 28, "start": 0, "end": 4, "ticks": 5 }
  },
  "sounds": {
    "intro": "sounds/intro.mp3",
    "happy": "sounds/happy.mp3",
    "sad": "sounds/sad.mp3"
  }
}
```
- **`fw` / `fh`:** Width and height of a **single frame** in pixels (so a 4-frame strip of `32×32` sprites is `128×32` total).
- **`ox` / `oy`:** Anchor/feet point inside one frame (`ox: 16` = horizontal center, `oy: 28` = near bottom feet so a ground buddy stands cleanly on the floor!).
- **`ticks`:** Lower = faster animation, higher = slower animation.

---

## Part 2: Step-by-Step How-To Guides

### How Do I Build & Equip My Own Custom Buddy From Scratch?

1. Open **Mod Manager → `Make Mods` → `Create a buddy`**.
2. Pick the starter template in **`Buddy to base yours on`** (**①** above).
3. Enter your **`Display name`**, check **`Internal ID`**, enter your **`Creator name`**, and select **`ground`**, **`float`**, or **`background`** (**②–④**).
4. Click **`Create buddy`** (**⑤**) — File Explorer opens your newly created buddy folder automatically.
5. Open **`icon.png`** and the PNG strips inside **`sprites/`** in *Aseprite*, *Paint.NET*, *GIMP*, or *Photoshop* and replace them with your own horizontal sprite strips.
6. Replace **`sounds/intro.mp3`**, **`happy.mp3`**, and **`sad.mp3`** with your own short audio clips (optional).
7. Open **`buddy.json`** in Notepad and update `frames`, `fw`, `fh`, `ox`, `oy`, `ticks`, and `scale` if your sprites are a different resolution or frame count than the template.
8. Launch **SSF2 Shell**, go to **Character Select**, click the round **`+`** button on a Human (`HMN`) player card, and pick your brand-new buddy from the **3×2 Buddy Grid**!

![Annotated 3x2 Buddy Picker grid on Character Select showing custom buddies ready to equip](../_images/m-shell-buddy-picker.png)

---

### How Do I Share My Custom Buddy with Friends?

- Open **Make Mods → [Package & Share a Mod](package-mods.md)** to export a one-click **`.ssfe`** file — or zip your buddy folder so anyone can drag-and-drop it straight onto Mod Manager!
- Need more details on how buddies behave in matches? See [In-Game Buddies](buddies.md).
