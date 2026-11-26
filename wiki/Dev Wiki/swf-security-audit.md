---
title: SWF security audit
summary: How Mod Manager refuses dangerous Flash APIs in expansion SWFs before Play and on download import.
order: 34
group: Build
---

# SWF security audit

## Info

| SWF security audit |
| --- |
| Scanner | `SwfApiScan` |
| Trust | `BuildTrust.ScanExpansions` |
| Import | Character and stage `ImportIntoShellAsync` refuse a failing source |
| Log | `[shell] trust … block=<n>` |
| Related | [Character import](character-import.md), [Stage import](stage-import.md), [Where things are](where-things-are.md) |

A downloaded expansion SWF is scanned for Flash APIs that should not ship in a character, stage, alt, or expansion `mod.swf`. A hit blocks Play and blocks import.

## Contents

1. [How it works](#how-it-works)
2. [Files](#files)
3. [Check](#check)
4. [References](#references)

## How it works

`SwfApiScan.RefusedIn` unwraps through `SwfPackage.ToSwf` (same as import: CWS, `.ssf` package, zlib) then looks for refused names in the payload (including a name split across two nearby printable runs, and a nested SWF). A nested mark that does not decompress is skipped — it does not mark the outer file `unreadable`. `BuildTrust.Check` runs that scan on every audited expansion SWF and puts hits in `DoNotRun`. `ShellSwfGuard.Ensure` will not start a shell that has any `DoNotRun` entry. Character and stage import call the same scan on the source file before the expansion folder is written.

| Function | What it does | Log / result |
| --- | --- | --- |
| `SwfApiScan.RefusedIn` | Unwraps then returns refused API names | Empty list = pass; `unreadable` only when the top-level file cannot unwrap |
| `SwfApiScan.EnsureClean` | Throws when the file has any refused name | Exception text lists the hits |
| `BuildTrust.ScanExpansions` | Audits `expansions/character/**/*.swf`, `expansions/stages/**/*.swf`, `expansions/alts/**/*.swf`, and `**/mod.swf`; skips `.bak`, `_template` / `ignore`, and legacy `expansions/ssf2mm/` (built-ins live under `data/ssf2mm`) | `[shell] trust … block=<n>` |
| `ImportIntoShellAsync` (character / stage) | Calls `EnsureClean` on the source before copy/clone | Import fails with the hit list |

Refused names: `URLLoader`, `URLRequest`, `URLStream`, `navigateToURL`, `Socket`, `ExternalInterface`, `FileReference`, `ApplicationDomain`, `loadBytes`, `FileStream`, `FileMode`, `flash.filesystem`, `fromCharCode`. `getDefinitionByName` alone is allowed (filter / linkage reflection); a call that names a refused API still fails on that API string.

## Files

| File | Role |
| --- | --- |
| `src/Services/SwfApiScan.cs` | Refuse list and scan |
| `src/Services/BuildTrust.cs` | Play-time expansion audit |
| `src/Services/ShellSwfGuard.cs` | Blocks Play when `DoNotRun` is non-empty |
| `src/Services/ShellCharacterCloneService.cs` | Import-time `EnsureClean` |
| `src/Services/ShellStageCloneService.cs` | Import-time `EnsureClean` |

## Check

```
dotnet test src/tests/SSF2ModManager.Tests/SSF2ModManager.Tests.csproj --filter SwfSneakTests
```

Install or import a clean fighter: trust `block=0`. A SWF that contains `FileStream` or `URLLoader` must not import, and Play must list it under the security check. A fighter that only uses `getDefinitionByName` for filters (e.g. Amy) must pass. Knuckles `DAT100.ssf` (CWS) must not report `unreadable`.

## Fixed

### Large CWS / 0.9b DAT reported unreadable
Symptom: Knuckles `DAT100.ssf` and other valid CWS files returned `unreadable` from `RefusedIn`. Function: `SwfApiScan.Scan`. Cause: false nested `CWS` marks inside the inflated body failed a local inflate and added `unreadable` for the whole file; top-level also did not use `SwfPackage.ToSwf`. Fix: unwrap with `ToSwf` first; nested inflate failures are skipped, not counted as `unreadable`.

### Soft extract blocked by legacy `expansions/ssf2mm/.../mod.swf`
Symptom: Check install folder never showed soft-extract HUD; log `[soft_extract] launch fail … security check: expansions/ssf2mm/expansions/mod.swf` then Keep with missing previews. Cause: leftover built-in `mod.swf` under legacy `expansions/ssf2mm` (FileStream APIs) was audited like a user expansion. Fix: skip `expansions/ssf2mm` in `EnumerateAuditedSwfs`; `EnsureExpansionsLayout` removes stray `mod.swf` there. Log: `[shell] trust … block=0` / `[soft_extract] launch pid=`.

## References

1. [Character import](character-import.md): where fighter SWFs land under `expansions/character`.
2. [Stage import](stage-import.md): where stage SWFs land under `expansions/stages`.
3. [Where things are](where-things-are.md): Shell `Build` layout.
4. [Pack file allowlist](pack-file-allowlist.md): non-SWF junk in a `.ssfe` never lands under expansions.
