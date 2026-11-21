using System.IO;
using Newtonsoft.Json;
using SSF2ModManager.Models;

namespace SSF2ModManager.Services
{
    public static class ArchiveModsCatalog
    {
        /// <summary>Best local/cached index (skips empty files so a stale build copy cannot wipe the list).</summary>
        public static ArchiveModIndex Load()
        {
            ArchiveModIndex? best = null;
            string? bestPath = null;
            foreach (var path in CandidatePaths())
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                        continue;
                    var json = File.ReadAllText(path);
                    var index = JsonConvert.DeserializeObject<ArchiveModIndex>(json);
                    if (index?.Entries == null || index.Entries.Count == 0)
                        continue;
                    if (best == null || index.Entries.Count > best.Entries.Count)
                    {
                        best = index;
                        bestPath = path;
                    }
                }
                catch (Exception ex)
                {
                    DebugLogger.Log("[archive] load skip " + ex.Message);
                }
            }

            if (best != null)
            {
                DebugLogger.Log($"[archive] load entries={best.Entries.Count} path={bestPath}");
                return best;
            }

            DebugLogger.Log("[archive] load entries=0");
            return new ArchiveModIndex();
        }

        public static IEnumerable<ArchiveModEntry> Installable()
        {
            foreach (var e in Load().Entries)
            {
                if (string.IsNullOrWhiteSpace(e.Id) || string.IsNullOrWhiteSpace(e.DownloadUrl))
                    continue;
                var type = (e.ModType ?? "").Trim().ToLowerInvariant();
                if (type is not ("character" or "stage" or "pack"))
                    continue;
                yield return e;
            }
        }

        /// <summary>First non-empty index file on disk (for seeding the AppData cache).</summary>
        public static string? FindBestLocalIndexPath()
        {
            string? bestPath = null;
            var bestCount = 0;
            foreach (var path in CandidatePaths())
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                        continue;
                    var index = JsonConvert.DeserializeObject<ArchiveModIndex>(File.ReadAllText(path));
                    var n = index?.Entries?.Count ?? 0;
                    if (n > bestCount)
                    {
                        bestCount = n;
                        bestPath = path;
                    }
                }
                catch { /* next */ }
            }
            return bestPath;
        }

        private static IEnumerable<string> CandidatePaths()
        {
            var paths = new List<string>
            {
                AppPaths.ArchiveModsCacheIndex,
                AppPaths.ArchiveModsBundledIndex
            };
            foreach (var root in AppPaths.EnumerateSidecarRoots())
            {
                paths.Add(Path.Combine(root, "ArchiveMods", "archive-mods-index.json"));
                paths.Add(Path.Combine(root, "runtime", "ArchiveMods", "archive-mods-index.json"));
            }
            // Dev: walk up from the exe to the repo's src/ArchiveMods
            try
            {
                var dir = new DirectoryInfo(AppPaths.ExeDirectory);
                for (var i = 0; i < 6 && dir != null; i++, dir = dir.Parent)
                {
                    paths.Add(Path.Combine(dir.FullName, "src", "ArchiveMods", "archive-mods-index.json"));
                    paths.Add(Path.Combine(dir.FullName, "ArchiveMods", "archive-mods-index.json"));
                }
            }
            catch { /* ignore */ }
            return paths;
        }
    }
}
