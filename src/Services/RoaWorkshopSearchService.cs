using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services.StagePorting;

namespace SSF2ModManager.Services
{
    public sealed class RoaWorkshopCatalogItem
    {
        public string WorkshopId { get; init; } = "";
        public string Title { get; init; } = "";
        public string Author { get; set; } = "";
        public string CreatorSteamId { get; init; } = "";
        public string PreviewUrl { get; init; } = "";
        public string Description { get; init; } = "";
        public long FileSizeBytes { get; init; }
        public long Subscriptions { get; init; }
        public long TimeUpdated { get; init; }
        public bool IsBuddy { get; init; }
        public bool IsSubscribed { get; set; }
        public string? LocalFolderPath { get; set; }
    }

    /// <summary>
    /// Searches public Rivals of Aether (App ID 383980) Steam Workshop Stages and Buddies
    /// without requiring a Steam API key, and resolves local subscription folders.
    /// </summary>
    public static class RoaWorkshopSearchService
    {
        private static readonly Regex ItemIdRegex = new(
            @"filedetails/\?id=(\d+)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex TotalEntriesRegex = new(
            @"of\s+([\d,]+)\s+entries",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex SteamId64Regex = new(@"^7656\d{13}$", RegexOptions.Compiled);
        private static readonly Regex XmlSteamIdRegex = new(
            @"<steamID><!\[CDATA\[([^\]]+)\]\]></steamID>|<steamID>([^<]+)</steamID>",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex HtmlTitleRegex = new(
            @"<title>\s*Steam Community\s*::\s*([^<]+?)\s*</title>",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly object SteamCacheLock = new();
        private static Dictionary<string, string>? _steamNameCache;

        public static bool IsSteamId64(string? value) =>
            !string.IsNullOrWhiteSpace(value) && SteamId64Regex.IsMatch(value.Trim());

        public static string SteamWorkshopCreatorUrl(string? steamId64) =>
            IsSteamId64(steamId64)
                ? $"https://steamcommunity.com/profiles/{steamId64!.Trim()}/myworkshopfiles/?appid=383980"
                : "";

        private static string SteamCachePath() =>
            Path.Combine(AppPaths.AppDataDir, "steam-creators-cache.json");

        private static Dictionary<string, string> LoadSteamCacheLocked()
        {
            if (_steamNameCache != null)
                return _steamNameCache;
            _steamNameCache = new Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                var p = SteamCachePath();
                if (File.Exists(p))
                {
                    var obj = JObject.Parse(File.ReadAllText(p));
                    foreach (var prop in obj.Properties())
                    {
                        var val = prop.Value?.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(val))
                            _steamNameCache[prop.Name] = val;
                    }
                }
            }
            catch { }
            return _steamNameCache;
        }

        private static void SaveSteamCacheLocked(Dictionary<string, string> cache)
        {
            try
            {
                var p = SteamCachePath();
                var dir = Path.GetDirectoryName(p);
                if (!string.IsNullOrWhiteSpace(dir))
                    Directory.CreateDirectory(dir);
                var obj = new JObject();
                foreach (var kv in cache)
                    obj[kv.Key] = kv.Value;
                File.WriteAllText(p, obj.ToString(Newtonsoft.Json.Formatting.None));
            }
            catch { }
        }

        public static string? TryGetCachedSteamName(string? steamId64)
        {
            if (!IsSteamId64(steamId64))
                return null;
            lock (SteamCacheLock)
            {
                return LoadSteamCacheLocked().TryGetValue(steamId64!.Trim(), out var name) ? name : null;
            }
        }

        public static async Task<string?> ResolveSteamPersonaNameAsync(
            string steamId64,
            CancellationToken ct = default,
            bool saveCache = true)
        {
            if (!IsSteamId64(steamId64))
                return null;
            var id = steamId64.Trim();
            var cached = TryGetCachedSteamName(id);
            if (!string.IsNullOrWhiteSpace(cached))
                return cached;
            string? name = null;
            try
            {
                var xml = await SharedHttp.GetStringAsync(
                    $"https://steamcommunity.com/profiles/{id}/?xml=1",
                    TimeSpan.FromSeconds(8),
                    ct).ConfigureAwait(false);
                var m = XmlSteamIdRegex.Match(xml);
                if (m.Success)
                {
                    var raw = !string.IsNullOrWhiteSpace(m.Groups[1].Value) ? m.Groups[1].Value : m.Groups[2].Value;
                    var decoded = System.Net.WebUtility.HtmlDecode(raw).Trim();
                    if (!string.IsNullOrWhiteSpace(decoded) && !IsSteamId64(decoded))
                        name = decoded;
                }
            }
            catch { }

            if (string.IsNullOrWhiteSpace(name))
            {
                try
                {
                    var html = await SharedHttp.GetStringAsync(
                        $"https://steamcommunity.com/profiles/{id}",
                        TimeSpan.FromSeconds(8),
                        ct).ConfigureAwait(false);
                    var m = HtmlTitleRegex.Match(html);
                    if (m.Success)
                    {
                        var decoded = System.Net.WebUtility.HtmlDecode(m.Groups[1].Value).Trim();
                        if (!string.IsNullOrWhiteSpace(decoded)
                            && !decoded.Equals("Error", StringComparison.OrdinalIgnoreCase)
                            && !IsSteamId64(decoded))
                            name = decoded;
                    }
                }
                catch { }
            }

            if (!string.IsNullOrWhiteSpace(name))
            {
                lock (SteamCacheLock)
                {
                    var cache = LoadSteamCacheLocked();
                    cache[id] = name;
                    if (saveCache)
                        SaveSteamCacheLocked(cache);
                }
                return name;
            }
            return null;
        }

        private static async Task<Dictionary<string, string>> ResolveViaSteamApiBatchAsync(
            IReadOnlyList<string> steamIds,
            CancellationToken ct)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            if (steamIds.Count == 0)
                return result;

            string? apiKey = null;
            try
            {
                var keyPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "SSF2ModManager",
                    "steam-api-key.txt");
                if (File.Exists(keyPath))
                    apiKey = File.ReadAllText(keyPath).Trim();
            }
            catch { }

