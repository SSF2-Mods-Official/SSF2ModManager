using System.IO;
using System.Net;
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

        private static readonly Regex DriveFolderId = new(
            @"/folders/([0-9A-Za-z_-]+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex DriveFolderItemId = new(
            @"data-id=""([0-9A-Za-z_-]{20,})""",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex DriveConfirm = new(
            @"confirm=([0-9A-Za-z_-]+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex DriveUuid = new(
            @"name=""uuid""\s+value=""([^""]+)""",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string HostName(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return "other";
            url = UnwrapRedirectTarget(url) ?? url;
            // Host only — query strings (YouTube redirect ?q=mediafire…) must not flip the host.
            string hostPart;
            try { hostPart = new Uri(url).Host; }
            catch { hostPart = url; }
            if (hostPart.Contains("mediafire.com", StringComparison.OrdinalIgnoreCase)) return "mediafire";
            if (hostPart.Contains("drive.google.com", StringComparison.OrdinalIgnoreCase)
                || hostPart.Contains("docs.google.com", StringComparison.OrdinalIgnoreCase)
                || hostPart.Contains("drive.usercontent.google.com", StringComparison.OrdinalIgnoreCase))
                return "gdrive";
            if (hostPart.Contains("dropbox.com", StringComparison.OrdinalIgnoreCase)) return "dropbox";
            if (hostPart.Contains("archive.org", StringComparison.OrdinalIgnoreCase)) return "archiveorg";
            return "direct";
        }

        /// <summary>
        /// Picks a fast, directly downloadable mirror from GameBanana's <c>_aAlternateFileSources</c>
        /// (e.g. MediaFire, Google Drive, Dropbox, Archive.org, or direct archive link) when safe to use.
        /// Returns null for multi-file mods (unless only one file exists) or unsupported/folder links.
        /// </summary>
        public static string? PickFastAlternateSource(SSF2ModManager.Models.GameBananaMod? mod, string? requestedArchiveUrl)
        {
            if (mod?.AlternateFileSources == null || mod.AlternateFileSources.Count == 0)
                return null;
            // Only swap in an alternate mirror when the request is a GameBanana /dl/ link
            // and the mod doesn't have multiple distinct files (so we don't grab the wrong file).
            if (!string.IsNullOrWhiteSpace(requestedArchiveUrl)
                && !GameBananaUrlHelper.TryExtractFileId(OneClickReceive.DirectDownloadUrl(requestedArchiveUrl), out _))
                return null;
            if (mod.Files != null && mod.Files.Count > 1)
                return null;

            foreach (var src in mod.AlternateFileSources)
            {
                var raw = src?.Url?.Trim();
                if (string.IsNullOrWhiteSpace(raw)
                    || (!raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                        && !raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
                    continue;
                if (IsSupportedFastMirrorUrl(raw))
                    return raw;
            }
            return null;
        }

        private static bool IsSupportedFastMirrorUrl(string url)
        {
            var low = url.ToLowerInvariant();
            if (low.Contains("mega.nz") || low.Contains("mega.co.nz")
                || low.Contains("discord.com") || low.Contains("discord.gg")
                || low.Contains("youtube.com") || low.Contains("youtu.be")
                || low.Contains("patreon.com") || low.Contains("ko-fi.com")
                || low.Contains("gamebanana.com"))
                return false;

            var host = HostName(url);
            if (host == "mediafire")
                return !low.Contains("/folder/");
            if (host == "gdrive")
                return ExtractDriveId(url) != null || ExtractDriveFolderId(url) != null;
            if (host == "dropbox")
                return !low.Contains("/sh/") && !low.Contains("/scl/fo/");
            if (host == "archiveorg")
                return low.Contains("/download/");
            // Direct archive link (e.g., GitHub release or direct CDN zip/rar/7z/ssfe)
            return low.EndsWith(".zip") || low.EndsWith(".rar") || low.EndsWith(".7z")
                || low.EndsWith(".ssfe") || low.Contains("/releases/download/");
        }

        /// <summary>
        /// YouTube description links wrap the real file URL in <c>?q=</c>.
        /// </summary>
        public static string? UnwrapRedirectTarget(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return null;
            try
            {
                var uri = new Uri(url.Trim());
                if (!uri.Host.Contains("youtube.com", StringComparison.OrdinalIgnoreCase)
                    && !uri.Host.Contains("youtu.be", StringComparison.OrdinalIgnoreCase))
                    return null;
                var q = QueryValue(uri.Query, "q");
                if (string.IsNullOrWhiteSpace(q))
                    return null;
                if (!q.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                    && !q.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    return null;
                return q;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// True when Download Mods search can 1-Click a pasted URL (Drive / MediaFire / Dropbox / archive.org).
        /// Requires a complete-looking URL so mid-typing does not start a download.
        /// </summary>
        public static bool IsPasteDownloadUrl(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return false;
            var t = text.Trim();
            // Reject multi-word search; a paste is one token.
            if (t.Contains(' ') || t.Contains('\n') || t.Contains('\t'))
                return false;
            if (!t.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                && !t.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return false;
            t = UnwrapRedirectTarget(t) ?? t;
            var host = HostName(t);
            if (host == "archiveorg")
                return LooksLikeArchiveOrgDownload(t);
            if (host is "mediafire" or "gdrive" or "dropbox")
                return true;
            return LooksLikeDirectFileUrl(t);
        }

        private static bool LooksLikeArchiveOrgDownload(string url)
        {
            try
            {
                var path = new Uri(url).AbsolutePath;
                // /download/<item>/<file> or deep member under a file
                if (!path.StartsWith("/download/", StringComparison.OrdinalIgnoreCase))
                    return false;
                var rest = path["/download/".Length..].Trim('/');
                return rest.Contains('/') || LooksLikeDirectFileUrl(url);
            }
            catch
            {
                return false;
            }
        }

        private static bool LooksLikeDirectFileUrl(string url)
        {
            try
            {
                var path = new Uri(url).AbsolutePath;
                var ext = Path.GetExtension(path);
                return ext.Equals(".zip", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".rar", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".7z", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".swf", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".ssfe", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        public static async Task<string> ResolveAsync(string url, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(url))
                throw new ArgumentException("URL is empty.", nameof(url));

            url = UnwrapRedirectTarget(url) ?? url;
            var host = HostName(url);
            using var handler = new HttpClientHandler
            {
                AllowAutoRedirect = true,
                CookieContainer = new CookieContainer(),
                UseCookies = true,
                AutomaticDecompression = DecompressionMethods.All
            };
            using var http = CreateClient(handler);
            string resolved = host switch
            {
                "mediafire" => await ResolveMediaFireAsync(http, url, cancellationToken),
                "gdrive" => await ResolveDriveAsync(http, url, cancellationToken),
                "dropbox" => NormalizeDropbox(url),
                "archiveorg" => NormalizeArchiveOrg(url),
                _ => url
            };
            DebugLogger.Log($"[archive] resolve host={host} ok=1");
            return resolved;
        }

        /// <summary>
        /// Opens the download response with a cookie jar (needed for Drive confirm + MediaFire CDN).
        /// Caller must dispose the returned client and response.
        /// </summary>
        public static async Task<(HttpClient Client, HttpResponseMessage Response)> OpenDownloadAsync(
            string archiveUrl,
            CancellationToken cancellationToken = default)
        {
            archiveUrl = UnwrapRedirectTarget(archiveUrl) ?? archiveUrl;
            var host = HostName(archiveUrl);
            var handler = new HttpClientHandler
            {
                AllowAutoRedirect = true,
                CookieContainer = new CookieContainer(),
                UseCookies = true,
                AutomaticDecompression = DecompressionMethods.All
            };
            var http = CreateClient(handler);
            http.Timeout = TimeSpan.FromMinutes(10);
            try
            {
                // MediaFire /download/ pages and Drive confirm flows need cookies + a browser Referer.
                if (host == "mediafire")
                    archiveUrl = NormalizeMediaFire(archiveUrl);

                string url = archiveUrl;
                if (host is "mediafire" or "gdrive" or "dropbox" or "archiveorg")
                    url = await ResolveWithClientAsync(http, archiveUrl, host, cancellationToken);

                HttpResponseMessage? response = null;
                for (var attempt = 0; attempt < 2; attempt++)
                {
                    response?.Dispose();
                    using var req = new HttpRequestMessage(HttpMethod.Get, url);
                    try
                    {
                        // CDN links often 403/HTML without a MediaFire/Drive referer.
                        req.Headers.Referrer = new Uri(
                            host == "gdrive" ? "https://drive.google.com/" : archiveUrl);
                    }
                    catch { /* bad archiveUrl for Uri */ }
                    response = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

                    if (host == "gdrive" && IsHtml(response))
                    {
                        response.Dispose();
                        var id = ExtractDriveId(url) ?? ExtractDriveId(archiveUrl)
                            ?? throw new InvalidOperationException("Could not read a Google Drive file id from the URL.");
                        url = UserContentDownloadUrl(id, "t");
                        continue;
                    }

                    if (host == "mediafire" && IsHtml(response))
                    {
                        // Stale CDN / landing HTML — re-parse the share page once.
                        response.Dispose();
                        url = await ResolveMediaFireAsync(http, archiveUrl, cancellationToken);
                        continue;
                    }
                    break;
                }

                response!.EnsureSuccessStatusCode();
                if (IsHtml(response))
                {
                    response.Dispose();
                    http.Dispose();
                    throw new InvalidOperationException(
                        host == "gdrive"
                            ? "Google Drive returned a web page instead of the file (not public, or confirm failed)."
                            : host == "mediafire"
                                ? "MediaFire returned a web page instead of the file (passworded, removed, or blocked)."
                                : host == "dropbox"
                                    ? "Dropbox returned a web page instead of the file (the link may have been deleted, expired, or disabled by Dropbox)."
                                    : "Download host returned a web page instead of the file.");
                }
                return (http, response);
            }
            catch
            {
                http.Dispose();
                throw;
            }
        }

        private static bool IsHtml(HttpResponseMessage response)
        {
            var ctype = response.Content.Headers.ContentType?.MediaType ?? "";
            return ctype.Contains("html", StringComparison.OrdinalIgnoreCase);
        }

        private static async Task<string> ResolveWithClientAsync(
            HttpClient http, string url, string host, CancellationToken ct) =>
            host switch
            {
                "mediafire" => await ResolveMediaFireAsync(http, url, ct),
                "gdrive" => await ResolveDriveAsync(http, url, ct),
                "dropbox" => NormalizeDropbox(url),
                "archiveorg" => NormalizeArchiveOrg(url),
                _ => url
            };

        private static string? QueryValue(string query, string key)
        {
            if (string.IsNullOrEmpty(query))
                return null;
            var q = query.StartsWith('?') ? query[1..] : query;
            foreach (var part in q.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var i = part.IndexOf('=');
                var k = i < 0 ? part : part[..i];
                if (!k.Equals(key, StringComparison.OrdinalIgnoreCase))
                    continue;
                var v = i < 0 || i >= part.Length - 1 ? "" : part[(i + 1)..];
                return Uri.UnescapeDataString(v.Replace('+', ' '));
            }
            return null;
        }

        private static HttpClient CreateClient(HttpMessageHandler? handler = null)
        {
            var http = handler == null ? new HttpClient() : new HttpClient(handler);
            http.Timeout = TimeSpan.FromMinutes(2);
            http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
            return http;
        }

        public static string NormalizeMediaFire(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return url;
            var trimmed = url.Trim();
            if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                trimmed = "https://" + trimmed[7..];
            try
            {
                var uri = new Uri(trimmed);
                if (!uri.Host.Contains("mediafire.com", StringComparison.OrdinalIgnoreCase))
                    return trimmed;
                // Strip stray MediaFire anti-bot/session query params (e.g. ?action=check) on share pages.
                if (uri.AbsolutePath.StartsWith("/file/", StringComparison.OrdinalIgnoreCase)
                    || uri.AbsolutePath.StartsWith("/download/", StringComparison.OrdinalIgnoreCase))
                {
                    if (!string.IsNullOrEmpty(uri.Query))
                    {
                        var kept = uri.Query.TrimStart('?')
                            .Split('&', StringSplitOptions.RemoveEmptyEntries)
                            .Where(p => !p.StartsWith("action=", StringComparison.OrdinalIgnoreCase)
                                     && !p.StartsWith("dkey=", StringComparison.OrdinalIgnoreCase)
                                     && !p.StartsWith("r=", StringComparison.OrdinalIgnoreCase))
                            .ToList();
                        var basePart = uri.GetLeftPart(UriPartial.Path);
                        return kept.Count > 0 ? basePart + "?" + string.Join("&", kept) : basePart;
                    }
                }
                return trimmed;
            }
            catch
            {
                return trimmed;
            }
        }

        private static async Task<string> ResolveMediaFireAsync(HttpClient http, string url, CancellationToken ct)
        {
            var cleanUrl = NormalizeMediaFire(url);
            using var response = await http.GetAsync(cleanUrl, ct);
            var final = response.RequestMessage?.RequestUri?.ToString() ?? cleanUrl;
            if (response.StatusCode == HttpStatusCode.Forbidden
                || response.StatusCode == (HttpStatusCode)429
                || response.StatusCode == HttpStatusCode.ServiceUnavailable)
            {
                throw new InvalidOperationException(
                    "MediaFire blocked direct download (anti-bot check). Open this link in your browser to download the archive, then drag-and-drop it into Mod Manager:\n" + cleanUrl);
            }
            response.EnsureSuccessStatusCode();
            if (!IsHtml(response)
                && Uri.TryCreate(final, UriKind.Absolute, out var finalUri)
                && finalUri.Host.StartsWith("download", StringComparison.OrdinalIgnoreCase)
                && finalUri.Host.EndsWith("mediafire.com", StringComparison.OrdinalIgnoreCase))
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
            if (final.Contains("action=check", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "MediaFire blocked direct download (anti-bot check). Open this link in your browser to download the archive, then drag-and-drop it into Mod Manager:\n" + cleanUrl);
            }
            throw new InvalidOperationException(
                "MediaFire page has no direct download button (passworded, removed, or anti-bot check). Try opening it in your browser and dragging the downloaded archive into Mod Manager:\n" + cleanUrl);
        }

        private static async Task<string> ResolveDriveAsync(HttpClient http, string url, CancellationToken ct)
        {
            var id = ExtractDriveId(url);
            if (id == null)
            {
                var folderId = ExtractDriveFolderId(url);
                if (folderId != null)
                    return await ResolveDriveFolderAsync(http, folderId, ct);
                throw new InvalidOperationException("Could not read a Google Drive file id from the URL.");
            }

            return await ResolveDriveFileIdAsync(http, id, ct);
        }

        private static async Task<string> ResolveDriveFolderAsync(HttpClient http, string folderId, CancellationToken ct)
        {
            var folderUrl = "https://drive.google.com/drive/folders/" + folderId;
            using var folderResp = await http.GetAsync(folderUrl, ct);
            folderResp.EnsureSuccessStatusCode();
            var html = await folderResp.Content.ReadAsStringAsync(ct);
            var candidates = ExtractDriveFolderFileIds(html, folderId);
            if (candidates.Count == 0)
                throw new InvalidOperationException(
                    "Google Drive folder is empty or not public — open it in your browser to download the archive.");

            // Probe up to 8 items to find the best downloadable archive (skipping .txt/.md/.json/.dmg/.pkg,
            // and preferring "Compact" archives when both Compact and Standard exist in the same folder).
            string? firstArchive = null;
            string? firstArchiveFile = null;
            string? fallbackNonArchive = null;
            foreach (var cand in candidates.Take(8))
            {
                var direct = UserContentDownloadUrl(cand, "t");
                try
                {
                    using var probe = await http.GetAsync(direct, HttpCompletionOption.ResponseHeadersRead, ct);
                    if (probe.IsSuccessStatusCode && !IsHtml(probe))
                    {
                        var dispName = (probe.Content.Headers.ContentDisposition?.FileNameStar
                            ?? probe.Content.Headers.ContentDisposition?.FileName ?? "").Trim('"');
                        if (dispName.EndsWith(".dmg", StringComparison.OrdinalIgnoreCase)
                            || dispName.EndsWith(".pkg", StringComparison.OrdinalIgnoreCase)
                            || dispName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)
                            || dispName.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
                            || dispName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                        {
                            fallbackNonArchive ??= direct;
                            continue;
                        }
                        if (dispName.Contains("compact", StringComparison.OrdinalIgnoreCase)
                            && (dispName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
                                || dispName.EndsWith(".rar", StringComparison.OrdinalIgnoreCase)
                                || dispName.EndsWith(".7z", StringComparison.OrdinalIgnoreCase)))
                        {
                            DebugLogger.Log($"[archive] gdrive folder={folderId} picked={cand} file={dispName} via=compact count={candidates.Count}");
                            return direct;
                        }
                        if (firstArchive == null)
                        {
                            firstArchive = direct;
                            firstArchiveFile = dispName;
                        }
                    }
                }
                catch { /* try next candidate */ }
            }
            if (firstArchive != null)
            {
                DebugLogger.Log($"[archive] gdrive folder={folderId} picked-first file={firstArchiveFile} count={candidates.Count}");
                return firstArchive;
            }
            if (fallbackNonArchive != null)
                return fallbackNonArchive;

            // Fallback to normal confirm flow on the first item.
            DebugLogger.Log($"[archive] gdrive folder={folderId} fallback={candidates[0]} count={candidates.Count}");
            return await ResolveDriveFileIdAsync(http, candidates[0], ct);
        }

        private static async Task<string> ResolveDriveFileIdAsync(HttpClient http, string id, CancellationToken ct)
        {
            // Prefer the usercontent endpoint — works for public files without a virus-scan form.
            var direct = UserContentDownloadUrl(id, "t");
            using (var probe = await http.GetAsync(direct, HttpCompletionOption.ResponseHeadersRead, ct))
            {
                if (probe.IsSuccessStatusCode && !IsHtml(probe))
                    return direct;
            }

            var baseUrl = "https://drive.google.com/uc?export=download&id=" + id;
            using var response = await http.GetAsync(baseUrl, HttpCompletionOption.ResponseHeadersRead, ct);
            if (response.IsSuccessStatusCode && !IsHtml(response))
            {
                // Followed to a binary URL
                return response.RequestMessage?.RequestUri?.ToString() ?? baseUrl;
            }

            var html = await response.Content.ReadAsStringAsync(ct);
            var conf = DriveConfirm.Match(html);
            var confirm = conf.Success ? conf.Groups[1].Value : "t";
            var uuid = DriveUuid.Match(html);
            if (uuid.Success)
                return UserContentDownloadUrl(id, confirm) + "&uuid=" + uuid.Groups[1].Value;
            return UserContentDownloadUrl(id, confirm);
        }

        public static string? ExtractDriveFolderId(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            var m = DriveFolderId.Match(url);
            return m.Success ? m.Groups[1].Value : null;
        }

        public static IReadOnlyList<string> ExtractDriveFolderFileIds(string html, string? folderId = null)
        {
            if (string.IsNullOrWhiteSpace(html))
                return Array.Empty<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var results = new List<string>();
            foreach (Match m in DriveFolderItemId.Matches(html))
            {
                var id = m.Groups[1].Value;
                if (string.IsNullOrWhiteSpace(id))
                    continue;
                if (!string.IsNullOrEmpty(folderId) && id.Equals(folderId, StringComparison.Ordinal))
                    continue;
                if (seen.Add(id))
                    results.Add(id);
            }
            return results;
        }

        public static string UserContentDownloadUrl(string fileId, string confirm = "t") =>
            "https://drive.usercontent.google.com/download?id=" + fileId
            + "&export=download&confirm=" + confirm;

        public static string? ExtractDriveId(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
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

        /// <summary>
        /// archive.org <c>/download/item/file</c> and deep member URLs are already direct.
        /// Details pages (<c>/details/</c>) become the matching download URL when possible.
        /// </summary>
        public static string NormalizeArchiveOrg(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return url;
            try
            {
                var uri = new Uri(url);
                var path = uri.AbsolutePath;
                if (path.StartsWith("/details/", StringComparison.OrdinalIgnoreCase))
                {
                    var rest = path["/details/".Length..].Trim('/');
                    if (!string.IsNullOrWhiteSpace(rest))
                        return "https://archive.org/download/" + rest + uri.Query;
                }
                return url;
            }
            catch
            {
                return url;
            }
        }
    }
}
