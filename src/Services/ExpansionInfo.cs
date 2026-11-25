using System.IO;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Shared info.json for expansion characters and stages. Shipped values win; install fills blanks.
    /// See Dev Wiki expansion-character-folder.
    /// </summary>
    public static class ExpansionInfo
    {
        public const string FileName = "info.json";

        public sealed class Stamp
        {
            public string? Name { get; init; }
            public string? Creator { get; init; }
            public string? Description { get; init; }
            public string? DownloadUrl { get; init; }
            public int GameBananaModId { get; init; }
            public string? YoutubeId { get; init; }
            public string? DisplayName { get; init; }
            public string? LinkageId { get; init; }
            public string? SeriesIcon { get; init; }
        }

        public static string PathFor(string folder) => Path.Combine(folder, FileName);

        public static JObject Load(string folder)
        {
            var path = PathFor(folder);
            try
            {
                if (File.Exists(path))
                    return JObject.Parse(File.ReadAllText(path));
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[expinfo] read fail " + ex.Message);
            }
            return new JObject();
        }

        public static void Save(string folder, JObject info)
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(PathFor(folder), info.ToString(Formatting.Indented));
        }

        /// <summary>SHA-256 hex of the primary .swf (not assets.swf). Empty when none.</summary>
        public static string ContentHash(string folder)
        {
            var swf = FindPrimarySwf(folder);
            if (swf == null)
                return "";
            try
            {
                using var stream = File.OpenRead(swf);
                var hash = SHA256.HashData(stream);
                return Convert.ToHexString(hash).ToLowerInvariant();
            }
            catch
            {
                return "";
            }
        }

        public static string? FindPrimarySwf(string folder)
        {
            if (!Directory.Exists(folder))
                return null;
            var folderName = Path.GetFileName(folder.TrimEnd('\\', '/'));
            var named = Path.Combine(folder, folderName + ".swf");
            if (File.Exists(named))
                return named;
            foreach (var file in Directory.GetFiles(folder, "*.swf"))
            {
                var name = Path.GetFileName(file);
                if (name.Equals("assets.swf", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (name.EndsWith(".ssf2mm.bak", StringComparison.OrdinalIgnoreCase))
                    continue;
                return file;
            }
            return null;
        }

        /// <summary>
        /// Expansion folder under <paramref name="expansionsRoot"/> named <paramref name="id"/>,
        /// or any sibling whose <c>info.json</c> <c>id</c> matches (display-name folders).
        /// </summary>
        public static string? FindFolderById(string? expansionsRoot, string? id)
        {
            if (string.IsNullOrWhiteSpace(expansionsRoot) || string.IsNullOrWhiteSpace(id))
                return null;
            if (!Directory.Exists(expansionsRoot))
                return null;
            var direct = Path.Combine(expansionsRoot, id);
            if (Directory.Exists(direct))
                return direct;
            foreach (var dir in Directory.GetDirectories(expansionsRoot))
            {
                var name = Path.GetFileName(dir);
                if (name.StartsWith('.') || name.StartsWith('_'))
                    continue;
                try
                {
                    var infoId = Load(dir)["id"]?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(infoId)
                        && infoId.Equals(id, StringComparison.OrdinalIgnoreCase))
                        return dir;
                }
                catch
                {
                    /* ignore bad info.json */
                }
            }
            return null;
        }

        /// <summary>
        /// Fills blank fields from <paramref name="stamp"/> and refreshes <c>hash</c> when missing.
        /// Does not overwrite non-empty shipped values.
        /// </summary>
        public static bool FillMissing(string folder, Stamp? stamp = null)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                return false;
            var info = Load(folder);
            var dirty = false;
            if (stamp != null)
            {
                dirty |= SetIfEmpty(info, "name", stamp.Name ?? stamp.DisplayName);
                dirty |= SetIfEmpty(info, "creator", stamp.Creator);
                dirty |= SetIfEmpty(info, "description", stamp.Description);
                dirty |= SetIfEmpty(info, "download", stamp.DownloadUrl);
                dirty |= SetIfEmpty(info, "id", stamp.LinkageId);
                dirty |= SetIfEmpty(info, "seriesIcon", stamp.SeriesIcon);
                dirty |= SetIfEmpty(info, "youtube", stamp.YoutubeId);
                if (stamp.GameBananaModId > 0 && (info["gamebanana"] == null || info["gamebanana"]!.Type == JTokenType.Null))
                {
                    info["gamebanana"] = stamp.GameBananaModId;
                    dirty = true;
                }
            }
            if (string.IsNullOrWhiteSpace(info["hash"]?.ToString()))
            {
                var hash = ContentHash(folder);
                if (hash.Length > 0)
                {
                    info["hash"] = hash;
                    dirty = true;
                }
            }
            if (info["enabled"] == null)
            {
                info["enabled"] = true;
                dirty = true;
            }
            if (dirty)
            {
                Save(folder, info);
                DebugLogger.Log($"[expinfo] fill id={Path.GetFileName(folder)}");
            }
            return dirty;
        }

        /// <summary>Writes css fields into info.json (no css_meta.json, no displayName key).</summary>
        public static void WriteCssFields(string folder, string displayName, string linkageId, string? seriesIcon = null, string? oldAssetId = null)
        {
            var info = Load(folder);
            info["name"] = displayName;
            info["id"] = linkageId;
            info.Remove("displayName");
            if (!string.IsNullOrWhiteSpace(seriesIcon))
                info["seriesIcon"] = seriesIcon;
            if (!string.IsNullOrWhiteSpace(oldAssetId))
            {
                info["oldassets"] = true;
                info["oldassetid"] = oldAssetId.Trim();
            }
            if (info["enabled"] == null)
                info["enabled"] = true;
            Save(folder, info);
            var legacy = Path.Combine(folder, "css_meta.json");
            if (File.Exists(legacy))
            {
                try { File.Delete(legacy); } catch { /* ignore */ }
            }
        }

        private static bool SetIfEmpty(JObject info, string key, string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;
            if (info[key] != null && !string.IsNullOrWhiteSpace(info[key]?.ToString()))
                return false;
            info[key] = value.Trim();
            return true;
        }
    }
}
