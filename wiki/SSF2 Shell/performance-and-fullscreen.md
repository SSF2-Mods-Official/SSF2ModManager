---
title: Performance & GPU Fullscreen Upscaling
summary: Complete guide to crisp, low-lag fullscreen in SSF2 Shell using the native D3D11 RCAS GPU 1x and GPU 2x upscaler inside Options -> Quality -> Advanced Settings, plus always-on performance boosts and F5 FPS counter.
order: 90
---

In vanilla SSF2 Beta, fullscreen relies on legacy Adobe AIR scaling (`Hardware (Speed)` and `Software (Quality)`), which often looks blurry or drops frames on modern 1080p, 1440p, and 4K displays. **SSF2 Shell** keeps both vanilla modes available as fallbacks and adds a native **D3D11 RCAS GPU Fullscreen Upscaler (`GPU 1x` & `GPU 2x`)** plus always-on in-match rendering optimizations.

---

## Part 1: Overview & Complete Visual Breakdown

### Step 1 — Opening `Options → Quality`

From the Main Menu, open **`Options`** → **`Quality`** (**①** below):

![Annotated SSF2 Shell Options screen highlighting Quality in the top row](../_images/m-shell-options.png)

![Annotated Options Quality screen highlighting the ADVANCED SETTINGS button at the bottom](../_images/m-shell-quality.png)

Notice that **`Fullscreen Quality`** lives inside **`ADVANCED SETTINGS`** (**①** above) — click **`ADVANCED SETTINGS`** to open the fullscreen upscaler controls!

---

### Step 2 — Inside `Quality → ADVANCED SETTINGS`

![Annotated Quality Advanced Settings screen showing the Fullscreen Quality dropdown with Hardware, Software, GPU 1x (Speed), and GPU 2x (Quality)](../_images/m-shell-quality-advanced.png)

#### All 4 `Fullscreen Quality` Modes Compared

| Option in `Fullscreen Quality` | Source | How It Works | Best For |
| --- | --- | --- | --- |
| **`Hardware (Speed)`** | Vanilla SSF2 | Legacy Adobe AIR hardware fullscreen. | Fallback if GPU upscaling has issues on an older driver. |
| **`Software (Quality)`** | Vanilla SSF2 | Legacy Adobe AIR software fullscreen. | Compatibility fallback. |
| **`GPU 1x (Speed)`** | **SSF2 Shell** | Renders at native SSF2 resolution (`640×360`) and upscales sharply on your GPU with **D3D11 + RCAS** sharpening. | **Maximum FPS** on laptops, older PCs, or integrated GPUs *(auto-selected on low-power iGPUs)*. |
| **`GPU 2x (Quality)`** | **SSF2 Shell** | Renders at 2× resolution (`1280×720`) and upscales cleanly on your GPU with **D3D11 + RCAS**. | **Sharpest visuals with minimal lag** on modern/dedicated GPUs *(default on dedicated GPUs)*. |

---

### Always-On In-Match Performance Boosts & `F5` FPS Counter

Even when playing **Windowed**, SSF2 Shell’s built-in **`PERFORMANCE & GPU UPSCALER`** module (on by default in **Options → `MOD MENU` → `TURN MODS ON/OFF`**) speeds up gameplay without altering physics or hitboxes:
- **Cached fighter shadows** — Eliminates redundant per-frame vector redraws during 4-player chaos.
- **Static stage background caching** — Keeps detailed vanilla and expansion stages running smoothly at full speed.
- **Live FPS Counter (`F5`):** Press **`F5`** anytime inside SSF2 Shell to toggle the on-screen FPS readout!

---

## Part 2: Step-by-Step How-To Guides

### How Do I Turn On Crisp GPU Fullscreen Upscaling?

1. Inside SSF2 Shell, open **Options → `Quality`**.
2. Click **`ADVANCED SETTINGS`** (**①** in the Quality screenshot above).
3. Open the **`Fullscreen Quality`** dropdown and pick **`GPU 2x (Quality)`** (sharpest) or **`GPU 1x (Speed)`** (maximum FPS on laptops/integrated GPUs).

![Step guide highlighting choosing GPU 2x (Quality) or GPU 1x (Speed) inside Quality Advanced Settings](../_images/m-step-gpu-fullscreen.png)

4. Exit Options and press **`Ctrl + F`** (or click the window’s **Maximize** button) to enter GPU fullscreen!
6. Press **`ESC`** or **`Ctrl + F`** anytime to exit fullscreen cleanly back to your exact previous window size and position!

---

### How Do I Make SSF2 Shell Always Launch Directly into Fullscreen?

1. Open **Mod Manager** and click **`Configure`** on the Home screen.
2. Check **`Fullscreen`** on the bottom bar of Configure.
3. Check **`Remember`** beside it if you want the main **`Play`** button on Home to always launch straight into fullscreen.
4. Click **`Save & Close`** (or **`Launch`**)!

---

### How Do I Check My Frame Rate (FPS) While Playing?

1. While inside SSF2 Shell (menu or mid-match), press **`F5`** on your keyboard.
2. Your live FPS counter appears in the corner — press **`F5`** again to hide it.

:::details Troubleshooting Performance & Fullscreen

- **Pressing `Ctrl + F` gives a black screen or flickers on an older GPU:** Open **Options → `Quality` → `ADVANCED SETTINGS` → `Fullscreen Quality`** and try **`GPU 1x (Speed)`** first, or switch back to vanilla **`Hardware (Speed)`**. You can also toggle **`PERFORMANCE & GPU UPSCALER`** off inside **Options → `MOD MENU` → `TURN MODS ON/OFF`** to test.
- **My window size got weird after exiting fullscreen:** Always exit fullscreen with **`ESC`** or **`Ctrl + F`** so SSF2 Shell restores your exact pre-fullscreen window bounds cleanly.
- **Matches still feel sluggish on a low-end laptop:** Switch **`Fullscreen Quality`** to **`GPU 1x (Speed)`**, lower vanilla **Quality** in **Options → `Quality`**, and disable **Auto-Record Matches** under **Options → `MOD MENU` → `MATCH RECORDINGS`** if it’s enabled.

:::
