---
title: Performance & GPU Fullscreen Upscaling
summary: Get crisp, low-lag fullscreen with SSF2 Shell's native D3D11 GPU 1x and GPU 2x upscaler plus always-on in-match performance boosts.
order: 90
---

Vanilla SSF2 Beta’s fullscreen options (`Hardware (Speed)` and `Software (Quality)`) rely on legacy Adobe AIR scaling, which can look blurry or lag on high-resolution monitors. **SSF2 Shell** leaves both vanilla modes intact and adds a native **D3D11 RCAS GPU Fullscreen Upscaler** plus always-on in-match rendering optimizations.

## Quick Start: Turning On GPU Fullscreen

1. Inside SSF2 Shell, open **Options → Quality**.
2. Find the **`Fullscreen Quality`** dropdown and choose one of SSF2 Shell’s GPU modes:
   - **`GPU 1x (Speed)`** — Renders at SSF2’s native resolution (`640×360`) and upscales sharply on your GPU with RCAS sharpening. Best for laptops, older PCs, or integrated GPUs.
   - **`GPU 2x (Quality)`** — Renders at 2× resolution (`1280×720`) and upscales on your GPU for the sharpest look. Best for modern/dedicated GPUs.
3. Press **`Ctrl + F`** (or click the window’s **Maximize** button) to enter fullscreen.
4. Press **`ESC`** or **`Ctrl + F`** anytime to exit fullscreen cleanly back to your exact saved windowed size and position!

---

## Fullscreen Quality Options Compared

| Option in `Options → Quality` | Source | How it works | Recommended for |
| --- | --- | --- | --- |
| **`Hardware (Speed)`** | Vanilla SSF2 | Standard Adobe AIR hardware fullscreen. | Compatibility fallback if GPU modes don’t work on your system. |
| **`Software (Quality)`** | Vanilla SSF2 | Standard Adobe AIR software fullscreen. | Compatibility fallback. |
| **`GPU 1x (Speed)`** | **SSF2 Shell** | Native D3D11 + RCAS GPU upscaling from 1× render resolution. | Maximum FPS / low-power integrated GPUs (auto-selected on low-power iGPUs). |
| **`GPU 2x (Quality)`** | **SSF2 Shell** | Native D3D11 + RCAS GPU upscaling from 2× render resolution. | Sharpest visuals with minimal lag (default on dedicated/modern GPUs). |

> **Tip:** Want SSF2 Shell to boot straight into fullscreen automatically? Check **`Fullscreen`** on the bottom bar of [Configure](configure.md) (and check **`Remember`** if you want `Play` to always start fullscreen).

---

## Always-On In-Match Performance Boosts

Even when playing **Windowed**, SSF2 Shell applies under-the-hood rendering optimizations during matches:
- **Cached fighter shadows** — Reduces repeated per-frame vector redraw work when multiple fighters are on screen.
- **Static stage background caching** — Keeps complex vanilla and expansion stages running smoothly without altering gameplay physics or hitboxes.

:::details Troubleshooting Fullscreen & Performance

- **Pressing `Ctrl + F` or Maximize gives a black screen or flickers on an older GPU:** Open **Options → Quality → Fullscreen Quality** and try **`GPU 1x (Speed)`** first, or switch back to vanilla **`Hardware (Speed)`**.
- **My window shrank or moved weirdly after fullscreen:** Make sure you exit fullscreen with **`ESC`** or **`Ctrl + F`** so SSF2 Shell restores your exact pre-fullscreen window size and coordinates.
- **How do I check my FPS in-game?** Press **`F5`** to toggle the FPS counter overlay.

:::
