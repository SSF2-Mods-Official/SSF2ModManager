using Newtonsoft.Json;
using SSF2ModManager.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web;

namespace SSF2ModManager.Services
{
    public class GameBananaApiClient : IDisposable
    {
        private readonly HttpClient _httpClient;

        // SSF2 GameBanana Game ID
        private const int SSF2_GAME_ID = 5789;
        // Super Smash Bros. Crusade GameBanana Game ID & Stages Category
        public const int SSBC_GAME_ID = 6137;
        public const int SSBC_STAGES_CATEGORY_ID = 6711;
        // M.U.G.E.N GameBanana Game ID & Maps (Stages) Category
        public const int MUGEN_GAME_ID = 5694;
        public const int MUGEN_STAGES_CATEGORY_ID = 6415;
        private const string API_BASE = "https://gamebanana.com/apiv11";

        public GameBananaApiClient()
        {
            _httpClient = SharedHttp.Client;
        }

        /// <summary>
        /// Search for mods on GameBanana for SSF2
        /// </summary>
        public async Task<(List<GameBananaMod> Mods, bool HasMore, int TotalCount)> SearchModsAsync(string query = "", int page = 1, int perPage = 15, string sort = "default")
        {
            string url;

            // "likes" and "downloads" sorts require the Mod/Index endpoint
            if (string.IsNullOrWhiteSpace(query) && (sort == "likes" || sort == "downloads"))
            {
                var indexSort = sort == "likes" ? "Generic_MostLiked" : "Generic_MostDownloaded";
                url = $"{API_BASE}/Mod/Index" +
                      $"?_nPage={page}&_nPerpage={perPage}" +
                      $"&_aFilters[Generic_Game]={SSF2_GAME_ID}" +
                      $"&_sSort={indexSort}";
            }
            else
            {
                string sortParam = sort switch
                {
                    "new" => "&_sSort=new",
                    "updated" => "&_sSort=updated",
                    _ => ""
                };

                if (!string.IsNullOrWhiteSpace(query))
                {
                    url = $"{API_BASE}/Util/Search/Results" +
                          $"?_sSearchString={HttpUtility.UrlEncode(query)}" +
                          $"&_nPage={page}&_nPerpage={perPage}" +
                          $"&_idGameRow={SSF2_GAME_ID}" +
                          $"&_sModelName=Mod" +
                          sortParam;
                }
                else
                {
                    url = $"{API_BASE}/Game/{SSF2_GAME_ID}/Subfeed" +
                          $"?_nPage={page}&_nPerpage={perPage}" +
                          $"&_sModelName=Mod" +
                          sortParam;
                }
            }

            var response = await _httpClient.GetStringAsync(url);
            return ParseRecordPage(response, requireModModel: true);
        }

        /// <summary>
        /// Mods in one GameBanana category. Download Mods ids: Events 49482, Music 49485, Characters 16597, Stages/Maps 6672, General/Game files 4259.
        /// Generic_MostRecent is not used; that sort returns HTTP 400.
        /// </summary>
        public async Task<(List<GameBananaMod> Mods, bool HasMore, int TotalCount)> SearchCategoryAsync(int categoryId, int page = 1, int perPage = 40)
        {
            var url = $"{API_BASE}/Mod/Index?_nPage={page}&_nPerpage={perPage}&_aFilters%5BGeneric_Category%5D={categoryId}";
            var response = await _httpClient.GetStringAsync(url);
            return ParseRecordPage(response, requireModModel: false);
        }

        /// <summary>Search Smash Bros. Crusade (Game 6137) Stages (Category 6711) on GameBanana.</summary>
        public async Task<(List<GameBananaMod> Mods, bool HasMore, int TotalCount)> SearchCrusadeStagesAsync(
            string query = "", int page = 1, int perPage = 30, CancellationToken cancellationToken = default)
        {
            string url;
            if (!string.IsNullOrWhiteSpace(query))
            {
                url = $"{API_BASE}/Util/Search/Results" +
                      $"?_sSearchString={HttpUtility.UrlEncode(query.Trim())}" +
                      $"&_nPage={page}&_nPerpage={perPage}" +
                      $"&_idGameRow={SSBC_GAME_ID}" +
                      $"&_sModelName=Mod";
            }
            else
            {
                url = $"{API_BASE}/Mod/Index?_nPage={page}&_nPerpage={perPage}&_aFilters%5BGeneric_Category%5D={SSBC_STAGES_CATEGORY_ID}";
            }
            var response = await _httpClient.GetStringAsync(url, cancellationToken);
            return ParseRecordPage(response, requireModModel: false);
        }

