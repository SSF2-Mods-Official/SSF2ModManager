using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Models;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Loads prebuilt local gzipped catalogs for Rivals of Aether Stages/Buddies and Crusade Stages
    /// from ArchiveMods folders so Download Mods can browse &amp; search thousands of items instantaneously.
    /// </summary>
    public static class ExternalCatalogStore
    {
        private static readonly object Gate = new();
        private static List<RoaWorkshopCatalogItem>? _roaStages;
        private static List<RoaWorkshopCatalogItem>? _roaBuddies;
        private static List<GameBananaMod>? _crusadeStages;
        private static List<GameBananaMod>? _mugenStages;

        public static string? ResolveCatalogPath(string fileName)
        {
            var candidates = new List<string>
            {
                Path.Combine(AppPaths.ArchiveModsCacheFolder, fileName),
                Path.Combine(AppPaths.ContentDirectory, "ArchiveMods", fileName)
            };
            foreach (var root in AppPaths.EnumerateSidecarRoots())
            {
                candidates.Add(Path.Combine(root, "ArchiveMods", fileName));
                candidates.Add(Path.Combine(root, "runtime", "ArchiveMods", fileName));
            }
            try
            {
                var dir = new DirectoryInfo(AppPaths.ExeDirectory);
                for (var i = 0; i < 6 && dir != null; i++, dir = dir.Parent)
                {
                    candidates.Add(Path.Combine(dir.FullName, "src", "ArchiveMods", fileName));
                    candidates.Add(Path.Combine(dir.FullName, "ArchiveMods", fileName));
                }
            }
            catch { }

            return candidates.FirstOrDefault(File.Exists);
        }

        public static List<RoaWorkshopCatalogItem> LoadRoaCatalog(bool buddies)
        {
            lock (Gate)
            {
                var cached = buddies ? _roaBuddies : _roaStages;
                if (cached != null)
                    return cached;

                var fileName = buddies ? "roa-buddies-index.json.gz" : "roa-stages-index.json.gz";
                var path = ResolveCatalogPath(fileName);
                var list = new List<RoaWorkshopCatalogItem>();
                if (path != null)
                {
                    try
                    {
                        var json = ReadGzipUtf8(path);
                        var arr = JArray.Parse(json);
                        foreach (var o in arr.OfType<JObject>())
                        {
                            var id = o["id"]?.ToString() ?? "";
                            var title = o["t"]?.ToString() ?? "";
                            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(title))
                                continue;
                            var rawAuthor = o["a"]?.ToString()?.Trim() ?? "";
                            var resolvedAuthor = RoaWorkshopSearchService.TryGetCachedSteamName(rawAuthor)
                                ?? (string.IsNullOrWhiteSpace(rawAuthor) ? "Workshop Creator" : rawAuthor);
                            list.Add(new RoaWorkshopCatalogItem
                            {
                                WorkshopId = id,
                                Title = title,
                                Author = resolvedAuthor,
                                CreatorSteamId = RoaWorkshopSearchService.IsSteamId64(rawAuthor) ? rawAuthor : "",
                                PreviewUrl = o["p"]?.ToString() ?? "",
                                Description = o["d"]?.ToString() ?? "",
                                Subscriptions = o["s"]?.Value<long?>() ?? 0,
                                TimeUpdated = o["u"]?.Value<long?>() ?? 0,
                                FileSizeBytes = o["f"]?.Value<long?>() ?? 0,
                                IsBuddy = buddies
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        DebugLogger.Error("Failed reading " + fileName, ex);
                    }
                }

                if (buddies)
                    _roaBuddies = list;
                else
                    _roaStages = list;
                return list;
            }
        }

        public static List<GameBananaMod> LoadCrusadeStagesCatalog()
        {
            lock (Gate)
            {
                if (_crusadeStages != null)
                    return _crusadeStages;

                var path = ResolveCatalogPath("crusade-stages-index.json.gz");
                var list = new List<GameBananaMod>();
                if (path != null)
                {
                    try
                    {
                        var json = ReadGzipUtf8(path);
                        list = JsonConvert.DeserializeObject<List<GameBananaMod>>(json) ?? new List<GameBananaMod>();
                    }
                    catch (Exception ex)
                    {
                        DebugLogger.Error("Failed reading crusade-stages-index.json.gz", ex);
                    }
                }
                _crusadeStages = list;
                return list;
            }
        }

        public static List<GameBananaMod> LoadMugenStagesCatalog()
        {
            lock (Gate)
            {
                if (_mugenStages != null)
                    return _mugenStages;

                var path = ResolveCatalogPath("mugen-stages-index.json.gz");
                var list = new List<GameBananaMod>();
                if (path != null)
                {
                    try
                    {
                        var json = ReadGzipUtf8(path);
                        list = JsonConvert.DeserializeObject<List<GameBananaMod>>(json) ?? new List<GameBananaMod>();
                    }
                    catch (Exception ex)
                    {
                        DebugLogger.Error("Failed reading mugen-stages-index.json.gz", ex);
                    }
                }

                _mugenStages = list;
                return list;
            }
        }

        private static string ReadGzipUtf8(string path)
        {
            using var fs = File.OpenRead(path);
            using var gz = new GZipStream(fs, CompressionMode.Decompress);
            using var sr = new StreamReader(gz, System.Text.Encoding.UTF8);
            return sr.ReadToEnd();
        }
    }
}
