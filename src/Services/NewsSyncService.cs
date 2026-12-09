using Newtonsoft.Json;
using SSF2ModManager.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace SSF2ModManager.Services
{
    public static class NewsSyncService
    {
        private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);

        public static async Task<NewsSyncResult> SyncAsync(SettingsService settings, bool force = false, CancellationToken ct = default)
        {
            var result = new NewsSyncResult();
            try
            {
                var json = await SharedHttp.GetStringAsync(AppInfo.NewsIndexUrl, RequestTimeout, ct).ConfigureAwait(false);
                var index = JsonConvert.DeserializeObject<NewsIndex>(json);
                if (index?.Articles == null || index.Articles.Count == 0)
                {
                    result.Success = true;
                    settings.SetLastNewsSync(DateTime.UtcNow, null);
                    return result;
                }

                Directory.CreateDirectory(AppPaths.NewsCacheFolder);
                using var gate = new SemaphoreSlim(4);

                foreach (var entry in index.Articles.Where(a => !string.IsNullOrWhiteSpace(a.Id) && !a.Draft))
                {
                    ct.ThrowIfCancellationRequested();
                    var cacheDir = Path.Combine(AppPaths.NewsCacheFolder, entry.Id);
                    var articlePath = Path.Combine(cacheDir, "article.md");

                    if (!force && File.Exists(articlePath) && await IsCacheFreshAsync(cacheDir, entry, ct).ConfigureAwait(false))
                        continue;

                    Directory.CreateDirectory(cacheDir);
                    var assets = entry.Assets?.Where(a => !string.IsNullOrWhiteSpace(a)).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
                                 ?? new List<string> { "article.md" };
                    if (!assets.Contains("article.md", StringComparer.OrdinalIgnoreCase))
                        assets.Insert(0, "article.md");

                    await Task.WhenAll(assets.Select(async asset =>
                    {
                        await gate.WaitAsync(ct).ConfigureAwait(false);
                        try
                        {
                            var url = $"{AppInfo.NewsRawBaseUrl}/{entry.Id}/{asset.Replace('\\', '/')}";
                            var dest = Path.Combine(cacheDir, asset);
                            var destDir = Path.GetDirectoryName(dest);
                            if (!string.IsNullOrEmpty(destDir))
                                Directory.CreateDirectory(destDir);

                            var bytes = await SharedHttp.GetByteArrayAsync(url, RequestTimeout, ct).ConfigureAwait(false);
                            await File.WriteAllBytesAsync(dest, bytes, ct).ConfigureAwait(false);
                        }
                        finally
                        {
                            gate.Release();
                        }
                    })).ConfigureAwait(false);

                    await File.WriteAllTextAsync(Path.Combine(cacheDir, ".sync-index-date"), entry.Date ?? "", ct).ConfigureAwait(false);
                    result.DownloadedCount++;
                }

                if (result.DownloadedCount > 0)
                    NewsService.InvalidateCache();

                result.Success = true;
                settings.SetLastNewsSync(DateTime.UtcNow, null);
            }
            catch (Exception ex)
            {
                DebugLogger.Error("News sync failed", ex);
                result.Success = false;
                result.ErrorMessage = ex.Message;
                settings.SetLastNewsSync(settings.GetLastNewsSyncUtc(), ex.Message);
            }

            return result;
        }

        public static void ClearCache()
        {
            try
            {
                if (Directory.Exists(AppPaths.NewsCacheFolder))
                    Directory.Delete(AppPaths.NewsCacheFolder, recursive: true);
                NewsService.InvalidateCache();
            }
            catch (Exception ex)
            {
                DebugLogger.Error("Failed to clear news cache", ex);
            }
        }

        private static async Task<bool> IsCacheFreshAsync(string cacheDir, NewsIndexEntry entry, CancellationToken ct)
        {
            var marker = Path.Combine(cacheDir, ".sync-index-date");
            if (!File.Exists(marker)) return false;
            var cachedDate = (await File.ReadAllTextAsync(marker, ct).ConfigureAwait(false)).Trim();
            return string.Equals(cachedDate, entry.Date?.Trim(), StringComparison.Ordinal);
        }
    }
}
