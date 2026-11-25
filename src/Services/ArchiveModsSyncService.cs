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
        public string Source { get; set; } = "";
    }

    public static class ArchiveModsSyncService
    {
        /// <summary>
        /// Prefer a local non-empty index (bundled / repo / cache). Optionally refresh from GitHub when online.
        /// </summary>
        public static async Task<ArchiveModsSyncResult> SyncAsync(bool forceRemote = false, CancellationToken ct = default)
        {
            var result = new ArchiveModsSyncResult();
            try
            {
                Directory.CreateDirectory(AppPaths.ArchiveModsCacheFolder);

                // Seed AppData only when the cache is missing/empty so a prior remote pull is kept.
                var cachePath = AppPaths.ArchiveModsCacheIndex;
                var cacheEmpty = !File.Exists(cachePath) || new FileInfo(cachePath).Length < 32;
                if (cacheEmpty)
                {
                    var localPath = ArchiveModsCatalog.FindBestLocalIndexPath();
                    if (!string.IsNullOrWhiteSpace(localPath)
                        && !string.Equals(localPath, cachePath, StringComparison.OrdinalIgnoreCase))
                    {
                        SeedCacheFrom(localPath);
                    }
                }

                if (!forceRemote)
                {
                    var local = ArchiveModsCatalog.Load();
                    if (local.Entries.Count > 0)
                    {
                        // Soft-check GitHub: rewrite when updated stamp or entry count moved.
                        var refreshed = await TryRemoteRefreshIfNewerAsync(
                            local.Updated, local.Entries.Count, ct);
                        if (refreshed.Success && refreshed.EntryCount > 0)
                            return refreshed;
                        result.Success = true;
                        result.EntryCount = local.Entries.Count;
                        result.Source = "local";
                        DebugLogger.Log($"[archive] sync local entries={result.EntryCount}");
                        return result;
                    }
                }

                var remote = await TryRemoteRefreshAsync(ct);
                if (remote.Success && remote.EntryCount > 0)
                    return remote;

                var fallback = ArchiveModsCatalog.Load();
                result.Success = fallback.Entries.Count > 0;
                result.EntryCount = fallback.Entries.Count;
                result.Source = "local";
                if (!result.Success)
                {
                    result.ErrorMessage = remote.ErrorMessage ?? "No local or remote archive index found.";
                    DebugLogger.Log("[archive] sync empty");
                }
                return result;
            }
            catch (Exception ex)
            {
                DebugLogger.Error("Archive mods sync failed", ex);
                result.Success = false;
                result.ErrorMessage = ex.Message;
                return result;
            }
        }

        private static async Task<ArchiveModsSyncResult> TryRemoteRefreshIfNewerAsync(
            string? localUpdated, int localCount, CancellationToken ct)
        {
            var result = new ArchiveModsSyncResult { Source = "remote" };
            try
            {
                using var http = CreateClient();
                var json = await http.GetStringAsync(AppInfo.ArchiveModsIndexUrl, ct);
                var index = JsonConvert.DeserializeObject<ArchiveModIndex>(json);
                var count = index?.Entries?.Count ?? 0;
                if (count == 0)
                {
                    result.Success = false;
                    return result;
                }
                var updated = index!.Updated?.Trim() ?? "";
                var marker = Path.Combine(AppPaths.ArchiveModsCacheFolder, ".sync-updated");
                var known = localUpdated?.Trim() ?? "";
                if (File.Exists(marker))
                {
                    try { known = (await File.ReadAllTextAsync(marker, ct)).Trim(); } catch { /* keep */ }
                }
                var stampSame = !string.IsNullOrEmpty(updated)
                    && string.Equals(updated, known, StringComparison.Ordinal);
                var countSameOrFewer = count <= localCount;
                if (stampSame && countSameOrFewer)
                {
                    result.Success = false;
                    DebugLogger.Log($"[archive] sync remote unchanged updated={updated} entries={count}");
                    return result;
                }
                await File.WriteAllTextAsync(AppPaths.ArchiveModsCacheIndex, json, ct);
                await File.WriteAllTextAsync(marker, updated, ct);
                result.Success = true;
                result.EntryCount = count;
                DebugLogger.Log(
                    $"[archive] sync remote entries={count} updated={updated} was={localCount}");
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                DebugLogger.Log("[archive] sync remote skip " + ex.Message);
            }
            return result;
        }

        private static async Task<ArchiveModsSyncResult> TryRemoteRefreshAsync(CancellationToken ct)
        {
            var result = new ArchiveModsSyncResult { Source = "remote" };
            try
            {
                using var http = CreateClient();
                var json = await http.GetStringAsync(AppInfo.ArchiveModsIndexUrl, ct);
                var index = JsonConvert.DeserializeObject<ArchiveModIndex>(json);
                var count = index?.Entries?.Count ?? 0;
                if (count == 0)
                {
                    result.Success = false;
                    result.ErrorMessage = "Remote archive index is empty.";
                    return result;
                }

                var marker = Path.Combine(AppPaths.ArchiveModsCacheFolder, ".sync-updated");
                var updated = index!.Updated?.Trim() ?? "";
                await File.WriteAllTextAsync(AppPaths.ArchiveModsCacheIndex, json, ct);
                await File.WriteAllTextAsync(marker, updated, ct);
                result.Success = true;
                result.EntryCount = count;
                DebugLogger.Log($"[archive] sync remote entries={count}");
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                DebugLogger.Log("[archive] sync remote skip " + ex.Message);
            }
            return result;
        }

        private static void SeedCacheFrom(string path)
        {
            try
            {
                var json = File.ReadAllText(path);
                var index = JsonConvert.DeserializeObject<ArchiveModIndex>(json);
                if (index?.Entries == null || index.Entries.Count == 0)
                    return;
                File.WriteAllText(AppPaths.ArchiveModsCacheIndex, json);
                File.WriteAllText(
                    Path.Combine(AppPaths.ArchiveModsCacheFolder, ".sync-updated"),
                    index.Updated?.Trim() ?? "");
                DebugLogger.Log($"[archive] seed cache from={path} entries={index.Entries.Count}");
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[archive] seed skip " + ex.Message);
            }
        }

        private static HttpClient CreateClient()
        {
            var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd(AppInfo.UserAgent);
            return http;
        }
    }
}
