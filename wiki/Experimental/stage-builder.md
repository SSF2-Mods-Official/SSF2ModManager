---
title: 2D & 3D Stage Builder
summary: Complete guide to SSF2 Shell's experimental in-game 2D & 3D Stage Builder — every top-bar, canvas, rail, layer, bottom dock, texture, Target Test, Preset, Share Code, and AS3 export tool explained step by step.
order: 10
experimental: true
---

**Stage Builder (2D & 3D)** is an **experimental** visual stage creation studio built directly into **SSF2 Shell** — styled like Custom Colors so you can draw, sculpt, texture, and playtest custom 2D and 3D stages right inside the game with zero Flash or Adobe Animate required, export them as real playable expansion stages, and trade compact **Share Codes** (`SSF2STAGE1:...`) with friends!

---

## Part 1: Overview & Complete Visual Breakdown

### Step 0 — Opening Stage Builder In-Game

From the Main Menu, go to **`Options`** → **`STAGE BUILDER`** (**②** below — sitting in the bottom SSF2 Shell row right beside `MOD MENU` and `MY JUKEBOX`):

![Annotated SSF2 Shell Options screen highlighting STAGE BUILDER in the bottom row](../_images/m-shell-options.png)

---

### Main Stage Builder Studio — Every Panel & Button Explained

![Annotated 2D & 3D Stage Builder main canvas showing Top Bar, Canvas Bar, Left Tool Rail, Right Layer/Test/Save Panel, and Bottom Shape/Materials Dock](../_images/m-shell-stage-builder.png)

#### ① Top Bar
| Button | What It Does |
| --- | --- |
| **`NAME:`** | Click to type your custom stage’s display name (used on Stage Select and when saving). |
| **`PRESETS`** | Opens the **Presets** library with **4 Classic Starters** and **10 Showcase 3D & Target Test stages** ready to play or remix! |
| **`STAGES`** | Loads, manages, or deletes your saved Stage Builder creations. |
| **`SHARE`** | Generates a compact **`SSF2STAGE1:...`** Share Code to paste on Discord, or pastes a friend’s Share Code to load their stage immediately! |
| **`SETTINGS`** | Opens stage dimensions, camera bounds, blastzones, and physics/visual settings. |
| **`?`** | Displays quick studio controls & shortcuts help. |
| **`BACK`** | Exits Stage Builder back to Options. |

#### ② Canvas Control Bar (Top of Canvas)
- **`Undo` / `Redo`** — Full multi-step undo/redo history for every shape, move, resize, and color change.
- **`2D` \| `3D`** — Switches cleanly between flat 2D editing and live 3D projection mode!
- **`3D Orbit`** — Drag to orbit the 3D camera angle while inspecting depth and faces.
- **Size Preset Badge (e.g., `Normal 900x510`)** — Shows/cycles stage canvas size.

#### ③ Left Tool Rail
| Tool | What It Does |
| --- | --- |
| **`SEL`** | Select, move, resize, or edit existing shapes, platforms, and spawns. |
| **`DRAW`** | Draw new terrain blocks, walls, or pass-through platforms directly onto the canvas. |
| **`ERAS`** | Click shapes to erase them quickly. |
| **`PLAC`** | Place special stage elements (spawns, ledges, gimmicks, targets). |
| **`MOVE`** | Pan the camera view around your stage canvas. |
| **`COPY`** | Duplicate the currently selected shape/platform cleanly. |
| **`1X`** | Toggles the **1× Fighter Scale Ghost** overlay so you can accurately judge jump heights, platform widths, and spacing while building! |

#### ④ Right Panel — Layers, Guides, Sky/Music & Playtesting
- **Layer Selectors:** **`FG Front Prop`** (foreground props drawn in front of fighters), **`PLAY Walkable`** (actual solid/pass-through stage geometry), **`BG Scenery`** (background decorations behind fighters), and **`TARGETS`** (Target Test layer).
- **View Toggles:** **`GRID`** (snapping grid overlay) and **`BOUNDS`** (camera & KO blastzone boundaries).
- **Environment:** **`SKY BG`** (pick solid/gradient sky or wire in any vanilla/custom SSF2 Shell Stage Background!) and **`BGM/FX`** (assign music from your **My Jukebox** library and stage effects).
- **Test & Export:** **`TEST P1`** (pick which fighter you playtest with), **`▶ TEST`** (instantly drops you onto your stage live to run, jump, and test ledges!), and **`✓ SAVE`** (saves & exports your stage straight to `expansions/stages/`!).

#### ⑤ Bottom Dock — `SHAPE` Tab (Materials, Color, Physics & Custom Textures)
- **`SHAPE` / `TARGETS` Tabs:** Switch between building stage geometry and configuring Break the Targets mode.
- **8 Built-in `MAT` Swatches:** `Squig`, `Grass`, `Wood`, `Stone`, `Metal`, `Ice`, `Lava`, and `Glass`.
- **`COLOR` + `WHEEL`:** Tint any material with quick swatches or a full color wheel.
- **Shape Properties:** **`Solid`** (toggle solid terrain vs. pass-through platform), **`Outline: On`** (toggle borders), **`Move: Static`** (make platforms move or orbit!), **`DEL`** (delete selected), **`CLR`** (clear layer).
- **`+ CUSTOM TEX`:** Opens the **Custom Texture Studio Modal** — upload custom images and map them in **2D Flat**, **Replace Shape**, or **3D Faces** mode with **Stretch / Tile** and **Tint** controls!

