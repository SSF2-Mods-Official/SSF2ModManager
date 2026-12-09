using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>Which archive (YouTube) mods were imported into one Shell: <c>expansions/user/archive-installs.json</c>.</summary>
    public static class ArchiveInstalls
    {
        public const string FileName = "archive-installs.json";

        private static readonly object CacheLock = new();
        private static string? _cachePath;
        private static DateTime _cacheMtime;
        private static JObject? _cacheDoc;

        public static string PathFor(string shellRoot) =>
            Path.Combine(ShellWorkspaceService.UserStateDirectory(shellRoot), FileName);

        public static void Record(string shellRoot, string archiveId, string? name, IEnumerable<(OneClickKind Kind, string Id)> items)
        {
            if (string.IsNullOrWhiteSpace(archiveId) || string.IsNullOrWhiteSpace(shellRoot))
                return;
            var list = items.Where(i => !string.IsNullOrWhiteSpace(i.Id)).ToList();
            lock (CacheLock)
            {
                var doc = LoadLocked(shellRoot);
                if (doc["mods"] is not JObject mods)
                {
                    mods = new JObject();
                    doc["mods"] = mods;
                }
                mods[archiveId] = new JObject
                {
                    ["name"] = name ?? "",
                    ["at"] = DateTime.UtcNow.ToString("o"),
                    ["items"] = new JArray(list.Select(i => new JObject { ["kind"] = i.Kind.ToString(), ["id"] = i.Id }))
                };
                SaveLocked(shellRoot, doc);
            }
            DebugLogger.Log($"[archive] record id={archiveId} items={list.Count}");
        }

        public static HashSet<string> InstalledIds(string? shellRoot)
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(shellRoot) || !Directory.Exists(shellRoot))
                return ids;

            var snapshot = new List<(string ArchiveId, List<(string? Kind, string? Id)> Items)>();
            lock (CacheLock)
            {
                if (LoadLocked(shellRoot)["mods"] is not JObject mods)
                    return ids;
                foreach (var prop in mods.Properties())
                {
                    var items = (prop.Value["items"] as JArray)?.OfType<JObject>()
                        .Select(i => ((string?)i["kind"], (string?)i["id"]))
                        .ToList() ?? new List<(string?, string?)>();
                    snapshot.Add((prop.Name, items));
                }
            }

            foreach (var (archiveId, items) in snapshot)
            {
                if (items.Count == 0)
                {
                    ids.Add(archiveId);
                    continue;
                }
                if (items.Any(i => GameBananaInstalls.ItemExists(shellRoot, i.Kind, i.Id)))
                    ids.Add(archiveId);
            }
            return ids;
        }

        /// <summary>
        /// Archive (YouTube) id that recorded this expansion item id.
        /// </summary>
        public static string? TryFindArchiveIdForItem(string? shellRoot, string? kind, string? itemId)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || string.IsNullOrWhiteSpace(itemId))
                return null;
            lock (CacheLock)
            {
                if (LoadLocked(shellRoot)["mods"] is not JObject mods)
                    return null;
                foreach (var prop in mods.Properties())
                {
                    foreach (var row in (prop.Value["items"] as JArray)?.OfType<JObject>() ?? Enumerable.Empty<JObject>())
                    {
                        var id = (string?)row["id"];
                        if (!string.Equals(id, itemId, StringComparison.OrdinalIgnoreCase))
                            continue;
                        if (!string.IsNullOrWhiteSpace(kind)
                            && !string.Equals((string?)row["kind"], kind, StringComparison.OrdinalIgnoreCase))
                            continue;
                        return prop.Name;
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// Deletes recorded items for this archive mod and drops the record.
        /// Log: <c>[archive] uninstall id=</c>
        /// </summary>
        public static int Uninstall(string shellRoot, string archiveId)
        {
            if (string.IsNullOrWhiteSpace(archiveId) || string.IsNullOrWhiteSpace(shellRoot))
                return 0;
            JArray? itemsCopy = null;
            lock (CacheLock)
            {
                var doc = LoadLocked(shellRoot);
                if (doc["mods"] is not JObject mods)
                    return 0;
                if (mods[archiveId] is not JObject entry)
                    return 0;
                if (entry["items"] is JArray arr)
                    itemsCopy = (JArray)arr.DeepClone();
                mods.Remove(archiveId);
                SaveLocked(shellRoot, doc);
            }
            var removed = UninstallItems.DeleteRecorded(shellRoot, itemsCopy);
            DebugLogger.Log($"[archive] uninstall id={archiveId} items={removed}");
            return removed;
        }

        private static void SaveLocked(string shellRoot, JObject doc)
        {
            var path = PathFor(shellRoot);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, doc.ToString(Formatting.Indented));
            _cachePath = path;
            _cacheMtime = File.GetLastWriteTimeUtc(path);
            _cacheDoc = doc;
        }

        private static JObject LoadLocked(string shellRoot)
        {
            var path = PathFor(shellRoot);
            if (!File.Exists(path))
                return new JObject { ["mods"] = new JObject() };
            try
            {
                var mtime = File.GetLastWriteTimeUtc(path);
                if (_cacheDoc != null
                    && string.Equals(_cachePath, path, StringComparison.OrdinalIgnoreCase)
                    && _cacheMtime == mtime)
                    return _cacheDoc;
                var doc = JObject.Parse(File.ReadAllText(path)) ?? new JObject { ["mods"] = new JObject() };
                _cachePath = path;
                _cacheMtime = mtime;
                _cacheDoc = doc;
                return doc;
            }
            catch
            {
                return new JObject { ["mods"] = new JObject() };
            }
        }
    }
}
