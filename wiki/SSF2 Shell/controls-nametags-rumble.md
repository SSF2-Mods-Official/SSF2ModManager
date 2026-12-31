---
title: Controller Profiles, Nametags & Rumble
summary: Follow-along walkthrough and reference to saving reusable keyboard and controller bindings per nametag profile, toggling Auto-Tag, syncing tags with Configure, and enabling knockback-scaled Controller Rumble in SSF2 Shell.
order: 70
---

In vanilla SSF2 Beta, **Options → Controls** binds buttons strictly to P1–P4 slots with no reusable player profiles, no CSS nametag selector, and no controller rumble. **SSF2 Shell** keeps vanilla Controls fully intact and upgrades it with **Controller Profiles + Nametags**, **`Auto-Tag (ON/OFF)`**, Mod Manager **Configure tag sync**, and **Controller Rumble**.

---

## Step-by-Step Guide

:::steps

:::step 1. Open `Options → Controls` Inside SSF2 Shell
![Annotated SSF2 Shell Options screen highlighting Controls in the top row](../_images/m-shell-options.png)

**Do this:** Plug in your controller (if using one), launch **SSF2 Shell**, and open **Main Menu → `Options` → `Controls`** (**①** on the top row).

**You should see:** The upgraded **Controls** screen opens with the Player/Device selector, SSF2 Shell’s **`Profiles`** dropdown, movement & **`Rumble`** checkboxes, **`Assign All`**, and **`Auto-Tag: ON/OFF`**.

:::stuck Controller not showing up in the Device dropdown?
Plug in your USB/Bluetooth controller **before** launching SSF2 Shell so Adobe AIR detects it cleanly at startup.
:::

:::step 2. Pick Your Device, Create a Nametag Profile & Bind Your Controls
![Step guide highlighting Device, Profiles dropdown, Tap Jump / Rumble toggles, Assign All, and Auto-Tag: ON/OFF](../_images/m-step-controls-profile.png)

**Do this:** Pick your player slot (`P1`) and input device (**`Keyboard`** or your Xbox/PlayStation/GameCube USB gamepad), open the **`Profiles`** dropdown to create a reusable profile with your nametag (e.g., `ALEX`), bind your controls (or click **`Assign All`**), and set **`Tap Jump`**, **`Auto-Dash`**, and **`D-Tap Dash`** the way you like!

**You should see:** Every binding and movement toggle saves permanently under your chosen nametag profile inside `SSF2 Shell\expansions\user\`!

:::stuck P1 and P2 keyboard bindings collided?
Create two separate saved **Profile** names (e.g., `P1_KEYS` and `P2_KEYS`) with non-overlapping keys so both players load their own controls cleanly!
:::

:::step 3. Enable `Rumble` & Choose `Auto-Tag: ON` or `OFF`
![Annotated Options Controls screen showing Rumble checkbox, Assign All, and Auto-Tag ON/OFF](../_images/m-shell-controls.png)

**Do this:** If you selected a vibration-capable controller, check **`Rumble`** (**③**) for subtle menu pulses and knockback-scaled in-match hit vibration! Then click **`Auto-Tag`** (**④**) beside **`Assign All`**: set **`Auto-Tag: ON`** to automatically stamp your tag onto your slot whenever you enter Character Select, or **`OFF`** if multiple friends share one PC.

**You should see:** **`Rumble`** is checked for your gamepad profile, and **`Auto-Tag: ON`** saves you from re-selecting your tag every session!

:::stuck Rumble is checked, why isn’t my controller vibrating?
Confirm your gamepad supports Windows XInput/rumble AND verify **`CONTROLLER RUMBLE`** is **`ON`** under **Options → `MOD MENU` → `TURN MODS ON/OFF`** (it is on by default). *(Keyboard input never shows the Rumble checkbox.)*
:::

:::step 4. Switch Profiles Anytime Right on Character Select (Pencil Icon)
![Annotated Character Select Screen highlighting the Nametag pencil icon on P1's card](../_images/m-shell-css.png)

**Do this:** Head to **Versus** or **Training → Character Select** and click the **pencil icon** (**④**) at the bottom-left of any player box (`P1–P4`) to pick any saved nametag (or pick the blank entry to clear it).

**You should see:** Your exact button layout, Tap Jump, Auto-Dash, D-Tap Dash, and Rumble settings activate immediately on that port — even if you’re playing on `P2`, `P3`, or `P4` today!

:::stuck Will Mod Manager updates erase my saved control profiles?
Never — all profiles and nametags live safely inside `SSF2 Shell\expansions\user\`, which updates always preserve.
:::

:::step 5. Bonus: Share Your Exact Tags With Mod Manager’s `Configure` Screen
![Annotated Configure bottom section showing the shared Tag dropdown column for P1-P4](../_images/m-mm-configure-players.png)

**Do this:** Open **Mod Manager → `Configure`** and scroll to the **Players (`P1–P4`)** table — open the **`Tag`** dropdown (**②**) on any port to pick your saved in-game nametag, click **`Add new…`** or **`Manage tags…`**, or even give CPU opponents custom HUD display names!

**You should see:** Every tag created in-game syncs seamlessly with Mod Manager so quick-launched matches already use your exact controls!

:::stuck Want a full setup walkthrough covering Controls + GPU Fullscreen + MP4 Recording together?
Check out our end-to-end bundle [Perfect Your Setup: Controls, Crisp GPU Fullscreen & Auto-Recording](perfect-setup-and-recording.md)!
:::

:::

---

## Complete Visual Reference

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

![Annotated Options Controls screen showing Device selector, Profiles dropdown, Tap Jump / Auto-Dash / D-Tap Dash / Rumble toggles, Assign All, and Auto-Tag ON/OFF](../_images/m-shell-controls.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **Player Slot & Device Dropdown (`Keyboard` / Controller)** | Pick which player slot (`P1–P4`) and input device (`Keyboard` or plugged-in gamepad) you are configuring. |
| **②** | **`Profiles` Dropdown *(SSF2 Shell)*** | Create, select, or manage reusable **Nametag Profiles**. Every binding and toggle you set saves automatically to the active profile! |
| **③** | **Movement & Rumble Checkboxes** | **`Tap Jump`**, **`Auto-Dash`**, **`D-Tap Dash`** *(vanilla toggles saved per profile)*, plus **`Rumble`** *(SSF2 Shell addition shown when a controller is selected)*. |
| **④** | **`Assign All` & `Auto-Tag: ON/OFF`** | **`Assign All`** steps through every button binding in order. **`Auto-Tag`** *(SSF2 Shell)* controls whether your saved tag automatically stamps onto your player box when entering Character Select. |

---

## More How-To Guides

- **Ready for crisp 1080p/4K GPU fullscreen next?** See [Performance & GPU Fullscreen Upscaling](performance-and-fullscreen.md).
- **Want to skip straight into matches with your nametag pre-equipped?** See [Quick-Launch & Match Presets (Configure)](configure.md).

:::details Troubleshooting Controls, Profiles & Rumble

- **Rumble is checked, why doesn’t my controller vibrate?** Make sure your controller supports Windows XInput/rumble and that `CONTROLLER RUMBLE` is **`ON`** in **Options → `MOD MENU` → `TURN MODS ON/OFF`**. *(Keyboard input never shows the Rumble checkbox.)*
- **P1 and P2 keyboard bindings collided:** Give P1 and P2 separate saved Profile names with non-overlapping keys in **Options → `Controls`**.
- **Will Mod Manager updates erase my saved control profiles?** No — all profiles and nametags are stored in `SSF2 Shell\expansions\user\`, which updates never overwrite.

:::
