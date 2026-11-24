---
title: Shell rebuild
summary: Manager updates always rebuild from vanilla. A target-hash miss is not “already patched.”
order: 25
group: Build
---

# Shell rebuild

## Info

| Shell rebuild |
| --- |
| Entry | `ShellBaseService.BuildAsync` → `shellbase.py build` |
| Input | Vanilla `SSF2.swf` + Next2Flash + `.ssfpatch` |
| Output | Shell folder overwrite; `Build/expansions` kept |
| Related | Where things are |

A Shell update never patches the old Shell again. It decompiles the vanilla game, applies the pack’s patches, checks `base.json` target hashes, then copies the new build into the Shell folder. Imported packs under `Build/expansions` stay across that wipe.

## Contents

1. [How it works](#how-it-works)
2. [Four vanilla builds](#four-vanilla-builds)
3. [Fixed](#fixed)
4. [References](#references)

## How it works

| Function | What it does | Log line |
| --- | --- | --- |
| `engine_for` | Picks `patches/engine2` or `patches/vanilla/<sha>` for this `SSF2.swf` hash | `vanilla sha=` |
| `stash_expansions` / `restore_expansions` | **Copies** `Build/expansions` aside before `reset_out`, merges it back after the overlay. Refuses if SSF2 / Mod Manager still has the folder open. Never `shutil.move` (Windows move→rmtree can empty packs on lock). | `kept expansions aside … via=` / `restored expansions entries=` / `refusing to stash` |
| `cmd_build` | Decompile → apply patches → match `target` hashes → compile `engine2.swf` | `engine2 source classes=… mismatched=` |
| `N2f.commit` | Short git HEAD when the Next2Flash folder is a checkout; empty for a release zip | Hint text uses `release zip (no git)` when empty |

## Four vanilla builds

SSF2 Beta 1.4.0.1 ships in more than one installer/portable layout. Each known `SSF2.swf` sha has its own patch set under `patches/vanilla/<sha>`, plus the capture set in `patches/engine2`. The 32-bit Program Files install is `0f13237a…`.

After editing `patches/engine2/patches` or `patches/engine2/added`, copy deltas into every vanilla tree with `tools/sync-vanilla-patches.ps1` (dry-run by default; `-Apply` writes; `-Files ResourceManager.as.patch` limits scope).

## Fixed

### `build.ps1` wiped `Build/expansions`

Symptom: After `python tools/shellbase.py build` (or `build.ps1`), imported characters, stages, mods, and songs under `Build/expansions` were gone.

Cause: `reset_out` deleted the whole `Build` tree, including packs that only lived there.

Function: `stash_expansions` before `reset_out`, `restore_expansions` in `finally`. Log: `kept expansions aside` then `restored expansions entries=`.

### Character folders emptied mid-rebuild (locked move)

Symptom: After a failed `shellbase.py build`, `Build/expansions/character/*` folders exist but have no `.swf` (and stages look the same). Temp `shellbase-keep-expansions-*` may hold a good copy.

Cause: `stash_expansions` used `shutil.move`. On Windows, when rename fails (SSF2 or Mod Manager locking a pack folder), move copies then `rmtree`s the source and leaves empty shells behind.

Function: `stash_expansions` — copytree first, verify entry count, refuse when SSF2/Mod Manager is open, only then clear the live tree. Log: `refusing to stash` / `kept expansions aside … via=`.

### Update failed with “Next2Flash release decompiles differently”

Symptom: Check Updates rebuild fails after a Shell release. Dialog blames Next2Flash.

Cause: `StageData.as` / `ModHost.as` were edited (profiler removal) without refreshing `base.json` `target` hashes on engine2 and every vanilla variant. Zip installs also have no git commit, so the old hint always said `release`.

Function: `cmd_build` target check. Log: `source mismatch com/mcleodgaming/ssf2/engine/StageData.as` (and ModHost).

## References

1. [Where things are](where-things-are.md) — where patches and build output live
2. [Built-in mods](built-in-mods.md) — packing mods into the Shell
