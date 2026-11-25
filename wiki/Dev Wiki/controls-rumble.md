---
title: Controls rumble checkbox
summary: Per-port rumble on/off on the Controls menu, even when menu_controls lacks the clips.
order: 35
group: Match
---

# Controls rumble checkbox

## Info

| Controls rumble checkbox |
| --- |
| Menu | `ControlsMenu` (`menu_controls`) |
| Save | `SaveData.getRumbleEnabled` / `setRumbleEnabled` (per playNum) |
| Global | `Gamepad.setGlobalRumbleEnabled` from any port on |
| Related | [Controller rumble](../SSF2%20Shell%20Features/rumble.md) |

Vanilla `menu_settings` / `menu_controls` has Tap Jump and Auto Dash, not Rumble. The Shell still needs a visible toggle on Controls.

## Contents

1. [How it works](#how-it-works)
2. [Check](#check)
3. [References](#references)

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `ControlsMenu` ctor | Wires `m_subMenu.rumble` / `rumbleTxt` when present. | none |
| `ensureRumbleControls` | If those clips are missing, builds a `CheckBox` on Tap Jump’s row past the Tap Jump label (Auto-Dash x + label span) and a "Rumble" label in the Profiles style (`Arial` white + glow/shadow) at Auto-Dash size (~12). | `[controls] rumble ui via=create` |
| `rumble_CHANGE` | Writes `SaveData.setRumbleEnabled` and buzzes the pad. | none |
| `RumbleMod.onRumble` | Skips when global or per-port rumble is off. | none |

## Check

1. Controls → gamepad port: see a Rumble checkbox to the right of Tap Jump, with visible "Rumble" text beside it (same look as Profiles).
2. Toggle off: menu pulse / match hit do not rumble that port.
3. Log once when created: `[controls] rumble ui via=create`.

## References

1. [Controller rumble](../SSF2%20Shell%20Features/rumble.md) — what rumble fires on.
2. [Controller profiles](controller-profiles.md) — other Controls chrome.
