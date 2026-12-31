---
title: Match Recording & Vault Replays
summary: Auto-record matches to MP4 with 4K thumbnails without OBS, and browse, organize, filter, and safely play .ssfrec replays in Vault.
order: 80
---

**SSF2 Shell** upgrades how you save and rewatch matches in two ways:
1. **Match Recorder** *(brand-new in SSF2 Shell)* — Automatically records real **`.mp4` videos** (with GPU H.264 + AAC audio and thumbnails) straight to your Documents folder, no OBS required.
2. **Vault Replay Browser** *(upgraded from vanilla’s single-file picker)* — Rebuilds **Vault → Load Replay** into a full folder browser with stage previews, extra folder support, filtering, bulk delete, and crash protection for incomplete replays.

---

## Part 1: Automatic & Manual MP4 Match Recording

### Configuring Auto-Recording
1. Inside SSF2 Shell, open **Options → `Mod Menu` → `Recordings`**.
2. Configure your preferences:
   - **Auto-Record:** Turn automatic match recording **On** or **Off**.
   - **Video Quality:** Choose your recording quality level.
   - **Max Saved Recordings:** Set how many recent automatic match recordings to keep (for example, the last 10 matches — older auto-recordings are pruned automatically, or set unlimited).

### Manual Recording & Quality Shortcuts
- Press **`Ctrl + Shift + R`** anytime during gameplay to manually start or stop a recording.
- Press **`Ctrl + Shift + Q`** anytime to cycle recording quality (**`Discord`** → **`High`** → **`Max`**) with an on-screen confirmation banner.
- Manual recordings (`Manual ...mp4`) are kept separately so auto-pruning doesn’t delete them.

### Where Recordings Are Saved & Smart Skipping
- **Folder:** `Documents\SSF2 Recordings\` (with generated thumbnails in `Documents\SSF2 Recordings\Thumbnails\`).
- **Smart auto-skip:** Automatic match recording automatically skips **Training Mode** and **Attract Mode** title-screen demos so your recordings folder stays clean.

---

## Part 2: Vault Replay Browser (`.ssfrec`)

Vanilla SSF2 Beta’s **Vault → Load Replay** opens a basic OS single-file dialog and can crash if a replay references a missing stage or empty slot. **SSF2 Shell** replaces it with an in-game Replay Browser.

![Vault menu showing Load Replay and Manage Costumes](../_images/shell-vault.png)

### Opening & Browsing Replays
1. From the main menu, go to **Vault → `Load Replay`**.
2. Every `.ssfrec` file in your replay folders appears as a row with its name.
3. **Hover any row** to preview its stage info and thumbnail immediately.
4. Click a replay to watch it — when playback finishes, SSF2 Shell returns you cleanly to the **Replay Browser** instead of kicking you back out to the Vault menu.

### Managing Folders, Filtering, Renaming & Deleting
- **`Manage Folders`:** Add extra custom folders alongside your default replay folder. Each added folder has **`View`** and **`Remove`** buttons *(the default replay folder cannot be removed)*.
- **`Filter`:** Type a mode name or keyword to narrow the replay list; clear the box to show everything again.
- **`Rename` / `Remove`:** Mark one or more replays (marked rows turn red with a check), then click **`Confirm`** to delete the marked replays (along with their preview thumbnails) or **`Cancel`** to back out safely.

### Safe Playback for Incomplete Replays
If an older `.ssfrec` replay references a stage you uninstalled or has an empty player slot:
- Unknown stages automatically fall back to **Battlefield** instead of crashing.
- Empty player slots are cleaned up automatically (and if no valid fighters exist, the menu stays put safely instead of freezing).

:::details Troubleshooting Recordings & Replays

- **I pressed `Ctrl + Shift + R` or finished a match, where is my MP4?** Open File Explorer and check **`Documents\SSF2 Recordings`**. Note that Training Mode matches are skipped by auto-recording (use `Ctrl + Shift + R` if you want to record a Training combo).
- **A `.ssfrec` replay desyncs:** Like vanilla SSF2 replays, `.ssfrec` files store inputs rather than video — if you edit a character’s moveset or disable a mod used in that replay, the inputs may play out differently. For permanent shareable video clips that work even after mod updates, use **Match Recording (MP4)**!

:::
