---
title: Performance & GPU Fullscreen Upscaling
summary: Follow-along walkthrough and reference to crisp, low-lag fullscreen in SSF2 Shell using the native D3D11 RCAS GPU 1x and GPU 2x upscaler inside Options -> Quality -> Advanced Settings, plus always-on performance boosts and F5 FPS counter.
order: 90
---

In vanilla SSF2 Beta, fullscreen relies on legacy Adobe AIR scaling (`Hardware (Speed)` and `Software (Quality)`), which often looks blurry or drops frames on modern 1080p, 1440p, and 4K displays. **SSF2 Shell** keeps both vanilla modes available as fallbacks and adds a native **D3D11 RCAS GPU Fullscreen Upscaler (`GPU 1x` & `GPU 2x`)** inside **`Options → Quality → ADVANCED SETTINGS`** plus always-on in-match rendering optimizations and a live **`F5`** FPS counter.

---

## Step-by-Step Guide

:::steps

:::step 1. Open `Options → Quality` Inside SSF2 Shell
![Annotated SSF2 Shell Options screen highlighting Quality in the top row](../_images/m-shell-options.png)

**Do this:** From the SSF2 Shell Main Menu, click **`Options`** → **`Quality`** (**①** on the top row).

**You should see:** The vanilla **Quality** screen opens with a highlighted **`ADVANCED SETTINGS`** button along the bottom.

:::stuck Why don’t I see GPU 1x or GPU 2x on the first Quality screen?
**`Fullscreen Quality`** lives one level deeper inside **`ADVANCED SETTINGS`** — Step 2 takes you straight there!
:::

:::step 2. Click `ADVANCED SETTINGS` at the Bottom of Quality
![Annotated Options Quality screen highlighting the ADVANCED SETTINGS button at the bottom](../_images/m-shell-quality.png)

**Do this:** Click **`ADVANCED SETTINGS`** (**①**) near the bottom of the **Quality** screen.

**You should see:** The **Quality Advanced Settings** panel opens displaying the **`Fullscreen Quality`** dropdown with all 4 modes: `Hardware (Speed)`, `Software (Quality)`, `GPU 1x (Speed)`, and `GPU 2x (Quality)`.

:::stuck Can I also verify the GPU Upscaler module is turned ON?
It’s enabled by default — you can double-check anytime under **Options → `MOD MENU` → `TURN MODS ON/OFF`** (`PERFORMANCE & GPU UPSCALER: ON`).
:::

:::step 3. Pick `GPU 2x (Quality)` or `GPU 1x (Speed)`
![Step guide highlighting choosing GPU 2x (Quality) or GPU 1x (Speed) inside Quality Advanced Settings](../_images/m-step-gpu-fullscreen.png)

**Do this:** Open the **`Fullscreen Quality`** dropdown and choose:
- **`GPU 2x (Quality)`** — Sharpest 1280×720 internal render + D3D11 RCAS sharpening for modern/dedicated GPUs on 1080p/1440p/4K monitors.
- **`GPU 1x (Speed)`** — Crisp 640×360 native render + D3D11 RCAS sharpening for **maximum 60 FPS** on laptops, older PCs, or integrated GPUs!

**You should see:** Your chosen GPU upscaling mode saves cleanly for every fullscreen session!

:::stuck Pressing Ctrl + F causes flicker or a black screen on an older graphics driver?
Switch **`Fullscreen Quality`** to **`GPU 1x (Speed)`** first, or fall back cleanly to vanilla **`Hardware (Speed)`** right inside this same dropdown!
:::

:::step 4. Toggle Crisp GPU Fullscreen (`Ctrl + F`) & Live FPS Counter (`F5`)
![Annotated Quality Advanced Settings screen showing the Fullscreen Quality dropdown](../_images/m-shell-quality-advanced.png)

**Do this:** Exit Options and press **`Ctrl + F`** (or click the window’s Maximize button) to jump into crisp GPU fullscreen! Press **`F5`** anytime in menus or mid-match to toggle the live FPS counter, and press **`ESC`** or **`Ctrl + F`** to return cleanly to your exact previous window size and position!

**You should see:** Razor-sharp sprites and HUD text filling your monitor with smooth 60 FPS gameplay and zero blurry scaling!

:::stuck Want SSF2 Shell to boot directly into Fullscreen every time?
Open Mod Manager’s **[Configure](configure.md)** screen, check **`Fullscreen`** (and **`Remember`** on the bottom bar if you want the Home **`Play`** button to always launch fullscreen), and click **`Save & Close`**!
:::

