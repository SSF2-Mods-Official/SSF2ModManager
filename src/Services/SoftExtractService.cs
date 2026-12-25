using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Quiet SSF2 boot after 1-click: bake CSS select stamps and stagepreview.png for new packs, then quit.
    /// </summary>
    public static class SoftExtractService
    {
        public const string JobFileName = "extract.json";
        public const string DoneFileName = "extract.done";
        public const string StagePreviewSkipFileName = "stagepreview.skip";
        /// <summary>Same stage busyMs / silent progress file → kill SSF2 and skip that id.</summary>
        public const int StallMs = 45_000;

        private static int _busy;

        /// <summary>True from the start of <see cref="RunAsync"/> until hue, trophy, and the extract process are finished.</summary>
        public static bool IsBusy => Volatile.Read(ref _busy) > 0;

        /// <summary>Test seams for running-game detection, closing, and relaunching after bake.</summary>
        public static Func<bool> IsGameRunningCheck { get; set; } = ShellConfigureLaunchService.IsGameRunning;
        public static Action CloseRunningGameAction { get; set; } = static () => ShellConfigureLaunchService.CloseRunningGame();
        public static Action<string> RelaunchGameAction { get; set; } = static root => ShellDirectLaunchService.Launch(root);

        public static string JobPath(string installRoot) =>
            Path.Combine(ShellWorkspaceService.StateDirectory(installRoot), JobFileName);

        public static string DonePath(string installRoot) =>
            Path.Combine(ShellWorkspaceService.StateDirectory(installRoot), DoneFileName);

        public static async Task RunAsync(
            string installRoot,
            IReadOnlyList<(OneClickKind Kind, string Id)> installed,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(installRoot) || !Directory.Exists(installRoot))
                return;

            var shouldRelaunch = false;
            Interlocked.Increment(ref _busy);
            try
            {
                shouldRelaunch = await RunCoreAsync(installRoot, installed, progress, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                Interlocked.Decrement(ref _busy);
            }

            if (shouldRelaunch && !cancellationToken.IsCancellationRequested)
            {
                DebugLogger.Log("[soft_extract] relaunching game after bake");
                progress?.Report("CSS art and stage previews ready — restarting SSF2…");
                try
                {
                    RelaunchGameAction(installRoot);
                }
                catch (Exception ex)
                {
                    DebugLogger.Log("[soft_extract] relaunch err " + ex.Message);
                }
            }
        }

        private static async Task<bool> RunCoreAsync(
            string installRoot,
            IReadOnlyList<(OneClickKind Kind, string Id)> installed,
            IProgress<string>? progress,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(installRoot) || !Directory.Exists(installRoot))
                return false;

            var characters = new List<string>();
            var stageFolders = new List<string>();
            var stages = new List<string>();
            foreach (var item in installed)
            {
                if (string.IsNullOrWhiteSpace(item.Id))
                    continue;
                if (item.Kind == OneClickKind.Character)
                {
                    characters.Add(item.Id);
                    continue;
                }
                if (item.Kind == OneClickKind.Stage)
                {
                    AddStageIds(installRoot, item.Id, stageFolders, stages);
                    continue;
                }
                if (item.Kind != OneClickKind.Pack)
                    continue;
                var norm = item.Id.Replace('\\', '/');
                var parts = norm.Split('/', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2)
                    continue;
                var leaf = parts[^1];
                if (parts[0].Equals("character", StringComparison.OrdinalIgnoreCase)
                    || parts[0].Equals("characters", StringComparison.OrdinalIgnoreCase))
                    characters.Add(leaf);
                else if (parts[0].Equals("stages", StringComparison.OrdinalIgnoreCase)
                    || parts[0].Equals("stage", StringComparison.OrdinalIgnoreCase))
                    AddStageIds(installRoot, leaf, stageFolders, stages);
            }
            // Folder name + sanitized + info.id so Flash matches Dio_Brando ↔ "Dio Brando" ↔ diojx.
            var charRoot = ShellWorkspaceService.CharacterExpansionsDirectory(installRoot);
            characters = characters
                .SelectMany(id =>
                {
                    var leaf = id.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries)[^1];
                    var sanitized = System.Text.RegularExpressions.Regex.Replace(leaf, @"[^a-zA-Z0-9_]", "_");
                    var ids = new List<string> { leaf, sanitized };
                    var dir = Path.Combine(charRoot, leaf);
                    if (!Directory.Exists(dir) && Directory.Exists(charRoot))
                    {
                        dir = Directory.GetDirectories(charRoot).FirstOrDefault(d =>
                        {
                            var name = Path.GetFileName(d);
                            var san = System.Text.RegularExpressions.Regex.Replace(name, @"[^a-zA-Z0-9_]", "_");
                            return name.Equals(leaf, StringComparison.OrdinalIgnoreCase)
                                || san.Equals(leaf, StringComparison.OrdinalIgnoreCase)
                                || san.Equals(sanitized, StringComparison.OrdinalIgnoreCase);
                        }) ?? dir;
                    }
                    if (Directory.Exists(dir))
                    {
                        try
                        {
                            var infoId = JObject.Parse(File.ReadAllText(Path.Combine(dir, "info.json")))
                                ["id"]?.ToString()?.Trim();
                            if (!string.IsNullOrWhiteSpace(infoId))
                                ids.Add(infoId!);
                        }
                        catch { /* ignore */ }
                    }
                    return ids;
                })
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            stages = stages.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            stageFolders = stageFolders.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            // Remember all newly installed character ids so post-extract passes only touch them
            // instead of walking every folder in expansions/character on every install.
            var installedChars = characters.ToList();

            // FMC misc stamp (and Builder portraits) already wrote PNGs — do not re-capture in SSF2.
            var beforeChars = characters.Count;
            var beforeStages = stages.Count;
            var keptChars = new List<string>();
            foreach (var id in characters)
            {
                if (NeedsCharacterSelectBake(installRoot, id))
                {
                    keptChars.Add(id);
                    continue;
                }
                // PNG already on disk (FMC misc / prior bake) — stamp selectFromHead so Play skips rebake.
                StampExistingSelect(installRoot, id);
            }
            characters = keptChars;
            var missingStageFolders = stageFolders
                .Where(f => StageNeedsPreviewBake(installRoot, f))
                .ToList();
            stages = MissingStagePreviewIds(installRoot, missingStageFolders);
            stageFolders = missingStageFolders;
            if (beforeChars != characters.Count || beforeStages != stages.Count)
            {
                DebugLogger.Log(
                    $"[soft_extract] skip stamped chars={beforeChars - characters.Count} " +
                    $"stages={beforeStages - stages.Count}");
            }

            var wasGameRunning = false;
            var launched = false;
            if (characters.Count > 0 || stages.Count > 0)
            {
                if (IsGameRunningCheck())
                {
                    wasGameRunning = true;
                    DebugLogger.Log($"[soft_extract] closing running game before bake chars={characters.Count} stages={stages.Count}");
                    progress?.Report("Closing SSF2 to generate CSS art and stage previews…");
                    await Task.Run(() => CloseRunningGameAction(), cancellationToken).ConfigureAwait(false);
                    await WaitForGameExitAsync(cancellationToken).ConfigureAwait(false);
                }

                launched = true;
                await RunJobAsync(installRoot, characters, stages, progress, cancellationToken)
                    .ConfigureAwait(false);

                // Soft extract can exit after load-timeouts / id misses while PNGs are still absent.
                // One retry for those folders so Keep / next Play is not a via=boot flood.
                var missing = MissingStagePreviewIds(installRoot, stageFolders);
                if (missing.Count > 0)
                {
                    DebugLogger.Log($"[soft_extract] incomplete stages={missing.Count}");
                    progress?.Report($"Retrying {missing.Count} stage preview(s)…");
                    await RunJobAsync(installRoot, Array.Empty<string>(), missing, progress, cancellationToken)
                        .ConfigureAwait(false);
                    var still = MissingStagePreviewIds(installRoot, stageFolders);
                    if (still.Count > 0)
                        DebugLogger.Log($"[soft_extract] still missing stages={still.Count}");
                }

                // Load-timeout / stall leaves PNGs missing. Boot would queue those via=boot.
                // This job owns them: skip so Play does not continue the extract.
                foreach (var folder in stageFolders)
                {
                    if (!StageNeedsPreviewBake(installRoot, folder))
                        continue;
                    MarkStagePreviewSkipped(installRoot, folder, "extract-left");
                }
            }

            // Only run character post-passes & roster rebuild when characters were actually installed.
            if (installedChars.Count > 0)
            {
                // Soft extract miss (unknown ModHost id): stamp select from charselect so Play skips rebake.
                var fallback = StampFallbackSelectFromCharselect(installRoot, folderOrIds: installedChars);
                if (fallback > 0)
                    DebugLogger.Log($"[soft_extract] fallback select n={fallback}");

                // FMC / prior stamp skips Flash bake — still write AdjustColor costumes.json so Play
                // does not queue select_from_head via=hue for newly added packs without costumes.
                DebugLogger.Log("[soft_extract] phase=hue start");
                var hue = WriteAdjustColorCostumesMissing(installRoot, folderOrIds: installedChars);
                DebugLogger.Log($"[soft_extract] phase=hue done n={hue}");
                if (hue > 0)
                    DebugLogger.Log($"[soft_extract] hue costumes n={hue}");

                // Same for trophy.png — boot mass SWF load OOMs; charselect copy is enough for Stand.
                DebugLogger.Log("[soft_extract] phase=trophy start");
                var trophies = WriteTrophyFromCharselectMissing(installRoot, folderOrIds: installedChars);
                DebugLogger.Log($"[soft_extract] phase=trophy done n={trophies}");
                if (trophies > 0)
                    DebugLogger.Log($"[soft_extract] trophy n={trophies}");
            }

            if (launched)
                await WaitForGameExitAsync(cancellationToken).ConfigureAwait(false);
            else
                DebugLogger.Log("[soft_extract] idle pids=" + GameProcessCount() + " via=skip");

            // Bake roster-index.json only when characters changed (stage/song-only installs skip it).
            if (installedChars.Count > 0)
            {
                try
                {
                    var idx = RosterScale.RosterIndexService.RebuildFromFolders(installRoot);
                    DebugLogger.Log($"[soft_extract] roster_index n={idx.Count}");
                }
                catch (Exception ex)
                {
                    DebugLogger.Log("[soft_extract] roster_index err " + ex.Message);
                }
            }

            DebugLogger.Log("[soft_extract] done");
            DebugLogger.Log("[soft_extract] play allowed");
            progress?.Report("CSS art and stage previews ready.");
            return wasGameRunning;
        }

        /// <summary>
        /// When Soft extract could not bake (unknown id), copy <c>charselect.png</c> → <c>select.png</c>
        /// and set <c>selectFromHead</c> so boot hydrate stays quiet.
        /// </summary>
        public static int StampFallbackSelectFromCharselect(
            string installRoot, IEnumerable<string>? folderOrIds = null)
        {
            var root = ShellWorkspaceService.CharacterExpansionsDirectory(installRoot);
            if (!Directory.Exists(root))
                return 0;
            IEnumerable<string> dirs;
            if (folderOrIds != null)
            {
                dirs = folderOrIds
                    .Select(id =>
                    {
                        var leaf = id.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries)[^1];
                        var direct = Path.Combine(root, leaf);
                        if (Directory.Exists(direct))
                            return direct;
                        return Directory.GetDirectories(root).FirstOrDefault(d =>
                        {
                            var name = Path.GetFileName(d);
                            var san = System.Text.RegularExpressions.Regex.Replace(name, @"[^a-zA-Z0-9_]", "_");
                            return name.Equals(leaf, StringComparison.OrdinalIgnoreCase)
                                || san.Equals(leaf, StringComparison.OrdinalIgnoreCase);
                        });
                    })
                    .Where(d => !string.IsNullOrWhiteSpace(d))
                    .Select(d => d!)
                    .Distinct(StringComparer.OrdinalIgnoreCase);
            }
            else
            {
                dirs = Directory.GetDirectories(root);
            }
            var n = 0;
            foreach (var dir in dirs)
            {
                if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
                    continue;
                if (!NeedsCharacterSelectBake(installRoot, Path.GetFileName(dir)!))
                {
                    StampExistingSelect(installRoot, Path.GetFileName(dir)!);
                    continue;
                }
                var assets = Path.Combine(dir, "assets");
                var select = Path.Combine(assets, "select.png");
                var charselect = Path.Combine(assets, "charselect.png");
                if (!IsCssSelectChip(charselect))
                    continue;
                try
                {
                    Directory.CreateDirectory(assets);
                    File.Copy(charselect, select, overwrite: true);
                    if (!IsCssSelectChip(select))
                    {
                        try { File.Delete(select); } catch { /* ignore */ }
                        continue;
                    }
                    if (CharacterFolderNormalize.EnsureSelectFromHeadStamp(dir, "charselect-fallback"))
                        DebugLogger.Log($"[soft_extract] fallback select id={Path.GetFileName(dir)}");
                    n++;
                }
                catch (Exception ex)
                {
                    DebugLogger.Log($"[soft_extract] fallback fail id={Path.GetFileName(dir)} {ex.Message}");
                }
            }
            return n;
        }

        /// <summary>
        /// Same AdjustColor slot list as Flash <c>writeAdjustColorCostumes</c> so Play hydrate
        /// does not force-load stamped packs only to write <c>costumes.json</c>.
        /// Skips folders that already have <c>costumes.json</c> / <c>costumes.as</c>.
        /// </summary>
        public static int WriteAdjustColorCostumesMissing(
            string installRoot, IEnumerable<string>? folderOrIds = null)
        {
            var root = ShellWorkspaceService.CharacterExpansionsDirectory(installRoot);
            if (!Directory.Exists(root))
                return 0;
            IEnumerable<string> dirs;
            if (folderOrIds != null)
            {
                dirs = folderOrIds
                    .Select(id =>
                    {
                        var leaf = id.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries)[^1];
                        var direct = Path.Combine(root, leaf);
                        if (Directory.Exists(direct))
                            return direct;
                        return Directory.GetDirectories(root).FirstOrDefault(d =>
                        {
                            var name = Path.GetFileName(d);
                            var san = System.Text.RegularExpressions.Regex.Replace(name, @"[^a-zA-Z0-9_]", "_");
                            return name.Equals(leaf, StringComparison.OrdinalIgnoreCase)
                                || san.Equals(leaf, StringComparison.OrdinalIgnoreCase);
                        });
                    })
                    .Where(d => !string.IsNullOrWhiteSpace(d))
                    .Select(d => d!)
                    .Distinct(StringComparer.OrdinalIgnoreCase);
            }
            else
            {
                dirs = Directory.GetDirectories(root);
            }

            // Matches ExpansionSelectFromHead.writeAdjustColorCostumes presets.
            var presets = new (int Hue, int Saturation, int Contrast, bool Base)[]
            {
                (0, 0, 0, true),
                (40, 15, 5, false),
                (75, 10, 0, false),
                (110, 5, 5, false),
                (160, 10, 0, false),
                (200, 15, 5, false),
                (265, 20, 0, false),
                (310, 15, 5, false),
                (0, -70, 20, false),
                (25, 5, 30, false),
            };
            var n = 0;
            foreach (var dir in dirs)
            {
                if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
                    continue;
                var jsonPath = Path.Combine(dir, "costumes.json");
                var asPath = Path.Combine(dir, "costumes.as");
                if (File.Exists(asPath))
                    continue;
                if (File.Exists(jsonPath) && new FileInfo(jsonPath).Length > 32)
                    continue;
                try
                {
                    var slots = new JArray();
                    foreach (var p in presets)
                    {
                        var slot = new JObject
                        {
                            ["hue"] = p.Hue,
                            ["saturation"] = p.Saturation,
                            ["brightness"] = 0,
                            ["contrast"] = p.Contrast,
                            ["paletteSwap"] = new JObject
                            {
                                ["colors"] = new JArray(),
                                ["replacements"] = new JArray(),
                            },
                            ["paletteSwapPA"] = new JObject
                            {
                                ["colors"] = new JArray(),
                                ["replacements"] = new JArray(),
                            },
                        };
                        if (p.Base)
                            slot["base"] = true;
                        slots.Add(slot);
                    }
                    File.WriteAllText(jsonPath, slots.ToString(Formatting.None));
                    DebugLogger.Log($"[soft_extract] hue costumes id={Path.GetFileName(dir)} n={slots.Count}");
                    n++;
                }
                catch (Exception ex)
                {
                    DebugLogger.Log($"[soft_extract] hue fail id={Path.GetFileName(dir)} {ex.Message}");
                }
            }
            return n;
        }

        /// <summary>
        /// Copy <c>charselect.png</c> → <c>trophy.png</c> when missing so Play skips trophy SWF mass-load.
        /// </summary>
        public static int WriteTrophyFromCharselectMissing(
            string installRoot, IEnumerable<string>? folderOrIds = null)
        {
            var root = ShellWorkspaceService.CharacterExpansionsDirectory(installRoot);
            if (!Directory.Exists(root))
                return 0;
            IEnumerable<string> dirs = folderOrIds != null
                ? folderOrIds
                    .Select(id =>
                    {
                        var leaf = id.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries)[^1];
                        var direct = Path.Combine(root, leaf);
                        if (Directory.Exists(direct))
                            return direct;
                        return Directory.GetDirectories(root).FirstOrDefault(d =>
                        {
                            var name = Path.GetFileName(d);
                            var san = System.Text.RegularExpressions.Regex.Replace(name, @"[^a-zA-Z0-9_]", "_");
                            return name.Equals(leaf, StringComparison.OrdinalIgnoreCase)
                                || san.Equals(leaf, StringComparison.OrdinalIgnoreCase);
                        });
                    })
                    .Where(d => !string.IsNullOrWhiteSpace(d))
                    .Select(d => d!)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                : Directory.GetDirectories(root);
            var n = 0;
            foreach (var dir in dirs)
            {
                if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
                    continue;
                var assets = Path.Combine(dir, "assets");
                var trophy = Path.Combine(assets, "trophy.png");
                if (File.Exists(trophy) && new FileInfo(trophy).Length >= 500)
                    continue;
                var charselect = Path.Combine(assets, "charselect.png");
                if (!File.Exists(charselect) || new FileInfo(charselect).Length < 500)
                    continue;
                try
                {
                    Directory.CreateDirectory(assets);
                    File.Copy(charselect, trophy, overwrite: true);
                    DebugLogger.Log($"[soft_extract] trophy id={Path.GetFileName(dir)}");
                    n++;
                }
                catch (Exception ex)
                {
                    DebugLogger.Log($"[soft_extract] trophy fail id={Path.GetFileName(dir)} {ex.Message}");
                }
            }
            return n;
        }

        private static void AddStageIds(
            string installRoot, string folderOrId, List<string> folders, List<string> jobIds)
        {
            var leaf = folderOrId.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries)[^1];
            folders.Add(leaf);
            jobIds.Add(leaf);
            var resourceId = ResolveStageResourceId(installRoot, leaf);
            if (!string.IsNullOrWhiteSpace(resourceId))
                jobIds.Add(resourceId.Trim());
        }

        /// <summary>True when soft extract still needs to bake CSS select for this folder/id.</summary>
        public static bool NeedsCharacterSelectBake(string installRoot, string folderOrId)
        {
            if (string.IsNullOrWhiteSpace(folderOrId))
                return false;
            var leaf = folderOrId.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries)[^1];
            var root = ShellWorkspaceService.CharacterExpansionsDirectory(installRoot);
            var dir = Path.Combine(root, leaf);
            if (!Directory.Exists(dir))
            {
                // Job may list sanitized linkage; try a case-insensitive folder match.
                if (!Directory.Exists(root))
                    return true;
                dir = Directory.GetDirectories(root)
                    .FirstOrDefault(d =>
                    {
                        var name = Path.GetFileName(d);
                        var san = System.Text.RegularExpressions.Regex.Replace(name, @"[^a-zA-Z0-9_]", "_");
                        return name.Equals(leaf, StringComparison.OrdinalIgnoreCase)
                            || san.Equals(leaf, StringComparison.OrdinalIgnoreCase);
                    }) ?? dir;
            }
            if (!Directory.Exists(dir))
                return true;
            try
            {
                var info = JObject.Parse(File.ReadAllText(Path.Combine(dir, "info.json")));
                var portedFrom = info["portedFrom"]?.ToString() ?? "";
                if (portedFrom.StartsWith("RivalsOfAether", StringComparison.OrdinalIgnoreCase))
                {
                    var sel = Path.Combine(dir, "assets", "select.png");
                    if (File.Exists(sel) && new FileInfo(sel).Length >= 500)
                        return false;
                }
            }
            catch { }
            var select = Path.Combine(dir, "assets", "select.png");
            // FMC `{id}_select` is often the full-body portrait. That is not the CSS chip.
            return !IsCssSelectChip(select);
        }

        /// <summary>Baked CSS plate is exactly 44×8 = 352. A smaller FMC sprite (Knuckles 134×205) is not the chip.</summary>
        public const int CssSelectChipSize = 352;

        public static bool IsCssSelectChip(string pngPath)
        {
            if (string.IsNullOrWhiteSpace(pngPath) || !File.Exists(pngPath) || new FileInfo(pngPath).Length < 500)
                return false;
            return TryPngSize(pngPath, out var w, out var h)
                && ((w == CssSelectChipSize && h == CssSelectChipSize)
                    || (w == CssSelectChipPng.ChipWidth && h == CssSelectChipPng.ChipHeight));
        }

        public static bool TryPngSize(string pngPath, out int width, out int height)
        {
            width = 0;
            height = 0;
            try
            {
                var buf = new byte[24];
                using var fs = File.OpenRead(pngPath);
                if (fs.Read(buf, 0, 24) < 24 || buf[0] != 137)
                    return false;
                width = (buf[16] << 24) | (buf[17] << 16) | (buf[18] << 8) | buf[19];
                height = (buf[20] << 24) | (buf[21] << 16) | (buf[22] << 8) | buf[23];
                return width > 0 && height > 0;
            }
            catch
            {
                return false;
            }
        }

        private static void StampExistingSelect(string installRoot, string folderOrId)
        {
            if (string.IsNullOrWhiteSpace(folderOrId))
                return;
            var leaf = folderOrId.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries)[^1];
            var root = ShellWorkspaceService.CharacterExpansionsDirectory(installRoot);
            var dir = Path.Combine(root, leaf);
            if (!Directory.Exists(dir) && Directory.Exists(root))
            {
                dir = Directory.GetDirectories(root)
                    .FirstOrDefault(d =>
                    {
                        var name = Path.GetFileName(d);
                        var san = System.Text.RegularExpressions.Regex.Replace(name, @"[^a-zA-Z0-9_]", "_");
                        return name.Equals(leaf, StringComparison.OrdinalIgnoreCase)
                            || san.Equals(leaf, StringComparison.OrdinalIgnoreCase);
                    }) ?? dir;
            }
            if (!Directory.Exists(dir))
                return;
            if (CharacterFolderNormalize.EnsureSelectFromHeadStamp(dir, "soft_extract"))
                DebugLogger.Log($"[soft_extract] stamp selectFromHead id={Path.GetFileName(dir)}");
        }

        private static bool StageNeedsPreviewBake(string installRoot, string folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
                return false;
            var dir = Path.Combine(ShellWorkspaceService.StageExpansionsDirectory(installRoot), folder);
            if (!Directory.Exists(dir))
                return false;
            if (File.Exists(Path.Combine(dir, StagePreviewSkipFileName)))
                return false;
            try
            {
                var info = JObject.Parse(File.ReadAllText(Path.Combine(dir, "info.json")));
                var portedFrom = info["portedFrom"]?.ToString() ?? "";
                if (!string.IsNullOrWhiteSpace(portedFrom))
                {
                    var portedPreview = Path.Combine(dir, "stagepreview.png");
                    if (File.Exists(portedPreview) && new FileInfo(portedPreview).Length >= 500)
                        return false;
                }
            }
            catch { }
            var preview = Path.Combine(dir, "stagepreview.png");
            return !File.Exists(preview) || new FileInfo(preview).Length < 1000;
        }

        /// <summary>Job ids (folder + resource id) for stage folders still missing stagepreview.png (not skipped).</summary>
        public static List<string> MissingStagePreviewIds(
            string installRoot, IReadOnlyList<string> stageFolders)
        {
            var missing = new List<string>();
            var root = ShellWorkspaceService.StageExpansionsDirectory(installRoot);
            foreach (var folder in stageFolders)
            {
                if (string.IsNullOrWhiteSpace(folder))
                    continue;
                var dir = Path.Combine(root, folder);
                if (!Directory.Exists(dir))
                    continue;
                if (File.Exists(Path.Combine(dir, "stagepreview.png")))
                    continue;
                if (File.Exists(Path.Combine(dir, StagePreviewSkipFileName)))
                    continue;
                missing.Add(folder);
                var id = ResolveStageResourceId(installRoot, folder);
                // Always add the resource id too — case can differ (folder Beta vs id beta).
                if (!string.IsNullOrWhiteSpace(id))
                    missing.Add(id.Trim());
            }
            return missing.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>Write stagepreview.skip so incomplete retry / boot capture leave this id alone.</summary>
        public static bool MarkStagePreviewSkipped(string installRoot, string detailOrId, string reason)
        {
            var folder = FindStageFolder(installRoot, detailOrId);
            if (string.IsNullOrWhiteSpace(folder))
            {
                DebugLogger.Log("[soft_extract] skip miss id=" + (detailOrId ?? "?"));
                return false;
            }
            try
            {
                var path = Path.Combine(folder, StagePreviewSkipFileName);
                File.WriteAllText(path, (reason ?? "stall") + "\n" + DateTime.UtcNow.ToString("o") + "\n");
                var leaf = Path.GetFileName(folder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                DebugLogger.Log($"[soft_extract] skip stage={leaf} reason={reason ?? "stall"}");
                return true;
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[soft_extract] skip fail " + ex.Message);
                return false;
            }
        }

        /// <summary>Resolve expansions/stages/&lt;folder&gt; from a progress detail or resource id.</summary>
        public static string? FindStageFolder(string installRoot, string? detailOrId)
        {
            var key = StripBusySeconds(detailOrId);
            if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(installRoot))
                return null;
            var root = ShellWorkspaceService.StageExpansionsDirectory(installRoot);
            if (!Directory.Exists(root))
                return null;
            var direct = Path.Combine(root, key);
            if (Directory.Exists(direct))
                return direct;
            foreach (var dir in Directory.EnumerateDirectories(root))
            {
                var leaf = Path.GetFileName(dir);
                if (leaf.Equals(key, StringComparison.OrdinalIgnoreCase))
                    return dir;
                try
                {
                    var id = ExpansionInfo.Load(dir)["id"]?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(id)
                        && id.Equals(key, StringComparison.OrdinalIgnoreCase))
                        return dir;
                }
                catch { /* keep scanning */ }
            }
            return null;
        }

        private static string StripBusySeconds(string? detail)
        {
            if (string.IsNullOrWhiteSpace(detail))
                return "";
            var s = detail.Trim();
            var open = s.LastIndexOf(" (", StringComparison.Ordinal);
            if (open > 0 && s.EndsWith(")", StringComparison.Ordinal))
                s = s[..open].Trim();
            return s;
        }

        private static async Task RunJobAsync(
            string installRoot,
            IReadOnlyList<string> characters,
            IReadOnlyList<string> stages,
            IProgress<string>? progress,
            CancellationToken cancellationToken)
        {
            if (characters.Count == 0 && stages.Count == 0)
                return;

            // The previous extract pid must be gone before another SSF2 starts.
            await WaitForGameExitAsync(cancellationToken).ConfigureAwait(false);
            if (GameProcessCount() > 0)
            {
                DebugLogger.Log("[soft_extract] launch refused pids=" + GameProcessCount());
                return;
            }

            // Leave the UI thread before BuildTrust / Process.Start — otherwise the busy
            // overlay freezes on the last pack-install line and Progress never paints.
            await Task.Yield();

            ClearDone(installRoot);
            ClearProgress(installRoot);
            WriteJob(installRoot, characters.ToList(), stages.ToList());
            WriteQuietBoot(installRoot);
            var pausedAirDebug = PauseAirDebugForExtract(installRoot);
            DebugLogger.Log($"[soft_extract] start chars={characters.Count} stages={stages.Count}");
            progress?.Report(
                $"Preparing CSS art and stage previews ({characters.Count} chars, {stages.Count} stages)…");

            Process? proc = null;
            try
            {
                // Do not use ShellDirectLaunchService.Launch — DropMissingFiles / Credits after a
                // Sandbox pack install can hang for minutes with no SSF2 process.
                // BuildTrust hashes expansion SWFs — keep that off the UI thread, and stream progress.
                proc = await Task.Run(
                        () => StartGame(installRoot, progress), cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                ClearJob(installRoot);
                ClearQuietBoot(installRoot);
                ClearProgress(installRoot);
                if (pausedAirDebug) RestoreAirDebugAfterExtract(installRoot);
                throw;
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[soft_extract] launch fail " + ex.Message);
                ClearJob(installRoot);
                ClearQuietBoot(installRoot);
                ClearProgress(installRoot);
                if (pausedAirDebug) RestoreAirDebugAfterExtract(installRoot);
                progress?.Report("Could not start SSF2 for previews: " + ex.Message);
                return;
            }
            if (proc == null)
            {
                DebugLogger.Log("[soft_extract] launch fail reason=null-process");
                ClearJob(installRoot);
                ClearQuietBoot(installRoot);
                ClearProgress(installRoot);
                if (pausedAirDebug) RestoreAirDebugAfterExtract(installRoot);
                progress?.Report("Could not start SSF2 for previews.");
                return;
            }
            DebugLogger.Log("[soft_extract] launch pid=" + proc.Id);
            progress?.Report(
                $"SSF2 started (pid {proc.Id}) — baking {characters.Count} chars, {stages.Count} stages…");

            // Pack installs can queue dozens of stages — 8 minutes was too short.
            var waitMinutes = Math.Clamp(
                3.0 + characters.Count * 0.25 + stages.Count * (25.0 / 60.0),
                3.0,
                45.0);
            var deadline = DateTime.UtcNow.AddMinutes(waitMinutes);
            var waitStarted = DateTime.UtcNow;
            DebugLogger.Log(
                $"[soft_extract] wait_min={waitMinutes:0.#} chars={characters.Count} stages={stages.Count}");
            var progressPath = ProgressPath(installRoot);
            DateTime lastProgressWrite = DateTime.UtcNow;
            string? lastDetailKey = null;
            string? lastReported = null;
            var stalled = false;
            var canceled = false;
            try
            {
                while (DateTime.UtcNow < deadline)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (File.Exists(DonePath(installRoot)))
                    {
                        DebugLogger.Log("[soft_extract] reached done");
                        break;
                    }
                    if (proc.HasExited)
                        break;

                    try
                    {
                        if (File.Exists(progressPath))
                        {
                            var write = File.GetLastWriteTimeUtc(progressPath);
                            if (write > lastProgressWrite)
                                lastProgressWrite = write;
                        }
                    }
                    catch { /* ignore */ }

                    var snap = TryReadProgress(installRoot);
                    var busy = snap.Busy;
                    var detailKey = StripBusySeconds(snap.Detail);
                    var phase = snap.Phase ?? "";
                    if (!string.IsNullOrWhiteSpace(detailKey)
                        && !string.Equals(detailKey, lastDetailKey, StringComparison.OrdinalIgnoreCase))
                    {
                        lastDetailKey = detailKey;
                        lastProgressWrite = DateTime.UtcNow;
                        DebugLogger.Log($"[soft_extract] progress phase={phase} id={detailKey}");
                    }

                    var waitSec = (int)(DateTime.UtcNow - waitStarted).TotalSeconds;
                    // Heartbeat every poll — include elapsed so the line moves before Flash writes progress.
                    if (!string.IsNullOrWhiteSpace(busy))
                        ReportProgressOnce(progress, ref lastReported, $"{busy} ({waitSec}s)");
                    else
                        ReportProgressOnce(progress, ref lastReported,
                            $"Waiting for SSF2 soft extract… ({waitSec}s)");

                    // Stall skip is stages-only — CSS portrait bakes can exceed 45s per id.
                    if (phase.Equals("stages", StringComparison.OrdinalIgnoreCase))
                    {
                        var silentMs = (DateTime.UtcNow - lastProgressWrite).TotalMilliseconds;
                        var busyMs = snap.BusyMs ?? 0;
                        var hung = (busyMs >= StallMs)
                            || (silentMs >= StallMs && !string.IsNullOrWhiteSpace(lastDetailKey));
                        if (hung && !string.IsNullOrWhiteSpace(lastDetailKey)
                            && !detailKeyLooksLikeQueueNoise(lastDetailKey))
                        {
                            DebugLogger.Log(
                                $"[soft_extract] stall id={lastDetailKey} busyMs={busyMs} silentMs={(int)silentMs}");
                            progress?.Report($"Stage preview stuck on {lastDetailKey} — skipping…");
                            MarkStagePreviewSkipped(installRoot, lastDetailKey, "stall");
                            stalled = true;
                            break;
                        }
                    }
                    else if (phase.Equals("boot", StringComparison.OrdinalIgnoreCase) && waitSec >= 60)
                    {
                        DebugLogger.Log($"[soft_extract] boot stall waitSec={waitSec} busyMs={snap.BusyMs ?? 0}");
                        progress?.Report("SSF2 soft extract stalled during boot — stopping…");
                        stalled = true;
                        break;
                    }

                    await Task.Delay(400, cancellationToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                canceled = true;
                throw;
            }
            finally
            {
                try
                {
                    if (!proc.HasExited)
                    {
                        if (stalled)
                        {
                            try { proc.Kill(entireProcessTree: true); }
                            catch { proc.CloseMainWindow(); }
                            proc.WaitForExit(4000);
                        }
                        else
                        {
                            proc.CloseMainWindow();
                            if (!proc.WaitForExit(4000))
                                proc.Kill(entireProcessTree: true);
                        }
                    }
                }
                catch (Exception ex)
                {
                    DebugLogger.Log("[soft_extract] stop " + ex.Message);
                }

                await WaitForGameExitAsync(canceled ? CancellationToken.None : cancellationToken).ConfigureAwait(false);
                ClearJob(installRoot);
                ClearDone(installRoot);
                ClearProgress(installRoot);
                ClearQuietBoot(installRoot);
                if (pausedAirDebug)
                    RestoreAirDebugAfterExtract(installRoot);
            }
        }

        private static bool PauseAirDebugForExtract(string installRoot)
        {
            try
            {
                var debugFile = Path.Combine(installRoot, "META-INF", "AIR", "DEBUG");
                var backupFile = debugFile + ".softextract.bak";
                if (!File.Exists(debugFile))
                    return false;
                if (File.Exists(backupFile))
                    File.Delete(backupFile);
                File.Move(debugFile, backupFile);
                DebugLogger.Log("[soft_extract] air debug paused");
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void RestoreAirDebugAfterExtract(string installRoot)
        {
            try
            {
                var debugFile = Path.Combine(installRoot, "META-INF", "AIR", "DEBUG");
                var backupFile = debugFile + ".softextract.bak";
                if (File.Exists(backupFile))
                {
                    if (File.Exists(debugFile))
                        File.Delete(backupFile);
                    else
                        File.Move(backupFile, debugFile);
                    DebugLogger.Log("[soft_extract] air debug restored");
                }
            }
            catch { }
        }

        /// <summary>Test seam. Production is <see cref="LaunchForReal"/>.</summary>
        public static Func<string, IProgress<string>?, Process> StartGame { get; set; } =
            LaunchForReal;

        /// <summary>Start SSF2 for soft extract without mappings drop / credits work.</summary>
        public static Process LaunchForReal(string installRoot, IProgress<string>? progress = null)
        {
            ShellWorkspaceService.EnsureExpansionsLayout(installRoot);
            ShellDirectLaunchService.ClearCommand(installRoot);
            progress?.Report("Checking expansion SWFs…");
            ShellSwfGuard.Ensure(installRoot, progress);
            var exe = ShellWorkspaceService.FindGameExecutable(installRoot)
                      ?? throw new FileNotFoundException(
                          "Could not find SSF2.exe in the SSF2 Shell build folder.",
                          installRoot);
            progress?.Report("Starting SSF2 for soft extract…");
            ShellDirectLaunchService.RaiseGameStarting();
            return Process.Start(new ProcessStartInfo(exe)
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(exe) ?? installRoot
            }) ?? throw new InvalidOperationException("SSF2.exe did not start.");
        }

        private static void ReportProgressOnce(
            IProgress<string>? progress, ref string? last, string message)
        {
            if (progress == null || string.IsNullOrWhiteSpace(message))
                return;
            if (string.Equals(last, message, StringComparison.Ordinal))
                return;
            last = message;
            progress.Report(message);
        }

        public static string ProgressPath(string installRoot) =>
            Path.Combine(ShellWorkspaceService.StateDirectory(installRoot), "extract.progress.json");

        private static bool detailKeyLooksLikeQueueNoise(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return true;
            return key.Equals("starting…", StringComparison.OrdinalIgnoreCase)
                || key.Equals("queueing…", StringComparison.OrdinalIgnoreCase)
                || key.StartsWith("loading ", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Busy label + 0..1 fraction + busyMs from <c>extract.progress.json</c>.</summary>
        public static (string? Busy, double? Fraction, int? BusyMs, string? Detail, string? Phase)
            TryReadProgress(string installRoot)
        {
            try
            {
                var path = ProgressPath(installRoot);
                if (!File.Exists(path))
                    return (null, null, null, null, null);
                var tok = JObject.Parse(File.ReadAllText(path));
                var phase = tok["phase"]?.ToString() ?? "";
                var current = tok["current"]?.Value<int>() ?? 0;
                var total = tok["total"]?.Value<int>() ?? 0;
                var detail = tok["detail"]?.ToString() ?? "";
                var busyMs = tok["busyMs"]?.Value<int>();
                double? fraction = total > 0 ? Math.Clamp((double)current / total, 0, 1) : null;
                string busy;
                if (phase.Equals("characters", StringComparison.OrdinalIgnoreCase))
                {
                    busy = string.IsNullOrWhiteSpace(detail)
                        ? $"CSS portraits {current}/{total}…"
                        : $"CSS portraits {current}/{total}: {detail}";
                }
                else if (phase.Equals("stages", StringComparison.OrdinalIgnoreCase))
                {
                    busy = string.IsNullOrWhiteSpace(detail)
                        ? $"Stage previews {current}/{total}…"
                        : $"Stage previews {current}/{total}: {detail}";
                }
                else if (phase.Equals("done", StringComparison.OrdinalIgnoreCase))
                    busy = "Finishing preview bake…";
                else
                {
                    busy = total > 0
                        ? $"Starting preview bake ({total} items)…"
                        : "Starting preview bake…";
                    fraction = null;
                }
                return (busy, fraction, busyMs, detail, phase);
            }
            catch
            {
                return (null, null, null, null, null);
            }
        }

        private static void ClearProgress(string installRoot)
        {
            try
            {
                var path = ProgressPath(installRoot);
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch { /* ignore */ }
        }

        private static void WriteJob(string installRoot, List<string> characters, List<string> stages)
        {
            ShellWorkspaceService.EnsureRuntimeState(installRoot);
            var payload = new JObject
            {
                ["characters"] = new JArray(characters),
                ["stages"] = new JArray(stages),
                ["writtenUtc"] = DateTime.UtcNow.ToString("o")
            };
            File.WriteAllText(JobPath(installRoot), payload.ToString(Formatting.Indented));
        }

        private static void WriteQuietBoot(string installRoot)
        {
            ShellWorkspaceService.EnsureRuntimeState(installRoot);
            var path = Path.Combine(ShellWorkspaceService.StateDirectory(installRoot), "boot.json");
            JObject payload;
            try
            {
                payload = File.Exists(path) ? JObject.Parse(File.ReadAllText(path)) : new JObject();
            }
            catch
            {
                payload = new JObject();
            }
            payload["bootIntro"] = "skip";
            payload["attractMode"] = false;
            payload["extract"] = true;
            payload["writtenUtc"] = DateTime.UtcNow.ToString("o");
            File.WriteAllText(path, payload.ToString(Formatting.Indented));
        }

        private static void ClearJob(string installRoot)
        {
            try
            {
                var path = JobPath(installRoot);
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch { /* ignore */ }
        }

        private static void ClearDone(string installRoot)
        {
            try
            {
                var path = DonePath(installRoot);
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch { /* ignore */ }
        }

        /// <summary>
        /// No SSF2 process before the next extract launch or before Play is allowed.
        /// A stall kill's <c>Process</c> handle can exit while the real game is still writing the log.
        /// </summary>
        private static async Task WaitForGameExitAsync(CancellationToken cancellationToken)
        {
            var killAfter = DateTime.UtcNow.AddSeconds(6);
            var giveUp = DateTime.UtcNow.AddSeconds(20);
            var killed = false;
            while (GameProcessCount() > 0 && DateTime.UtcNow < giveUp)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!killed && DateTime.UtcNow >= killAfter)
                {
                    KillGameProcesses();
                    killed = true;
                }
                await Task.Delay(250, cancellationToken).ConfigureAwait(false);
            }
            DebugLogger.Log("[soft_extract] idle pids=" + GameProcessCount());
        }

        private static int GameProcessCount()
        {
            var n = 0;
            foreach (var exe in ShellWorkspaceService.GameExeNames)
            {
                var name = Path.GetFileNameWithoutExtension(exe);
                n += CountAndDispose(name);
            }
            n += CountAndDispose("adl");
            return n;
        }

        private static int CountAndDispose(string name)
        {
            try
            {
                var found = Process.GetProcessesByName(name);
                var count = found.Length;
                foreach (var p in found)
                    p.Dispose();
                return count;
            }
            catch { return 0; }
        }

        private static void KillGameProcesses()
        {
            foreach (var exe in ShellWorkspaceService.GameExeNames)
            {
                var name = Path.GetFileNameWithoutExtension(exe);
                Process[] found;
                try { found = Process.GetProcessesByName(name); }
                catch { continue; }
                foreach (var proc in found)
                {
                    try
                    {
                        if (!proc.HasExited)
                            proc.Kill(entireProcessTree: true);
                    }
                    catch { /* already gone */ }
                    finally { proc.Dispose(); }
                }
            }
            Process[] adl;
            try { adl = Process.GetProcessesByName("adl"); }
            catch { return; }
            foreach (var proc in adl)
            {
                try
                {
                    if (!proc.HasExited)
                        proc.Kill(entireProcessTree: true);
                }
                catch { /* already gone */ }
                finally { proc.Dispose(); }
            }
        }

        /// <summary>
        /// Call before every normal Play. Leftover <c>extract.json</c> / quiet boot from a manual
        /// or crashed soft extract would otherwise re-enter preview bake and look like a freeze.
        /// </summary>
        public static void EnsureNormalBoot(string installRoot)
        {
            if (string.IsNullOrWhiteSpace(installRoot))
                return;
            ClearJob(installRoot);
            ClearDone(installRoot);
            ClearProgress(installRoot);
            ClearQuietBoot(installRoot);
            // One-shot migrate: write roster-index.json when missing so Play skips folder walk.
            try
            {
                RosterScale.RosterIndexService.EnsureIndex(installRoot);
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[soft_extract] roster_index ensure err " + ex.Message);
            }
        }

        /// <summary>Remove extract/skip flags so the next Play is a normal boot.</summary>
        private static void ClearQuietBoot(string installRoot)
        {
            var path = Path.Combine(ShellWorkspaceService.StateDirectory(installRoot), "boot.json");
            try
            {
                if (!File.Exists(path))
                    return;
                var payload = JObject.Parse(File.ReadAllText(path));
                payload.Remove("extract");
                if (string.Equals((string?)payload["bootIntro"], "skip", StringComparison.OrdinalIgnoreCase))
                    payload["bootIntro"] = "default";
                if (payload["attractMode"] != null && payload["attractMode"]!.Type == JTokenType.Boolean
                    && payload["attractMode"]!.Value<bool>() == false)
                    payload["attractMode"] = true;
                payload["writtenUtc"] = DateTime.UtcNow.ToString("o");
                File.WriteAllText(path, payload.ToString(Formatting.Indented));
                DebugLogger.Log("[soft_extract] boot cleared");
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[soft_extract] boot clear skip " + ex.Message);
            }
        }

        /// <summary>Soft extract / capture keys are resource ids; folder names may have spaces.</summary>
        public static string ResolveStageResourceId(string installRoot, string folderOrId)
        {
            if (string.IsNullOrWhiteSpace(folderOrId))
                return folderOrId ?? "";
            var folder = Path.Combine(ShellWorkspaceService.StageExpansionsDirectory(installRoot), folderOrId);
            if (Directory.Exists(folder))
            {
                var id = ExpansionInfo.Load(folder)["id"]?.ToString();
                if (!string.IsNullOrWhiteSpace(id))
                    return id.Trim();
                try { return ShellCharacterCloneService.ExpansionGameId(folderOrId); }
                catch { /* keep */ }
            }
            return folderOrId.Trim();
        }
    }
}
