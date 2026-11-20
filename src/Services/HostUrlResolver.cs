using System.Net.Http;
using System.Text.RegularExpressions;

namespace SSF2ModManager.Services
{
    /// <summary>Turns MediaFire / Drive share pages into a direct file URL for <see cref="OneClickReceive.DownloadAsync"/>.</summary>
    public static class HostUrlResolver
    {
        private static readonly Regex MediaFireHref = new(
            @"aria-label=""Download file""[^>]*href=""(https://download\d+\.mediafire\.com/[^""]+)""|href=""(https://download\d+\.mediafire\.com/[^""]+)""[^>]*(?:aria-label=""Download file""|id=""downloadButton"")",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

        private static readonly Regex MediaFireFallback = new(
            @"https://download\d+\.mediafire\.com/[^""\s<>]+",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex DriveFileId = new(
            @"/file/d/([^/]+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex DriveConfirm = new(
            @"confirm=([0-9A-Za-z_-]+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string HostName(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return "other";
            if (url.Contains("mediafire.com", StringComparison.OrdinalIgnoreCase)) return "mediafire";
            if (url.Contains("drive.google.com", StringComparison.OrdinalIgnoreCase)
                || url.Contains("docs.google.com", StringComparison.OrdinalIgnoreCase))
                return "gdrive";
            if (url.Contains("dropbox.com", StringComparison.OrdinalIgnoreCase)) return "dropbox";
            return "direct";
        }

        public static async Task<string> ResolveAsync(string url, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(url))
                throw new ArgumentException("URL is empty.", nameof(url));

            var host = HostName(url);
            using var http = CreateClient();
            string resolved = host switch
            {
                "mediafire" => await ResolveMediaFireAsync(http, url, cancellationToken),
                "gdrive" => await ResolveDriveAsync(http, url, cancellationToken),
                "dropbox" => NormalizeDropbox(url),
                _ => url
            };
            DebugLogger.Log($"[archive] resolve host={host} ok=1");
            return resolved;
        }

        private static HttpClient CreateClient()
        {
            var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
            http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
            return http;
        }

        private static async Task<string> ResolveMediaFireAsync(HttpClient http, string url, CancellationToken ct)
        {
            using var response = await http.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();
            var final = response.RequestMessage?.RequestUri?.ToString() ?? url;
            if (final.Contains("download", StringComparison.OrdinalIgnoreCase)
                && final.Contains("mediafire.com", StringComparison.OrdinalIgnoreCase)
                && !final.Contains("/file/", StringComparison.OrdinalIgnoreCase))
                return final;

            var html = await response.Content.ReadAsStringAsync(ct);
            var m = MediaFireHref.Match(html);
            if (m.Success)
            {
                var href = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                if (!string.IsNullOrWhiteSpace(href))
                    return href;
            }
            var m2 = MediaFireFallback.Match(html);
            if (m2.Success)
                return m2.Value;
            throw new InvalidOperationException("MediaFire page has no download button (passworded, removed, or blocked).");
        }

        private static async Task<string> ResolveDriveAsync(HttpClient http, string url, CancellationToken ct)
        {
            var id = ExtractDriveId(url)
                ?? throw new InvalidOperationException("Could not read a Google Drive file id from the URL.");
            var baseUrl = "https://drive.google.com/uc?export=download&id=" + id;
            using var response = await http.GetAsync(baseUrl, HttpCompletionOption.ResponseHeadersRead, ct);
            var ctype = response.Content.Headers.ContentType?.MediaType ?? "";
            if (!ctype.Contains("html", StringComparison.OrdinalIgnoreCase))
            {
                response.Dispose();
                return baseUrl;
            }
            var html = await response.Content.ReadAsStringAsync(ct);
            var conf = DriveConfirm.Match(html);
            if (conf.Success)
                return baseUrl + "&confirm=" + conf.Groups[1].Value;
            if (html.Contains("Virus scan warning", StringComparison.OrdinalIgnoreCase))
            {
                // Cookie-based confirm: try confirm=t
                return baseUrl + "&confirm=t";
            }
            throw new InvalidOperationException("Google Drive file is not publicly downloadable.");
        }

        public static string? ExtractDriveId(string url)
        {
            var m = DriveFileId.Match(url);
            if (m.Success) return m.Groups[1].Value;
            try
            {
                var uri = new Uri(url);
                foreach (var part in (uri.Query ?? "").TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
                {
                    var kv = part.Split('=', 2);
                    if (kv.Length == 2 && kv[0].Equals("id", StringComparison.OrdinalIgnoreCase))
                        return Uri.UnescapeDataString(kv[1]);
                }
            }
            catch
            {
                return null;
            }
            return null;
        }

        public static string NormalizeDropbox(string url)
        {
            if (url.Contains("dl=0", StringComparison.OrdinalIgnoreCase))
                return url.Replace("dl=0", "dl=1", StringComparison.OrdinalIgnoreCase);
            if (url.Contains("dl=1", StringComparison.OrdinalIgnoreCase))
                return url;
            return url + (url.Contains('?') ? "&" : "?") + "dl=1";
        }
    }
}