:::

:::compare GPU 1x (Speed) — Laptops & Max 60 FPS | GPU 2x (Quality) — Crisp 1080p / 4K Visuals
![Quality Advanced Settings dropdown highlighting GPU 1x (Speed)](../_images/w-cmp-gpu-std.png)
Renders at native `640×360` and upscales sharply with D3D11 RCAS — ideal for integrated GPUs, laptops, and 4-player chaos at rock-solid 60 FPS!
===
![Quality Advanced Settings dropdown highlighting GPU 2x (Quality)](../_images/w-cmp-gpu-2x.png)
Renders at `1280×720` (2×) with D3D11 RCAS sharpening — razor-sharp vectors, portraits, and HUD edges on modern 1080p, 1440p, and 4K displays!
:::

---

## Complete Visual Reference

### All 4 `Fullscreen Quality` Modes (`Options → Quality → ADVANCED SETTINGS`)

| Option in `Fullscreen Quality` | Source | How It Works | Best For |
| --- | --- | --- | --- |
| **`Hardware (Speed)`** | Vanilla SSF2 | Legacy Adobe AIR hardware fullscreen. | Fallback if GPU upscaling has issues on an older driver. |
| **`Software (Quality)`** | Vanilla SSF2 | Legacy Adobe AIR software fullscreen. | Compatibility fallback. |
| **`GPU 1x (Speed)`** | **SSF2 Shell** | Renders at native SSF2 resolution (`640×360`) and upscales sharply on your GPU with **D3D11 + RCAS** sharpening. | **Maximum FPS** on laptops, older PCs, or integrated GPUs *(auto-selected on low-power iGPUs)*. |
| **`GPU 2x (Quality)`** | **SSF2 Shell** | Renders at 2× resolution (`1280×720`) and upscales cleanly on your GPU with **D3D11 + RCAS**. | **Sharpest visuals with minimal lag** on modern/dedicated GPUs *(default on dedicated GPUs)*. |

### Always-On In-Match Performance Boosts & `F5` FPS Counter
Even when playing **Windowed**, SSF2 Shell’s built-in **`PERFORMANCE & GPU UPSCALER`** module (enabled by default under **Options → `MOD MENU` → `TURN MODS ON/OFF`**) accelerates gameplay without altering physics or hitboxes:
- **Cached fighter shadows** — Eliminates redundant per-frame vector redraws during 4-player matches.
- **Static stage background caching** — Keeps detailed vanilla and expansion stages running smoothly at full speed.
- **Live FPS Counter (`F5`):** Press **`F5`** anytime inside SSF2 Shell to toggle the on-screen FPS readout!

---

## More How-To Guides

### Always Launch Directly Into Fullscreen
1. Open **Mod Manager → [Configure](configure.md)**.
2. Check **`Fullscreen`** on the bottom bar (plus **`Remember`** if you want the Home **`Play`** button to keep launching fullscreen).
3. Click **`Save & Close`** (or **`Launch`**)!

### Full Optimization Bundle
- Want to dial in **Controls**, **GPU Fullscreen**, **MP4 Match Recording**, and **Vault Replays** all at once? Follow [Perfect Your Setup: Controls, Crisp GPU Fullscreen & Auto-Recording](perfect-setup-and-recording.md).

:::details Troubleshooting Performance & Fullscreen

- **Pressing `Ctrl + F` gives a black screen or flickers on an older GPU:** Open **Options → `Quality` → `ADVANCED SETTINGS` → `Fullscreen Quality`** and try **`GPU 1x (Speed)`** first, or switch back to vanilla **`Hardware (Speed)`**. You can also toggle **`PERFORMANCE & GPU UPSCALER`** off inside **Options → `MOD MENU` → `TURN MODS ON/OFF`** to test.
- **My window size got weird after exiting fullscreen:** Always exit fullscreen with **`ESC`** or **`Ctrl + F`** so SSF2 Shell restores your exact pre-fullscreen window bounds cleanly.
- **Matches still feel sluggish on a low-end laptop:** Switch **`Fullscreen Quality`** to **`GPU 1x (Speed)`**, lower vanilla **Quality** in **Options → `Quality`**, and disable **Auto-Record Matches** under **Options → `MOD MENU` → `MATCH RECORDINGS`** if it’s enabled.

:::