        /// <summary>Search M.U.G.E.N (Game 5694) Maps/Stages (Category 6415) on GameBanana.</summary>
        public async Task<(List<GameBananaMod> Mods, bool HasMore, int TotalCount)> SearchMugenStagesAsync(
            string query = "", int page = 1, int perPage = 30, CancellationToken cancellationToken = default)
        {
            string url;
            if (!string.IsNullOrWhiteSpace(query))
            {
                url = $"{API_BASE}/Util/Search/Results" +
                      $"?_sSearchString={HttpUtility.UrlEncode(query.Trim())}" +
                      $"&_nPage={page}&_nPerpage={perPage}" +
                      $"&_idGameRow={MUGEN_GAME_ID}" +
                      $"&_sModelName=Mod";
            }
            else
            {
                url = $"{API_BASE}/Mod/Index?_nPage={page}&_nPerpage={perPage}&_aFilters%5BGeneric_Category%5D={MUGEN_STAGES_CATEGORY_ID}";
            }
            var response = await _httpClient.GetStringAsync(url, cancellationToken);
            return ParseRecordPage(response, requireModModel: false);
        }

        /// <summary>Every SSF2 mod, 50 a page. Records carry preview, submitter, likes and views but no description.</summary>
        public async Task<(List<GameBananaMod> Mods, bool HasMore, int TotalCount)> BrowseIndexAsync(int page, int perPage = 50)
        {
            var url = $"{API_BASE}/Mod/Index?_nPage={page}&_nPerpage={perPage}&_aFilters%5BGeneric_Game%5D={SSF2_GAME_ID}";
            var response = await _httpClient.GetStringAsync(url);
            return ParseRecordPage(response, requireModModel: false);
        }

        /// <summary>Subtitle (<c>_sDescription</c>), description (<c>_sText</c>), download count and files for one mod.</summary>
        public async Task<GameBananaMod?> GetModDetailsAsync(int modId)
        {
            var url = $"{API_BASE}/Mod/{modId}?_csvProperties=_sName,_sDescription,_sText,_nDownloadCount,_aFiles,_aAlternateFileSources,_aPreviewMedia,_aEmbeddedMedia,_aSubmitter,_aCredits,_sProfileUrl,_aGame";
            var response = await _httpClient.GetStringAsync(url);
            try
            {
                return JsonConvert.DeserializeObject<GameBananaMod>(response);
            }
            catch
            {
                var minUrl = $"{API_BASE}/Mod/{modId}?_csvProperties=_sName,_aSubmitter,_sProfileUrl";
                var minResp = await _httpClient.GetStringAsync(minUrl);
                return JsonConvert.DeserializeObject<GameBananaMod>(minResp);
            }
        }

        /// <summary>The paths inside a GameBanana file, from <c>apiv13/File/&lt;id&gt;/RawFileList</c> (plain text, one per line).</summary>
        public async Task<List<string>> GetRawFileListAsync(int fileId, CancellationToken cancellationToken = default)
        {
            var url = $"https://gamebanana.com/apiv13/File/{fileId}/RawFileList";
            var text = await _httpClient.GetStringAsync(url, cancellationToken);
            return text.Split('\n')
                .Select(l => l.Trim())
                .Where(l => l.Length > 0 && !l.StartsWith("{") && !l.StartsWith("<"))
                .ToList();
        }

        public async Task<byte[]> GetBytesAsync(string url, CancellationToken cancellationToken = default) =>
            await _httpClient.GetByteArrayAsync(url, cancellationToken);

