---
title: Controller Profiles, Nametags & Rumble
summary: Complete guide to saving reusable keyboard and controller bindings per nametag profile, toggling Auto-Tag, syncing tags with Configure, and enabling knockback-scaled Controller Rumble in SSF2 Shell.
order: 70
---

In vanilla SSF2 Beta, **Options → Controls** binds buttons strictly to P1–P4 slots with no reusable player profiles, no CSS nametag selector, and no controller rumble. **SSF2 Shell** keeps vanilla Controls fully intact and upgrades it with **Controller Profiles + Nametags**, **`Auto-Tag (ON/OFF)`**, Mod Manager **Configure tag sync**, and **Controller Rumble**.

---

## Part 1: Overview & Complete Visual Breakdown

### Vanilla SSF2 Beta vs. SSF2 Shell Controls

| Feature | Vanilla SSF2 Beta | Added by SSF2 Shell |
| --- | --- | --- |
| **Key & Gamepad Bindings** | Saved per P1–P4 slot only | Saved **per Nametag Profile** (including **Tap Jump**, **Auto-Dash**, and **D-Tap Dash**) so every player keeps their own controls regardless of port! |
| **Nametag Picker on CSS** | Not available | **Pencil icon** on the bottom-left of every CSS player card picks or clears a saved tag & auto-loads that player’s controls. |
| **`Auto-Tag: ON / OFF`** | Not available | Automatically stamps your last-used nametag/profile onto your slot whenever you enter Character Select. |
| **Controller Rumble** | Not available | Per-player **`Rumble`** checkbox adds subtle menu vibration and knockback-scaled in-match hit vibration. |
| **Configure Sync** | Not available | Every nametag created in-game syncs directly with Mod Manager’s [Configure](configure.md) **`Tag`** dropdown (even for CPU HUD names). |

---

### Annotated `Options → Controls` Screen

Open **Main Menu → `Options` → `Controls`** (**①** below):

![Annotated SSF2 Shell Options screen highlighting Controls in the top row](../_images/m-shell-options.png)

![Annotated Options Controls screen showing Device selector, Profiles dropdown, Tap Jump / Auto-Dash / D-Tap Dash / Rumble toggles, Assign All, and Auto-Tag ON/OFF](../_images/m-shell-controls.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **Player Slot & Device Dropdown (`Keyboard` / Controller)** | Pick which player slot (`P1–P4`) and input device (`Keyboard` or plugged-in gamepad) you are configuring. |
| **②** | **`Profiles` Dropdown *(SSF2 Shell)*** | Create, select, or manage reusable **Nametag Profiles**. Every binding and toggle you set saves automatically to the active profile! |
| **③** | **Movement & Rumble Checkboxes** | **`Tap Jump`**, **`Auto-Dash`**, **`D-Tap Dash`** *(vanilla toggles saved per profile)*, plus **`Rumble`** *(SSF2 Shell addition shown when a controller is selected)*. |
| **④** | **`Assign All` & `Auto-Tag: ON/OFF`** | **`Assign All`** steps through every button binding in order. **`Auto-Tag`** *(SSF2 Shell)* controls whether your saved tag automatically stamps onto your player box when entering Character Select. |

---

### Picking Nametags on Character Select & in Configure

![Annotated Character Select Screen highlighting the Nametag pencil icon on P1's card](../_images/m-shell-css.png)

- **On Character Select (Callout ④ above):** Click the **pencil icon** on the bottom-left of any player box (next to `P1`, `P2`, etc.) to pick any saved nametag — SSF2 Shell immediately loads that player’s saved keyboard/controller profile! Pick the blank entry to clear the tag.
- **In Mod Manager Configure (Callout ② below):** The **`Tag`** dropdown on every player row (`P1–P4`) shares the exact same tag list — use **`Add new…`** or **`Manage tags…`** to create or delete tags, or even assign display nametags to CPU players!

![Annotated Configure bottom section showing the shared Tag dropdown column for P1-P4](../_images/m-mm-configure-players.png)

---

## Part 2: Step-by-Step How-To Guides

### How Do I Create a Reusable Controller / Keyboard Profile (Nametag)?

1. Inside SSF2 Shell, go to **Options → `Controls`**.
2. Pick your player slot (`P1`) and your input device (**①** in the Controls image above — e.g., `Keyboard` or your Xbox/PlayStation/GameCube USB controller).
3. Open the **`Profiles`** dropdown and create a new profile with your tag name (e.g., `ALEX`), bind your controls, check **`Rumble`** if using a controller, and flip **`Auto-Tag`** to **`ON`** if you want your tag stamped automatically.

![Step guide highlighting Device, Profiles dropdown, Tap Jump / Rumble toggles, Assign All, and Auto-Tag: ON/OFF](../_images/m-step-controls-profile.png)

4. Exit Controls — your profile saves permanently to `SSF2 Shell\expansions\user\`!

---

### How Do I Switch Profiles Quickly Between Friends on Character Select?

1. On **Character Select**, click the **pencil icon** on the bottom-left of your player box (**④** in the CSS image above).
2. Click your saved nametag in the popup list.
3. Your exact button layout, Tap Jump, Auto-Dash, D-Tap Dash, and Rumble settings activate instantly for that port — even if you’re playing on `P2`, `P3`, or `P4` today!

---

### How Do I Make My Nametag Automatically Equip Every Time I Enter Character Select?

1. Open **Options → `Controls`**.
2. Make sure your preferred profile is selected in **`Profiles`** (**②**).
3. Click **`Auto-Tag`** beside **`Assign All`** (**④**) so it reads **`Auto-Tag: ON`**.
4. Next time you open Character Select, your nametag and bindings are already stamped onto your player box automatically! *(Set **`Auto-Tag: OFF`** if you share one PC with multiple players and prefer picking tags manually each session.)*

---

### How Do I Turn On Controller Rumble?

1. Plug in your vibration-capable controller (Xbox / XInput / compatible USB controller) before launching SSF2 Shell.
2. Go to **Options → `Controls`**, select your controller in the Device dropdown (**①**), and check **`Rumble`** (**③**).
3. *(Verify **`CONTROLLER RUMBLE`** is **`ON`** under **Options → `MOD MENU` → `TURN MODS ON/OFF`** — it is on by default.)*
4. Enjoy subtle pulses when navigating menus and dynamic knockback-scaled vibration on every hit during matches!

:::details Troubleshooting Controls, Profiles & Rumble

- **Rumble is checked, why doesn’t my controller vibrate?** Make sure your controller supports Windows XInput/rumble and that `CONTROLLER RUMBLE` is **`ON`** in **Options → `MOD MENU` → `TURN MODS ON/OFF`**. (Keyboard input never shows the Rumble checkbox.)
- **P1 and P2 keyboard bindings collided:** Give P1 and P2 separate saved Profile names with non-overlapping keys in **Options → `Controls`**.
- **Will Mod Manager updates erase my saved control profiles?** No — all profiles and nametags are stored in `SSF2 Shell\expansions\user\`, which updates never overwrite.

:::
