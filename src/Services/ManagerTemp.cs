using System.Diagnostics;
using System.IO;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// One folder for Mod Manager download/extract jobs, plus sweep of leftover Windows Temp junk.
    /// </summary>
    public static class ManagerTemp
    {
        public static string Root => AppPaths.TempDir;

        /// <summary>Creates <c>temp\&lt;kind&gt;-&lt;guid&gt;\</c> under <see cref="Root"/>.</summary>
        public static string NewJob(string kind)
        {
            var safe = string.IsNullOrWhiteSpace(kind) ? "job" : kind.Trim().ToLowerInvariant();
            foreach (var c in Path.GetInvalidFileNameChars())
                safe = safe.Replace(c, '-');
            var dir = Path.Combine(Root, safe + "-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        /// <summary>
        /// Clears <see cref="Root"/> and best-effort deletes legacy <c>%TEMP%\ssf2mm*</c> folders.
        /// </summary>
        public static (int RootRemoved, int LegacyRemoved) Sweep()
        {
            var rootRemoved = ClearDirectory(Root);
            var legacyRemoved = ClearLegacySystemTemp();
            DebugLogger.Log($"[temp] sweep root={rootRemoved} legacy={legacyRemoved}");
            return (rootRemoved, legacyRemoved);
        }

        public static void Open()
        {
            Directory.CreateDirectory(Root);
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = Root,
                UseShellExecute = true
            });
        }

        private static int ClearDirectory(string dir)
        {
            if (!Directory.Exists(dir))
                return 0;
            var n = 0;
            foreach (var child in Directory.GetDirectories(dir))
            {
                try
                {
                    Directory.Delete(child, true);
                    n++;
                }
                catch
                {
                }
            }
            foreach (var file in Directory.GetFiles(dir))
            {
                try
                {
                    File.Delete(file);
                    n++;
                }
                catch
                {
                }
            }
            return n;
        }

        private static int ClearLegacySystemTemp()
        {
            var systemTemp = Path.GetTempPath();
            if (!Directory.Exists(systemTemp))
                return 0;
            var n = 0;
            foreach (var child in Directory.GetDirectories(systemTemp, "ssf2mm*"))
            {
                try
                {
                    Directory.Delete(child, true);
                    n++;
                }
                catch
                {
                }
            }
            return n;
        }
    }
}
