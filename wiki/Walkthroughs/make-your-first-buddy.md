---
title: Turn Any Sprite Sheet Into an In-Game Companion Buddy (No Coding!)
summary: Follow-along walkthrough to scaffold a custom companion Buddy, replace its horizontal sprite strips and sounds, tune buddy.json, and equip it on Character Select — zero Flash or coding required.
order: 80
---

> **Quick Launch:** [Open Make Mods in Mod Manager](ssf2mm://open/make-mods)

Want your favorite pixel-art mascot, OC, or pet cheering you on during every SSF2 match? **Create a buddy** builds a complete, ready-to-edit companion folder for you in seconds — so you can swap in your own PNG sprite strips and play with your Buddy in-game without ever opening Flash or writing ActionScript!

- **What You’ll Build:** A fully animated companion Buddy inside `SSF2 Shell\expansions\buddies\<Internal_ID>\` that reacts live to running, taunting, ledges, KOs, and hits — plus a `32×32` Character Select icon and optional MP3 reactions. *(Buddies are purely visual companions and never interfere with hitboxes or gameplay.)*
- **What You Need:** **~15–20 minutes**, **0 Flash / 0 coding tools**, any free image editor (*Aseprite*, *Paint.NET*, *GIMP*, *Photopea*, or *Photoshop*), and **Notepad** (or VS Code) if you change sprite sizes in `buddy.json`.

---

## Follow Along Step-by-Step

:::steps
:::step 1. Open Make Mods → Create a buddy
![Annotated Make Mods top section showing CREATE tools including Create a buddy](../_images/m-mm-make-top.png)

**Do this:** In **Mod Manager**, click **`Make Mods`** on the sidebar (or click the **Quick Launch** button at the top of this page), then under **`CREATE`** click **`Create a buddy`**.

**You should see:** The **`Create a buddy`** setup screen opens with fields for Base Buddy, Display Name, Internal ID, Creator Name, and Movement Mode.

:::stuck Stuck on this step?
Don’t see `Create a buddy`? Make sure you clicked **`Make Mods`** (not `Download Mods` or `Manage Mods`) and stay near the top of the page under **`CREATE`**. If you just want to download ready-made *Rivals of Aether* Workshop buddies instead of making your own, see [In-Game Buddies](buddies.md).
:::
:::step 2. Name Your Buddy, Pick a Movement Mode & Click Create buddy
![Annotated Create a buddy window showing Base Buddy template, Display Name, Internal ID, Creator Name, Movement Mode, and Create buddy button](../_images/m-mm-make-create-buddy.png)

**Do this:** Fill in your Buddy’s template, name, creator, and movement mode, then click **`Create buddy`**:
1. In **`Buddy to base yours on`** (**①**), pick the clean starter template *(or clone any already-installed buddy as a reference)*.
2. Type your **`Display name`** (**②**, e.g., `Pixel Cat`) — Mod Manager automatically generates a safe **`Internal ID`** folder name (e.g., `pixel_cat`).
3. Type your handle in **`Creator name`** (**③**) so your credits are saved right inside `buddy.json`.
4. Pick your **`Movement mode`** (**④**):
   - **`ground`** — Walks and hops along stage platforms while avoiding blastzones.
   - **`float`** — Hovers and flies behind your fighter anywhere on screen, even off-stage.
   - **`background`** — Animates in the stage backdrop behind the fight.
5. Click **`Create buddy`** (**⑤**).

**You should see:** Mod Manager scaffolds a complete buddy folder at `<SSF2 Shell>\expansions\buddies\<Internal_ID>\` with `icon.png`, `sprites/`, `sounds/`, and `buddy.json` — and opens it automatically in Windows File Explorer!

:::stuck Stuck on this step?
Keep **`Internal ID`** to letters, numbers, and underscores with no spaces. If File Explorer didn’t pop up in front, check your Windows taskbar or open **Manage Mods → `Buddies` → `Open folder`**.
:::
:::step 3. Learn How Horizontal Sprite Strips & buddy.json Fit Together
![Visual buddy.json sprite strip diagram explaining 4-frame 128x32 strips, fw and fh frame dimensions, ox and oy feet anchor on the stage floor, ticks speed bar, and ground/float/background modes](../_images/w-buddy-strip-diagram.png)

**Do this:** Open your new buddy’s **`sprites/`** folder and compare the template PNGs with the diagram above before you start drawing:
- Each animation is a single **horizontal PNG strip** with frames lined up side-by-side (for example, 4 frames of `32×32` pixels = a `128×32` PNG).
- **`fw` / `fh`** = width & height of **one single frame** (not the whole strip!).
- **`ox` / `oy`** = the **feet/anchor dot** inside one frame (`ox: 16` = horizontal center, `oy: 28` = near the bottom edge so a `ground` buddy stands cleanly on the stage floor instead of sinking or floating).
- **`ticks`** = playback speed (**lower = faster**, **higher = slower**).

**You should see:** Eight template strips inside `sprites/` (`idle`, `run`, `taunt`, `wait`, `turn`, `ledge`, `happy`, `sad`), one `32×32` `icon.png` in the root folder, and three template MP3s in `sounds/`.

:::stuck Stuck on this step?
Don’t want to draw all 8 animations on day one? Start by replacing just **`icon.png`**, **`idle`**, and **`run`** — keep the other template strips (or copy your `idle` strip for `wait`/`turn`) and upgrade them one by one later!
:::
:::step 4. Swap In Your Sprites, Optional Sounds & Tune buddy.json
![Annotated Manage Mods Home screen showing the Buddies category tile](../_images/m-mm-manage-home.png)

**Do this:** Replace the template art/sounds, update `buddy.json` if needed, and verify **`Enabled`** in **Manage Mods → `Buddies`**:
1. Open **`icon.png`** (`32×32` transparent PNG) and your strips in **`sprites/`** using *Aseprite*, *Paint.NET*, *GIMP*, or *Photopea*, and save your own artwork over them.
2. *(Optional)* Replace **`sounds/intro.mp3`**, **`happy.mp3`**, and **`sad.mp3`** with short MP3 sound clips (1–2 seconds works best!).
3. Open **`buddy.json`** in Notepad — if your sprites use a different frame count or pixel size than the template, update `frames`, `end`, `fw`, `fh`, `ox`, `oy`, `ticks`, or `scale` (see the copy-paste starter template right below this walkthrough!) and save.
4. In Mod Manager, open **Manage Mods → `Buddies`** and confirm your new Buddy is listed and checked **`Enabled`**.

**You should see:** Your Buddy card appears under **Manage Mods → `Buddies`** with **`Enabled`** checked.

:::stuck Stuck on this step?
If your Buddy disappears or fails to load in-game after editing `buddy.json`, double-check for a missing comma or extra trailing comma in JSON! Every `"file"` path must also match the exact filename inside `sprites/` or `sounds/`.
:::
:::step 5. Launch SSF2 Shell & Click the Round `+` Buddy Button on CSS
![Annotated Character Select Screen highlighting the round + Buddy button in the bottom-right corner of P1's card](../_images/m-shell-css.png)

**Do this:** Click **`Home`** → **`Play`** in Mod Manager, go to **Versus** or **Training** → **Character Select**, and click the round **`+`** button at the bottom-right corner of your **Human (`HMN`)** player card (**③** above) — or move your CSS hand over **`+`** and press Attack.

**You should see:** The **3×2 Buddy Picker Grid** pops open right over your player card!

:::stuck Stuck on this step?
Don’t see the round **`+`** button? Three quick checks: (1) Only **Human (`HMN`)** cards show it (not CPU slots), (2) your Buddy must be **`Enabled`** in **Manage Mods → `Buddies`**, and (3) inside SSF2 Shell, **Options → `MOD MENU` → `TURN MODS ON/OFF` → `ROA BUDDIES`** must be **`ON`**.
:::
:::step 6. Pick Your Brand-New Buddy From the 3×2 Buddy Grid
![Annotated 3x2 Buddy Picker grid showing NONE, installed custom buddies, and page dots](../_images/m-shell-buddy-picker.png)

**Do this:** Click your new Buddy’s `32×32` **`icon.png`** tile inside the **3×2 Buddy Grid** (**②** above). If you already have more than 5 buddies installed, click the page arrows/dots (**③**) to flip to the next page.

**You should see:** Your Buddy’s icon locks onto your player card so it is equipped for the upcoming match!

:::stuck Stuck on this step?
Seeing the old template icon instead of your art? Confirm you overwrote `icon.png` inside `<SSF2 Shell>\expansions\buddies\<Internal_ID>\`, then close and relaunch SSF2 Shell so it reloads the updated PNG.
:::
:::step 7. Hop Into Training or Versus & Watch Your Buddy React!
![Step guide highlighting picking a buddy inside the 3x2 Buddy Picker grid and equipping it for matches](../_images/m-step-buddy-equip.png)

**Do this:** Pick any fighter and stage and start a quick **Training** or **Versus** match. Run across the stage, taunt, hang on the ledge, and KO the CPU to preview every animation strip and sound clip live!

**You should see:** Your Buddy spawns beside your fighter, plays `intro.mp3`, follows you according to your chosen movement mode, and switches states cleanly during taunts, hits, and KOs.

:::stuck Stuck on this step?
Buddy floating above the ground or sinking through the floor? Open `buddy.json` and adjust **`oy`** (increase `oy` to lift the sprite up, decrease `oy` to lower it). Animation cutting frames in half? Verify `total image width ÷ frames = fw` exactly!
:::
:::step 8. Export Your Finished Buddy as a One-Click `.ssfe` to Share
![Step guide highlighting checking local mods and clicking Package to export an FLA-free .ssfe](../_images/m-step-package-ssfe.png)

**Do this:** Once your animations and anchor points feel great, open **Make Mods → `Edit mod info`** to double-check your title/credits, then open **Make Mods → `Package a mod to share`**, check your Buddy, and click **`Package`**!

**You should see:** Mod Manager writes a clean, self-contained **`.ssfe`** file that anyone can drag-and-drop onto Mod Manager or install from GameBanana in one click.

:::stuck Stuck on this step?
Want the full release checklist including GameBanana categories and testing your `.ssfe` locally? Follow [Package Your Mod & Publish to GameBanana](package-and-upload-gamebanana.md) next!
:::
:::

---

## Copy-Pasteable Starter `buddy.json` Template

Use this clean template whenever you resize sprites or add frames in `<SSF2 Shell>\expansions\buddies\<Internal_ID>\buddy.json`:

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

### Quick Cheat Sheet: All 8 States & 3 Sounds

| Asset | When It Plays In-Game |
| --- | --- |
| **`idle` / `wait`** | Standing calmly beside your fighter between actions. |
| **`run` / `turn`** | Chasing after your fighter across stage terrain or turning around. |
| **`taunt`** | Reacting when you taunt during a match. |
| **`ledge`** | Reacting near the edge of the stage / ledge grabs. |
| **`happy` + `happy.mp3`** | Celebrating when you score a KO or big moment. |
| **`sad` + `sad.mp3`** | Reacting when your fighter gets hit or KO’d. |
| **`intro.mp3`** | Short sound clip played right when the match begins. |

---

## Where to Go Next

- **Ready to share your Buddy with the world?** Follow [Package Your Mod (.ssfe) & Publish to GameBanana](package-and-upload-gamebanana.md).
- **Want the full Buddy field reference?** Read [Create a Buddy](create-a-buddy.md) and [In-Game Buddies](buddies.md).
