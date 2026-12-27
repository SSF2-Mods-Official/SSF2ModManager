using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using SSF2ModManager.Models;

namespace SSF2ModManager.Services
{
    public static class ArchiveModsCatalog
    {
        private static readonly Regex UpdatedFieldRegex = new(
            "\"updated\"\\s*:\\s*\"([^\"]+)\"",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly object CacheLock = new();
        private static string? _cachedPath;
        private static long _cachedLength;
        private static DateTime _cachedWriteUtc;
        private static ArchiveModIndex? _cachedIndex;
        private static IReadOnlyList<ArchiveModEntry>? _cachedInstallable;

        public static void InvalidateCache()
        {
            lock (CacheLock)
            {
                _cachedPath = null;
                _cachedLength = 0;
                _cachedWriteUtc = DateTime.MinValue;
                _cachedIndex = null;
                _cachedInstallable = null;
            }
        }

        /// <summary>Best local/cached index (skips empty files so a stale build copy cannot wipe the list).</summary>
        public static ArchiveModIndex Load()
        {
            lock (CacheLock)
            {
                if (_cachedIndex != null && _cachedPath != null)
                {
                    try
                    {
                        var fi = new FileInfo(_cachedPath);
                        if (fi.Exists && fi.Length == _cachedLength && fi.LastWriteTimeUtc == _cachedWriteUtc)
                            return _cachedIndex;
                    }
                    catch { }
                }

                // Prefer the newest "updated" timestamp (not file byte length, since CRLF
                // bundled files can be larger in bytes than a newer LF remote-synced cache).
                var candidates = SelectBestCandidates(CandidatePaths(), AppPaths.ArchiveModsCacheIndex);

                foreach (var fi in candidates)
                {
                    try
                    {
                        var json = File.ReadAllText(fi!.FullName);
                        var index = JsonConvert.DeserializeObject<ArchiveModIndex>(json);
                        if (index?.Entries == null || index.Entries.Count == 0)
                            continue;
                        _cachedPath = fi.FullName;
                        _cachedLength = fi.Length;
                        _cachedWriteUtc = fi.LastWriteTimeUtc;
                        _cachedIndex = index;
                        _cachedInstallable = null;
                        DebugLogger.Log($"[archive] load entries={index.Entries.Count} path={fi.FullName}");
                        return index;
                    }
                    catch (Exception ex)
                    {
                        DebugLogger.Log("[archive] load skip " + ex.Message);
                    }
                }

                DebugLogger.Log("[archive] load entries=0");
                return new ArchiveModIndex();
            }
        }

        public static IReadOnlyList<ArchiveModEntry> Installable()
        {
            lock (CacheLock)
            {
                var index = Load();
                if (_cachedInstallable != null && ReferenceEquals(index, _cachedIndex))
                    return _cachedInstallable;

                var list = new List<ArchiveModEntry>(index.Entries.Count);
                foreach (var e in index.Entries)
                {
                    if (string.IsNullOrWhiteSpace(e.Id) || string.IsNullOrWhiteSpace(e.DownloadUrl))
                        continue;
                    var type = (e.ModType ?? "").Trim().ToLowerInvariant();
                    if (type is not ("character" or "stage" or "pack"))
                        continue;
                    list.Add(e);
                }
                if (ReferenceEquals(index, _cachedIndex))
                    _cachedInstallable = list;
                return list;
            }
        }

        /// <summary>First non-empty index file on disk (for seeding the AppData cache).</summary>
        public static string? FindBestLocalIndexPath()
        {
            lock (CacheLock)
            {
                Load();
                return _cachedPath;
            }
        }

        public static List<FileInfo> SelectBestCandidates(IEnumerable<string> candidatePaths, string? preferredPath = null)
        {
            return candidatePaths
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(p =>
                {
                    try
                    {
                        var fi = new FileInfo(p);
                        if (!fi.Exists || fi.Length <= 32)
                            return null;
                        return new
                        {
                            File = fi,
                            UpdatedUtc = TryReadUpdatedUtc(fi.FullName),
                            IsPreferred = !string.IsNullOrWhiteSpace(preferredPath)
                                && string.Equals(fi.FullName, preferredPath, StringComparison.OrdinalIgnoreCase)
                        };
                    }
                    catch { return null; }
                })
                .Where(x => x != null)
                .OrderByDescending(x => x!.UpdatedUtc)
                .ThenByDescending(x => x!.IsPreferred)
                .ThenByDescending(x => x!.File.Length)
                .Select(x => x!.File)
                .ToList();
        }

        public static DateTimeOffset TryReadUpdatedUtc(string path)
        {
            try
            {
                var buffer = new byte[512];
                int read;
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    read = fs.Read(buffer, 0, buffer.Length);
                }
                if (read <= 0)
                    return DateTimeOffset.MinValue;
                var head = Encoding.UTF8.GetString(buffer, 0, read);
                var m = UpdatedFieldRegex.Match(head);
                if (m.Success && DateTimeOffset.TryParse(
                    m.Groups[1].Value.Trim(),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var parsed))
                {
                    return parsed;
                }
            }
            catch { /* ignore */ }
            return DateTimeOffset.MinValue;
        }

        private static IEnumerable<string> CandidatePaths()
        {
            var paths = new List<string>
            {
                AppPaths.ArchiveModsCacheIndex,
                AppPaths.ArchiveModsBundledIndex
            };
            foreach (var root in AppPaths.EnumerateSidecarRoots())
            {
                paths.Add(Path.Combine(root, "ArchiveMods", "archive-mods-index.json"));
                paths.Add(Path.Combine(root, "runtime", "ArchiveMods", "archive-mods-index.json"));
            }
            // Dev: walk up from the exe to the repo's src/ArchiveMods
            try
            {
                var dir = new DirectoryInfo(AppPaths.ExeDirectory);
                for (var i = 0; i < 6 && dir != null; i++, dir = dir.Parent)
                {
                    paths.Add(Path.Combine(dir.FullName, "src", "ArchiveMods", "archive-mods-index.json"));
                    paths.Add(Path.Combine(dir.FullName, "ArchiveMods", "archive-mods-index.json"));
                }
            }
            catch { /* ignore */ }
            return paths;
        }
    }
}
