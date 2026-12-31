---
title: 2D & 3D Stage Builder
summary: Complete interactive walkthrough and tool reference for SSF2 Shell's experimental in-game 2D & 3D Stage Builder — build, playtest, save, turn into Break the Targets, and share custom stages with zero Flash required.
order: 10
experimental: true
---

> **Quick Launch:** [Open Settings in Mod Manager (Experimental Channel)](ssf2mm://open/settings)

**Stage Builder (2D & 3D)** is an **experimental** visual stage creation studio built directly into **SSF2 Shell** — styled like Custom Colors so you can draw, sculpt, texture, turn into custom **Break the Targets** courses, and playtest custom 2D and 3D stages right inside the game with **zero Flash or Adobe Animate**, export them as real playable expansion stages, and trade compact **Share Codes** (`SSF2STAGE1:...`) with friends!

> **Experimental Feature Note:** Stage Builder lives in the **Experimental** update channel. If you don’t see **`STAGE BUILDER`** inside SSF2 Shell’s **Options** menu yet, switch your channel in **Settings → `▸ Advanced` → `Update channel` → `Experimental (Early test builds)`** first (see [Experimental Update Channel](experimental-channel.md)).

---

## Step-by-Step Guide

:::steps

:::step 1. Open Stage Builder Inside SSF2 Shell Options
![Annotated SSF2 Shell Options screen highlighting STAGE BUILDER in the bottom row](../_images/m-shell-options.png)

**Do this:** Launch **SSF2 Shell**, open **`Options`** from the Main Menu, and click **`STAGE BUILDER`** (**②** in the bottom SSF2 Shell row right beside `MOD MENU` and `MY JUKEBOX`).

**You should see:** The full **2D & 3D Stage Builder** studio opens with a top bar (`NAME:`, `PRESETS`, `STAGES`, `SHARE`, `SETTINGS`), a floating canvas bar (`Undo`/`Redo`, `2D | 3D`, `3D Orbit`), a left tool rail, a right layer/test/save panel, and the bottom `SHAPE` / `TARGETS` dock.

:::stuck Don’t see STAGE BUILDER in Options?
You are still on the **Stable** channel. Close SSF2 Shell, click **[Open Settings](ssf2mm://open/settings)** in Mod Manager, expand **`▸ Advanced`**, and switch **`Update channel`** to **`Experimental (Early test builds)`**. Switching channels never touches your installed mods or saved user data!
:::

:::step 2. Turn On Your Scale & Boundary Guides (`1X`, `GRID`, `BOUNDS`)
![Fresh Stage Builder canvas highlighting 1X Fighter Scale ghost, GRID, and BOUNDS](../_images/w-sb-blank-canvas.png)

**Do this:** Before drawing a single block, click **`3D`** on the top **`2D | 3D`** bar, toggle **`1X`** on the left tool rail, and turn on **`GRID`** and **`BOUNDS`** on the right panel.

**You should see:** A snapping grid covers the canvas, colored camera & KO blastzone boxes frame the arena, and the **`1X` Fighter Scale Ghost** appears on screen so you can judge real fighter height, jump arcs, and platform widths instantly.

:::stuck Why shouldn’t I skip 1X Fighter Scale?
Building without **`1X`** is the #1 beginner mistake — stages almost always end up either way too gigantic or too cramped for fair jumps. Keep **`1X`** on while blocking out your main floor and platforms!
:::

:::step 3. Draw Your Main Floor & Jump-Through Platforms on `PLAY Walkable`
![Drawing a PLAY Walkable platform using the DRAW tool and built-in MAT swatches](../_images/w-sb-draw-platform.png)

**Do this:** Select **`PLAY Walkable`** on the right layer panel, click **`DRAW`** on the left tool rail, pick any of the **8 built-in `MAT` swatches** (`Squig`, `Grass`, `Wood`, `Stone`, `Metal`, `Ice`, `Lava`, or `Glass`) in the bottom `SHAPE` dock, and click-drag to create your main island. Draw 2–3 upper platforms and click **`Solid`** in the bottom dock to turn it **OFF** so fighters can jump *through* them from below! Use **`COPY`** on the left rail to mirror left/right platforms evenly.

**You should see:** Your solid main stage island and thin pass-through platforms snap cleanly to the grid with real 3D thickness and material shading.

:::stuck Fighter falling straight through the main stage?
Check two quick things: make sure you drew on the **`PLAY Walkable`** layer (not `BG Scenery` or `FG Front Prop`), and select the main island with **`SEL`** to confirm **`Solid`** is turned **ON** in the bottom dock.
:::

:::step 4. Orbit Your Stage in Live 3D & Add Depth Layers
![Animated 2D Blueprint to 3D Projection and smooth 3D Orbit camera preview](../_images/w-sb-orbit-loop.webp)

**Do this:** Click **`3D Orbit`** on the top canvas control bar and click-drag anywhere on the canvas to spin the live 3D camera around your blocks. Exit orbit to add decorative props on **`BG Scenery`** (behind fighters) or **`FG Front Prop`** (in front of fighters), or select any platform with **`SEL`** and click **`Move: Static`** in the bottom dock to make a moving or orbiting platform!

**You should see:** Your stage smoothly tilts in real 3D perspective so you can inspect block depth, ledges, and scenery parallax from any angle.

:::stuck Clicking 3D Orbit tells me to switch to 3D?
Click **`3D`** on the **`2D | 3D`** pill in the top canvas bar first — **`3D Orbit`** only activates when your stage project is in **3D** mode!
:::

:::step 5. Set Your Sky Backdrop, Stage Music & Bounds (`SKY BG`, `BGM/FX`, `SETTINGS`)
![Annotated Stage Builder studio highlighting SKY BG, BGM/FX, and SETTINGS controls](../_images/m-shell-stage-builder.png)

**Do this:** Click **`SKY BG`** on the right panel to choose a sky color, gradient, or any vanilla/custom SSF2 Shell Stage Background. Then click **`BGM/FX`** to assign a song from your **My Jukebox** library — or open **`SETTINGS`** in the top bar for canvas size presets (`Normal 900x510`), blastzones, Floor FX, and Hue. *(Want custom PNG textures wrapped onto 3D faces? Click **`+ CUSTOM TEX`** on the bottom dock or follow [Custom Textured Stages & 3D Material Looks](textured-stage-guide.md)!)*

**You should see:** Your chosen sky fills the backdrop behind your 3D arena and your stage’s music queues automatically on load.

:::stuck Want to study finished 3D layouts for inspiration?
Click **`PRESETS`** in the top bar anytime to open all **14 built-in templates** — **4 Classic Starters** and **10 3D Showcase & Target Test stages** — and remix any of them!
:::

:::step 6. Playtest Every Jump & Ledge Live with `▶ TEST`
![Live ▶ TEST playtesting with Mario and Sandbag on a custom 3D stage](../_images/w-sb-test-live.png)

**Do this:** Optionally click **`TEST P1`** on the right panel to pick your favorite fighter, then click **`▶ TEST`** to drop directly onto your stage in live gameplay! Test double-jumps, ledge grabs, platform drop-throughs, and KO blastzones — then exit back to polish with **`SEL`**, **`ERAS`**, **`MOVE`**, or **`Undo`**.

**You should see:** Your fighter lands directly on your newly drawn 3D stage with real physics, collisions, ledges, sky, and music running live.

:::stuck My upper platform is just out of reach!
Return to the editor, confirm **`1X`** is ON, pick **`SEL`** on the left rail, and nudge the platform lower inside the fighter ghost’s jump height, then hit **`▶ TEST`** again!
:::

:::step 7. Name Your Stage & Export It with `✓ SAVE`
![Stage Builder step guide highlighting drawing on PLAY Walkable, clicking TEST to playtest, and clicking SAVE](../_images/m-step-sb-build-test.png)

**Do this:** Click **`NAME:`** in the top-left bar, type a display name (for example, `Sky Citadel 3D`), and click **`✓ SAVE`** on the right panel.

**You should see:** Stage Builder exports a real playable `<StageId>.swf`, `info.json`, re-editable `stage.json`, `assets/`, and starter AS3 `src/StageScript.as` straight into `SSF2 Shell\expansions\stages\<StageId>\`, automatically registering your stage on **Stage Select (Page 2+)**!

:::stuck I saved my stage — where is it on Stage Select?
Custom and expansion stages start on **Page 2+** (`← PAGE 1 →` on Stage Select). You can also reload saved projects anytime inside Stage Builder via **`STAGES`**, or pin your stage to Page 1 using [Stage Select Editor](stage-select-editor.md)!
:::

:::step 8. Trade Your Stage Instantly with a `SHARE` Code (`SSF2STAGE1:...`)
![Stage Builder SHARE modal showing SSF2STAGE1 code, COPY CODE, and Paste & Import buttons](../_images/w-sb-share-modal.png)

**Do this:** Click **`SHARE`** in the top bar, then click **`COPY CODE`** to copy your compact **`SSF2STAGE1:...`** Share Code to paste on Discord. To load a friend’s creation, copy their code, open **`SHARE`**, and click **`Paste & Import`**!

**You should see:** The **Stage Share Code** dialog encodes or imports the complete stage layout, 3D geometry, built-in `MAT` styles, moving platforms, and Target Test placements in one click.

:::stuck Does a Share Code include custom PNG textures?
Share Codes transfer your complete layout, 3D blocks, built-in `MAT` swatches, color tints, moving platforms, and targets as pure text! If you also uploaded custom PNG textures via **`+ CUSTOM TEX`**, package the stage folder as an `.ssfe` mod using [Package Mods & Publish to GameBanana](package-mods.md).
:::

:::

:::compare Blueprint: 1X Fighter Ghost + GRID + BOUNDS | Live Result: Balanced 3D Stage in ▶ TEST
![Fresh Stage Builder blueprint with 1X Fighter Scale ghost, GRID, and BOUNDS](../_images/w-sb-blank-canvas.png)
Sizing your main floor and upper platforms against the **`1X` Fighter Scale Ghost** and **`BOUNDS`** box guarantees fair jumps and clean blastzones on your first draft.
===
![Live ▶ TEST playtesting with Mario and Sandbag on a custom 3D stage](../_images/w-sb-test-live.png)
When you hit **`▶ TEST`**, every block width, platform gap, and ledge height matches real fighter scale 1-to-1 with zero guesswork!
:::

---

## Complete Visual Reference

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
- **`+ CUSTOM TEX`:** Opens the **Custom Texture Studio Modal** — upload custom PNG/JPG images and map them in **`2D FLAT`**, **`REPLACE SHAPE`**, or **`3D FACES`** mode with **`UV Fit: Stretch Fit` / `Tile Repeat`** and **`Color Tint`** controls! *(See the full visual walkthrough: [How to Make Custom Textured Stages & 3D Material Looks](textured-stage-guide.md).)*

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
- **`Target Test: OFF (VS Stage)`** toggle — Switches your stage between a regular Versus stage and a timed Break the Targets course (exported neatly to the Target Test menu instead of cluttering Versus Stage Select!).
- **26 Vanilla SSF2 Target Styles** (`Teal`, `Night`, `Pinball`, `Mario`, `Link`, `MegaMan`, `Pikachu`, plus `<` / `>` arrows for Sora, Sonic, Kirby, Goku, Naruto, Ichigo, Samus, Fox, Marth, Ness, Peach, Zelda, DK, and more).
- **`Move: Static`** — Make selected targets patrol or orbit for harder speedrun courses!
- **`+ Add Target` / `Del` / `Place`** — Place, move, and remove breakable targets anywhere on your stage!

---

### What `✓ SAVE` Exports (`<SSF2 Shell>\expansions\stages\<StageId>\`)

| File / Folder | Purpose |
| --- | --- |
| **`<StageId>.swf` + `info.json`** | Real playable expansion stage automatically registered on **Stage Select (Page 2+)** (or **Break the Targets** if Target Test is ON)! |
| **`stage.json`** | Full re-editable 2D/3D Stage Builder project file — reopen it from **`STAGES`** anytime to keep editing. |
| **`assets/`** | Any uploaded custom textures, 2D layers, or background media. |
| **`src/StageScript.as` + `src/build.ps1`** | Clean starter ActionScript 3 template with an `onUpdate()` hook for modders who want to add custom wind, timers, or scripted hazards! |

---

## More How-To Guides

### Build & Speedrun a Custom Break the Targets Course

:::steps

:::step 1. Prep an Obstacle Layout (or Study `Neon Target Gauntlet 3D`)
![Annotated Stage Builder Presets modal highlighting Neon Target Gauntlet 3D](../_images/m-shell-stage-builder-presets.png)

**Do this:** Draw a course layout on **`PLAY Walkable`** (with **`1X`** scale ON) — or open **`PRESETS`** and load **`Neon Target Gauntlet 3D`** to inspect a complete 3D Break the Targets showcase!

**You should see:** Your walls, ledges, and platforms are ready to hold breakable targets.

:::stuck Want to build a classic 10-target speedrun map?
Keep **`1X`** toggled ON while blocking jumps so even slow-recovery fighters can reach off-stage pockets safely.
:::

:::step 2. Switch to the `TARGETS` Tab & Flip `Target Test` ON
![Annotated Stage Builder Targets tab showing Target Test toggle, 26 target styles, and target buttons](../_images/m-shell-stage-builder-targets.png)

**Do this:** Click the **`TARGETS`** tab on the bottom dock (below `SHAPE`), then click **`Target Test: OFF (VS Stage)`** to flip it to **ON**.

**You should see:** Target Test mode activates — telling SSF2 Shell to run timed **`READY... GO!`** Break the Targets rules during **`▶ TEST`** and save your course into **Solo → Stadium → Break the Targets** (tagged **`[TARGET TEST]`** inside **`STAGES`**).

:::stuck Why flip Target Test ON instead of leaving it OFF?
Leaving it OFF exports a normal Versus arena. Flipping it **ON** adds the real Break the Targets timer, target counter, and keeps the course neatly inside the Target Test menu!
:::

:::step 3. Pick From 26 Target Styles & Place Moving or Static Targets
![Step guide highlighting the Target Test toggle, 26 target styles, and + Add Target button](../_images/m-step-sb-targets.png)

**Do this:** Browse the **26 vanilla SSF2 Target Styles** (`Teal`, `Night`, `Pinball`, `Mario`, `Link`, `MegaMan`, `Pikachu`, `<` / `>`), click **`+ Add Target`** or **`Place`** to position all your targets across the map, and optionally select a target with **`SEL`** + click **`Move: Static`** to make it move or orbit! Use **`Del`** to remove extras.

**You should see:** Themed bullseye targets appear cleanly on the **`TARGETS`** layer across your stage.

:::stuck Target accidentally placed inside a solid wall?
Click **`TARGETS`** on the right layer panel so you only select targets, grab the trapped one with **`SEL`**, and nudge it into open air.
:::

:::step 4. Speedrun Live (`▶ TEST`), Save (`✓ SAVE`) & Share (`SHARE`)
![Live ▶ TEST playtesting inside Stage Builder](../_images/w-sb-test-live.png)

**Do this:** Pick a fighter with **`TEST P1`**, click **`▶ TEST`** to speedrun your own course live, then name it under **`NAME:`**, click **`✓ SAVE`**, and click **`SHARE` → `COPY CODE`** to challenge friends with your **`SSF2STAGE1:...`** code!

**You should see:** Your custom course runs live timed Break the Targets gameplay and saves cleanly under **Solo → Stadium → Break the Targets**!

:::stuck Looking for more Solo Mode challenges?
Take on SSF2 Shell’s 6th Classic Mode difficulty past Insane in [Classic Mode Plus (Peril Roulette)](classic-mode-plus.md)!
:::

:::

### Add Custom PNG Textures & 3D Face Looks
- Follow our full visual walkthrough for **`+ CUSTOM TEX`**, **`2D FLAT` / `REPLACE SHAPE` / `3D FACES`**, **`Tile Repeat` vs. `Stretch Fit`**, and **`Color Tint`**: [How to Make Custom Textured Stages & 3D Material Looks](textured-stage-guide.md).

:::details Troubleshooting & Known Experimental Limitations

- **Stage Builder is under active development** — UI controls, 3D projection details, and Share Code format may evolve across Experimental builds.
- **For traditional hand-animated Flash stages:** Continue using [Create a Stage](add-stage.md) + Adobe Animate / Flash CS6 (or [Peptide](peptide.md)).
- **My stage isn’t showing on Stage Select Page 1:** Expansion stages appear on **Page 2+** by default; use [Stage Select Editor](stage-select-editor.md) to move it to Page 1!

:::