---

### `PRESETS` Library (14 Built-in Starters & 3D Showcases)

![Annotated Stage Builder Presets modal showing 4 Classic Starters and 10 3D Showcase & Target Test stages](../_images/m-shell-stage-builder-presets.png)

Click **`PRESETS`** in the top bar anytime to start from or study 14 complete stages:
- **4 Classic Starters:** *My Battlefield 3D*, *My Final Dest 3D*, *My Smashville 3D*, *My Tower 3D*.
- **10 3D Showcase & Target Test Stages:** *Prism Sanctuary 3D*, *Orbit Foundry 3D*, *Glacier Spire 3D*, *Skyline Drift 3D*, *Clockwork Observatory 3D*, *Emerald Canopy 3D*, *Small Town Square 3D*, *Big City Rooftops 3D*, *Metropolis Mega-Arena 3D*, and *Neon Target Gauntlet 3D* (Target Test).

---

### `TARGETS` Tab (Custom Break the Targets Mode)

![Annotated Stage Builder Targets tab showing Target Test mode toggle, 26 vanilla SSF2 target styles, + Add Target, Del, and Place buttons](../_images/m-shell-stage-builder-targets.png)

Click the **`TARGETS`** tab on the bottom dock to turn any stage into a custom **Target Test** course:
- **`Target Test: OFF (VS Stage)`** toggle — Switches your stage between a regular Versus stage and a timed Break the Targets course.
- **26 Vanilla SSF2 Target Styles** (`Teal`, `Night`, `Pinball`, `Mario`, `Link`, `MegaMan`, `Pikachu`, `< >` to browse Sora, Sonic, Kirby, Goku, Naruto, Ichigo, Samus, Fox, Marth, Ness, Peach, Zelda, DK, etc.).
- **`+ Add Target` / `Del` / `Place`** — Place and reposition breakable targets anywhere on your stage!

---

### What `✓ SAVE` Exports (`<SSF2 Shell>\expansions\stages\<StageId>\`)

| File / Folder | Purpose |
| --- | --- |
| **`<StageId>.swf` + `info.json`** | Real playable expansion stage automatically registered on **Stage Select (Page 2+)**! |
| **`stage.json`** | Full re-editable 2D/3D Stage Builder project file — reopen it from **`STAGES`** anytime to keep editing. |
| **`assets/`** | Any uploaded custom textures, 2D layers, or background media. |
| **`src/StageScript.as` + `src/build.ps1`** | Clean starter ActionScript 3 template with an `onUpdate()` hook for modders who want to add custom wind, timers, or scripted hazards! |

---

## Part 2: Step-by-Step How-To Guides

### How Do I Build, Playtest & Export My First Custom 3D Stage?

1. Inside SSF2 Shell, go to **Options → `STAGE BUILDER`**.
2. Click **`PRESETS`** and pick **`My Battlefield 3D`** (or start from a blank canvas!).
3. Toggle **`1X`** on the left rail so you can see fighter scale, and **`GRID`** + **`BOUNDS`** on the right panel.
4. Select **`PLAY Walkable`** on the right, pick **`DRAW`** on the left rail, pick a material (e.g., `Grass` or `Metal`), and draw new platforms — toggle **`Solid`** or **`Move: Static`** on the bottom dock for pass-through or moving platforms!
5. Click **`SKY BG`** and **`BGM/FX`** on the right panel to give your stage a backdrop and song.
6. Click **`▶ TEST`** on the right panel to jump right onto your stage and test every jump, ledge grab, and blastzone!

![Step guide highlighting drawing on PLAY Walkable, clicking TEST to playtest, and clicking SAVE](../_images/m-step-sb-build-test.png)

7. Click **`NAME:`** at the top-left to name your stage, then click **`✓ SAVE`** on the right panel.
8. Exit Stage Builder, go to **Versus → Stage Select**, and flip to **Page 2+** (`← PAGE 1 →`) to play your brand-new stage!

---

### How Do I Turn a Stage into a Custom Break the Targets Stage?

1. Build or load your stage layout in Stage Builder.
2. Click the **`TARGETS`** tab in the bottom dock (third image above).
3. Flip **`Target Test: OFF (VS Stage)`** to **ON**.
4. Pick any of the **26 Target Styles** (e.g., `Teal`, `Mario`, `Sonic`, `Goku`) and click **`+ Add Target`** / **`Place`** to position all your targets across the map.

![Step guide highlighting the Target Test toggle, 26 target styles, and + Add Target button](../_images/m-step-sb-targets.png)

5. Click **`▶ TEST`** to speedrun your own Target Test course, then click **`✓ SAVE`**!

---

### How Do I Share a Stage with a Friend Using a Share Code?

1. Load your stage in **Stage Builder** and click **`SHARE`** in the top bar.
2. Copy the generated **`SSF2STAGE1:...`** Share Code and paste it to your friend in Discord.
3. Your friend opens **Stage Builder → `SHARE`**, pastes the code, and your entire layout loads instantly for them to test and save!

:::details Known Experimental Limitations

- **Stage Builder is under active development** — UI controls, 3D projection details, and Share Code format may evolve across updates.
- For traditional hand-animated Flash stages, continue using [Create a Stage](add-stage.md) + Adobe Animate / Flash CS6.

:::
