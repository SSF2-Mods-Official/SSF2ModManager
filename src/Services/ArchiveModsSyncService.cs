using System.IO;
using System.Net.Http;
using Newtonsoft.Json;
using SSF2ModManager.Models;

namespace SSF2ModManager.Services
{
    public sealed class ArchiveModsSyncResult
    {
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public int EntryCount { get; set; }
    }

    public static class ArchiveModsSyncService
    {
        public static async Task<ArchiveModsSyncResult> SyncAsync(bool force = false, CancellationToken ct = default)
        {
            var result = new ArchiveModsSyncResult();
            try
            {
                Directory.CreateDirectory(AppPaths.ArchiveModsCacheFolder);
                using var http = CreateClient();
                var json = await http.GetStringAsync(AppInfo.ArchiveModsIndexUrl, ct);
                var index = JsonConvert.DeserializeObject<ArchiveModIndex>(json);
                if (index?.Entries == null)
                {
                    result.Success = true;
                    return result;
                }

                var marker = Path.Combine(AppPaths.ArchiveModsCacheFolder, ".sync-updated");
                var updated = index.Updated?.Trim() ?? "";
                if (!force && File.Exists(marker) && File.Exists(AppPaths.ArchiveModsCacheIndex)
                    && string.Equals(File.ReadAllText(marker).Trim(), updated, StringComparison.Ordinal))
                {
                    result.Success = true;
                    result.EntryCount = index.Entries.Count;
                    return result;
                }

                await File.WriteAllTextAsync(AppPaths.ArchiveModsCacheIndex, json, ct);
                await File.WriteAllTextAsync(marker, updated, ct);
                result.Success = true;
                result.EntryCount = index.Entries.Count;
                DebugLogger.Log($"[archive] sync entries={result.EntryCount}");
            }
            catch (Exception ex)
            {
                DebugLogger.Error("Archive mods sync failed", ex);
                result.Success = false;
                result.ErrorMessage = ex.Message;
            }
            return result;
        }

        private static HttpClient CreateClient()
        {
            var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd(AppInfo.UserAgent);
            return http;
        }
    }
}
