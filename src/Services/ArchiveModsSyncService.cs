using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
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
        private static readonly TimeSpan RemoteCooldown = TimeSpan.FromMinutes(30);
        private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);
        private static DateTime _lastRemoteCheckUtc = DateTime.MinValue;

        /// <summary>
        /// Prefer a local non-empty index (bundled / repo / cache). Optionally refresh from GitHub when online.
        /// Uses conditional ETag / Last-Modified headers and a 30-minute cooldown to avoid re-downloading 2+ MB JSON.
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
                        if (DateTime.UtcNow - _lastRemoteCheckUtc < RemoteCooldown || IsCooldownActiveOnDisk())
                        {
                            result.Success = true;
                            result.EntryCount = local.Entries.Count;
                            result.Source = "local";
                            return result;
                        }

                        // Soft-check GitHub with ETag/If-Modified-Since before transferring body.
                        var refreshed = await TryRemoteRefreshIfNewerAsync(
                            local.Updated, local.Entries.Count, ct).ConfigureAwait(false);
                        if (refreshed.Success && refreshed.EntryCount > 0)
                            return refreshed;
                        result.Success = true;
                        result.EntryCount = local.Entries.Count;
                        result.Source = "local";
                        DebugLogger.Log($"[archive] sync local entries={result.EntryCount}");
                        return result;
                    }
                }

                var remote = await TryRemoteRefreshAsync(ct).ConfigureAwait(false);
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

        private static bool IsCooldownActiveOnDisk()
        {
            try
            {
                var checkPath = Path.Combine(AppPaths.ArchiveModsCacheFolder, ".sync-checked-utc");
                if (!File.Exists(checkPath))
                    return false;
                var raw = File.ReadAllText(checkPath).Trim();
                if (DateTime.TryParse(raw, null, System.Globalization.DateTimeStyles.RoundtripKind, out var checkedAt))
                {
                    _lastRemoteCheckUtc = checkedAt;
                    return DateTime.UtcNow - checkedAt < RemoteCooldown;
                }
            }
            catch { }
            return false;
        }

        private static void RecordCheckedNow()
        {
            var now = DateTime.UtcNow;
            _lastRemoteCheckUtc = now;
            try
            {
                File.WriteAllText(
                    Path.Combine(AppPaths.ArchiveModsCacheFolder, ".sync-checked-utc"),
                    now.ToString("o"));
            }
            catch { }
        }

        private static async Task<ArchiveModsSyncResult> TryRemoteRefreshIfNewerAsync(
            string? localUpdated, int localCount, CancellationToken ct)
        {
            var result = new ArchiveModsSyncResult { Source = "remote" };
            try
            {
                var etagPath = Path.Combine(AppPaths.ArchiveModsCacheFolder, ".sync-etag");
                using var req = new HttpRequestMessage(HttpMethod.Get, AppInfo.ArchiveModsIndexUrl);
                req.Headers.UserAgent.ParseAdd(AppInfo.UserAgent);
                if (File.Exists(etagPath))
                {
                    var etag = (await File.ReadAllTextAsync(etagPath, ct).ConfigureAwait(false)).Trim();
                    if (!string.IsNullOrWhiteSpace(etag) && EntityTagHeaderValue.TryParse(etag, out var parsed))
                        req.Headers.IfNoneMatch.Add(parsed);
                }

                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(RequestTimeout);
                using var resp = await SharedHttp.Client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false);
                RecordCheckedNow();

                if (resp.StatusCode == HttpStatusCode.NotModified)
                {
                    result.Success = false;
                    DebugLogger.Log("[archive] sync remote 304 Not Modified");
                    return result;
                }

                resp.EnsureSuccessStatusCode();
                var json = await resp.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(false);
                var index = JsonConvert.DeserializeObject<ArchiveModIndex>(json);
                var count = index?.Entries?.Count ?? 0;
                if (count == 0)
                {
                    result.Success = false;
                    return result;
                }
                if (resp.Headers.ETag != null)
                    await File.WriteAllTextAsync(etagPath, resp.Headers.ETag.ToString(), ct).ConfigureAwait(false);

                var updated = index!.Updated?.Trim() ?? "";
                var marker = Path.Combine(AppPaths.ArchiveModsCacheFolder, ".sync-updated");
                var known = localUpdated?.Trim() ?? "";
                if (File.Exists(marker))
                {
                    try { known = (await File.ReadAllTextAsync(marker, ct).ConfigureAwait(false)).Trim(); } catch { /* keep */ }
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
                await File.WriteAllTextAsync(AppPaths.ArchiveModsCacheIndex, json, ct).ConfigureAwait(false);
                await File.WriteAllTextAsync(marker, updated, ct).ConfigureAwait(false);
                ArchiveModsCatalog.InvalidateCache();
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
                var etagPath = Path.Combine(AppPaths.ArchiveModsCacheFolder, ".sync-etag");
                using var req = new HttpRequestMessage(HttpMethod.Get, AppInfo.ArchiveModsIndexUrl);
                req.Headers.UserAgent.ParseAdd(AppInfo.UserAgent);
                if (File.Exists(etagPath) && File.Exists(AppPaths.ArchiveModsCacheIndex))
                {
                    var etag = (await File.ReadAllTextAsync(etagPath, ct).ConfigureAwait(false)).Trim();
                    if (!string.IsNullOrWhiteSpace(etag) && EntityTagHeaderValue.TryParse(etag, out var parsed))
                        req.Headers.IfNoneMatch.Add(parsed);
                }

                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(RequestTimeout);
                using var resp = await SharedHttp.Client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false);
                RecordCheckedNow();

                if (resp.StatusCode == HttpStatusCode.NotModified)
                {
                    var cached = ArchiveModsCatalog.Load();
                    if (cached.Entries.Count > 0)
                    {
                        result.Success = true;
                        result.EntryCount = cached.Entries.Count;
                        result.Source = "local";
                        DebugLogger.Log("[archive] sync remote 304 Not Modified");
                        return result;
                    }
                }

                resp.EnsureSuccessStatusCode();
                var json = await resp.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(false);
                var index = JsonConvert.DeserializeObject<ArchiveModIndex>(json);
                var count = index?.Entries?.Count ?? 0;
                if (count == 0)
                {
                    result.Success = false;
                    result.ErrorMessage = "Remote archive index is empty.";
                    return result;
                }

                if (resp.Headers.ETag != null)
                    await File.WriteAllTextAsync(etagPath, resp.Headers.ETag.ToString(), ct).ConfigureAwait(false);

                var marker = Path.Combine(AppPaths.ArchiveModsCacheFolder, ".sync-updated");
                var updated = index!.Updated?.Trim() ?? "";
                await File.WriteAllTextAsync(AppPaths.ArchiveModsCacheIndex, json, ct).ConfigureAwait(false);
                await File.WriteAllTextAsync(marker, updated, ct).ConfigureAwait(false);
                ArchiveModsCatalog.InvalidateCache();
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
                ArchiveModsCatalog.InvalidateCache();
                DebugLogger.Log($"[archive] seed cache from={path} entries={index.Entries.Count}");
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[archive] seed skip " + ex.Message);
            }
        }
    }
}
