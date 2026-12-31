---
title: Experimental Update Channel
summary: Follow-along walkthrough and reference to opting into early Experimental test builds of Mod Manager and SSF2 Shell, telling which channel you are running from the sidebar, and switching cleanly back to Stable anytime.
order: 30
experimental: true
---

> **Quick Launch:** [Open Settings in Mod Manager](ssf2mm://open/settings)

**SSF2 Mod Manager** provides two update channels inside **Settings → `▸ Advanced`**: **`Stable (Recommended)`** for tested everyday play, and **`Experimental (Early test builds)`** for early access to upcoming features and tools like the **2D & 3D Stage Builder**. Switching channels updates only the changed files and **never deletes** your installed mods or saved user data!

---

## Step-by-Step Guide

:::steps

:::step 1. Close SSF2 Shell & Open Mod Manager `Settings`
![Annotated Settings Update Channel section showing the Stable vs Experimental dropdown and Check for Updates button](../_images/m-mm-settings-channel.png)

**Do this:** Close **SSF2 Shell** (`SSF2.exe`) first so no game files are locked, then click **[Open Settings in Mod Manager](ssf2mm://open/settings)** (or click the **⚙️ Settings** gear on the right sidebar) and scroll to the bottom to expand **`▸ Advanced`**.

**You should see:** The **`Update channel`** dropdown (**①**) and **`Check for Updates`** button (**②**) appear inside the **`▸ Advanced`** section.

:::stuck Will switching to Experimental wipe my installed mods, music, or custom colors?
**Never!** Switching between **Stable** and **Experimental** never deletes anything inside `SSF2 Shell\expansions\` or `SSF2 Shell\expansions\user\` (your mods, CSS/SSS layouts, uploaded MP3s, custom recolors, and control profiles all stay 100% safe!).
:::

:::step 2. Switch `Update channel` to `Experimental (Early test builds)`
![Zoomed step highlighting the Update channel dropdown and Check for Updates button](../_images/m-step-switch-channel.png)

**Do this:** Click **`Update channel`** (**①**) and select **`Experimental (Early test builds)`**.

**You should see:** **`Check for Updates.exe`** launches automatically, downloads only the files that differ between Stable and Experimental, and reopens Mod Manager cleanly!

:::stuck Want to manually check for a newer Experimental build later?
Click **`Check for Updates`** (**②**) anytime right beside the dropdown to trigger **`Check for Updates.exe`** on your active channel!
:::

:::step 3. Confirm Your Active Channel on the Bottom-Right Sidebar Badge
![Annotated Mod Manager right sidebar highlighting the bottom version & Experimental build badge](../_images/m-mm-sidebar.png)

**Do this:** Look at the **version badge at the bottom of Mod Manager’s right sidebar** (**⑤**).

**You should see:**
- **Experimental:** Displays **`(Exp)`** plus the exact build number (for example, `v1.0 (Exp) Build 30`) so you immediately know you’re on an Experimental test build!
- **Stable:** Displays a clean release version such as `v1.0`.

:::stuck Ready to try the biggest Experimental features right away?
Jump straight into [2D & 3D Stage Builder](stage-builder.md), [Custom Textured Stages & 3D Material Looks](textured-stage-guide.md), [Visual Editing with Peptide](peptide.md), or [Porting MUGEN Stages](porting-mugen.md)!
:::

:::step 4. Switch Cleanly Back to `Stable (Recommended)` Anytime
![Annotated Settings Update Channel section showing the Stable vs Experimental dropdown](../_images/m-mm-settings-channel.png)

**Do this:** Whenever you want to return to Stable, close **SSF2 Shell**, open **⚙️ Settings → `▸ Advanced` → `Update channel`**, and choose **`Stable (Recommended)`**.

**You should see:** **`Check for Updates.exe`** swaps your launcher and Shell files cleanly back to the latest Stable release while keeping every mod, song, and saved layout intact!

:::stuck Hit a bug on an Experimental build?
Include the exact channel and build number from the bottom-right sidebar (for example `v1.0 (Exp) Build 30`) plus logs captured with **`Debug`** (see [Debug Mode, Logs & Hitbox Viewer](debug-and-hitboxes.md)) when reporting a bug on [GitHub Issues](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/issues)!
:::

:::

---

## Complete Visual Reference

### Where to Switch Channels (`Settings → ▸ Advanced → Update channel`)

![Annotated Settings Update Channel section showing the Stable vs Experimental dropdown and Check for Updates button](../_images/m-mm-settings-channel.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`Update channel` Dropdown** | Switch between **`Stable (Recommended)`** and **`Experimental (Early test builds)`**. Immediately hands off to **`Check for Updates.exe`** to swap only the files that differ between channels! |
| **②** | **`Check for Updates` Button** | Manually launches **`Check for Updates.exe`** anytime to check your active channel for a newer build. |

> **Safe Switching Guarantee:** Switching between **Stable** and **Experimental** never deletes your installed mods in `SSF2 Shell\expansions\` or your saved settings, CSS/SSS layouts, uploaded music, palettes, and control profiles in `SSF2 Shell\expansions\user\`!

---

## More How-To Guides

- **Explore Experimental Tools:** [2D & 3D Stage Builder](stage-builder.md) · [Visual Editing with Peptide](peptide.md) · [Porting MUGEN Stages](porting-mugen.md)
- **Full Settings Overview:** [Settings & Updates](settings-and-updates.md)

:::details Tip for Bug Reports on Experimental

Whenever you report a bug or crash on [GitHub Issues](https://github.com/SSF2-Mods-Official/SSF2-Mod-Manager-Build/issues), always include the exact channel and build number shown at the bottom of the right sidebar (for example, `v1.0 (Exp) Build 30`) and attach logs captured with **`Debug`** (see [Debug Mode, Logs & Hitbox Viewer](debug-and-hitboxes.md)).

:::
