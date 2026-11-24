using System.Collections.Concurrent;
using System.IO;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Process-wide FFDec symbolClass linkage maps (path + length + mtime).
    /// </summary>
    public static class JpexsLinkageMapCache
    {
        private sealed class Entry
        {
            public required Dictionary<string, int> Map { get; init; }
            public long Length { get; init; }
            public DateTime MtimeUtc { get; init; }
        }

        private static readonly ConcurrentDictionary<string, Entry> Cache =
            new(StringComparer.OrdinalIgnoreCase);

        public static bool TryGet(string swfPath, out Dictionary<string, int> map)
        {
            map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(swfPath) || !File.Exists(swfPath))
                return false;
            if (!Cache.TryGetValue(swfPath, out var entry))
                return false;
            var fi = new FileInfo(swfPath);
            if (entry.Length != fi.Length || entry.MtimeUtc != fi.LastWriteTimeUtc)
            {
                Cache.TryRemove(swfPath, out _);
                return false;
            }
            map = entry.Map;
            return true;
        }

        public static void Put(string swfPath, Dictionary<string, int> map)
        {
            if (string.IsNullOrWhiteSpace(swfPath) || !File.Exists(swfPath))
                return;
            var fi = new FileInfo(swfPath);
            Cache[swfPath] = new Entry
            {
                Map = map,
                Length = fi.Length,
                MtimeUtc = fi.LastWriteTimeUtc
            };
        }

        public static void Invalidate(string swfPath)
        {
            if (string.IsNullOrWhiteSpace(swfPath))
                return;
            Cache.TryRemove(swfPath, out _);
        }
    }
}