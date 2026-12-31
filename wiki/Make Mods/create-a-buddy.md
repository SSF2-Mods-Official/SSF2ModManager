---
title: Create a Buddy
summary: Complete guide to creating your own custom companion Buddy — scaffolding icon.png, all 8 animation sprite strips, 3 template MP3 sounds, and buddy.json, then equipping and sharing it.
order: 35
---

> **Quick Launch:** [Open Make Mods in Mod Manager](ssf2mm://open/make-mods)

**Create a buddy** lets anyone with basic pixel art or PNG sprites build a fully animated companion Buddy for **SSF2 Shell** — **no Flash or ActionScript coding required!** Mod Manager scaffolds a ready-to-edit buddy folder with `icon.png`, all 8 horizontal animation sprite strips, 3 template `.mp3` sound effects, and a clean `buddy.json` config file. *(Buddies are purely visual companions and never interfere with hitboxes or gameplay.)*

- **What You Need:** ~15–20 minutes, **0 Flash / 0 coding tools**, any free image editor (*Aseprite*, *Paint.NET*, *GIMP*, *Photopea*, or *Photoshop*), and **Notepad** (or VS Code) if you adjust sprite sizes in `buddy.json`.

---

## Step-by-Step Guide

:::steps
:::step 1. Open Make Mods → Create a buddy
![Annotated Make Mods top section showing CREATE tools including Create a buddy](../_images/m-mm-make-top.png)

**Do this:** In **Mod Manager**, click **`Make Mods`** on the sidebar (or click the **Quick Launch** button above), then under **`CREATE`** click **`Create a buddy`**.

**You should see:** The **`Create a buddy`** setup screen opens with fields for Base Buddy, Display Name, Internal ID, Creator Name, and Movement Mode.

:::stuck Stuck on this step?
Don’t see `Create a buddy`? Make sure you clicked **`Make Mods`** (not `Download Mods` or `Manage Mods`) and look under **`CREATE`** near the top. If you want ready-made *Rivals of Aether* Workshop buddies instead of building your own, see [In-Game Buddies](buddies.md).
:::
:::step 2. Name Your Buddy, Pick a Movement Mode & Click Create buddy
![Annotated Create a buddy screen showing Base Buddy template, Display Name, Internal ID, Creator Name, Movement Mode, and Create buddy button](../_images/m-mm-make-create-buddy.png)

**Do this:** Fill in your Buddy’s template, name, creator, and movement mode, then click **`Create buddy`**:
1. In **`Buddy to base yours on`** (**①**), pick the clean starter template *(or clone any already-installed buddy as a starting point)*.
2. Type your **`Display name`** (**②**, e.g., `Pixel Cat`) — Mod Manager automatically generates a safe **`Internal ID`** folder name (`expansions/buddies/<Internal_ID>/`).
3. Type your handle in **`Creator name`** (**③**) so your credits are written straight into `buddy.json`.
4. Pick your **`Movement mode`** (**④**): **`ground`** (walks/hops on platforms), **`float`** (flies behind your fighter anywhere), or **`background`** (animates in the stage backdrop).
5. Click **`Create buddy`** (**⑤**).

**You should see:** Mod Manager scaffolds the complete buddy folder inside `<SSF2 Shell>\expansions\buddies\<Internal_ID>\` and opens it automatically in Windows File Explorer!

:::stuck Stuck on this step?
Keep **`Internal ID`** to letters, numbers, and underscores with no spaces. If File Explorer didn’t jump to the front, check your taskbar or open **Manage Mods → `Buddies` → `Open folder`**.
:::
:::step 3. Understand Horizontal Sprite Strips & buddy.json
![Visual buddy.json sprite strip diagram explaining 4-frame 128x32 strips, fw and fh frame dimensions, ox and oy feet anchor on the stage floor, ticks speed bar, and ground/float/background modes](../_images/w-buddy-strip-diagram.png)

**Do this:** Open your new buddy’s **`sprites/`** folder and match the template PNGs to the diagram above before editing:
- Each animation is a single **horizontal PNG strip** with frames lined up side-by-side (for example, 4 frames of `32×32` pixels = a `128×32` PNG).
- **`fw` / `fh`** = width & height of **one single frame** in pixels.
- **`ox` / `oy`** = anchor/feet point inside one frame (`ox: 16` = horizontal center, `oy: 28` = near bottom feet so a `ground` buddy stands cleanly on the floor!).
- **`ticks`** = playback speed (**lower = faster**, **higher = slower**).

**You should see:** Eight template strips inside `sprites/` (`idle`, `run`, `taunt`, `wait`, `turn`, `ledge`, `happy`, `sad`), one `32×32` `icon.png` in the root folder, and three template MP3s in `sounds/`.

:::stuck Stuck on this step?
Don’t want to draw all 8 animations right away? Start by replacing just **`icon.png`**, **`idle`**, and **`run`** — keep the other template strips (or reuse your `idle` strip for `wait`/`turn`) and upgrade them later!
:::
:::step 4. Replace Art/Sounds, Tune buddy.json & Confirm Enabled
![Annotated Manage Mods Home screen showing the Buddies category tile](../_images/m-mm-manage-home.png)

**Do this:** Swap in your custom art and optional sounds, tune `buddy.json` if needed, and verify **`Enabled`** in **Manage Mods → `Buddies`**:
1. Open **`icon.png`** (`32×32`) and the PNG strips in **`sprites/`** in *Aseprite*, *Paint.NET*, *GIMP*, *Photopea*, or *Photoshop* and save your custom artwork over them.
2. *(Optional)* Replace **`sounds/intro.mp3`**, **`happy.mp3`**, and **`sad.mp3`** with short 1–2 second MP3 clips.
3. Open **`buddy.json`** in Notepad and update `frames`, `end`, `fw`, `fh`, `ox`, `oy`, `ticks`, or `scale` if your sprites differ from the template.
4. Open **Manage Mods → `Buddies`** in Mod Manager and confirm your new Buddy is checked **`Enabled`**.

**You should see:** Your Buddy card appears under **Manage Mods → `Buddies`** with **`Enabled`** checked.

:::stuck Stuck on this step?
If your Buddy disappears after editing `buddy.json`, check for a missing comma or extra trailing comma in JSON, and verify every `"file"` path matches the exact filename inside `sprites/` or `sounds/`.
:::
:::step 5. Launch SSF2 Shell & Click the Round `+` Buddy Button on CSS
![Annotated Character Select Screen highlighting the round + Buddy button in the bottom-right corner of P1's card](../_images/m-shell-css.png)

**Do this:** Click **`Home`** → **`Play`** in Mod Manager, go to **Versus** or **Training** → **Character Select**, and click the round **`+`** button at the bottom-right corner of your **Human (`HMN`)** player card (**③** above) — or move your CSS hand over **`+`** and press Attack.

**You should see:** The **3×2 Buddy Picker Grid** pops open right over your player card!

:::stuck Stuck on this step?
Don’t see the round **`+`** button? Check three things: (1) only **Human (`HMN`)** cards show it (not CPU slots), (2) your Buddy is checked **`Enabled`** in **Manage Mods → `Buddies`**, and (3) inside SSF2 Shell, **Options → `MOD MENU` → `TURN MODS ON/OFF` → `ROA BUDDIES`** is **`ON`**.
:::
:::step 6. Pick Your New Buddy From the 3×2 Buddy Grid
![Annotated 3x2 Buddy Picker grid on Character Select showing custom buddies ready to equip](../_images/m-shell-buddy-picker.png)

**Do this:** Click your new Buddy’s `32×32` **`icon.png`** tile inside the **3×2 Buddy Grid** (**②** above). If you have more than 5 buddies installed, click the page arrows/dots (**③**) to flip pages.

**You should see:** Your Buddy’s icon locks onto your player card so it is equipped for the upcoming match!

:::stuck Stuck on this step?
Still seeing the old template icon? Confirm you overwrote `icon.png` inside `<SSF2 Shell>\expansions\buddies\<Internal_ID>\`, then close and relaunch SSF2 Shell so it reloads the PNG.
:::
:::step 7. Playtest Your Buddy’s Reactions Live in a Match
![Step guide highlighting picking a buddy inside the 3x2 Buddy Picker grid and equipping it for matches](../_images/m-step-buddy-equip.png)

**Do this:** Pick any fighter and stage and start a quick **Training** or **Versus** match. Run across the stage, taunt, grab the ledge, and KO the CPU to verify every animation strip and sound clip live!

**You should see:** Your Buddy spawns beside your fighter, plays `intro.mp3`, follows you according to your movement mode, and switches animations cleanly on taunts, hits, and KOs.

:::stuck Stuck on this step?
Buddy floating above or sinking through the floor? Adjust **`oy`** in `buddy.json` (higher `oy` lifts the sprite up; lower `oy` drops it down). Frames slicing in half? Confirm `total image width ÷ frames = fw` exactly!
:::
:::step 8. Package Your Finished Buddy as a One-Click `.ssfe`
![Step guide highlighting checking local mods and clicking Package to export an FLA-free .ssfe](../_images/m-step-package-ssfe.png)

**Do this:** Open **Make Mods → `Edit mod info`** to confirm your title/credits, then open **Make Mods → `Package a mod to share`**, check your Buddy, and click **`Package`**!

**You should see:** Mod Manager exports a clean, self-contained **`.ssfe`** file anyone can drag-and-drop onto Mod Manager or install from GameBanana in one click.

:::stuck Stuck on this step?
Want the full release and GameBanana checklist? Follow [Package & Share a Mod](package-mods.md)!
:::
:::

---

## Complete Visual Reference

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

### Copy-Pasteable Starter `buddy.json` Template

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
    "taunt": { "file": "sprites/taunt_strip4.png", "frames": 4, "fw": 32, "fh": 32, "ox": 16, "oy": 28, "start": 0, "end": 4, "ticks": 5 },
    "wait":  { "file": "sprites/wait_strip4.png",  "frames": 4, "fw": 32, "fh": 32, "ox": 16, "oy": 28, "start": 0, "end": 4, "ticks": 6 },
    "turn":  { "file": "sprites/turn_strip4.png",  "frames": 4, "fw": 32, "fh": 32, "ox": 16, "oy": 28, "start": 0, "end": 4, "ticks": 4 },
    "ledge": { "file": "sprites/ledge_strip4.png", "frames": 4, "fw": 32, "fh": 32, "ox": 16, "oy": 28, "start": 0, "end": 4, "ticks": 5 },
    "happy": { "file": "sprites/happy_strip4.png", "frames": 4, "fw": 32, "fh": 32, "ox": 16, "oy": 28, "start": 0, "end": 4, "ticks": 4 },
    "sad":   { "file": "sprites/sad_strip4.png",   "frames": 4, "fw": 32, "fh": 32, "ox": 16, "oy": 28, "start": 0, "end": 4, "ticks": 6 }
  },
  "sounds": {
    "intro": "sounds/intro.mp3",
    "happy": "sounds/happy.mp3",
    "sad":   "sounds/sad.mp3"
  }
}
```
- **`fw` / `fh`:** Width and height of a **single frame** in pixels (so a 4-frame strip of `32×32` sprites is `128×32` total).
- **`ox` / `oy`:** Anchor/feet point inside one frame (`ox: 16` = horizontal center, `oy: 28` = near bottom feet so a ground buddy stands cleanly on the floor!).
- **`ticks`:** Lower = faster animation, higher = slower animation.

---

## More How-To Guides

### Quick Cheat Sheet: When Each State & Sound Plays

| Asset | When It Plays In-Game |
| --- | --- |
| **`idle` / `wait`** | Standing calmly beside your fighter between actions. |
| **`run` / `turn`** | Chasing after your fighter across stage terrain or turning around. |
| **`taunt`** | Reacting when you taunt during a match. |
| **`ledge`** | Reacting near the edge of the stage / ledge grabs. |
| **`happy` + `happy.mp3`** | Celebrating when you score a KO or big moment. |
| **`sad` + `sad.mp3`** | Reacting when your fighter gets hit or KO’d. |
| **`intro.mp3`** | Short sound clip played right when the match begins. |

### How Do I Share My Custom Buddy with Friends?

- Open **Make Mods → [Package & Share a Mod](package-mods.md)** to export a one-click **`.ssfe`** file — or zip your buddy folder so anyone can drag-and-drop it straight onto Mod Manager!
- Need more details on downloading or managing buddies in-game? See [In-Game Buddies](buddies.md).

:::details Troubleshooting Custom Buddies

- **My Buddy doesn’t show up in the 3×2 Buddy Grid:** Check **Manage Mods → `Buddies`** to confirm it is **`Enabled`**, check `buddy.json` for JSON syntax errors, and restart SSF2 Shell.
- **The sprite frames look shifted or cut off:** Confirm your horizontal PNG width equals `fw × frames` exactly, and that `start: 0` and `end` match your frame count.
- **Ground buddy hovers or sinks into platforms:** Tweak **`oy`** in `buddy.json` (higher moves the sprite up relative to the floor, lower moves it down).

:::
