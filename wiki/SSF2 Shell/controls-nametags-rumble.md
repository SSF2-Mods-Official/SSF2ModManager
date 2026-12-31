---
title: Controller Profiles, Nametags & Rumble
summary: Save keyboard and controller bindings per nametag, toggle Auto-Tag on Character Select, share tags with Configure, and enable Controller Rumble.
order: 70
---

Vanilla SSF2 Beta lets you bind controls per player slot in **Options → Controls**, but bindings aren't tied to reusable player profiles and there is no controller rumble. **SSF2 Shell** adds **Controller Profiles + Nametags**, **Auto-Tag**, and **Controller Rumble** on top of vanilla Controls.

## What SSF2 Shell Adds to Controls

| Feature | Vanilla SSF2 Beta | Added by SSF2 Shell |
| --- | --- | --- |
| **Keyboard & Controller Binding** | Yes (per P1–P4 slot) | Saves bindings **per Nametag Profile** (including **Tap Jump**, **Auto-Dash**, and **D-Tap Dash**) so players never have to rebind when switching seats. |
| **Nametags on CSS** | No profile picker | **Pencil icon** on each player’s CSS box picks or creates a saved tag/profile, synced with Mod Manager’s **Configure** window. |
| **Auto-Tag** | — | **`Auto-Tag (ON / OFF)`** toggle beside **`Assign All`** controls whether your saved tag stamps automatically when entering Character Select. |
| **Controller Rumble** | — | Per-player **`Rumble`** checkbox on **Options → Controls** adds vibration for menus, title screen, and match hits scaled by knockback. |

---

## Setting Up a Controller Profile (In-Game)

1. Open **Options → Controls** inside SSF2 Shell.
2. Select a player slot (P1–P4) and open the **Profiles** dropdown at the top of the Controls screen.
3. Pick an existing nametag profile or create a new one.
4. Bind your keyboard or controller buttons and configure **Tap Jump**, **Auto-Dash**, **D-Tap Dash**, and **Rumble**.
5. Exit Controls — your bindings save automatically to that profile under `SSF2 Shell\expansions\user\`.

### Using `Auto-Tag (ON / OFF)`
Beside **`Assign All`** in **Options → Controls**, toggle **`Auto-Tag`**:
- **`Auto-Tag: ON`** — Automatically stamps your last-used nametag/profile onto your player box whenever you enter Character Select.
- **`Auto-Tag: OFF`** — Leaves player boxes untagged by default until you manually pick a tag on Character Select.

---

## Picking Nametags on Character Select (and in Configure)

![Character Select screen highlighting the Nametag pencil button (callout 4)](../_images/shell-css-annotated.png)

### On Character Select (Callout ④ above)
1. Click the **pencil icon** on the bottom-left of any player’s card (next to `P1`, `P2`, etc.).
2. Pick any saved nametag from the list — your saved keyboard/controller profile loads automatically for that slot!
3. Choose an empty/blank entry to clear the nametag from that slot.

### Shared with Configure
Every nametag you create in-game is shared directly with the **`Tag`** dropdown in Mod Manager’s [Configure](configure.md) screen (and tags created or deleted via **`Add new…`** / **`Manage tags…`** in Configure sync right back into the game). Even CPU slots can display a nametag in Configure.

---

## Enabling Controller Rumble

1. Open **Options → Controls** in SSF2 Shell.
2. Check the **`Rumble`** checkbox (to the right of **Tap Jump**) for each player using a vibration-capable controller.

**What triggers rumble:**
- Short subtle pulses when navigating menus and on the title screen.
- In-match hit vibration scaled dynamically by knockback strength.
- Clean automatic stop when leaving a match or closing a menu.

:::details Troubleshooting Profiles & Rumble

- **Rumble is checked, but my controller doesn’t vibrate:** Confirm your controller supports XInput/rumble on Windows and that its driver exposes vibration to Adobe AIR (the built-in `rumble` mod is already enabled by default in Essentials).
- **My keyboard controls collided between P1 and P2:** Make sure each player has their own saved Profile name or separate key bindings in **Options → Controls** — v1.0+ also fixes P1→P2 keyboard profile collisions.
- **Where are profiles stored?** Inside `SSF2 Shell\expansions\user\`, so Mod Manager updates keep all your profiles and bindings intact.

:::
