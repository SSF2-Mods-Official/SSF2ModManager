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
        public const string ScreenSss = "sss";
        public const string ScreenSssEdit = "sssedit";
        public const string ScreenJukebox = "jukebox";
        public const string ScreenCssEdit = "cssedit";
        public const string ScreenVaultCostumes = "vault";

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

        public static Process? Launch(string installRoot, string? screen = null, IDictionary<string, object?>? extra = null)
        {
            if (SoftExtractService.IsBusy)
            {
                DebugLogger.Log("[soft_extract] play blocked");
                return null;
            }
            SoftExtractService.EnsureNormalBoot(installRoot);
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

            if (ShellConfigureLaunchService.IsGameRunning())
            {
                var live = string.IsNullOrWhiteSpace(screen) ? ScreenHome : screen.Trim().ToLowerInvariant();
                if (!string.Equals(live, ScreenHome, StringComparison.OrdinalIgnoreCase))
                {
                    var payload = new JObject
                    {
                        ["op"] = "applyLaunch",
                        ["screen"] = live
                    };
                    if (extra != null)
                    {
                        foreach (var pair in extra)
                        {
                            if (pair.Value != null)
                                payload[pair.Key] = JToken.FromObject(pair.Value);
                        }
                    }
                    ShellConfigureLaunchService.WriteCmd(installRoot, payload);
                }
                ShellConfigureLaunchService.FocusGameWindow();
                return null;
            }

            var exe = FindBetaExe(installRoot);

            try { CreditsService.Update(installRoot); } catch { }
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
            });
            return null;
        }

        /// <summary>
        /// Play. Starts Super Smash Flash 2 Beta.exe and returns. Does not write boot prefs,
        /// merge controller profiles, update credits, or clear launch.json.
        /// </summary>
        public static void StartGame(string installRoot)
        {
            var exe = FindBetaExe(installRoot);
            DebugLogger.Log("[launch] exe=" + Path.GetFileName(exe));
            RaiseGameStarting();
            StartOffUi(new ProcessStartInfo(exe)
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(exe) ?? installRoot
            });
        }

        private static string FindBetaExe(string installRoot)
        {
            var name = ShellWorkspaceService.GameExeName;
            var direct = Path.Combine(installRoot, name);
            if (File.Exists(direct))
                return direct;
            var found = ShellWorkspaceService.FindGameExecutable(installRoot);
            if (found != null && found.EndsWith(name, StringComparison.OrdinalIgnoreCase))
                return found;
            throw new FileNotFoundException(
                "Could not find Super Smash Flash 2 Beta.exe in the SSF2 Shell build folder.",
                installRoot);
        }

        /// <summary>Test seam. Production calls <see cref="Process.Start(ProcessStartInfo)"/>.</summary>
        public static Func<ProcessStartInfo, Process?> StartProcess { get; set; } =
            static psi => Process.Start(psi);

        /// <summary>
        /// Shell execute waits until the new process is idle. That wait must not run on the UI thread.
        /// </summary>
        public static void StartOffUi(ProcessStartInfo psi)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { StartProcess(psi); }
                catch (Exception ex) { DebugLogger.Log("[launch] " + ex.Message); }
            });
        }
    }
}
