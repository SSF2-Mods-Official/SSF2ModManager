using System;
using System.IO;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Reads and writes the build update channel (.ssf2-build-channel) shared with Check for Updates.exe.
    /// Absent or "master" = Stable; "experimental" = Experimental branch.
    /// </summary>
    public static class BuildChannelService
    {
        public const string ChannelFileName = ".ssf2-build-channel";
        public const string StableBranch = "master";
        public const string ExperimentalBranch = "experimental";

        public static string ResolveBuildRoot(string? fallbackRoot = null)
        {
            var baseDir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (File.Exists(Path.Combine(baseDir, "Check for Updates.exe"))
                || File.Exists(Path.Combine(baseDir, "SSF2ModManager.exe"))
                || File.Exists(Path.Combine(baseDir, ChannelFileName)))
            {
                return baseDir;
            }
            if (!string.IsNullOrWhiteSpace(fallbackRoot) && Directory.Exists(fallbackRoot))
                return fallbackRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return baseDir;
        }

        public static string GetBranch(string? root = null)
        {
            try
            {
                var dir = string.IsNullOrWhiteSpace(root) ? ResolveBuildRoot() : root;
                var path = Path.Combine(dir, ChannelFileName);
                if (File.Exists(path))
                {
                    var val = File.ReadAllText(path).Trim();
                    if (val.Equals(ExperimentalBranch, StringComparison.OrdinalIgnoreCase))
                        return ExperimentalBranch;
                }
            }
            catch { }
            return StableBranch;
        }

        public static bool IsExperimental(string? root = null) =>
            string.Equals(GetBranch(root), ExperimentalBranch, StringComparison.OrdinalIgnoreCase);

        public static void SetExperimental(bool experimental, string? root = null)
        {
            var dir = string.IsNullOrWhiteSpace(root) ? ResolveBuildRoot() : root;
            var path = Path.Combine(dir, ChannelFileName);
            if (experimental)
            {
                File.WriteAllText(path, ExperimentalBranch);
            }
            else if (File.Exists(path))
            {
                File.Delete(path);
            }
            DebugLogger.Log($"[build] channel set={(experimental ? ExperimentalBranch : StableBranch)} root={dir}");
        }
    }
}
