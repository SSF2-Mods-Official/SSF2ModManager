using System.IO;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Hashes the manager has already accepted. Stored outside the build so a mod
    /// folder cannot replace the list. An entry counts only while the file's size,
    /// write time, and sha256 still match.
    /// </summary>
    public static class BuildTrustStore
    {
        public static string? FilePath { get; set; }

        public static string TrustPath =>
            FilePath ?? Path.Combine(AppPaths.AppDataDir, "build-trust.json");

        public readonly struct Entry
        {
            public Entry(string sha256, long length, long unixSeconds, string rules)
            {
                Sha256 = sha256;
                Length = length;
                UnixSeconds = unixSeconds;
                Rules = rules;
            }

            public string Sha256 { get; }
            public long Length { get; }
            public long UnixSeconds { get; }
            public string Rules { get; }
        }

        public static bool TryGet(string buildRoot, string relative, out Entry entry)
        {
            entry = default;
            JObject row;
            lock (Gate)
            {
                var files = Read();
                var key = Key(buildRoot, relative);
                if (files[key] is JObject found)
                {
                    row = found;
                }
                else
                {
                    var prop = files.Properties()
                        .FirstOrDefault(p => string.Equals(p.Name, key, StringComparison.OrdinalIgnoreCase));
                    if (prop?.Value is not JObject ciFound)
                        return false;
                    row = ciFound;
                }
            }
            entry = new Entry(
                row.Value<string>("sha256") ?? "",
                row.Value<long?>("length") ?? -1,
                row.Value<long?>("unix") ?? -1,
                row.Value<string>("rules") ?? "");
            return entry.Sha256.Length > 0;
        }

        public static void Remember(string buildRoot, string relative, string sha256, long length, long unixSeconds, string? rules = null) =>
            RememberMany(new[] { (buildRoot, relative, sha256, length, unixSeconds, rules) });

        /// <summary>One read + one atomic write for a whole batch of accepted files.</summary>
        public static void RememberMany(IEnumerable<(string BuildRoot, string Relative, string Sha256, long Length, long UnixSeconds, string? Rules)> items)
        {
            lock (Gate)
            {
                var root = Read();
                var any = false;
                foreach (var item in items)
                {
                    var row = new JObject
                    {
                        ["sha256"] = item.Sha256,
                        ["length"] = item.Length,
                        ["unix"] = item.UnixSeconds
                    };
                    if (!string.IsNullOrEmpty(item.Rules))
                        row["rules"] = item.Rules;
                    root[Key(item.BuildRoot, item.Relative)] = row;
                    any = true;
                }
                if (!any)
                    return;
                var path = TrustPath;
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                var tmp = path + ".tmp";
                File.WriteAllText(tmp, new JObject { ["files"] = root }.ToString(Newtonsoft.Json.Formatting.Indented));
                File.Move(tmp, path, true);
                _cachePath = path;
                _cache = root;
                _cacheStamp = Stamp(path);
            }
        }

        public static string Sha256(string path)
        {
            using var sha = SHA256.Create();
            using var file = File.OpenRead(path);
            return Convert.ToHexString(sha.ComputeHash(file)).ToLowerInvariant();
        }

        public static long UnixSeconds(string path) =>
            new DateTimeOffset(File.GetLastWriteTimeUtc(path)).ToUnixTimeSeconds();

        private static readonly object Gate = new();
        private static JObject? _cache;
        private static string? _cachePath;
        private static (long Length, long Ticks) _cacheStamp;

        private static (long Length, long Ticks) Stamp(string path)
        {
            var info = new FileInfo(path);
            return info.Exists ? (info.Length, info.LastWriteTimeUtc.Ticks) : (-1, 0);
        }

        private static JObject Read()
        {
            lock (Gate)
            {
                try
                {
                    var path = TrustPath;
                    var stamp = Stamp(path);
                    if (_cache != null && _cachePath == path && _cacheStamp == stamp)
                        return _cache;
                    JObject files;
                    if (stamp.Length < 0)
                        files = new JObject();
                    else
                        files = JObject.Parse(File.ReadAllText(path))["files"] as JObject ?? new JObject();
                    _cache = files;
                    _cachePath = path;
                    _cacheStamp = stamp;
                    return files;
                }
                catch
                {
                    return new JObject();
                }
            }
        }

        private static string Key(string buildRoot, string relative) =>
            Path.GetFullPath(buildRoot).TrimEnd('\\') + "|" + relative.Replace('\\', '/');
    }
}
