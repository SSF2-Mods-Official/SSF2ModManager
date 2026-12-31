---
title: Vault Replay Browser (.ssfrec)
summary: Complete guide to SSF2 Shell's upgraded Vault Replay Browser — browsing .ssfrec replays with live hover previews, managing extra replay folders, filtering, renaming, bulk deleting, and crash-safe playback.
order: 82
---

In vanilla SSF2 Beta, clicking **Vault → Load Replay** opens a bare Windows single-file dialog with zero previews, no folder management, and frequent crashes if a replay references a missing custom stage or empty slot. **SSF2 Shell** replaces that dialog with a full **in-game Vault Replay Browser**.

> **`.ssfrec` Replay vs. MP4 Video:** `.ssfrec` files are tiny input recordings saved by SSF2 at the end of a match — they re-simulate the match inside the game engine. If you want permanent shareable `.mp4` videos for YouTube or Discord that never desync after mod updates, see [Match Recording (MP4)](match-recording.md).

---

## Part 1: Overview & Complete Visual Breakdown

### Opening the Vault & Replay Browser

From the SSF2 Shell Main Menu, click **`Vault`** (**④** below), then click **`LOAD REPLAY`** (**①** in the Vault menu):

![Annotated SSF2 Shell Main Menu highlighting Vault](../_images/m-shell-main-menu.png)

![Annotated Vault screen showing LOAD REPLAY, INTRO 0.8, INTRO 0.9, INTRO BETA, and MANAGE COSTUMES](../_images/m-shell-vault.png)

---

### Vault Replay Browser — Every Control Explained

![Annotated Vault Replay Browser showing Choose Replay list, Manage Folders, Rename, Remove, Filter search box, and live hover preview panel](../_images/m-shell-replay-browser.png)

| Callout | Control | What It Does |
| --- | --- | --- |
| **①** | **`Choose Replay` Scrollable List** | Lists every `.ssfrec` file across your active replay folder(s). Hover any row to preview it instantly; click a row to start playback! When the replay ends, SSF2 Shell returns you cleanly right back to the Replay Browser (instead of kicking you out to Vault). |
| **②** | **Live Hover Preview Box** | Automatically displays the replay’s stage thumbnail and match details as your mouse moves over each row. |
| **③** | **`Manage Folders`** | Add extra custom replay folders alongside your default folder (great for sorting tournament sets, combos, or friendlies). Each custom folder has **`View`** and **`Remove`** buttons *(the default replay folder is protected and cannot be removed)*. |
| **④** | **`Rename` & `Remove`** | **`Rename`** lets you give a replay a memorable name (e.g., `Grand Finals Game 5`). **`Remove`** enters multi-select delete mode: click one or more rows (marked rows turn red with a check), then click **`Confirm`** to delete the replays and their thumbnails, or **`Cancel`** to back out safely. |
| **⑤** | **`Filter` Box** | Type any keyword, fighter, stage, or mode name to filter the replay list immediately; clear the box to show all replays again. |

---

### Crash Protection for Old or Modded Replays

If you try to play an older `.ssfrec` replay that references a custom stage you uninstalled or contains an empty player slot:
- **Missing stage fallback:** Unknown stages automatically fall back to **Battlefield** instead of crashing the game.
- **Empty slot cleanup:** Empty player slots are cleaned up automatically — and if a corrupted file has zero valid fighters, the Replay Browser stays put safely instead of freezing!

---

## Part 2: Step-by-Step How-To Guides

### How Do I Watch & Preview Saved Replays?

1. From the Main Menu, go to **Vault → `LOAD REPLAY`**.
2. Move your cursor over the rows in **`Choose Replay`** to preview stage thumbnails live, click any row to watch, or use **`Manage Folders`** / **`Filter`** / **`Rename`** / **`Remove`** on the side.

![Step guide highlighting Choose Replay previewing, Manage Folders, Rename, Remove, and Filter](../_images/m-step-replay-manage.png)

3. When the replay finishes (or when you exit playback), you land right back in the Replay Browser ready to watch the next one!

---

### How Do I Add a Custom Folder of Replays (e.g., Downloaded Tournament Replays)?

1. Open **Vault → `LOAD REPLAY`**.
2. Click **`Manage Folders`** (**③** above).
3. Add the folder on your PC containing your `.ssfrec` files.
4. Click **`View`** beside that folder to browse and play every replay inside it! *(Click **`Remove`** beside any custom folder later to unlink it from the browser without deleting the default folder.)*

---

### How Do I Filter, Rename, or Bulk-Delete Old Replays?

- **Filter:** Click the **`Filter`** box (**⑤**) and type a mode, character, or title keyword — the list narrows in real time.
- **Rename:** Select a replay, click **`Rename`** (**④**), type your new name, and confirm.
- **Bulk Delete:**
  1. Click **`Remove`** (**④**).
  2. Click every replay you want to delete — each selected row highlights red with a checkmark.
  3. Click **`Confirm`** to permanently remove the marked `.ssfrec` files (and their cached thumbnails), or **`Cancel`** to leave everything untouched.

:::details Troubleshooting Vault Replays

- **My replay played differently than the original match (desynced):** `.ssfrec` files store controller inputs rather than video. If you changed a modded fighter’s moveset or switched game versions since saving the replay, inputs can play out differently. For permanent, guaranteed-accurate video clips, use [Match Recording (MP4)](match-recording.md)!
- **Can I record a `.ssfrec` replay as an `.mp4` video?** Yes! Start playing any replay from the Vault Replay Browser and press **`Ctrl + Shift + R`** to capture it as a crisp `.mp4` straight into `Documents\SSF2 Recordings\`!

:::
