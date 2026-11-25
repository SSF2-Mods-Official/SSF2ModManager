using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Which GameBanana mods were imported into one Shell build: <c>expansions/user/gamebanana-installs.json</c>.
    /// </summary>
    public static class GameBananaInstalls
    {
        public const string FileName = "gamebanana-installs.json";

        public static string PathFor(string shellRoot) =>
            Path.Combine(ShellWorkspaceService.UserStateDirectory(shellRoot), FileName);

        public static void Record(string shellRoot, int modId, int fileId, string? name, IEnumerable<(OneClickKind Kind, string Id)> items)
        {
            if (modId <= 0 || string.IsNullOrWhiteSpace(shellRoot))
                return;
            var doc = Load(shellRoot);
            if (doc["mods"] is not JObject mods)
            {
                mods = new JObject();
                doc["mods"] = mods;
            }
            var list = items.Where(i => !string.IsNullOrWhiteSpace(i.Id)).ToList();
            mods[modId.ToString(System.Globalization.CultureInfo.InvariantCulture)] = new JObject
            {
                ["fileId"] = fileId,
                ["name"] = name ?? "",
                ["at"] = DateTime.UtcNow.ToString("o"),
                ["items"] = new JArray(list.Select(i => new JObject { ["kind"] = i.Kind.ToString(), ["id"] = i.Id }))
            };
            Directory.CreateDirectory(Path.GetDirectoryName(PathFor(shellRoot))!);
            File.WriteAllText(PathFor(shellRoot), doc.ToString(Formatting.Indented));
            DebugLogger.Log($"[gbinstalls] record mod={modId} items={list.Count}");
        }

        /// <summary>
        /// Deletes recorded items for this GameBanana mod and drops the record.
        /// Log: <c>[gbinstalls] uninstall mod=</c>
        /// </summary>
        public static int Uninstall(string shellRoot, int modId)
        {
            if (modId <= 0 || string.IsNullOrWhiteSpace(shellRoot))
                return 0;
            var doc = Load(shellRoot);
            if (doc["mods"] is not JObject mods)
                return 0;
            var key = modId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (mods[key] is not JObject entry)
                return 0;
            var removed = UninstallItems.DeleteRecorded(shellRoot, entry["items"] as JArray);
            mods.Remove(key);
            Directory.CreateDirectory(Path.GetDirectoryName(PathFor(shellRoot))!);
            File.WriteAllText(PathFor(shellRoot), doc.ToString(Formatting.Indented));
            DebugLogger.Log($"[gbinstalls] uninstall mod={modId} items={removed}");
            return removed;
        }

        /// <summary>
        /// GameBanana mod id that recorded this expansion item id (character / stage folder name).
        /// Log: none.
        /// </summary>
        public static int? TryFindModIdForItem(string? shellRoot, string? kind, string? itemId)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || string.IsNullOrWhiteSpace(itemId))
                return null;
            if (Load(shellRoot)["mods"] is not JObject mods)
                return null;
            foreach (var prop in mods.Properties())
            {
                if (!int.TryParse(prop.Name, out var modId) || modId <= 0)
                    continue;
                foreach (var row in (prop.Value["items"] as JArray)?.OfType<JObject>() ?? Enumerable.Empty<JObject>())
                {
                    var id = (string?)row["id"];
                    if (!string.Equals(id, itemId, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (!string.IsNullOrWhiteSpace(kind)
                        && !string.Equals((string?)row["kind"], kind, StringComparison.OrdinalIgnoreCase))
                        continue;
                    return modId;
                }
            }
            return null;
        }

        public sealed class InstallEntry
        {
            public int ModId { get; init; }
            public int FileId { get; init; }
            public string Name { get; init; } = "";
        }

        /// <summary>Mod ids whose recorded items still exist in this build.</summary>
        public static HashSet<int> InstalledModIds(string? shellRoot) =>
            new(List(shellRoot).Select(e => e.ModId));

        /// <summary>Installed records whose items still exist in this build.</summary>
        public static List<InstallEntry> List(string? shellRoot)
        {
            var list = new List<InstallEntry>();
            if (string.IsNullOrWhiteSpace(shellRoot) || !Directory.Exists(shellRoot))
                return list;
            if (Load(shellRoot)["mods"] is not JObject mods)
                return list;
            foreach (var prop in mods.Properties())
            {
                if (!int.TryParse(prop.Name, out var modId) || modId <= 0)
                    continue;
                var items = (prop.Value["items"] as JArray)?.OfType<JObject>().ToList() ?? new List<JObject>();
                if (items.Count > 0
                    && !items.Any(i => ItemExists(shellRoot, (string?)i["kind"], (string?)i["id"])))
                    continue;
                list.Add(new InstallEntry
                {
                    ModId = modId,
                    FileId = (int?)prop.Value["fileId"] ?? 0,
                    Name = ((string?)prop.Value["name"])?.Trim() ?? ""
                });
            }
            DebugLogger.Log($"[gbinstalls] installed={list.Count} shell={shellRoot}");
            return list;
        }

        public static bool ItemExists(string shellRoot, string? kind, string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return false;
            return kind switch
            {
                nameof(OneClickKind.Stage) => Directory.Exists(Path.Combine(ShellWorkspaceService.StageExpansionsDirectory(shellRoot), id)),
                nameof(OneClickKind.Character) => Directory.Exists(Path.Combine(ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot), id)),
                nameof(OneClickKind.Song) => File.Exists(Path.Combine(shellRoot, "data", "sound", id + ".swf")),
                _ => Directory.Exists(Path.Combine(ShellWorkspaceService.ExpansionsRoot(shellRoot), id))
            };
        }

        private static JObject Load(string shellRoot)
        {
            var path = PathFor(shellRoot);
            try
            {
                if (File.Exists(path))
                    return JObject.Parse(File.ReadAllText(path));
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[gbinstalls] read failed " + ex.Message);
            }
            return new JObject();
        }
    }
}
