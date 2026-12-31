---
title: 2D & 3D Stage Builder
summary: Build custom 2D and 3D stages visually inside SSF2 Shell with presets, textures, targets, Share Codes, and starter AS3 hazards.
order: 10
experimental: true
---

**Stage Builder (2D & 3D)** is an experimental visual stage studio built directly into **SSF2 Shell** — styled like Custom Colors so you can build playable custom stages without Adobe Animate or Flash CS6, test them live, export real `expansions/stages/` packs, and share compact **Share Codes**.

## Quick Start

1. Launch **SSF2 Shell** and go to **Options** — click **`Stage Builder`** *(located right next to Mod Menu and My Jukebox)*.
2. Start from a blank canvas or open **Presets** to load one of the built-in 2D/3D starter or showcase stages.
3. Place platforms, shapes, ledges, spawns, or targets, pick a background and music track, and click **Test** to playtest live!
4. Export your stage — it saves as a real expansion stage under `<SSF2 Shell>\expansions\stages\<StageId>\` and shows up on Stage Select.

---

## Key Features Inside Stage Builder

### 2D & 3D Editing Modes
- Toggle between **2D** and **3D** rendering modes with a full-bleed live scenic backdrop and a **1× Fighter scale ghost** so you can judge platform widths and jump heights accurately while building.
- **Real Undo / Redo** history as you place, move, resize, and paint shapes.

### Bottom Studio Dock (`Shape` & `Targets` Tabs)
- **`Shape` tab:** Place solid terrain, pass-through platforms, moving/orbiting platforms, ledges, and spawn points using painted material swatches.
- **`Targets` tab:** Turn your creation into a custom **Target Test** stage with **26 vanilla SSF2 target styles** (Teal, Night, Pinball, plus character-themed targets like Mario, Link, Mega Man, Pikachu, Sora, Sonic, Kirby, Goku, Naruto, Ichigo, Samus, Fox, Marth, Ness, Peach, Zelda, DK, etc.).

### Custom Texture Studio Modal
- Upload custom images and map them in **2D Flat**, **Replace Shape**, or **3D Faces** mode with **Stretch / Tile** and **Tint** controls.

### Stage Settings, Backgrounds & Music
- Configure stage size, blastzones/camera bounds, background color/effects, **vanilla or custom Stage Backgrounds** (wired into SSF2 Shell’s Camera Background system), and **stage music** from your Jukebox library.

### Built-in Presets (4 Classic Starters + 10 Showcase 3D Stages)
Explore or remix 14 built-in templates right out of the box:
- **4 Classic Starters:** *My Battlefield 3D*, *My Final Dest 3D*, *My Smashville 3D*, *My Tower 3D*.
- **10 Showcase 3D Stages:** *Prism Sanctuary 3D*, *Orbit Foundry 3D*, *Glacier Spire 3D*, *Skyline Drift 3D*, *Clockwork Observatory 3D*, *Emerald Canopy 3D*, *Small Town Square 3D*, *Big City Rooftops 3D*, *Metropolis Mega-Arena 3D*, and *Neon Target Gauntlet 3D* (Target Test).

### Share Codes (`SSF2STAGE1:...`)
- Generate a compact text **Share Code** (`SSF2STAGE1:...`) for any Stage Builder layout to paste in Discord, or paste someone else’s Share Code to load and play their stage immediately.

---

## What Exporting Creates (Including Custom AS3 Hazards)

Exporting a stage writes a complete, editable expansion pack to `<SSF2 Shell>\expansions\stages\<StageId>\`:

| File / Folder | Purpose |
| --- | --- |
| `<StageId>.swf` + `info.json` | Playable expansion stage registered on Stage Select. |
| `stage.json` | Full re-editable 2D/3D Stage Builder project file (load it back into Stage Builder anytime). |
| `assets/` | Uploaded custom textures, 2D layers, and background images/videos. |
| `src/StageScript.as` + `src/build.ps1` | Clean starter ActionScript 3 template with an `onUpdate()` hook so modders who want custom hazards, wind, or stage gimmicks can code them cleanly! |

:::details Known Experimental Limitations

- Stage Builder is under active development — UI layout, 3D projection details, and Share Code format may evolve across updates.
- For traditional hand-animated Flash stages, continue using [Create a Stage](add-stage.md) + Adobe Animate / Flash CS6.

:::
