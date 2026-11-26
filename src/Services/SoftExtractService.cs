using System.Diagnostics;
using System.IO;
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
            // Include folder name + sanitized id so Flash wantsCharacter matches Dio_Brando ↔ "Dio Brando".
            characters = characters
                .SelectMany(id =>
                {
                    var leaf = id.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries)[^1];
                    var sanitized = System.Text.RegularExpressions.Regex.Replace(leaf, @"[^a-zA-Z0-9_]", "_");
                    return new[] { leaf, sanitized };
                })
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            stages = stages.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            stageFolders = stageFolders.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (characters.Count == 0 && stages.Count == 0)
                return;

            if (ShellConfigureLaunchService.IsGameRunning())
            {
                // Do not leave extract.json — a leftover job would quit the next Play after stamp bake.
                DebugLogger.Log($"[soft_extract] skip running chars={characters.Count} stages={stages.Count}");
                progress?.Report("Game is open — CSS art and stage previews finish on the next cold boot.");
                return;
            }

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

            DebugLogger.Log("[soft_extract] done");
            progress?.Report("CSS art and stage previews ready.");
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

        /// <summary>Job ids (folder + resource id) for stage folders still missing stagepreview.png.</summary>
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
                missing.Add(folder);
                var id = ResolveStageResourceId(installRoot, folder);
                // Always add the resource id too — case can differ (folder Beta vs id beta).
                if (!string.IsNullOrWhiteSpace(id))
                    missing.Add(id.Trim());
            }
            return missing.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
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

            // Leave the UI thread before BuildTrust / Process.Start — otherwise the busy
            // overlay freezes on the last pack-install line and Progress never paints.
            await Task.Yield();

            ClearDone(installRoot);
            ClearProgress(installRoot);
            WriteJob(installRoot, characters.ToList(), stages.ToList());
            WriteQuietBoot(installRoot);
            DebugLogger.Log($"[soft_extract] start chars={characters.Count} stages={stages.Count}");
            progress?.Report(
                $"Preparing CSS art and stage previews ({characters.Count} chars, {stages.Count} stages)…");

            Process? proc = null;
            try
            {
                // Do not use ShellDirectLaunchService.Launch — DropMissingFiles / Credits after a
                // Sandbox pack install can hang for minutes with no SSF2 process.
                // BuildTrust hashes expansion SWFs — keep that off the UI thread.
                proc = await Task.Run(() => LaunchExtractGame(installRoot), cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[soft_extract] launch fail " + ex.Message);
                ClearJob(installRoot);
                ClearQuietBoot(installRoot);
                ClearProgress(installRoot);
                progress?.Report("Could not start SSF2 for previews: " + ex.Message);
                return;
            }
            if (proc == null)
            {
                DebugLogger.Log("[soft_extract] launch fail reason=null-process");
                ClearJob(installRoot);
                ClearQuietBoot(installRoot);
                ClearProgress(installRoot);
                progress?.Report("Could not start SSF2 for previews.");
                return;
            }
            DebugLogger.Log("[soft_extract] launch pid=" + proc.Id);
            progress?.Report("Baking CSS art and stage previews…");

            // Pack installs can queue dozens of stages — 8 minutes was too short.
            var waitMinutes = Math.Clamp(
                3.0 + characters.Count * 0.25 + stages.Count * (25.0 / 60.0),
                3.0,
                45.0);
            var deadline = DateTime.UtcNow.AddMinutes(waitMinutes);
            DebugLogger.Log(
                $"[soft_extract] wait_min={waitMinutes:0.#} chars={characters.Count} stages={stages.Count}");
            string? lastBusy = null;
            double lastFrac = -1;
            while (DateTime.UtcNow < deadline)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (File.Exists(DonePath(installRoot)))
                    break;
                if (proc.HasExited)
                    break;
                var snap = TryReadProgress(installRoot);
                var busy = snap.Busy;
                var frac = snap.Fraction ?? -1;
                if ((!string.IsNullOrWhiteSpace(busy) && !string.Equals(busy, lastBusy, StringComparison.Ordinal))
                    || (frac >= 0 && Math.Abs(frac - lastFrac) > 0.0001))
                {
                    lastBusy = busy ?? lastBusy;
                    lastFrac = frac;
                    if (!string.IsNullOrWhiteSpace(busy))
                        progress?.Report(busy!);
                }
                await Task.Delay(400, cancellationToken).ConfigureAwait(false);
            }

            try
            {
                if (!proc.HasExited)
                {
                    proc.CloseMainWindow();
                    if (!proc.WaitForExit(4000))
                        proc.Kill(entireProcessTree: true);
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[soft_extract] stop " + ex.Message);
            }

            ClearJob(installRoot);
            ClearDone(installRoot);
            ClearProgress(installRoot);
            ClearQuietBoot(installRoot);
        }

        /// <summary>Start SSF2 for soft extract without mappings drop / credits work.</summary>
        private static Process LaunchExtractGame(string installRoot)
        {
            ShellWorkspaceService.EnsureExpansionsLayout(installRoot);
            ShellDirectLaunchService.ClearCommand(installRoot);
            ShellSwfGuard.Ensure(installRoot);
            var exe = ShellWorkspaceService.FindGameExecutable(installRoot)
                      ?? throw new FileNotFoundException(
                          "Could not find SSF2.exe in the SSF2 Shell build folder.",
                          installRoot);
            ShellDirectLaunchService.RaiseGameStarting();
            return Process.Start(new ProcessStartInfo(exe)
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(exe) ?? installRoot
            }) ?? throw new InvalidOperationException("SSF2.exe did not start.");
        }

        public static string ProgressPath(string installRoot) =>
            Path.Combine(ShellWorkspaceService.StateDirectory(installRoot), "extract.progress.json");

        /// <summary>Busy label + 0..1 fraction from <c>extract.progress.json</c> (null fraction = indeterminate).</summary>
        public static (string? Busy, double? Fraction) TryReadProgress(string installRoot)
        {
            try
            {
                var path = ProgressPath(installRoot);
                if (!File.Exists(path))
                    return (null, null);
                var tok = JObject.Parse(File.ReadAllText(path));
                var phase = tok["phase"]?.ToString() ?? "";
                var current = tok["current"]?.Value<int>() ?? 0;
                var total = tok["total"]?.Value<int>() ?? 0;
                var detail = tok["detail"]?.ToString() ?? "";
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
                return (busy, fraction);
            }
            catch
            {
                return (null, null);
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
