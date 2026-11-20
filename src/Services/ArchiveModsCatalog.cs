using System.IO;
using Newtonsoft.Json;
using SSF2ModManager.Models;

namespace SSF2ModManager.Services
{
    public static class ArchiveModsCatalog
    {
        public static ArchiveModIndex Load()
        {
            foreach (var path in CandidatePaths())
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    var json = File.ReadAllText(path);
                    var index = JsonConvert.DeserializeObject<ArchiveModIndex>(json);
                    if (index?.Entries == null) continue;
                    DebugLogger.Log($"[archive] load entries={index.Entries.Count} path={path}");
                    return index;
                }
                catch (Exception ex)
                {
                    DebugLogger.Log("[archive] load skip " + ex.Message);
                }
            }
            return new ArchiveModIndex();
        }

        public static IEnumerable<ArchiveModEntry> Installable()
        {
            foreach (var e in Load().Entries)
            {
                if (string.IsNullOrWhiteSpace(e.Id) || string.IsNullOrWhiteSpace(e.DownloadUrl))
                    continue;
                var type = (e.ModType ?? "").Trim().ToLowerInvariant();
                if (type is not ("character" or "stage"))
                    continue;
                yield return e;
            }
        }

        private static IEnumerable<string> CandidatePaths()
        {
            yield return AppPaths.ArchiveModsCacheIndex;
            yield return AppPaths.ArchiveModsBundledIndex;
        }
    }
}
