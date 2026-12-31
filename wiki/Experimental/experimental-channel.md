---
title: Experimental Update Channel
summary: Complete guide to opting into early Experimental test builds of Mod Manager and SSF2 Shell, telling which channel you are running from the sidebar, and switching cleanly back to Stable anytime.
order: 30
experimental: true
---

> **Quick Launch:** [Open Settings in Mod Manager](ssf2mm://open/settings)

**SSF2 Mod Manager** provides two update channels inside **Settings → `▸ Advanced`**:
- **`Stable (Recommended)`** — Fully tested public releases built for reliable everyday play.
- **`Experimental (Early test builds)`** — Early previews of upcoming features, fixes, and in-progress tools (like Stage Builder updates) before they hit Stable. Expect occasional bugs or changing UI!

---

## Part 1: Overview & Complete Visual Breakdown

### Where to Switch Channels (`Settings → ▸ Advanced → Update channel`)

![Annotated Settings Update Channel section showing the Stable vs Experimental dropdown and Check for Updates button](../_images/m-mm-settings-channel.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`Update channel` Dropdown** | Switch between **`Stable (Recommended)`** and **`Experimental (Early test builds)`**. Changing the dropdown immediately hands off to **`Check for Updates.exe`** to swap only the files that differ between channels! |
| **②** | **`Check for Updates` Button** | Manually launches **`Check for Updates.exe`** anytime to check your active channel for a newer build. |

---

### How to Tell Which Channel You Are Running

Check the **version badge at the bottom of Mod Manager’s right sidebar** (**⑤** below):
- **Stable:** Shows a clean release version such as `v1.0`.
- **Experimental:** Shows **`(Exp)`** plus the exact build number (for example, `v1.0 (Exp) Build 30`) so you always know immediately which test build you have installed!

![Annotated Mod Manager right sidebar highlighting the bottom version & Experimental build badge](../_images/m-mm-sidebar.png)

> **Safe Switching Guarantee:** Switching between **Stable** and **Experimental** never deletes your installed mods in `SSF2 Shell\expansions\` or your saved settings, CSS/SSS layouts, uploaded music, palettes, and control profiles in `SSF2 Shell\expansions\user\`!

---

## Part 2: Step-by-Step How-To Guides

### How Do I Opt In to the Experimental Channel?

1. Close **SSF2 Shell** (`SSF2.exe`) first so no game files are locked during the update.
2. Open **Mod Manager** and click the **⚙️ Settings** icon on the right sidebar.
3. Scroll to the bottom and click **`▸ Advanced`** to expand it.
4. Click **`Update channel`** and select **`Experimental (Early test builds)`**.

![Zoomed step highlighting the Update channel dropdown and Check for Updates button](../_images/m-step-switch-channel.png)

5. **`Check for Updates.exe`** runs automatically and updates only the changed files.
6. When Mod Manager reopens, check the bottom-right sidebar badge to confirm you see **`(Exp) Build …`**!

---

### How Do I Switch Back to Stable?

1. Close **SSF2 Shell** (`SSF2.exe`).
2. Open **⚙️ Settings → `▸ Advanced` → `Update channel`**.
3. Pick **`Stable (Recommended)`** — **`Check for Updates.exe`** cleanly switches your launcher and Shell files back to the latest Stable release while keeping all your mods and user data intact!

:::details Tip for Bug Reports on Experimental

Whenever you report an issue in [GitHub Issues](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/issues) or [Discord](discord.md), always include the exact channel and build number shown at the bottom of the right sidebar (for example, `v1.0 (Exp) Build 30`) and attach logs captured with **`Debug`** (see [Debug Mode, Logs & Hitbox Viewer](debug-and-hitboxes.md)).

:::
