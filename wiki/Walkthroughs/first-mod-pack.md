---
title: "Zero to Modded SSF2: Download, Fix Icons & Stack Echoes"
summary: Complete beginner follow-along walkthrough — go from a fresh Mod Manager install to batch-downloading characters and stages, fixing cropped CSS portraits, stacking Echo fighters, and launching your first modded match.
order: 10
---

> **Quick Launch:** [Open Download Mods](ssf2mm://open/download-mods) · [Open Manage Mods](ssf2mm://open/manage-mods) · [Open Edit CSS Icon](ssf2mm://open/make-mods/edit-css-icon)

### What You'll Build
A fully modded **SSF2 Shell** roster from scratch: multiple new characters and stages installed cleanly with the batch **Download Queue**, crisp centered Character Select portraits with two-line nameplates, duplicate fighter variants neatly stacked as **Echo Fighters**, and your new roster ready on **Page 2+** of Character & Stage Select.

### What You Need
- **Time:** ~5 minutes
- **External tools:** **0** (no Adobe Flash, no file editing, no manual `.swf` patching!)
- **Ready to go:** Your extracted **SSF2 Mod Manager** folder (unzipped into a normal folder like `Desktop\SSF2 Mod Manager`, not `C:\Program Files`) and an internet connection.

---

## Step-by-Step Follow-Along

:::steps
:::step 1. Launch Mod Manager & Open Download Mods
![Annotated Mod Manager home screen showing every main button including Download Mods](../_images/m-mm-home.png)
**Do this:** Double-click **`SSF2ModManager.exe`** inside your extracted folder, then click the green **`Download Mods`** tile on the Home screen.
**You should see:** The **Download Mods** browser opens with the **Category** dropdown (`All`), **Search** box, and rows of mod cards with **`Download`** and **`Queue`** buttons.
:::stuck Stuck on this step?
Saw a blue **"Windows protected your PC"** SmartScreen popup? Click **`More info`** → **`Run anyway`**. Got a **"Could not find SSF2 Shell"** error? Make sure you right-clicked the `.zip` → **Extract All…** first so the `SSF2 Shell` folder sits right next to `SSF2ModManager.exe` (never launch from inside a `.zip` preview).
:::
:::step 2. Search & Queue Multiple Mods at Once
![Annotated Download Mods showing a queued card switched to Un-queue and the View queue (1) button](../_images/m-mm-dl-queued-card.png)
**Do this:** Leave **Category** on **`All`**, type any character or stage name into **Search** (or browse newest uploads), and click **`Queue`** on 2–3 mods you want. *(Tip: you can also paste a GameBanana, YouTube, MediaFire, Google Drive, or archive.org link straight into **Search**!)*
**You should see:** Each queued card switches from **`Queue`** to **`Un-queue`**, and the **`View queue`** counter in the top-right action bar counts up (e.g. `View queue (1)`).
:::stuck Stuck on this step?
Only want to install one mod right now? Click **`Download`** instead of **`Queue`** to install it immediately. Already have a `.ssfe`, `.zip`, `.rar`, `.7z`, `.swf`, or `.ssf` file on your PC? Just **drag and drop** it anywhere onto the Mod Manager window!
:::
:::step 3. Run Your Batch Download Queue
![Annotated Download queue dialog showing Remove per item, Start queue, Clear, and Close buttons](../_images/m-mm-dl-queue-dlg.png)
**Do this:** Click **`View queue`** in the top-right action bar, review your list, and click **`Start queue`**. If an install review popup appears (**File Picker**, **Extra Alts Review**, **Unnamed Stage Prompt**, or **Inline CSS Icon Framing**), select only what you want and confirm.
**You should see:** Mod Manager downloads, unpacks, and installs every queued mod automatically one after another until each card displays the **`Installed`** badge.
:::stuck Stuck on this step?
Saw a **Security Audit Warning**? Click **`Cancel`** unless you trust the creator and recognize a known false positive. External link (MediaFire/Google Drive) timed out? Click **`Page`** on that card to download the archive in your browser, then **drag and drop** the downloaded file straight onto Mod Manager!
:::
:::step 4. Open Manage Mods → Characters & Fix Icons Inline
![Annotated Manage Mods Characters view showing Search, inline CSS portrait framing, Enabled, Echo controls, and Copy Credits](../_images/m-mm-manage-characters.png)
**Do this:** Click **`Home`** in the top-left breadcrumb bar, click **`Manage Mods`**, and open the **`Characters`** tile. Hover your mouse over any fighter's portrait thumbnail on the left of their card: **left-click & drag** to center their face, **scroll your mouse wheel** to zoom in or out, or **double-click** to reset.
**You should see:** Every installed expansion fighter appears with live portrait framing that saves automatically to `assets/select.png` — zero save buttons needed!
:::stuck Stuck on this step?
Can't find a stage or buddy you downloaded? Stages live under **Manage Mods → `Stages`**, and companions live under **`Buddies`**. Also confirm **`Enabled`** is checked on the card.
:::
:::step 5. Watch the Full Edit CSS Icon Workflow (Pan, Zoom & Two-Line Nameplate)
![Looping animation of Edit CSS Icon showing pan, scroll-zoom, double-space two-line nameplate, and Save CSS icon](../_images/w-mod-workflow-loop.webp)
**Do this:** Need to fix a cramped nameplate, replace blurry art, or flip which way a character faces? Click **`Home`** → **`Make Mods`** → **`Edit CSS icon`** (or use the Quick Launch button above) and pick your fighter in the **`Expansion character`** dropdown.
**You should see:** A full live `352×352` CSS icon canvas on the left alongside **`Current select.png`** and a true-scale **`New (in-game size)`** preview.
:::stuck Stuck on this step?
Make sure you already downloaded at least one expansion character first — **`Edit CSS icon`** lists installed expansion fighters (Beta, v0.9b, clones, and Echoes).
:::
:::step 6. Polish Nameplates, Nudge 1px & Save Your CSS Icon
![Step guide highlighting portrait drag/zoom, double-space nameplate text, and Save CSS icon](../_images/m-step-edit-css-save.png)
**Do this:** Drag and zoom the portrait until the head and upper torso fill the tile cleanly, then click **`Nameplate text`** and type a **double space (`  `)** to create a crisp two-line title (for example, `SUPER  SONIC`). Hold **`Shift`** while clicking **`←` `→` `↑` `↓`** for ultra-precise 1-pixel nudges while checking **`New (in-game size)`**, then click **`Save CSS icon`**.
**You should see:** **`Current select.png`** updates immediately to match your crisp new icon pixel-for-pixel!
:::stuck Stuck on this step?
Want to replace the image completely? Click **`Choose image…`** to pick any transparent `.png` (check **`Also replace character portrait (charselect.png)`** to update the large Character Select bust too, and **`Flip image horizontally`** if they face the wrong way).
:::
:::step 7. Stack Duplicate Fighter Variants as Echo Fighters
![Zoomed step showing inline CSS portrait drag/zoom and Echo + Parent fighter controls](../_images/m-step-echo-and-icon.png)
**Do this:** Back in **Manage Mods → `Characters`**, find any variant fighter you don't want taking up a separate roster slot (for example, *Ultra Instinct Goku* or *Super Sonic*). Check the **`Echo`** checkbox on their card and select the base fighter (e.g., `Goku`) in the **`Parent`** dropdown right beside it.
**You should see:** The fighter stays enabled and neatly tucked inside their parent's CSS slot — in-game, hover over the parent tile and cycle alts to switch right into your Echo fighter!
:::stuck Stuck on this step?
Changed your mind later? Just uncheck **`Echo`** on their card in **Manage Mods → `Characters`** and relaunch SSF2 Shell — they immediately return to their own standalone CSS square.
:::
:::step 8. Launch SSF2 Shell & Find Page 2+ on Character Select
![Step guide highlighting the Page 2+ arrow and the + Add to Roster button on Character Select](../_images/m-step-css-pages-add.png)
**Do this:** Click **`Home`** → **`Play`** to launch **SSF2 Shell**, open **Group → Versus** (or **Solo → Training**), and click the **`→`** page arrow on **Character Select** to jump to **Page 2+**. *(If a fighter is sitting on the bench, click the **`+`** button to place them or click **`Add All`**!)*
**You should see:** All of your new characters with crisp framed CSS icons on **Page 2+**, your Echo stacked cleanly inside its parent slot, and any downloaded stages ready on **Page 2+** of Stage Select (`← PAGE 1 →`)!
:::stuck Stuck on this step?
Installed a mod while SSF2 Shell was already open? Close `SSF2.exe` and click **`Play`** again so the game loads the new expansion folder. Want to drag your favorite fighters onto Page 1? Open **Options → `MOD MENU` → `EDIT CHARACTER SELECT`** (remember: Mod Menu opens only from **Options**, never `F1`!).
:::
:::

---

## Before & After: Why Framing Your CSS Icon Matters

:::compare Before: Off-Center Crop & Cramped Single-Line Name | After: Centered Portrait & Clean Two-Line Nameplate
![Off-center cropped CSS icon with cramped nameplate text](../_images/w-cmp-css-bad.png)
Tiny or off-center artwork and long single-line text look hard to read at real Character Select size.
===
![Crisp centered Sonic CSS icon with two-line ALL-STAR SONIC nameplate](../_images/w-cmp-css-good.png)
Zoomed-in framing + a double space (`  `) in **`Nameplate text`** creates an official-looking SSF2 tile.
:::

---

### Where to Go Next
- Want your own custom **`.mp3`** songs on every stage and menu? Follow [Build Your Ultimate Soundtrack: Custom MP3s on Any Stage & Menu](custom-music-setup.md).
- Ready to import stages & companion buddies from **Rivals of Aether**, **Crusade**, and **SSF2 v0.9b**? Jump to [Cross-Game Roster: Port RoA Stages & Buddies, Crusade Stages & v0.9b Mods](port-roa-crusade-09b.md).
- Need full reference docs? See [How to Download & Play Mods](download-mods.md), [Manage Mods](manage-mods.md), [Edit CSS Icon](edit-css-icon.md), and [Character Select Editor](character-select-editor.md).
