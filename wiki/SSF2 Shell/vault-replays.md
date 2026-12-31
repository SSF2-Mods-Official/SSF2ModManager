---
title: Vault Replay Browser (.ssfrec)
summary: Follow-along walkthrough and reference to SSF2 Shell's upgraded Vault Replay Browser — browsing .ssfrec replays with live hover previews, managing extra replay folders, filtering, renaming, bulk deleting, and crash-safe playback.
order: 82
---

In vanilla SSF2 Beta, clicking **Vault → Load Replay** opens a bare Windows single-file dialog with zero previews, no folder management, and frequent crashes if a replay references a missing custom stage or empty slot. **SSF2 Shell** replaces that dialog with a full **in-game Vault Replay Browser** with live hover thumbnails, custom folder tabs, instant search filtering, bulk deletion, and crash protection.

> **`.ssfrec` Replay vs. MP4 Video:** `.ssfrec` files are tiny input recordings that re-simulate a match inside SSF2. If you want permanent shareable `.mp4` videos for YouTube or Discord that never desync after mod updates, see [Match Recording (MP4)](match-recording.md).

---

## Step-by-Step Guide

:::steps

:::step 1. Open `Vault → LOAD REPLAY` From the Main Menu
![Annotated Vault screen showing LOAD REPLAY, INTRO 0.8, INTRO 0.9, INTRO BETA, and MANAGE COSTUMES](../_images/m-shell-vault.png)

**Do this:** From the SSF2 Shell Main Menu, click **`Vault`**, then click **`LOAD REPLAY`** (**①** at the top of the Vault list).

**You should see:** The upgraded **Vault Replay Browser** opens showing your **`Choose Replay`** scrollable list, a **Live Hover Preview Box**, **`Manage Folders`**, **`Rename`**, **`Remove`**, and the **`Filter`** search box.

:::stuck Where do `.ssfrec` replays come from?
Whenever you save a replay at the end of a Versus match in SSF2, it saves an `.ssfrec` input replay directly into your default replay folder — ready to browse here!
:::

:::step 2. Hover to Preview & Click Any Row to Play (Crash-Safe!)
![Step guide highlighting Choose Replay previewing, Manage Folders, Rename, Remove, and Filter](../_images/m-step-replay-manage.png)

**Do this:** Move your cursor over any row in **`Choose Replay`** to inspect its stage thumbnail and match details live in the preview box, then click a row to start playback! When playback finishes or you exit, you return cleanly right back to the Replay Browser!

**You should see:** Smooth replay playback — and even if a replay references a custom stage you later uninstalled, SSF2 Shell automatically falls back to **Battlefield** (and cleans up empty slots) instead of crashing!

:::stuck My replay played differently than the original match (desynced)!
Because `.ssfrec` files re-simulate button inputs, changing a modded fighter’s moveset or switching game versions can cause inputs to diverge. To lock in a permanent video clip that can never desync, press **`Ctrl + Shift + R`** during playback to record it as an `.mp4`!
:::

:::step 3. Organize Sets With `Manage Folders` & Instant `Filter` Search
![Annotated Vault Replay Browser showing Choose Replay list, Manage Folders, Rename, Remove, Filter search box, and live hover preview panel](../_images/m-shell-replay-browser.png)

**Do this:** Click **`Manage Folders`** (**③**) to add extra custom replay folders on your PC (great for downloaded tournament replays, combos, or friendlies) and click **`View`** beside any folder to switch into it! Type any character, stage, or title keyword into **`Filter`** (**⑤**) to narrow huge lists in real time.

**You should see:** Your replay list updates instantly as you switch folders or type into **`Filter`** — and your default replay folder stays protected from accidental removal.

:::stuck How do I unlink a custom folder later?
Open **`Manage Folders`** (**③**) and click **`Remove`** next to that custom folder — it unlinks cleanly from the browser while leaving your default folder untouched!
:::

:::step 4. `Rename` Memorable Sets or Bulk-Delete Clutter With `Remove`
![Step guide highlighting Rename and multi-select Remove inside Vault Replay Browser](../_images/m-step-replay-manage.png)

**Do this:** Select a highlight match and click **`Rename`** (**④**) to give it a clear title (like `Grand Finals Game 5`). To clean up old files fast, click **`Remove`** (**④**) to enter multi-select delete mode, click every row you want gone (marked rows highlight red with a checkmark), and click **`Confirm`** (or **`Cancel`** to back out safely)!

**You should see:** Marked `.ssfrec` files and their cached thumbnails clean up in one sweep without leaving leftover clutter!

:::stuck Want to capture a highlight replay straight to `.mp4` for Discord?
Click the replay to start watching it, then press **`Ctrl + Shift + R`** to start and stop SSF2 Shell’s built-in [Match Recording (MP4)](match-recording.md) — your `.mp4` saves straight to `Documents\SSF2 Recordings\`!
:::

:::

---

## Complete Visual Reference

### Opening the Vault & Replay Browser

![Annotated SSF2 Shell Main Menu highlighting Vault](../_images/m-shell-main-menu.png)

### Vault Replay Browser — Every Control Explained

![Annotated Vault Replay Browser showing Choose Replay list, Manage Folders, Rename, Remove, Filter search box, and live hover preview panel](../_images/m-shell-replay-browser.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`Choose Replay` Scrollable List** | Lists every `.ssfrec` file across your active replay folder(s). Hover any row to preview live; click to watch — returns cleanly back to the Replay Browser when finished! |
| **②** | **Live Hover Preview Box** | Automatically displays the replay’s stage thumbnail and match details as your mouse moves over each row. |
| **③** | **`Manage Folders`** | Add extra custom replay folders alongside your default folder. Each custom folder has **`View`** and **`Remove`** buttons *(the default folder is protected)*. |
| **④** | **`Rename` & `Remove`** | **`Rename`** renames a replay cleanly. **`Remove`** enters multi-select delete mode (red checkmarks) with **`Confirm`** and **`Cancel`** buttons, removing both `.ssfrec` files and thumbnails. |
| **⑤** | **`Filter` Box** | Type any keyword, fighter, stage, or mode name to filter the replay list immediately; clear the box to show all replays again. |

### Crash Protection for Old or Modded Replays
- **Missing stage fallback:** Unknown or uninstalled custom stages automatically fall back to **Battlefield** instead of crashing.
- **Empty slot cleanup:** Empty player slots are cleaned up automatically — and corrupted files with zero valid fighters stay safely on the browser instead of freezing!

---

## More How-To Guides

- **Want automatic `.mp4` videos of every match without desyncs?** See [Match Recording (MP4)](match-recording.md).
- **Want to optimize Controls, GPU Fullscreen, Recording & Replays together?** Follow [Perfect Your Setup: Controls, Crisp GPU Fullscreen & Auto-Recording](perfect-setup-and-recording.md).

:::details Troubleshooting Vault Replays

- **My replay played differently than the original match (desynced):** `.ssfrec` files store controller inputs rather than video. If you changed a modded fighter’s moveset or switched game versions since saving the replay, inputs can play out differently. For permanent, guaranteed-accurate video clips, use [Match Recording (MP4)](match-recording.md)!
- **Can I record a `.ssfrec` replay as an `.mp4` video?** Yes! Start playing any replay from the Vault Replay Browser and press **`Ctrl + Shift + R`** to capture it as a crisp `.mp4` straight into `Documents\SSF2 Recordings\`!

:::
