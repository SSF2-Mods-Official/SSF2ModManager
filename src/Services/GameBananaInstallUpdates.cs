using SSF2ModManager.Models;

namespace SSF2ModManager.Services
{
    public sealed class GameBananaInstallUpdate
    {
        public int ModId { get; init; }
        public string Name { get; init; } = "";
        public int InstalledFileId { get; init; }
        public int LatestFileId { get; init; }
        public string LatestFileName { get; init; } = "";
        public List<(OneClickKind Kind, string Id)> KeptItems { get; init; } = new();
        public string ProfileUrl => $"https://gamebanana.com/mods/{ModId}";
        /// <summary>Queue / 1-Click URL for the newest GameBanana file.</summary>
        public string OneClickUrl =>
            $"ssf2mm:https://gamebanana.com/mmdl/{LatestFileId},Mod,{ModId}";
    }

    /// <summary>
    /// Compares Shell <see cref="GameBananaInstalls"/> records to GameBanana file lists.
    /// </summary>
    public static class GameBananaInstallUpdates
    {
        public static async Task<List<GameBananaInstallUpdate>> FindAsync(
            string? shellRoot,
            GameBananaApiClient api,
            CancellationToken ct = default)
        {
            var hits = new List<GameBananaInstallUpdate>();
            if (string.IsNullOrWhiteSpace(shellRoot) || api == null)
                return hits;
            foreach (var entry in GameBananaInstalls.List(shellRoot))
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var files = await api.GetModFilesAsync(entry.ModId);
                    var latest = files?.OrderByDescending(f => f.DateAdded).FirstOrDefault();
                    if (latest == null)
                        continue;
                    var recorded = entry.Files.Select(f => f.FileId).Where(id => id > 0).ToHashSet();
                    if (recorded.Count == 0 && entry.FileId > 0)
                        recorded.Add(entry.FileId);
                    if (recorded.Count == 0)
                        continue;
                    if (recorded.Contains(latest.Id))
                        continue;
                    var kept = entry.Files.SelectMany(f => f.Items)
                        .Select(i => (i.Kind, i.Id))
                        .ToList();
                    hits.Add(new GameBananaInstallUpdate
                    {
                        ModId = entry.ModId,
                        Name = string.IsNullOrWhiteSpace(entry.Name) ? ("Mod " + entry.ModId) : entry.Name,
                        InstalledFileId = entry.FileId,
                        LatestFileId = latest.Id,
                        LatestFileName = latest.FileName ?? "",
                        KeptItems = kept
                    });
                }
                catch (Exception ex)
                {
                    DebugLogger.Log($"[gbinstalls] update check skip mod={entry.ModId} {ex.Message}");
                }
            }
            DebugLogger.Log($"[gbinstalls] updates n={hits.Count}");
            return hits;
        }
    }
}
