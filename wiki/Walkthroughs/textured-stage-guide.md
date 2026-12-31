---
title: How to Make Custom Textured Stages & 3D Material Looks
summary: Complete visual walkthrough to styling 3D stages with built-in MAT swatches, Custom Texture Studio (+ CUSTOM TEX), 2D Flat vs. Replace Shape vs. 3D Faces, Tile Repeat vs. Stretch Fit, Color Tint, and custom stage skies.
order: 65
experimental: true
---

> **Quick Launch:** [Open Settings in Mod Manager (Switch to Experimental)](ssf2mm://open/settings)

Built-in shapes get your layout playable fast — **custom textures and 3D face mapping** are what make a Stage Builder creation look like a genuine handcrafted SSF2 stage! In this walkthrough, you’ll learn how to combine the **8 built-in `MAT` swatches** with the **`+ CUSTOM TEX` Custom Texture Studio** so bricks repeat crisply without stretching, grass tops meet stone walls cleanly on **3D Faces**, and transparent PNG artwork turns into custom stage props with **`REPLACE SHAPE`**.

> **Experimental Feature Note:** Stage Builder’s Custom Texture Studio is part of the **Experimental** update channel. Make sure Mod Manager is switched to **`Experimental (Early test builds)`** under **Settings → `▸ Advanced` → `Update channel`** (see [Experimental Update Channel](experimental-channel.md)).

### What You’ll Build
A richly textured **3D custom stage** combining built-in materials, crisp repeating PNG textures mapped onto targeted 3D faces (`Top Deck`, `Front Only`, `Top + Front`, or `All Faces`), transparent cutout scenery props using **`REPLACE SHAPE`**, and a matching backdrop and atmosphere.

### What You Need
- **Time:** ~8–10 minutes
- **External tools:** **0 external tools** (just any `.png` or `.jpg` image you want to use as a texture — square seamless tiles like `64×64`, `128×128`, or `256×256` look sharpest!)
- **Requirement:** SSF2 Mod Manager on the **Experimental** build channel

---

## Visual Lesson: Stretched vs. Tiled 3D Textures (The #1 Beginner Fix!)

Before you apply your first brick, wood, or stone texture to a wide platform, look at the huge difference one single toggle inside **`+ CUSTOM TEX`** makes:

:::compare Before: UV Fit — Stretch Fit (Blurry / Squished) | After: UV Fit — Tile Repeat (Crisp 1:1 Bricks)
![Stage deck using UV Fit Stretch Fit with a single texture stretched wide across the platform](../_images/w-cmp-tex-stretch.png)
**`UV Fit: Stretch Fit`** stretches one copy of your image across the entire block width — great for a logo or painting, but warped on long floors and walls.
===
![Stage deck using UV Fit Tile Repeat showing crisp repeating bricks across every 3D face](../_images/w-cmp-tex-tile.png)
**`UV Fit: Tile Repeat`** repeats your texture seamlessly at true 1:1 proportions across every 3D face for crisp, authentic stage architecture!
:::

---

## Follow-Along Walkthrough (8 Steps)

:::steps

:::step 1. Open Stage Builder & Load a 3D Stage (or Preset)
![Annotated Stage Builder Presets modal showing 4 Classic Starters and 10 3D Showcase stages](../_images/m-shell-stage-builder-presets.png)

**Do this:** Inside SSF2 Shell (**Options → `STAGE BUILDER`**), make sure **`3D`** is active on the **`2D | 3D`** canvas bar. Load your own stage from **`STAGES`** — or click **`PRESETS`** in the top bar and pick a 3D showcase like *My Battlefield 3D* or *Prism Sanctuary 3D* to practice texturing right away!

**You should see:** Your 3D blocks and platforms appear on the canvas with **`SHAPE`** selected in the bottom dock.

:::stuck Should I start from scratch or remix a Preset?
Remixing a Preset is the fastest way to learn textures — you can click any existing block with **`SEL`** and test custom PNGs on it in seconds without risking your own stage layout!
:::

:::step 2. Base-Style Your Shapes with the 8 Built-In `MAT` Swatches & `COLOR` Wheel
![Selecting built-in MAT swatches on a PLAY Walkable platform in Stage Builder](../_images/w-sb-draw-platform.png)

**Do this:** Pick **`SEL`** on the left tool rail, click a block on your stage, and test the **8 built-in `MAT` swatches** in the bottom `SHAPE` dock: **`Squig`**, **`Grass`**, **`Wood`**, **`Stone`**, **`Metal`**, **`Ice`**, **`Lava`**, and **`Glass`**. Click **`COLOR`** or **`WHEEL`** to shift its palette, and toggle **`Outline: On`** to choose between bold comic borders or sleek realistic edges.

**You should see:** The selected block updates immediately in real time with its new surface pattern, tint, and border style.

:::stuck When should I use built-in MAT vs. custom PNGs?
Use built-in **`MAT`** swatches for secondary blocks and quick prototypes (they share cleanly inside pure-text **`SSF2STAGE1:...`** Share Codes!), and save custom PNGs for hero floors, signature architecture, and cutout props!
:::

:::step 3. Select a Block & Open `+ CUSTOM TEX` (Custom Texture Studio)
![Live Custom Texture Studio modal showing Browse PNG/JPG, 2D FLAT, REPLACE SHAPE, 3D FACES, UV Fit, and Color Tint](../_images/w-sb-custom-tex-modal.png)

**Do this:** With your main stage block or wall selected using **`SEL`**, click the **`+ CUSTOM TEX`** button on the right side of the bottom `SHAPE` dock.

**You should see:** The **`CUSTOM TEXTURE STUDIO`** modal opens showing a live thumbnail box on the top-left, **`+ Browse PNG / JPG...`**, **`Clear Texture`**, the 3 Texture Mode cards (**`2D FLAT`**, **`REPLACE SHAPE`**, **`3D FACES`**), **3D Face Targeting**, **`UV Fit`**, **`Color Tint`**, and **`APPLY & CLOSE`**.

:::stuck Modal says “NEW SHAPES” instead of “SHAPE #N”?
That means no block is currently selected on the canvas! Close the modal, pick **`SEL`** on the left rail, click the exact block you want to texture, and click **`+ CUSTOM TEX`** again — the title will now confirm **`CUSTOM TEXTURE STUDIO — SHAPE #N`**.
:::

:::step 4. Upload Your Texture Image (`+ Browse PNG / JPG...`)
![Custom Texture Studio modal highlighting the + Browse PNG / JPG upload button and thumbnail preview](../_images/w-sb-custom-tex-modal.png)

**Do this:** Click **`+ Browse PNG / JPG...`** inside the modal and choose any `.png` or `.jpg` file on your PC.

**You should see:** Your image thumbnail appears immediately in the preview square, the status line updates to `assets/<yourfile> (Applied to Shape #N!)`, and your texture wraps live onto the block behind the modal! Stage Builder automatically copies the image into your stage’s `assets/` folder when you save.

:::stuck What image sizes work best?
For repeating floors and brick walls, seamless square PNGs (`64×64`, `128×128`, or `256×256`) look ultra-crisp and load instantly. For decorative cutout props (pillars, trees, signs), use a transparent `.png`!
:::

:::step 5. Choose Your Texture Mode (`2D FLAT`, `REPLACE SHAPE`, or `3D FACES`)
![3D Orbit camera rotating around a textured 3D stage to inspect all wrapped faces](../_images/w-sb-orbit-loop.webp)

**Do this:** Click one of the 3 **Texture Mode** cards inside **`CUSTOM TEXTURE STUDIO`**:
- **`2D FLAT`** — Clipped image fill inside the shape / front face (ideal for flat 2D stages or painted wall panels).
- **`REPLACE SHAPE`** — Replaces the visible block with your transparent PNG cutout sprite while keeping your drawn shape as its invisible hitbox! (Amazing for statues, trees, or props on **`BG Scenery`** or **`FG Front Prop`**.)
- **`3D FACES`** — Wraps your texture onto chosen 3D block faces! Pick **`All Faces`**, **`Front Only`**, **`Top Deck`**, or **`Top + Front`** right below the cards.

**You should see:** Selecting **`3D FACES`** reveals the 4 face-targeting pills (`All Faces`, `Front Only`, `Top Deck`, `Top + Front`), letting you put e.g. a grassy top deck on top while keeping stone sides on the front!

:::stuck My transparent PNG prop still shows a solid box behind it!
Make sure you clicked the middle card — **`REPLACE SHAPE`** — instead of `2D FLAT` or `3D FACES`. **`REPLACE SHAPE`** hides the primitive block fill and draws only your transparent PNG cutout!
:::

:::step 6. Flip `UV Fit: Tile Repeat` & Experiment with `Color Tint`
![Crisp tiled brick texture repeating cleanly at 1:1 proportions across 3D faces](../_images/w-cmp-tex-tile.png)

**Do this:** Click **`UV Fit: Stretch Fit`** to toggle it to **`UV Fit: Tile Repeat`** for repeating materials (bricks, stone, wood planks, grass, metal grates) — or keep **`Stretch Fit`** for a single stretched mural or emblem. Want to recolor a single grayscale stone PNG into blue ice, red magma, and golden temple blocks? Click **`Color Tint: OFF`** to switch it **ON**, then tint each block with your bottom-dock **`COLOR`** / **`WHEEL`** swatch! Click **`APPLY & CLOSE`**.

**You should see:** Your texture tiles seamlessly without distortion across every targeted 3D face, and tinting dyes the texture cleanly while preserving every crack and highlight.

:::stuck My uploaded PNG looks too dark or weirdly tinted!
Reopen **`+ CUSTOM TEX`** on that block and check **`Color Tint`** — flip **`Color Tint: OFF`** so your original PNG colors render at 100% accuracy without multiplying against the active bottom-dock swatch.
:::

:::step 7. Pair Your Textures with Matching `SKY BG`, `BGM/FX` & `3D Orbit`
![Annotated Stage Builder studio highlighting SKY BG, BGM/FX, and layer panels](../_images/m-shell-stage-builder.png)

**Do this:** Click **`SKY BG`** on the right panel (or **`SETTINGS`** in the top bar) to pick a sky color, vanilla SSF2 Stage Background, or custom background image/MP4 that complements your textures. Then click **`BGM/FX`** to set Floor FX, Hue, and stage music, and spin the stage with **`3D Orbit`** on the top bar to check every angle for seams.

**You should see:** Your textured 3D platforms pop clearly against the background without fighters blending into visual clutter.

:::stuck Want to add custom video/image backgrounds to regular stages too?
Check out the [Custom Stage Backgrounds & Menu Backgrounds Walkthrough](custom-stage-and-menu-bg.md) to swap any vanilla or expansion stage’s backdrop with `CAM BG` or `FULL STAGE` media!
:::

:::step 8. Playtest Visual Readability (`▶ TEST`) & Export (`✓ SAVE`)
![Live ▶ TEST playtesting on a custom 3D stage with Mario and Sandbag](../_images/w-sb-test-live.png)

**Do this:** Click **`▶ TEST`** on the right panel and fight on your newly textured stage to check contrast, ledge clarity, and platform visibility in real motion. Once you love the look, confirm your stage **`NAME:`** in the top-left bar and click **`✓ SAVE`**!

**You should see:** Your textured stage exports cleanly into `SSF2 Shell\expansions\stages\<StageId>\` with all uploaded images stored inside `assets/` and ready to play on **Stage Select (Page 2+)**.

:::stuck How do I share a stage that uses custom PNG textures with friends?
A **`SHARE`** (`SSF2STAGE1:...`) code shares your full layout, built-in `MAT` styles, and color tints as pure text, while uploaded PNGs live inside `SSF2 Shell\expansions\stages\<StageId>\assets\`. To send friends your custom PNG textures too, package the stage cleanly as an `.ssfe` mod using [Package Your Mod (.ssfe) & Publish to GameBanana](package-and-upload-gamebanana.md)!
:::

:::

---

## Quick Cheat Sheet: Picking the Right Custom Texture Mode

| Mode | What It Does | Best Used For | Recommended `UV Fit` |
| --- | --- | --- | --- |
| **`2D FLAT`** | Clips your image inside the shape / front face | 2D stages, painted banners, flat murals | `Stretch Fit` (art) or `Tile Repeat` (patterns) |
| **`REPLACE SHAPE`** | Draws your transparent PNG cutout while keeping the shape’s hitbox | Custom pillars, statues, trees, floating props (`BG Scenery` / `FG Front Prop`) | `Stretch Fit` |
| **`3D FACES`** | Wraps your texture onto chosen 3D faces (`All Faces`, `Front Only`, `Top Deck`, `Top + Front`) | 3D main islands, brick walls, grass-top / stone-side platforms | `Tile Repeat` |

---

## Where to Go Next
- **Need the basics of drawing, sizing, and playtesting a 3D stage?** [Create Your First 3D Stage in Stage Builder](first-3d-stage.md)
- **Want to make a custom skin for your favorite *fighter* next?** [How to Make a Custom Fighter Skin / Recolor & Share It](custom-fighter-skin.md)
- **Full Stage Builder reference:** [2D & 3D Stage Builder](stage-builder.md)