            if (string.IsNullOrWhiteSpace(apiKey))
                return result;

            for (var i = 0; i < steamIds.Count; i += 100)
            {
                ct.ThrowIfCancellationRequested();
                var chunk = steamIds.Skip(i).Take(100).ToList();
                var csv = string.Join(",", chunk);
                try
                {
                    var url = $"https://api.steampowered.com/ISteamUser/GetPlayerSummaries/v2/?key={Uri.EscapeDataString(apiKey)}&steamids={csv}";
                    var json = await SharedHttp.GetStringAsync(url, TimeSpan.FromSeconds(10), ct).ConfigureAwait(false);
                    var root = JObject.Parse(json);
                    var players = root["response"]?["players"] as JArray;
                    if (players == null)
                        continue;
                    foreach (var p in players)
                    {
                        var sid = p["steamid"]?.ToString()?.Trim();
                        var persona = p["personaname"]?.ToString()?.Trim();
                        if (IsSteamId64(sid) && !string.IsNullOrWhiteSpace(persona) && !IsSteamId64(persona))
                            result[sid!] = persona!;
                    }
                }
                catch { }
            }
            return result;
        }

        public static async Task<bool> ResolveAuthorsAsync(IEnumerable<RoaWorkshopCatalogItem> items, CancellationToken ct = default)
        {
            var list = items.ToList();
            var changed = false;
            var toFetch = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in list)
            {
                if (!string.IsNullOrWhiteSpace(item.LocalFolderPath))
                {
                    var iniPath = Path.Combine(item.LocalFolderPath, "config.ini");
                    if (File.Exists(iniPath) && (string.IsNullOrWhiteSpace(item.Author) || IsSteamId64(item.Author)))
                    {
                        try
                        {
                            foreach (var line in File.ReadLines(iniPath))
                            {
                                var trimmed = line.Trim();
                                if (trimmed.StartsWith("author=", StringComparison.OrdinalIgnoreCase))
                                {
                                    var val = trimmed[7..].Trim().Trim('"');
                                    if (!string.IsNullOrWhiteSpace(val) && !IsSteamId64(val))
                                    {
                                        item.Author = val;
                                        changed = true;
                                    }
                                    break;
                                }
                            }
                        }
                        catch { }
                    }
                }

                if (IsSteamId64(item.Author))
                {
                    var cached = TryGetCachedSteamName(item.Author);
                    if (!string.IsNullOrWhiteSpace(cached))
                    {
                        item.Author = cached;
                        changed = true;
                    }
                    else
                    {
                        toFetch.Add(item.Author.Trim());
                    }
                }
            }

            if (toFetch.Count == 0)
                return changed;

            var resolved = new System.Collections.Concurrent.ConcurrentDictionary<string, string>(
                await ResolveViaSteamApiBatchAsync(toFetch.ToList(), ct).ConfigureAwait(false),
                StringComparer.Ordinal);

            var remaining = toFetch.Where(sid => !resolved.ContainsKey(sid)).ToList();
            if (remaining.Count > 0)
            {
                using var sem = new SemaphoreSlim(6, 6);
                await Task.WhenAll(remaining.Select(async sid =>
                {
                    await sem.WaitAsync(ct).ConfigureAwait(false);
                    try
                    {
                        var name = await ResolveSteamPersonaNameAsync(sid, ct, saveCache: false).ConfigureAwait(false);
                        if (!string.IsNullOrWhiteSpace(name))
                            resolved[sid] = name;
                    }
                    finally
                    {
                        sem.Release();
                    }
                })).ConfigureAwait(false);
            }

            if (!resolved.IsEmpty)
            {
                lock (SteamCacheLock)
                {
                    var cache = LoadSteamCacheLocked();
                    foreach (var kv in resolved)
                        cache[kv.Key] = kv.Value;
                    SaveSteamCacheLocked(cache);
                }
            }

