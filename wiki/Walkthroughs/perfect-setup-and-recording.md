---
title: "Pro Setup: Profiles, Rumble, GPU Fullscreen & Auto-Recording Clips"
summary: Follow-along beginner walkthrough to create reusable nametag control profiles with Auto-Tag and Rumble, enable crisp D3D11 GPU fullscreen, auto-record MP4 clips without OBS, browse Vault replays, and skip menus with Configure.
order: 40
---

> **Quick Launch:** [Open Configure in Mod Manager](ssf2mm://open/configure) · [Open Settings in Mod Manager](ssf2mm://open/settings)

### What You'll Build
A tournament-ready **SSF2 Shell** setup from zero to pro: your own saved keyboard or controller **Nametag Profile** with **Auto-Tag** and knockback-scaled **Controller Rumble**, razor-sharp **D3D11 RCAS GPU Fullscreen**, automatic zero-OBS **`.mp4`** match recording (plus instant manual **`Ctrl + Shift + R`** combo clips), and a one-click **Configure** preset that skips straight past menus!

### What You Need
- **Time:** ~5 minutes
- **External tools:** **0** (no OBS, no third-party capture cards, no external button remappers!)
- **Optional hardware:** Plug in your Xbox / XInput / vibration-capable USB controller *before* launching SSF2 Shell if you want **Controller Rumble**.

---

## Step-by-Step Follow-Along

:::steps
:::step 1. Create a Reusable Control Profile & Turn On Rumble
![Step guide highlighting Device, Profiles dropdown, Tap Jump / Rumble toggles, Assign All, and Auto-Tag: ON/OFF](../_images/m-step-controls-profile.png)
**Do this:** In **SSF2 Shell**, open **Options → `Controls`**. Pick your slot (`P1`) and input device (**`Keyboard`** or your plugged-in controller), open the **`Profiles`** dropdown to create a named profile (e.g., `ALEX`), bind your keys/buttons (or click **`Assign All`**), set **Tap Jump / Auto-Dash / D-Tap Dash**, check **`Rumble`** (shown for controllers), and flip **`Auto-Tag`** to **`ON`**.
**You should see:** Your bindings and toggles save permanently inside `SSF2 Shell\expansions\user\` — and with **`Auto-Tag: ON`**, your nametag and controls automatically stamp onto your player card every time you enter Character Select!
:::stuck Stuck on this step?
Controller isn't vibrating with **`Rumble`** checked? Make sure your gamepad was plugged in before starting SSF2 Shell, supports Windows XInput/rumble, and that **`CONTROLLER RUMBLE`** is **`ON`** inside **Options → `MOD MENU` → `TURN MODS ON/OFF`** (note: keyboard mode never shows the Rumble checkbox).
:::
:::step 2. Switch Profiles Anytime on Character Select
![Annotated Character Select Screen highlighting the Nametag pencil icon on P1's card](../_images/m-shell-css.png)
**Do this:** On **Character Select**, click the small **pencil icon** at the bottom-left corner of any player card (`P1–P4`) and pick any saved nametag from the popup list.
**You should see:** That port instantly loads that player's saved bindings, Tap Jump, Auto-Dash, D-Tap Dash, and Rumble settings — even if they sit on `P2`, `P3`, or `P4`!
:::stuck Stuck on this step?
Sharing one PC locally with friends and don't want your tag auto-applied every session? Switch **`Auto-Tag`** to **`OFF`** in **Options → `Controls`** so each player picks their own tag via the pencil icon.
:::
:::step 3. Open `Options → Quality → ADVANCED SETTINGS`
![Annotated Options Quality screen highlighting the ADVANCED SETTINGS button at the bottom](../_images/m-shell-quality.png)
**Do this:** From the Main Menu, open **Options → `Quality`**, then click the **`ADVANCED SETTINGS`** button at the bottom of the screen.
**You should see:** The **Quality Advanced Settings** panel opens showing the **`Fullscreen Quality`** dropdown.
:::stuck Stuck on this step?
Looking for **`Fullscreen Quality`** on the first Quality page? It always lives one level inside **`Options → Quality → ADVANCED SETTINGS`**!
:::
:::step 4. Enable `GPU 2x (Quality)` or `GPU 1x (Speed)` & Test Fullscreen
![Step guide highlighting choosing GPU 2x (Quality) or GPU 1x (Speed) inside Quality Advanced Settings](../_images/m-step-gpu-fullscreen.png)
**Do this:** Open **`Fullscreen Quality`** and choose **`GPU 2x (Quality)`** (sharpest 1280×720 D3D11 + RCAS upscaling on modern/dedicated GPUs) or **`GPU 1x (Speed)`** (maximum 60 FPS on laptops/integrated GPUs). Exit Options, press **`Ctrl + F`** to enter fullscreen, and press **`F5`** anytime to toggle the live FPS counter!
**You should see:** Crisp, low-lag fullscreen — and pressing **`ESC`** or **`Ctrl + F`** exits cleanly right back to your exact previous window size and position!
:::stuck Stuck on this step?
Seeing flicker or a black screen on an older graphics driver? Switch **`Fullscreen Quality`** to **`GPU 1x (Speed)`** first, or fall back to vanilla **`Hardware (Speed)`** in the same dropdown.
:::
:::step 5. Turn On Zero-OBS Auto-Recording for Matches
![Step guide highlighting AUTO-RECORD MATCHES ON, RECORDING QUALITY, MAX RECORDINGS KEPT, and OPEN RECORDINGS FOLDER](../_images/m-step-record-setup.png)
**Do this:** Open **Options → `MOD MENU` → `MATCH RECORDINGS`** *(Mod Menu opens only from **Options**, never `F1`!)*. Switch **`AUTO-RECORD MATCHES`** to **`ON`**, pick **`RECORDING QUALITY`** (**`DISCORD`** for compact uploads, **`HIGH`** for balanced clips, or **`MAX (NATIVE)`** for YouTube editing), and set **`MAX RECORDINGS KEPT`** (e.g., `10` for automatic rolling cleanup).
**You should see:** Every Versus and Solo match now records automatically to a real **`.mp4`** video + generated 4K thumbnail in **`Documents\SSF2 Recordings\`** as soon as the match finishes!
:::stuck Stuck on this step?
Played Training Mode and didn't get a video? Auto-Record intentionally skips **Training Mode** and **Attract Mode** demos so your drive doesn't fill with hour-long labbing files — use Step 6 to capture Training combos!
:::
:::step 6. Manually Record Training Combos (`Ctrl+Shift+R`) & Cycle Quality (`Ctrl+Shift+Q`)
![Annotated Match Recordings screen showing OPEN RECORDINGS FOLDER and Ctrl+Shift+R / Ctrl+Shift+Q shortcuts](../_images/m-shell-recordings.png)
**Do this:** Inside **Training Mode**, a match, or menus, press **`Ctrl + Shift + R`** to start recording, pull off your combo, and press **`Ctrl + Shift + R`** again to stop and save. Anytime you want to change bitrate on the fly, press **`Ctrl + Shift + Q`** to cycle **`Discord`** → **`High`** → **`Max`** live! Click **`OPEN RECORDINGS FOLDER`** to jump straight to **`Documents\SSF2 Recordings\`**.
**You should see:** An on-screen confirmation banner whenever you cycle quality, and your clip saved as `Manual ...mp4` *(manual recordings are **never** deleted by auto-pruning!)*.
:::stuck Stuck on this step?
Discord saying your clip is over the file size limit? Press **`Ctrl + Shift + Q`** until the banner reads **`Discord`** before recording your next clip!
:::
:::step 7. Browse Saved `.ssfrec` Input Replays in Vault & Export to MP4
![Step guide highlighting Choose Replay previewing, Manage Folders, Rename, Remove, and Filter](../_images/m-step-replay-manage.png)
**Do this:** From the Main Menu, click **Vault → `LOAD REPLAY`** to open the upgraded **Vault Replay Browser**. Hover any row to preview its stage thumbnail live, use **`Filter`**, **`Rename`**, **`Manage Folders`**, or multi-select **`Remove`**, and click any replay to watch. *(Want to convert a `.ssfrec` replay into a permanent YouTube/Discord `.mp4` that never desyncs after mod updates? Start playing the replay and press **`Ctrl + Shift + R`**!)*
**You should see:** Smooth crash-safe replay browsing that returns you right back to the Replay Browser when a replay ends.
:::stuck Stuck on this step?
Worried an old `.ssfrec` replay referencing an uninstalled stage will crash the game? SSF2 Shell automatically falls back missing stages to **Battlefield** and cleans empty slots safely.
:::
:::step 8. Skip Menus & Auto-Launch Fullscreen With Configure
![Annotated Configure bottom section showing P1-P4 rows, shared Tag column, Remember, Fullscreen, and Launch controls](../_images/m-mm-configure-players.png)
**Do this:** Back in **Mod Manager**, click **`Configure`** on the Home screen. Choose your favorite **`Starting menu`** (like **`Training`** or **`Versus`**), pick your synced nametag in the shared **`Tag`** column, check **`Fullscreen`** (and **`Load match immediately`** if you want to skip straight past CSS/SSS), and check **`Remember`** if you want Home's **`Play`** button to reuse this preset every launch. Click **`Launch`** (or **`Save & Close`**)!
**You should see:** Clicking **`Play`** now boots SSF2 Shell straight into your exact fullscreen preset with your nametag already equipped!
:::stuck Stuck on this step?
Want Home's **`Play`** button to boot to the normal Title Screen again? Open **`Configure`**, **uncheck `Remember`**, and click **`Save & Close`**.
:::
:::

---

## Visual Comparison: `GPU 1x (Speed)` vs. `GPU 2x (Quality)`

:::compare GPU 1x (Speed) — Max 60 FPS for Laptops & iGPUs | GPU 2x (Quality) — Razor-Sharp 1080p/4K Upscaling
![Quality Advanced Settings highlighting GPU 1x (Speed) mode](../_images/w-cmp-gpu-std.png)
Renders at native `640×360` with fast D3D11 + RCAS sharpening — ideal for laptops, integrated graphics, and 4-player chaos.
===
![Quality Advanced Settings highlighting GPU 2x (Quality) mode](../_images/w-cmp-gpu-2x.png)
Renders at crisp `1280×720` (2×) with D3D11 + RCAS upscaling — the default best-looking choice on modern dedicated GPUs.
:::

---

## Essential Pro Shortcuts Cheat Sheet

| Shortcut | Where | What It Does |
| --- | --- | --- |
| **`Ctrl + F`** / **`ESC`** | Anywhere in SSF2 Shell | Toggle **GPU Fullscreen** / cleanly return to windowed size. |
| **`F5`** | Anywhere in SSF2 Shell | Toggle the live on-screen **FPS counter**. |
| **`Ctrl + Shift + R`** | Anywhere in SSF2 Shell | Manually start or stop **MP4 Match Recording** (works in Training!). |
| **`Ctrl + Shift + Q`** | Anywhere in SSF2 Shell | Cycle recording quality (**`Discord`** → **`High`** → **`Max`**) live. |
| **`F3`** / **`Ctrl + Shift + M`** | Anywhere in SSF2 Shell | Open **My Jukebox** / instant-mute Jukebox music. |

### Where to Go Next
- Want to expand your roster with stages & buddies from **Rivals of Aether**, **Crusade**, and **SSF2 v0.9b**? Follow [Cross-Game Roster: Port RoA Stages & Buddies, Crusade Stages & v0.9b Mods](port-roa-crusade-09b.md).
- Need full reference docs? See [Controller Profiles, Nametags & Rumble](controls-nametags-rumble.md), [Performance & GPU Fullscreen](performance-and-fullscreen.md), [Match Recording (MP4)](match-recording.md), [Vault Replay Browser](vault-replays.md), and [Configure](configure.md).
