using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Which GameBanana mods were imported into one Shell build: <c>expansions/user/gamebanana-installs.json</c>.
    /// After Keep, <see cref="RecordKept"/> lists only surviving items (per fileId).
    /// </summary>
    public static class GameBananaInstalls
    {
        public const string FileName = "gamebanana-installs.json";

        public static string PathFor(string shellRoot) =>
            Path.Combine(ShellWorkspaceService.UserStateDirectory(shellRoot), FileName);

        public sealed class ItemRef
        {
            public OneClickKind Kind { get; init; }
            public string Id { get; init; } = "";
        }

        public sealed class FileSlice
        {
            public int FileId { get; init; }
            public List<ItemRef> Items { get; init; } = new();
        }

        public sealed class InstallEntry
        {
            public int ModId { get; init; }
            public string Name { get; init; } = "";
            public List<FileSlice> Files { get; init; } = new();
            /// <summary>Legacy single file id (last slice / flat record).</summary>
            public int FileId => Files.Count > 0 ? Files[^1].FileId : 0;
        }

        /// <summary>
        /// Soft-install provisional write: upsert one <c>files[]</c> slice for this fileId.
        /// Log: <c>[gbinstalls] record mod= file= items=</c>
        /// </summary>
        public static void Record(string shellRoot, int modId, int fileId, string? name, IEnumerable<(OneClickKind Kind, string Id)> items)
        {
            if (modId <= 0 || string.IsNullOrWhiteSpace(shellRoot))
                return;
            var list = items.Where(i => !string.IsNullOrWhiteSpace(i.Id))
                .Select(i => new ItemRef { Kind = i.Kind, Id = i.Id })
                .ToList();
            lock (CacheLock)
            {
                var doc = LoadLocked(shellRoot);
                var mods = EnsureMods(doc);
                var key = Key(modId);
                var entry = mods[key] as JObject ?? new JObject();
                var files = ReadFilesArray(entry);
                files.RemoveAll(f => f.FileId == fileId);
                files.Add(new FileSlice { FileId = fileId, Items = list });
                WriteEntry(mods, key, name ?? (string?)entry["name"] ?? "", files);
                SaveLocked(shellRoot, doc);
            }
            DebugLogger.Log($"[gbinstalls] record mod={modId} file={fileId} items={list.Count}");
        }

        /// <summary>
        /// After Keep: replace the mod entry with only kept items (per fileId). Empty removes the mod.
        /// Log: <c>[gbinstalls] kept mod= files= items=</c>
        /// </summary>
        public static void RecordKept(
            string shellRoot,
            int modId,
            string? name,
            IEnumerable<(int FileId, IReadOnlyList<(OneClickKind Kind, string Id)> Items)> files)
        {
            if (modId <= 0 || string.IsNullOrWhiteSpace(shellRoot))
                return;
            var slices = new List<FileSlice>();
            var total = 0;
            foreach (var (fileId, items) in files)
            {
                var kept = items
                    .Where(i => !string.IsNullOrWhiteSpace(i.Id) && ItemExists(shellRoot, i.Kind.ToString(), i.Id))
                    .Select(i => new ItemRef { Kind = i.Kind, Id = i.Id })
                    .ToList();
                if (kept.Count == 0)
                    continue;
                slices.Add(new FileSlice { FileId = fileId, Items = kept });
                total += kept.Count;
            }
            lock (CacheLock)
            {
                var doc = LoadLocked(shellRoot);
                var mods = EnsureMods(doc);
                var key = Key(modId);
                if (slices.Count == 0)
                {
                    mods.Remove(key);
                    SaveLocked(shellRoot, doc);
                    DebugLogger.Log($"[gbinstalls] kept mod={modId} files=0 items=0");
                    return;
                }
                WriteEntry(mods, key, name ?? "", slices);
                SaveLocked(shellRoot, doc);
            }
            DebugLogger.Log($"[gbinstalls] kept mod={modId} files={slices.Count} items={total}");
        }

        /// <summary>Cancel undo: drop the mod entry (disk already cleared).</summary>
        public static void Clear(string shellRoot, int modId)
        {
            if (modId <= 0 || string.IsNullOrWhiteSpace(shellRoot))
                return;
            lock (CacheLock)
            {
                var doc = LoadLocked(shellRoot);
                if (doc["mods"] is not JObject mods)
                    return;
                var key = Key(modId);
                if (mods[key] == null)
                    return;
                mods.Remove(key);
                SaveLocked(shellRoot, doc);
            }
            DebugLogger.Log($"[gbinstalls] clear mod={modId}");
        }

        /// <summary>
        /// Deletes recorded items for this GameBanana mod and drops the record.
        /// Log: <c>[gbinstalls] uninstall mod=</c>
        /// </summary>
        public static int Uninstall(string shellRoot, int modId)
        {
            if (modId <= 0 || string.IsNullOrWhiteSpace(shellRoot))
                return 0;
            List<FileSlice> slices;
            JArray? legacyFlat = null;
            lock (CacheLock)
            {
                var doc = LoadLocked(shellRoot);
                if (doc["mods"] is not JObject mods)
                    return 0;
                var key = Key(modId);
                if (mods[key] is not JObject entry)
                    return 0;
                slices = ReadFilesArray(entry);
                if (entry["files"] == null && entry["items"] is JArray flat)
                    legacyFlat = (JArray)flat.DeepClone();
                mods.Remove(key);
                SaveLocked(shellRoot, doc);
            }
            var removed = 0;
            foreach (var slice in slices)
            {
                var arr = new JArray(slice.Items.Select(i =>
                    new JObject { ["kind"] = i.Kind.ToString(), ["id"] = i.Id }));
                removed += UninstallItems.DeleteRecorded(shellRoot, arr);
            }
            if (legacyFlat != null)
                removed += UninstallItems.DeleteRecorded(shellRoot, legacyFlat);
            DebugLogger.Log($"[gbinstalls] uninstall mod={modId} items={removed}");
            return removed;
        }

        /// <summary>
        /// Returns the stage linkage id (from info.json "id", falling back to folder name)
        /// of a surviving Stage installed from the given GameBanana mod id, or null if none.
        /// </summary>
        public static string? TryFindStageIdForMod(string? shellRoot, int modId)
        {
            if (modId <= 0 || string.IsNullOrWhiteSpace(shellRoot))
                return null;
            foreach (var entry in List(shellRoot, requireExisting: true))
            {
                if (entry.ModId != modId)
                    continue;
                foreach (var slice in entry.Files)
                {
                    foreach (var item in slice.Items)
                    {
                        if (item.Kind != OneClickKind.Stage || string.IsNullOrWhiteSpace(item.Id))
                            continue;
                        var folder = Path.Combine(shellRoot, "expansions", "stages", item.Id);
                        var infoPath = Path.Combine(folder, "info.json");
                        if (File.Exists(infoPath))
                        {
                            try
                            {
                                var obj = JObject.Parse(File.ReadAllText(infoPath));
                                var linkId = obj["id"]?.ToString()?.Trim();
                                if (!string.IsNullOrWhiteSpace(linkId))
                                    return linkId;
                            }
                            catch { /* fall back to folder name */ }
                        }
                        return item.Id;
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// GameBanana mod id that recorded this expansion item id (character / stage folder name).
        /// </summary>
        public static int? TryFindModIdForItem(string? shellRoot, string? kind, string? itemId)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || string.IsNullOrWhiteSpace(itemId))
                return null;
            foreach (var entry in List(shellRoot, requireExisting: false))
            {
                foreach (var slice in entry.Files)
                {
                    foreach (var item in slice.Items)
                    {
                        if (!string.Equals(item.Id, itemId, StringComparison.OrdinalIgnoreCase))
                            continue;
                        if (!string.IsNullOrWhiteSpace(kind)
                            && !string.Equals(item.Kind.ToString(), kind, StringComparison.OrdinalIgnoreCase))
                            continue;
                        return entry.ModId;
                    }
                }
            }
            return null;
        }

        /// <summary>Mod ids whose recorded items still exist in this build.</summary>
        public static HashSet<int> InstalledModIds(string? shellRoot) =>
            new(List(shellRoot).Select(e => e.ModId));

        /// <summary>Installed records with at least one surviving item.</summary>
        public static List<InstallEntry> List(string? shellRoot, bool requireExisting = true)
        {
            var rawEntries = new List<InstallEntry>();
            if (string.IsNullOrWhiteSpace(shellRoot) || !Directory.Exists(shellRoot))
                return rawEntries;
            lock (CacheLock)
            {
                if (LoadLocked(shellRoot)["mods"] is not JObject mods)
                    return rawEntries;
                foreach (var prop in mods.Properties())
                {
                    if (!int.TryParse(prop.Name, out var modId) || modId <= 0)
                        continue;
                    if (prop.Value is not JObject entry)
                        continue;
                    rawEntries.Add(new InstallEntry
                    {
                        ModId = modId,
                        Name = ((string?)entry["name"])?.Trim() ?? "",
                        Files = ReadFilesArray(entry)
                    });
                }
            }

            if (!requireExisting)
                return rawEntries;

            var list = new List<InstallEntry>(rawEntries.Count);
            foreach (var entry in rawEntries)
            {
                var files = entry.Files
                    .Select(f => new FileSlice
                    {
                        FileId = f.FileId,
                        Items = f.Items
                            .Where(i => ItemExists(shellRoot, i.Kind.ToString(), i.Id))
                            .ToList()
                    })
                    .Where(f => f.Items.Count > 0)
                    .ToList();
                if (files.Count == 0)
                    continue;
                list.Add(new InstallEntry
                {
                    ModId = entry.ModId,
                    Name = entry.Name,
                    Files = files
                });
            }
            DebugLogger.Log($"[gbinstalls] installed={list.Count} shell={shellRoot}");
            return list;
        }

        /// <summary>Surviving kept items for a mod (all files, or one fileId).</summary>
        public static List<(OneClickKind Kind, string Id)> KeptItems(string? shellRoot, int modId, int? fileId = null)
        {
            var result = new List<(OneClickKind, string)>();
            if (string.IsNullOrWhiteSpace(shellRoot) || modId <= 0 || !Directory.Exists(shellRoot))
                return result;
            List<FileSlice>? slices = null;
            lock (CacheLock)
            {
                if (LoadLocked(shellRoot)["mods"] is JObject mods && mods[Key(modId)] is JObject entry)
                    slices = ReadFilesArray(entry);
            }
            if (slices == null)
                return result;
            foreach (var slice in slices)
            {
                if (fileId is int want && slice.FileId != want)
                    continue;
                foreach (var item in slice.Items)
                {
                    if (ItemExists(shellRoot, item.Kind.ToString(), item.Id))
                        result.Add((item.Kind, item.Id));
                }
            }
            return result;
        }

        public static bool ItemExists(string shellRoot, string? kind, string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return false;
            return kind switch
            {
                nameof(OneClickKind.Stage) =>
                    ExpansionInfo.FindFolderById(ShellWorkspaceService.StageExpansionsDirectory(shellRoot), id) != null,
                nameof(OneClickKind.Character) =>
                    ExpansionInfo.FindFolderById(ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot), id) != null,
                nameof(OneClickKind.Song) => File.Exists(Path.Combine(shellRoot, "data", "sound", id + ".swf")),
                nameof(OneClickKind.Alt) => Directory.Exists(Path.Combine(ShellWorkspaceService.ExpansionsRoot(shellRoot), id.Replace('/', Path.DirectorySeparatorChar))),
                _ => Directory.Exists(Path.Combine(ShellWorkspaceService.ExpansionsRoot(shellRoot), id))
            };
        }

        private static string Key(int modId) =>
            modId.ToString(CultureInfo.InvariantCulture);

        private static JObject EnsureMods(JObject doc)
        {
            if (doc["mods"] is JObject mods)
                return mods;
            mods = new JObject();
            doc["mods"] = mods;
            return mods;
        }

        private static List<FileSlice> ReadFilesArray(JObject entry)
        {
            var list = new List<FileSlice>();
            if (entry["files"] is JArray files)
            {
                foreach (var row in files.OfType<JObject>())
                {
                    var fileId = (int?)row["fileId"] ?? 0;
                    var items = ParseItems(row["items"] as JArray);
                    list.Add(new FileSlice { FileId = fileId, Items = items });
                }
                return list;
            }
            // Legacy flat fileId + items
            var legacyId = (int?)entry["fileId"] ?? 0;
            var legacyItems = ParseItems(entry["items"] as JArray);
            if (legacyId > 0 || legacyItems.Count > 0)
                list.Add(new FileSlice { FileId = legacyId, Items = legacyItems });
            return list;
        }

        private static List<ItemRef> ParseItems(JArray? arr)
        {
            var items = new List<ItemRef>();
            if (arr == null)
                return items;
            foreach (var row in arr.OfType<JObject>())
            {
                var id = ((string?)row["id"])?.Trim() ?? "";
                if (id.Length == 0)
                    continue;
                var kindStr = (string?)row["kind"] ?? nameof(OneClickKind.Character);
                if (!Enum.TryParse<OneClickKind>(kindStr, true, out var kind))
                    kind = OneClickKind.Character;
                items.Add(new ItemRef { Kind = kind, Id = id });
            }
            return items;
        }

        private static void WriteEntry(JObject mods, string key, string name, List<FileSlice> files)
        {
            var flat = files.SelectMany(f => f.Items).ToList();
            var lastId = files.Count > 0 ? files[^1].FileId : 0;
            mods[key] = new JObject
            {
                ["fileId"] = lastId,
                ["name"] = name ?? "",
                ["at"] = DateTime.UtcNow.ToString("o"),
                ["items"] = new JArray(flat.Select(i => new JObject { ["kind"] = i.Kind.ToString(), ["id"] = i.Id })),
                ["files"] = new JArray(files.Select(f => new JObject
                {
                    ["fileId"] = f.FileId,
                    ["items"] = new JArray(f.Items.Select(i =>
                        new JObject { ["kind"] = i.Kind.ToString(), ["id"] = i.Id }))
                }))
            };
        }

        private static readonly object CacheLock = new();
        private static string? _cachePath;
        private static DateTime _cacheMtime;
        private static JObject? _cacheDoc;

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
            try
            {
                if (File.Exists(path))
                {
                    var mtime = File.GetLastWriteTimeUtc(path);
                    if (_cacheDoc != null
                        && string.Equals(_cachePath, path, StringComparison.OrdinalIgnoreCase)
                        && _cacheMtime == mtime)
                        return _cacheDoc;
                    var doc = JObject.Parse(File.ReadAllText(path));
                    _cachePath = path;
                    _cacheMtime = mtime;
                    _cacheDoc = doc;
                    return doc;
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[gbinstalls] read failed " + ex.Message);
            }
            return new JObject();
        }
    }
}
