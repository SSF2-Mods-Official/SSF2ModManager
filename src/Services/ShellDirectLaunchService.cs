using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Writes a one-shot launch command that the Shell <c>manager_bridge</c> pack reads after boot
    /// so Mod Manager can open Character Select / Stage Select without patching engine2.
    /// </summary>
    public static class ShellDirectLaunchService
    {
        public const string RelativePath = @"expansions\state\launch.json";
        public const string ScreenHome = "home";
        public const string ScreenCss = "css";
        public const string ScreenTraining = "training_css";
        public const string ScreenSss = "sss";
        public const string ScreenSssEdit = "sssedit";
        public const string ScreenJukebox = "jukebox";
        public const string ScreenCssEdit = "cssedit";
        public const string ScreenVaultCostumes = "vault";
        public const string ScreenMenuBg = "menubg";
        public const string ScreenModMenuIntros = "mod_menu_intros";

        /// <summary>Test seams for running-game detection and closing.</summary>
        public static Func<bool> IsGameRunningCheck { get; set; } = ShellConfigureLaunchService.IsGameRunning;
        public static Action CloseRunningGameAction { get; set; } = static () => ShellConfigureLaunchService.CloseRunningGame();

        /// <summary>Fires when a launch is about to start SSF2.exe. Already-running games do not raise it.</summary>
        public static event Action? GameStarting;

        public static void RaiseGameStarting()
        {
            try { GameStarting?.Invoke(); }
            catch { /* the player pause must not block the launch */ }
        }

        public static string GetLaunchFilePath(string installRoot) =>
            Path.Combine(installRoot, RelativePath);

        public static void WriteCommand(string installRoot, string screen, IDictionary<string, object?>? extra = null)
        {
            if (string.IsNullOrWhiteSpace(installRoot))
                throw new ArgumentException("Install root is required.", nameof(installRoot));
            ShellWorkspaceService.EnsureRuntimeState(installRoot);
            var path = GetLaunchFilePath(installRoot);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var payload = new Dictionary<string, object?>
            {
                ["screen"] = string.IsNullOrWhiteSpace(screen) ? ScreenHome : screen.Trim().ToLowerInvariant(),
                ["writtenUtc"] = DateTime.UtcNow.ToString("o")
            };
            if (extra != null)
            {
                foreach (var pair in extra)
                    payload[pair.Key] = pair.Value;
            }
            File.WriteAllText(path, JsonConvert.SerializeObject(payload, Formatting.Indented));
        }

        public static void ClearCommand(string installRoot)
        {
            try
            {
                var path = GetLaunchFilePath(installRoot);
                if (File.Exists(path)) File.Delete(path);
            }
            catch { /* ignore */ }
        }

        public static Process? Launch(string installRoot, string? screen = null, IDictionary<string, object?>? extra = null, bool skipTrustCheck = false)
        {
            if (SoftExtractService.IsBusy)
            {
                DebugLogger.Log("[soft_extract] play blocked");
                return null;
            }
            SoftExtractService.EnsureNormalBoot(installRoot);
            if (!skipTrustCheck)
                ShellSwfGuard.Ensure(installRoot);
            if (!string.IsNullOrWhiteSpace(screen)
                && !string.Equals(screen, ScreenHome, StringComparison.OrdinalIgnoreCase))
            {
                WriteCommand(installRoot, screen, extra);
            }
            else
            {
                ClearCommand(installRoot);
            }

            var needClose = IsGameRunningCheck();
            var exe = FindPlayExe(installRoot);

            try { ContentPackService.EnsureBuiltInModsInIndex(installRoot); } catch { }
            try { CreditsService.Update(installRoot); } catch { }
            try { PortedContentService.DisableMismatchedPorts(installRoot); } catch { }
            try
            {
                var dropped = MappingsEditService.DropMissingFiles(installRoot);
                if (dropped.Count > 0)
                    DebugLogger.Log("[mappings] dropped missing " + string.Join(",", dropped));
            }
            catch { }

            RaiseGameStarting();
            StartOffUi(new ProcessStartInfo(exe)
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(exe) ?? installRoot
            }, closeFirst: needClose);
            return null;
        }

        /// <summary>
        /// Picks a random stock fighter id from <c>data/character</c>, falling back to <c>mario</c> when none are on disk.
        /// </summary>
        public static string PickRandomVanillaCharacter(string installRoot, string? excludeId = null, Random? rng = null)
        {
            var folder = ShellWorkspaceService.CharacterDirectory(installRoot);
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (Directory.Exists(folder))
            {
                foreach (var file in Directory.GetFiles(folder, "*.swf").Concat(Directory.GetFiles(folder, "*.ssf")))
                {
                    var id = Path.GetFileNameWithoutExtension(file);
                    if (string.IsNullOrWhiteSpace(id)) continue;
                    if (id.Equals("random", StringComparison.OrdinalIgnoreCase)) continue;
                    if (MappingsEditService.IsPlaceholderId(id)) continue;
                    if (!string.IsNullOrWhiteSpace(excludeId)
                        && id.Equals(excludeId, StringComparison.OrdinalIgnoreCase))
                        continue;
                    ids.Add(id);
                }
            }
            if (ids.Count == 0)
                return "mario";
            var list = ids.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
            var random = rng ?? Random.Shared;
            return list[random.Next(list.Count)];
        }

        /// <summary>Resolves the Training mode stage id (<c>traininggrid</c> when present, otherwise <c>battlefield</c>).</summary>
        public static string ResolveTrainingStage(string installRoot)
        {
            var stageDir = Path.Combine(installRoot, "data", "stage");
            if (File.Exists(Path.Combine(stageDir, "traininggrid.swf"))
                || File.Exists(Path.Combine(stageDir, "traininggrid.ssf")))
                return "traininggrid";
            return "battlefield";
        }

        /// <summary>Builds the <c>launch.json</c> extra payload that jumps directly into Training mode.</summary>
        public static Dictionary<string, object?> BuildTrainingTestExtra(
            string installRoot, string playerCharacterId, string opponentCharacterId, string? stageIdOverride = null)
        {
            return new Dictionary<string, object?>
            {
                ["bootIntro"] = "skip",
                ["match"] = new Dictionary<string, object?>
                {
                    ["immediate"] = true,
                    ["stage"] = string.IsNullOrWhiteSpace(stageIdOverride)
                        ? ResolveTrainingStage(installRoot)
                        : stageIdOverride.Trim(),
                    ["hazards"] = true,
                    ["players"] = new object[]
                    {
                        new Dictionary<string, object?>
                        {
                            ["character"] = playerCharacterId,
                            ["exist"] = true,
                            ["human"] = true,
                            ["level"] = 1
                        },
                        new Dictionary<string, object?>
                        {
                            ["character"] = opponentCharacterId,
                            ["exist"] = true,
                            ["human"] = false,
                            ["level"] = 1
                        },
                        new Dictionary<string, object?>
                        {
                            ["character"] = "",
                            ["exist"] = false,
                            ["human"] = false,
                            ["level"] = 1
                        },
                        new Dictionary<string, object?>
                        {
                            ["character"] = "",
                            ["exist"] = false,
                            ["human"] = false,
                            ["level"] = 1
                        }
                    }
                }
            };
        }

        /// <summary>
        /// Immediately launches Training mode on <paramref name="stageId"/> with Mario vs a random vanilla character.
        /// </summary>
        public static Process? LaunchStageTest(string installRoot, string stageId, Random? rng = null)
        {
            if (string.IsNullOrWhiteSpace(stageId))
                throw new ArgumentException("Stage id is required.", nameof(stageId));
            var p1 = PickRandomVanillaCharacter(installRoot, excludeId: null, rng: rng);
            var p2 = PickRandomVanillaCharacter(installRoot, excludeId: p1, rng: rng);
            var extra = BuildTrainingTestExtra(installRoot, p1, p2, stageId.Trim());
            return Launch(installRoot, ScreenTraining, extra);
        }

        /// <summary>
        /// Immediately launches <paramref name="characterId"/> into Training mode against a random vanilla character.
        /// </summary>
        public static Process? LaunchTrainingTest(string installRoot, string characterId, Random? rng = null)
        {
            if (string.IsNullOrWhiteSpace(characterId))
                return Launch(installRoot, ScreenCss);
            var opponent = PickRandomVanillaCharacter(installRoot, excludeId: characterId, rng: rng);
            var extra = BuildTrainingTestExtra(installRoot, characterId, opponent);
            DebugLogger.Log($"[launch] training test p1={characterId} p2={opponent}");
            return Launch(installRoot, ScreenTraining, extra);
        }

        /// <summary>
        /// Play. Starts the game exe in the Shell folder and returns. Does not write boot prefs,
        /// merge controller profiles, update credits, or clear launch.json.
        /// </summary>
        public static void StartGame(string installRoot)
        {
            var exe = ShellWorkspaceService.FindGameExecutableAtRoot(installRoot)
                      ?? throw new FileNotFoundException(
                          "Could not find an .exe in the SSF2 Shell folder.",
                          installRoot);
            try { ContentPackService.EnsureBuiltInModsInIndex(installRoot); } catch { }
            EnsureAirErrorReportingConfig();
            DebugLogger.Log("[launch] exe=" + Path.GetFileName(exe) + " via=direct");
            RaiseGameStarting();
            StartProcess(new ProcessStartInfo(exe)
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(exe) ?? installRoot
            });
        }

        /// <summary>
        /// Ensures %USERPROFILE%\mm.cfg enables AIR runtime error reporting and removes any
        /// stale TraceOutputFileName pointing at a non-existent directory so flashlog.txt works.
        /// </summary>
        internal static void EnsureAirErrorReportingConfig()
        {
            try
            {
                var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (string.IsNullOrWhiteSpace(profile))
                    return;
                var mmPath = Path.Combine(profile, "mm.cfg");
                var lines = File.Exists(mmPath)
                    ? File.ReadAllLines(mmPath).ToList()
                    : new List<string>();
                var changed = !File.Exists(mmPath);
                var hasErr = false;
                var hasTrace = false;
                for (var i = lines.Count - 1; i >= 0; i--)
                {
                    var trimmed = lines[i].Trim();
                    if (trimmed.StartsWith("ErrorReportingEnable=", StringComparison.OrdinalIgnoreCase))
                    {
                        hasErr = true;
                        if (!trimmed.Equals("ErrorReportingEnable=1", StringComparison.OrdinalIgnoreCase))
                        {
                            lines[i] = "ErrorReportingEnable=1";
                            changed = true;
                        }
                    }
                    else if (trimmed.StartsWith("TraceOutputFileEnable=", StringComparison.OrdinalIgnoreCase))
                    {
                        hasTrace = true;
                        if (!trimmed.Equals("TraceOutputFileEnable=1", StringComparison.OrdinalIgnoreCase))
                        {
                            lines[i] = "TraceOutputFileEnable=1";
                            changed = true;
                        }
                    }
                    else if (trimmed.StartsWith("TraceOutputFileName=", StringComparison.OrdinalIgnoreCase))
                    {
                        var target = trimmed["TraceOutputFileName=".Length..].Trim().Trim('"');
                        var parent = string.IsNullOrWhiteSpace(target) ? null : Path.GetDirectoryName(target);
                        if (string.IsNullOrWhiteSpace(parent) || !Directory.Exists(parent))
                        {
                            lines.RemoveAt(i);
                            changed = true;
                        }
                    }
                }
                if (!hasErr)
                {
                    lines.Add("ErrorReportingEnable=1");
                    changed = true;
                }
                if (!hasTrace)
                {
                    lines.Add("TraceOutputFileEnable=1");
                    changed = true;
                }
                if (changed)
                    File.WriteAllLines(mmPath, lines, new System.Text.UTF8Encoding(false));
            }
            catch
            {
            }
        }

        private static string FindPlayExe(string installRoot)
        {
            return ShellWorkspaceService.FindGameExecutable(installRoot)
                   ?? throw new FileNotFoundException(
                       "Could not find an .exe in the SSF2 Shell folder.",
                       installRoot);
        }

        /// <summary>Test seam. Production calls <see cref="Process.Start(ProcessStartInfo)"/>.</summary>
        public static Func<ProcessStartInfo, Process?> StartProcess { get; set; } =
            static psi => Process.Start(psi);

        /// <summary>
        /// Shell execute waits until the new process is idle. That wait must not run on the UI thread.
        /// </summary>
        public static void StartOffUi(ProcessStartInfo psi, bool closeFirst = false)
        {
            var closeFn = CloseRunningGameAction;
            var startFn = StartProcess;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    if (closeFirst)
                        closeFn();
                    startFn(psi);
                }
                catch (Exception ex) { DebugLogger.Log("[launch] " + ex.Message); }
            });
        }
    }
}