            foreach (var item in list)
            {
                if (IsSteamId64(item.Author) && resolved.TryGetValue(item.Author.Trim(), out var name))
                {
                    item.Author = name;
                    changed = true;
                }
            }
            return changed;
        }

        public static string? FindLocalWorkshopItemDir(string workshopId)
        {
            if (string.IsNullOrWhiteSpace(workshopId))
                return null;
            foreach (var lib in RoaWorkshopScanner.FindSteamLibraryRoots())
            {
                var candidate = Path.Combine(lib, "steamapps", "workshop", "content", "383980", workshopId);
                if (Directory.Exists(candidate) && File.Exists(Path.Combine(candidate, "config.ini")))
                    return candidate;
            }
            var localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrWhiteSpace(localApp))
            {
                var localCandidate = Path.Combine(localApp, "RivalsofAether", "stages", workshopId);
                if (Directory.Exists(localCandidate) && File.Exists(Path.Combine(localCandidate, "config.ini")))
                    return localCandidate;
            }
            return null;
        }

        public static async Task<List<RoaWorkshopCatalogItem>> SearchAsync(
            bool buddies,
            string query,
            string sortMode = "trend",
            int page = 1,
            CancellationToken ct = default)
        {
            var (items, _, _) = await SearchPageAsync(buddies, query, sortMode, page, ct).ConfigureAwait(false);
            return items;
        }

        public static async Task<(List<RoaWorkshopCatalogItem> Items, bool HasMore, int TotalCount)> SearchPageAsync(
            bool buddies,
            string query,
            string sortMode = "trend",
            int page = 1,
            CancellationToken ct = default)
        {
            var tag = buddies ? "Buddies" : "Stages";
            var sort = sortMode == "mostrecent" ? "mostrecent" : "trend";
            var pageNum = Math.Max(1, page);
            var url = $"https://steamcommunity.com/workshop/browse/?appid=383980&browsesort={sort}&section=readytouseitems&requiredtags%5B%5D={tag}&p={pageNum}";
            if (!string.IsNullOrWhiteSpace(query))
                url += "&searchtext=" + Uri.EscapeDataString(query.Trim());

            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
            using var resp = await SharedHttp.Client.SendAsync(req, ct).ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();
            var html = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

            var totalCount = 0;
            var totalMatch = TotalEntriesRegex.Match(html);
            if (totalMatch.Success)
                int.TryParse(totalMatch.Groups[1].Value.Replace(",", ""), out totalCount);

            var ids = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Match m in ItemIdRegex.Matches(html))
            {
                var id = m.Groups[1].Value;
                if (seen.Add(id))
                {
                    ids.Add(id);
                    if (ids.Count >= 30)
                        break;
                }
            }

            if (ids.Count == 0)
                return (new List<RoaWorkshopCatalogItem>(), false, totalCount);

            var form = new List<KeyValuePair<string, string>>
            {
                new("itemcount", ids.Count.ToString())
            };
            for (var i = 0; i < ids.Count; i++)
                form.Add(new KeyValuePair<string, string>($"publishedfileids[{i}]", ids[i]));

            using var apiReq = new HttpRequestMessage(HttpMethod.Post, "https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/")
            {
                Content = new FormUrlEncodedContent(form)
            };
            using var apiResp = await SharedHttp.Client.SendAsync(apiReq, ct).ConfigureAwait(false);
            apiResp.EnsureSuccessStatusCode();
            var jsonText = await apiResp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

            var root = JObject.Parse(jsonText);
            var details = root["response"]?["publishedfiledetails"] as JArray;
            if (details == null)
                return (new List<RoaWorkshopCatalogItem>(), false, totalCount);

            var results = new List<RoaWorkshopCatalogItem>(details.Count);
            foreach (var d in details.OfType<JObject>())
            {
                var wid = d["publishedfileid"]?.ToString() ?? "";
                var title = d["title"]?.ToString() ?? "";
                if (string.IsNullOrWhiteSpace(wid) || string.IsNullOrWhiteSpace(title))
                    continue;
                var localDir = FindLocalWorkshopItemDir(wid);
                var rawCreator = d["creator"]?.ToString()?.Trim() ?? "";
                var displayAuthor = TryGetCachedSteamName(rawCreator)
                    ?? (string.IsNullOrWhiteSpace(rawCreator) ? "Workshop Creator" : rawCreator);
                results.Add(new RoaWorkshopCatalogItem
                {
                    WorkshopId = wid,
                    Title = title,
                    Author = displayAuthor,
                    CreatorSteamId = IsSteamId64(rawCreator) ? rawCreator : "",
                    PreviewUrl = d["preview_url"]?.ToString() ?? "",
                    Description = d["description"]?.ToString() ?? "",
                    FileSizeBytes = d["file_size"]?.Value<long?>() ?? 0,
                    Subscriptions = d["subscriptions"]?.Value<long?>() ?? 0,
                    TimeUpdated = d["time_updated"]?.Value<long?>() ?? 0,
                    IsBuddy = buddies,
                    IsSubscribed = localDir != null,
                    LocalFolderPath = localDir
                });
            }

            await ResolveAuthorsAsync(results, ct).ConfigureAwait(false);

            var hasMore = ids.Count >= 25 && (totalCount <= 0 || pageNum * 30 < totalCount);
            return (results, hasMore, totalCount);
        }
    }
}
