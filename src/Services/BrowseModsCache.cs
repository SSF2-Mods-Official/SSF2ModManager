using System.IO;
using Newtonsoft.Json;
using SSF2ModManager.Models;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Disk cache for Download Mods (GameBanana index pages + mod details).
    /// See Dev Wiki browse-mods.
    /// </summary>
    public static class BrowseModsCache
    {
        public static TimeSpan SnapshotTtl { get; set; } = TimeSpan.FromHours(6);

        /// <summary>Test seam. Production uses AppData BrowseMods.</summary>
        public static string? FolderOverride { get; set; }

        public static string Folder
        {
            get
            {
                var dir = FolderOverride ?? Path.Combine(AppPaths.AppDataDir, "BrowseMods");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        private static string SnapshotPath => Path.Combine(Folder, "snapshot.json");
        private static string DetailsPath(int modId) => Path.Combine(Folder, $"mod-{modId}.json");

        public sealed class Snapshot
        {
            public DateTime SavedUtc { get; set; }
            public List<GameBananaMod> Mods { get; set; } = new();
        }

        public sealed class DetailsEntry
        {
            public long Modified { get; set; }
            public string Version { get; set; } = "";
            public GameBananaMod? Mod { get; set; }
        }

        /// <summary>True when a refresh was not asked and the snapshot is still inside the TTL.</summary>
        public static bool ShouldFetchNetwork(bool refreshRequested)
        {
            if (refreshRequested)
                return true;
            return !TryLoadSnapshot(out _);
        }

        public static bool TryLoadSnapshot(out List<GameBananaMod> mods)
        {
            mods = new List<GameBananaMod>();
            try
            {
                if (!File.Exists(SnapshotPath))
                    return false;
                var json = File.ReadAllText(SnapshotPath);
                var snap = JsonConvert.DeserializeObject<Snapshot>(json);
                if (snap?.Mods == null || snap.Mods.Count == 0)
                    return false;
                if (DateTime.UtcNow - snap.SavedUtc > SnapshotTtl)
                {
                    DebugLogger.Log($"[browse] cache snapshot stale age={(DateTime.UtcNow - snap.SavedUtc).TotalHours:0.0}h");
                    return false;
                }
                mods = snap.Mods;
                DebugLogger.Log($"[browse] cache snapshot hit mods={mods.Count}");
                return true;
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[browse] cache snapshot skip " + ex.Message);
                return false;
            }
        }

        public static void SaveSnapshot(IEnumerable<GameBananaMod> mods)
        {
            try
            {
                var list = mods.Where(m => m != null).ToList();
                var snap = new Snapshot { SavedUtc = DateTime.UtcNow, Mods = list };
                File.WriteAllText(SnapshotPath, JsonConvert.SerializeObject(snap));
                DebugLogger.Log($"[browse] cache snapshot save mods={list.Count}");
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[browse] cache snapshot save skip " + ex.Message);
            }
        }

        public static bool TryGetDetails(GameBananaMod indexMod, out GameBananaMod? details)
        {
            details = null;
            try
            {
                var path = DetailsPath(indexMod.Id);
                if (!File.Exists(path))
                {
                    DebugLogger.Log($"[browse] cache miss id={indexMod.Id}");
                    return false;
                }
                var entry = JsonConvert.DeserializeObject<DetailsEntry>(File.ReadAllText(path));
                if (entry?.Mod == null)
                    return false;
                var modified = indexMod.DateModifiedTimestamp != 0
                    ? indexMod.DateModifiedTimestamp
                    : indexMod.DateUpdatedTimestamp;
                var version = indexMod.Version ?? "";
                if (entry.Modified != modified || !string.Equals(entry.Version, version, StringComparison.Ordinal))
                {
                    DebugLogger.Log($"[browse] cache stale id={indexMod.Id}");
                    return false;
                }
                details = entry.Mod;
                DebugLogger.Log($"[browse] cache hit id={indexMod.Id}");
                return true;
            }
            catch (Exception ex)
            {
                DebugLogger.Log($"[browse] cache read skip id={indexMod.Id} {ex.Message}");
                return false;
            }
        }

        public static void PutDetails(GameBananaMod indexMod, GameBananaMod details)
        {
            try
            {
                var modified = indexMod.DateModifiedTimestamp != 0
                    ? indexMod.DateModifiedTimestamp
                    : indexMod.DateUpdatedTimestamp;
                var entry = new DetailsEntry
                {
                    Modified = modified,
                    Version = indexMod.Version ?? "",
                    Mod = details
                };
                File.WriteAllText(DetailsPath(indexMod.Id), JsonConvert.SerializeObject(entry));
            }
            catch (Exception ex)
            {
                DebugLogger.Log($"[browse] cache write skip id={indexMod.Id} {ex.Message}");
            }
        }
    }
}
