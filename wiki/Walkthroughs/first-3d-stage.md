---
title: Create Your First 3D Stage in Stage Builder (Blank Canvas to Match)
summary: Follow-along beginner walkthrough to build, playtest, save, and share your first real 3D stage inside SSF2 Shell's Stage Builder — from blank canvas to live Versus match with zero Flash or external tools.
order: 60
experimental: true
---

> **Quick Launch:** [Open Settings in Mod Manager (Switch to Experimental)](ssf2mm://open/settings)

Want to build your own playable **3D SSF2 stage** without touching Flash, Adobe Animate, or a single line of code? **SSF2 Shell’s 2D & 3D Stage Builder** lets you draw terrain, sculpt 3D depth, spin a live 3D Orbit camera, drop straight onto your stage to playtest jumps and ledges, and export a real stage onto **Stage Select** in under 10 minutes.

> **Experimental Feature Note:** Stage Builder lives in the **Experimental** update channel. If you don’t see **`STAGE BUILDER`** inside SSF2 Shell’s **Options** menu yet, switch your channel in **Settings → `▸ Advanced` → `Update channel` → `Experimental (Early test builds)`** first (see [Experimental Update Channel](experimental-channel.md)).

### What You’ll Build
A complete, playable **custom 3D stage** with a solid main island, jump-through upper platforms, background scenery, your choice of sky & music, and a compact **`SSF2STAGE1:...`** Share Code — exported directly into `SSF2 Shell\expansions\stages\` and ready to play on **Stage Select (Page 2+)**.

### What You Need
- **Time:** ~8–10 minutes
- **External tools:** **0 external tools** (no Flash, no Adobe Animate, no coding)
- **Requirement:** SSF2 Mod Manager running the **Experimental** build channel

---

## Follow-Along Walkthrough (9 Steps)

:::steps

:::step 1. Open Stage Builder Inside SSF2 Shell Options
![Annotated SSF2 Shell Options screen highlighting STAGE BUILDER in the bottom row](../_images/m-shell-options.png)

**Do this:** Launch **SSF2 Shell**, open **`Options`** from the Main Menu, and click **`STAGE BUILDER`** in the bottom SSF2 Shell row (sitting right beside `MOD MENU` and `MY JUKEBOX`).

**You should see:** The full **2D & 3D Stage Builder** studio opens with a top bar (`NAME:`, `PRESETS`, `STAGES`, `SHARE`, `SETTINGS`), a floating canvas bar (`Undo`/`Redo`, `2D | 3D`, `3D Orbit`), a left tool rail, a right layer/test/save panel, and the bottom `SHAPE` / `TARGETS` dock.

:::stuck Don’t see STAGE BUILDER in Options?
You are still on the **Stable** channel. Close SSF2 Shell, click **[Open Settings](ssf2mm://open/settings)** in Mod Manager, expand **`▸ Advanced`**, and switch **`Update channel`** to **`Experimental (Early test builds)`**. Your mods and saved user data stay 100% untouched!
:::

:::step 2. Turn On Your Scale & Boundary Guides (`1X`, `GRID`, `BOUNDS`)
![Fresh Stage Builder canvas highlighting 1X Fighter Scale ghost, GRID, and BOUNDS](../_images/w-sb-blank-canvas.png)

**Do this:** Before drawing a single block, click **`3D`** on the top **`2D | 3D`** bar, toggle **`1X`** on the left tool rail, and turn on **`GRID`** and **`BOUNDS`** on the right panel.

**You should see:** A snapping grid covers the canvas, colored camera & KO blastzone boxes frame the arena, and the **`1X` Fighter Scale Ghost** appears on screen so you can judge real fighter height, jump arcs, and platform widths instantly.

:::stuck Why shouldn’t I skip 1X Fighter Scale?
Building without **`1X`** is the #1 beginner mistake — stages almost always end up either way too gigantic (taking 10 seconds to walk across) or so cramped that fighters get KO’d off a single jab. Keep **`1X`** on while blocking out your layout!
:::

:::step 3. Draw Your Main Floor & Jump-Through Platforms on `PLAY Walkable`
![Drawing a PLAY Walkable platform using the DRAW tool and built-in MAT swatches](../_images/w-sb-draw-platform.png)

**Do this:** Select **`PLAY Walkable`** on the right layer panel, click **`DRAW`** on the left tool rail, pick any of the **8 built-in `MAT` swatches** (`Squig`, `Grass`, `Wood`, `Stone`, `Metal`, `Ice`, `Lava`, or `Glass`) in the bottom `SHAPE` dock, and click-drag to create your main island. Next, draw 2 or 3 smaller platforms above it and click **`Solid`** in the bottom dock to turn it **OFF** so fighters can jump *through* those upper platforms from underneath! Use **`COPY`** on the left rail to clone a left platform cleanly to the right side.

**You should see:** Your solid main stage island and thin pass-through platforms snap cleanly to the grid with real 3D thickness and material shading.

:::stuck Fighter falling straight through the main stage?
Check two quick things: make sure you drew on the **`PLAY Walkable`** layer (not `BG Scenery` or `FG Front Prop`), and select the main island with **`SEL`** to verify **`Solid`** is turned **ON** in the bottom dock.
:::

:::step 4. Orbit Your Stage in Live 3D & Add Depth Layers
![Animated 2D Blueprint to 3D Projection and smooth 3D Orbit camera preview](../_images/w-sb-orbit-loop.webp)

**Do this:** Click **`3D Orbit`** on the top canvas control bar and click-drag anywhere on the canvas to rotate the live 3D camera around your blocks. Exit orbit to add decorative props on **`BG Scenery`** (behind fighters) or **`FG Front Prop`** (in front of fighters), or select a platform with **`SEL`** and click **`Move: Static`** in the bottom dock to make a moving or orbiting platform!

**You should see:** Your stage smoothly tilts in real 3D perspective so you can inspect block depth, ledges, and scenery parallax from any angle.

:::stuck Clicking 3D Orbit tells me to switch to 3D?
Click **`3D`** on the **`2D | 3D`** pill in the top canvas bar first — **`3D Orbit`** only activates when your stage project is in **3D** mode!
:::

:::step 5. Set Your Sky Backdrop, Stage Music & Bounds (`SKY BG`, `BGM/FX`, `SETTINGS`)
![Annotated Stage Builder studio highlighting SKY BG, BGM/FX, and SETTINGS controls](../_images/m-shell-stage-builder.png)

**Do this:** Click **`SKY BG`** on the right panel to choose a sky color, gradient, or any vanilla/custom SSF2 Shell Stage Background. Then click **`BGM/FX`** to assign a song from your **My Jukebox** library (or click **`SETTINGS`** in the top bar to adjust canvas size presets like `Normal 900x510`, blastzones, Floor FX, and Hue).

**You should see:** Your chosen sky fills the background behind your 3D arena, and your stage’s music is queued to play automatically when loaded.

:::stuck Want to study finished 3D layouts for ideas?
Click **`PRESETS`** in the top bar anytime to open all **14 built-in templates** — **4 Classic Starters** (*My Battlefield 3D*, *My Final Dest 3D*, *My Smashville 3D*, *My Tower 3D*) and **10 3D Showcase & Target Test stages** — and remix any of them!
:::

:::step 6. Playtest Every Jump & Ledge Live with `▶ TEST`
![Live ▶ TEST playtesting with Mario and Sandbag on a custom 3D stage](../_images/w-sb-test-live.png)

**Do this:** Optionally click **`TEST P1`** on the right panel to pick your favorite fighter, then click **`▶ TEST`** to drop directly onto your stage in live gameplay! Run across the floor, test double-jumps up to your platforms, grab both ledges, and check how close the KO blastzones feel. Exit back to the editor and polish any awkward spots using **`SEL`**, **`ERAS`**, **`MOVE`** (camera pan), or **`Undo`**.

**You should see:** Your fighter lands directly on your newly drawn 3D stage with live physics, collisions, ledges, sky, and music running in real time.

:::stuck My upper platform is just out of reach!
Return to the editor, confirm **`1X`** is toggled ON, pick **`SEL`** on the left tool rail, and nudge the platform lower until it sits comfortably inside the fighter ghost’s jump height. Then hit **`▶ TEST`** again — the loop takes 2 seconds!
:::

:::step 7. Name Your Stage & Export It with `✓ SAVE`
![Stage Builder step guide highlighting naming the stage, testing, and clicking SAVE](../_images/m-step-sb-build-test.png)

**Do this:** Click the **`NAME:`** box in the top-left bar, type a display name for your creation (for example, `Sky Citadel 3D`), and click **`✓ SAVE`** at the bottom of the right panel.

**You should see:** A confirmation toast appears as Stage Builder automatically exports your stage to `SSF2 Shell\expansions\stages\<StageId>\` — complete with a playable `<StageId>.swf`, `info.json`, re-editable `stage.json`, `assets/`, and starter AS3 `src/StageScript.as`!

:::stuck How do I come back and edit my stage later?
Click **`STAGES`** in the top bar anytime inside Stage Builder! Every saved project is listed there so you can reload, tweak, and re-save without starting over.
:::

:::step 8. Play Your Stage in a Real Versus Match (Stage Select Page 2+)
![SSF2 Shell Stage Select showing the bottom page switcher bar](../_images/m-shell-sss-bar.png)

**Do this:** Click **`BACK`** in the top-right bar to exit Stage Builder, open **Versus → Stage Select**, and click the **`→`** page arrow at the bottom (`← PAGE 1 →`) to flip to **Page 2+**. Select your brand-new stage and start a match!

**You should see:** Your custom 3D stage tile appears on **Stage Select (Page 2+)** with its display name and loads straight into a full Versus, Training, or Special Smash match.

:::stuck I saved my stage, why isn’t it on Page 1?
All newly created and installed expansion stages are placed on **Page 2+** automatically so your classic Page 1 stays clean. Want to move your stage onto Page 1? Use the in-game [Stage Select Editor](stage-select-editor.md) (`EDIT` on Stage Select)!
:::

:::step 9. Trade Your Stage Instantly with a `SHARE` Code (`SSF2STAGE1:...`)
![Stage Builder SHARE modal showing SSF2STAGE1 code, COPY CODE, and Paste & Import buttons](../_images/w-sb-share-modal.png)

**Do this:** Reopen your stage in **Stage Builder** and click **`SHARE`** in the top bar. Click **`COPY CODE`** to copy your compact **`SSF2STAGE1:...`** Share Code to your clipboard and paste it to a friend in Discord. To load a friend’s stage, copy their code, open **`SHARE`**, and click **`Paste & Import`**!

**You should see:** The **Stage Share Code** dialog displays your encoded `SSF2STAGE1:...` text and copies or imports the entire stage layout, materials, and settings in one click.

:::stuck Does a Share Code include custom PNG textures?
Share Codes transfer your complete layout, 3D geometry, built-in `MAT` swatches, color tints, moving platforms, and Target Test placements as pure text! If you also uploaded custom PNG textures via **`+ CUSTOM TEX`**, see the [Custom Textured Stages Walkthrough](textured-stage-guide.md) to share your stage folder or `.ssfe` pack.
:::

:::

---

## Visual Lesson: Why Checking `1X` Scale Before Testing Matters

:::compare Blueprint: 1X Fighter Ghost + GRID + BOUNDS | Live Result: Balanced 3D Stage in ▶ TEST
![Fresh Stage Builder blueprint with 1X Fighter Scale ghost, GRID, and BOUNDS](../_images/w-sb-blank-canvas.png)
Sizing your main floor and upper platforms against the **`1X` Fighter Scale Ghost** and **`BOUNDS`** box guarantees fair jumps and clean blastzones on your very first draft.
===
![Live ▶ TEST playtesting with Mario and Sandbag on a custom 3D stage](../_images/w-sb-test-live.png)
When you hit **`▶ TEST`**, every block width, platform gap, and ledge height matches real fighter scale 1-to-1 with zero guesswork!
:::

---

## Where to Go Next
- **Upgrade your stage’s look with custom PNG textures & 3D face wrapping:** [How to Make Custom Textured Stages & 3D Material Looks](textured-stage-guide.md)
- **Turn your layout into a timed Break the Targets course:** [Build a Custom Break the Targets Stage & Master Classic Mode Plus](custom-target-test-and-classic.md)
- **Full tool-by-tool Stage Builder reference:** [2D & 3D Stage Builder](stage-builder.md)