        private static (List<GameBananaMod> Mods, bool HasMore, int TotalCount) ParseRecordPage(string response, bool requireModModel)
        {
            var root = Newtonsoft.Json.Linq.JObject.Parse(response);
            if (root["_aRecords"] is Newtonsoft.Json.Linq.JArray recordsArr)
            {
                var mods = recordsArr.ToObject<List<GameBananaMod>>() ?? new List<GameBananaMod>();
                if (requireModModel)
                    mods = mods.Where(m => m.ModelName == "Mod").ToList();

                bool hasMore = false;
                int totalCount = 0;
                if (root["_aMetadata"] is Newtonsoft.Json.Linq.JObject meta)
                {
                    if (meta["_bIsComplete"] != null)
                        hasMore = !meta.Value<bool>("_bIsComplete");
                    if (meta["_nRecordCount"] != null)
                        totalCount = meta.Value<int>("_nRecordCount");
                }

                return (mods, hasMore, totalCount);
            }
            return (new List<GameBananaMod>(), false, 0);
        }

        /// <summary>
        /// Get all mods for SSF2 (fetches all pages). Used for client-side filtering by author/category.
        /// Results are cached for the session.
        /// </summary>
        private List<GameBananaMod>? _allModsCache;
        private DateTime _allModsCacheTime;

        public async Task<List<GameBananaMod>> GetAllModsAsync()
        {
            // Cache for 5 minutes
            if (_allModsCache != null && (DateTime.Now - _allModsCacheTime).TotalMinutes < 5)
                return _allModsCache;

            var allMods = new List<GameBananaMod>();
            int page = 1;
            bool hasMore = true;

            while (hasMore)
            {
                var (mods, more, _) = await SearchModsAsync("", page, 50);
                allMods.AddRange(mods);
                hasMore = more;
                page++;
                if (page > 20) break; // Safety limit
            }

            _allModsCache = allMods;
            _allModsCacheTime = DateTime.Now;
            return allMods;
        }

        /// <summary>
        /// Get a specific mod by ID
        /// </summary>
        public async Task<GameBananaMod?> GetModAsync(int modId)
        {
            var url = $"{API_BASE}/Mod/{modId}/ProfilePage";
            var response = await _httpClient.GetStringAsync(url);
            return JsonConvert.DeserializeObject<GameBananaMod>(response);
        }

        public async Task<string?> GetModCreditsLineAsync(int modId)
        {
            var url = $"{API_BASE}/Mod/{modId}?_csvProperties=_aSubmitter,_aCredits";
            var response = await _httpClient.GetStringAsync(url);
            var mod = JsonConvert.DeserializeObject<GameBananaMod>(response);
            return mod?.FormatCreditsLine();
        }

        /// <summary>
        /// Fetch only the _sText (description HTML) for a mod. Lightweight single-property fetch.
        /// </summary>
        public async Task<string> GetModTextAsync(int modId)
        {
            var url = $"{API_BASE}/Mod/{modId}?_csvProperties=_sText";
            var response = await _httpClient.GetStringAsync(url);
            var mod = JsonConvert.DeserializeObject<GameBananaMod>(response);
            return mod?.FullText ?? "";
        }

        /// <summary>
        /// Get files for a specific mod
        /// </summary>
        public async Task<List<GameBananaFile>> GetModFilesAsync(int modId, CancellationToken cancellationToken = default)
        {
            var url = $"{API_BASE}/Mod/{modId}?_csvProperties=_aFiles";
            var response = await _httpClient.GetStringAsync(url, cancellationToken);
            var mod = JsonConvert.DeserializeObject<GameBananaMod>(response);
            return mod?.Files ?? new List<GameBananaFile>();
        }

        /// <summary>
        /// Download a file from GameBanana
        /// </summary>
        public async Task<byte[]> DownloadFileAsync(string downloadUrl, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, downloadUrl);
            req.Headers.Referrer = new Uri("https://gamebanana.com/");
            using var response = await SharedHttp.DownloadClient.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            var totalBytes = response.Content.Headers.ContentLength ?? -1;
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var ms = totalBytes > 0
                ? new MemoryStream((int)Math.Min(totalBytes, int.MaxValue))
                : new MemoryStream();

            var buffer = new byte[81920];
            long totalRead = 0;
            int bytesRead;
            while ((bytesRead = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken)) > 0)
            {
                ms.Write(buffer, 0, bytesRead);
                totalRead += bytesRead;
                if (totalBytes > 0)
                    progress?.Report((double)totalRead / totalBytes * 100.0);
            }

            return ms.ToArray();
        }

        public void Dispose()
        {
            // Uses SharedHttp.Client; intentionally do not dispose shared client.
        }
    }
}
