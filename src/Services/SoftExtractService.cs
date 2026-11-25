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
                    stages.Add(ResolveStageResourceId(installRoot, item.Id));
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
                    stages.Add(ResolveStageResourceId(installRoot, leaf));
            }
            characters = characters.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            stages = stages.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (characters.Count == 0 && stages.Count == 0)
                return;

            if (ShellConfigureLaunchService.IsGameRunning())
            {
                // Do not leave extract.json — a leftover job would quit the next Play after stamp bake.
                DebugLogger.Log($"[soft_extract] skip running chars={characters.Count} stages={stages.Count}");
                progress?.Report("Game is open — CSS art and stage previews finish on the next cold boot.");
                return;
            }

            ClearDone(installRoot);
            WriteJob(installRoot, characters, stages);
            WriteQuietBoot(installRoot);
            DebugLogger.Log($"[soft_extract] start chars={characters.Count} stages={stages.Count}");
            progress?.Report("Preparing CSS art and stage previews…");

            Process? proc = null;
            try
            {
                proc = ShellDirectLaunchService.Launch(installRoot);
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[soft_extract] launch fail " + ex.Message);
                ClearJob(installRoot);
                ClearQuietBoot(installRoot);
                return;
            }

            var deadline = DateTime.UtcNow.AddMinutes(8);
            while (DateTime.UtcNow < deadline)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (File.Exists(DonePath(installRoot)))
                    break;
                if (proc != null && proc.HasExited)
                    break;
                await Task.Delay(400, cancellationToken);
            }

            try
            {
                if (proc != null && !proc.HasExited)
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
            ClearQuietBoot(installRoot);
            DebugLogger.Log("[soft_extract] done");
            progress?.Report("CSS art and stage previews ready.");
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
