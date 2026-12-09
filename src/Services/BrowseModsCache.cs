using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using SSF2ModManager.Models;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Disk + in-memory cache for Download Mods (GameBanana index pages + mod details).
    /// Stores a combined <c>details-bundle.json</c> alongside per-mod files so cold startup
    /// avoids hundreds of individual file opens.
    /// </summary>
    public static class BrowseModsCache
    {
        public static TimeSpan SnapshotTtl { get; set; } = TimeSpan.FromHours(6);

        /// <summary>Test seam. Production uses AppData BrowseMods.</summary>
        public static string? FolderOverride { get; set; }

        private static readonly object CacheLock = new();
        private static string? _memFolder;
        private static Snapshot? _memSnapshot;
        private static Dictionary<int, DetailsEntry> _memDetails = new();
        private static bool _bundleLoaded;
        private static bool _bundleDirty;

        public static string Folder
        {
            get
            {
                var dir = FolderOverride ?? Path.Combine(AppPaths.AppDataDir, "BrowseMods");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        private static string CurrentFolderPath() =>
            FolderOverride ?? Path.Combine(AppPaths.AppDataDir, "BrowseMods");

        private static void EnsureFolderLocked(string folder)
        {
            if (string.Equals(_memFolder, folder, StringComparison.OrdinalIgnoreCase))
                return;
            _memFolder = folder;
            _memSnapshot = null;
            _memDetails = new Dictionary<int, DetailsEntry>();
            _bundleLoaded = false;
            _bundleDirty = false;
        }

        private static string SnapshotPath(string folder) => Path.Combine(folder, "snapshot.json");
        private static string BundlePath(string folder) => Path.Combine(folder, "details-bundle.json");
        private static string DetailsPath(string folder, int modId) => Path.Combine(folder, $"mod-{modId}.json");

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

        /// <summary>True when a refresh was asked or the snapshot is missing/expired.</summary>
        public static bool ShouldFetchNetwork(bool refreshRequested)
        {
            if (refreshRequested)
                return true;
            var folder = CurrentFolderPath();
            lock (CacheLock)
            {
                EnsureFolderLocked(folder);
                if (_memSnapshot?.Mods is { Count: > 0 } && DateTime.UtcNow - _memSnapshot.SavedUtc <= SnapshotTtl)
                    return false;
            }
            return !TryLoadSnapshot(out _);
        }

        public static bool TryLoadSnapshot(out List<GameBananaMod> mods, bool allowStale = false)
        {
            mods = new List<GameBananaMod>();
            var folder = Folder;
            lock (CacheLock)
            {
                EnsureFolderLocked(folder);
                if (_memSnapshot?.Mods is { Count: > 0 })
                {
                    if (allowStale || DateTime.UtcNow - _memSnapshot.SavedUtc <= SnapshotTtl)
                    {
                        mods = _memSnapshot.Mods.ToList();
                        return true;
                    }
                    _memSnapshot = null;
                }
            }

            try
            {
                var path = SnapshotPath(folder);
                if (!File.Exists(path))
                    return false;
                var json = File.ReadAllText(path);
                var snap = JsonConvert.DeserializeObject<Snapshot>(json);
                if (snap?.Mods == null || snap.Mods.Count == 0)
                    return false;
                if (!allowStale && DateTime.UtcNow - snap.SavedUtc > SnapshotTtl)
                {
                    DebugLogger.Log($"[browse] cache snapshot stale age={(DateTime.UtcNow - snap.SavedUtc).TotalHours:0.0}h");
                    return false;
                }
                lock (CacheLock)
                {
                    EnsureFolderLocked(folder);
                    _memSnapshot = snap;
                }
                mods = snap.Mods.ToList();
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
                var folder = Folder;
                var list = mods.Where(m => m != null).ToList();
                var snap = new Snapshot { SavedUtc = DateTime.UtcNow, Mods = list };
                lock (CacheLock)
                {
                    EnsureFolderLocked(folder);
                    _memSnapshot = snap;
                }
                File.WriteAllText(SnapshotPath(folder), JsonConvert.SerializeObject(snap));
                FlushDetailsBundle();
                DebugLogger.Log($"[browse] cache snapshot save mods={list.Count}");
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[browse] cache snapshot save skip " + ex.Message);
            }
        }

        private static void EnsureBundleLoaded(string folder)
        {
            lock (CacheLock)
            {
                EnsureFolderLocked(folder);
                if (_bundleLoaded)
                    return;
                _bundleLoaded = true;
            }

            var bundlePath = BundlePath(folder);
            if (!File.Exists(bundlePath))
                return;
            try
            {
                var dict = JsonConvert.DeserializeObject<Dictionary<int, DetailsEntry>>(File.ReadAllText(bundlePath));
                if (dict == null || dict.Count == 0)
                    return;
                lock (CacheLock)
                {
                    EnsureFolderLocked(folder);
                    foreach (var kv in dict)
                        _memDetails.TryAdd(kv.Key, kv.Value);
                }
            }
            catch { }
        }

        public static void FlushDetailsBundle()
        {
            string folder;
            Dictionary<int, DetailsEntry>? copy = null;
            lock (CacheLock)
            {
                if (!_bundleDirty || string.IsNullOrEmpty(_memFolder))
                    return;
                folder = _memFolder;
                _bundleDirty = false;
                copy = new Dictionary<int, DetailsEntry>(_memDetails);
            }
            try
            {
                Directory.CreateDirectory(folder);
                var path = BundlePath(folder);
                var tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonConvert.SerializeObject(copy));
                File.Move(tmp, path, overwrite: true);
            }
            catch { }
        }

        public static bool TryGetDetailsById(int modId, out GameBananaMod? details)
        {
            details = null;
            if (modId <= 0)
                return false;
            var folder = Folder;
            EnsureBundleLoaded(folder);
            lock (CacheLock)
            {
                if (_memDetails.TryGetValue(modId, out var hit) && hit.Mod != null)
                {
                    details = hit.Mod;
                    return true;
                }
            }
            try
            {
                var path = DetailsPath(folder, modId);
                if (!File.Exists(path))
                    return false;
                var entry = JsonConvert.DeserializeObject<DetailsEntry>(File.ReadAllText(path));
                if (entry?.Mod == null)
                    return false;
                lock (CacheLock)
                {
                    EnsureFolderLocked(folder);
                    _memDetails[modId] = entry;
                }
                details = entry.Mod;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool TryGetDetails(GameBananaMod indexMod, out GameBananaMod? details)
        {
            details = null;
            var folder = Folder;
            EnsureBundleLoaded(folder);
            DetailsEntry? entry = null;
            var fromMem = false;
            lock (CacheLock)
            {
                if (_memDetails.TryGetValue(indexMod.Id, out var hit))
                {
                    entry = hit;
                    fromMem = true;
                }
            }

            try
            {
                if (entry == null)
                {
                    var path = DetailsPath(folder, indexMod.Id);
                    if (!File.Exists(path))
                    {
                        DebugLogger.Log($"[browse] cache miss id={indexMod.Id}");
                        return false;
                    }
                    entry = JsonConvert.DeserializeObject<DetailsEntry>(File.ReadAllText(path));
                    if (entry?.Mod != null)
                    {
                        lock (CacheLock)
                        {
                            EnsureFolderLocked(folder);
                            _memDetails[indexMod.Id] = entry;
                            _bundleDirty = true;
                        }
                    }
                }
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
                if (!fromMem)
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
                var folder = Folder;
                var modified = indexMod.DateModifiedTimestamp != 0
                    ? indexMod.DateModifiedTimestamp
                    : indexMod.DateUpdatedTimestamp;
                var entry = new DetailsEntry
                {
                    Modified = modified,
                    Version = indexMod.Version ?? "",
                    Mod = details
                };
                lock (CacheLock)
                {
                    EnsureFolderLocked(folder);
                    _memDetails[indexMod.Id] = entry;
                    _bundleDirty = true;
                }
                File.WriteAllText(DetailsPath(folder, indexMod.Id), JsonConvert.SerializeObject(entry));
            }
            catch (Exception ex)
            {
                DebugLogger.Log($"[browse] cache write skip id={indexMod.Id} {ex.Message}");
            }
        }
    }
}
