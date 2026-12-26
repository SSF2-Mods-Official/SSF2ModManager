using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Writes a 0.9b stage MP3 as an uploaded song the jukebox and the song HUD already play.
    /// </summary>
    public static class StageSongStore
    {
        private static readonly object FileGate = new();

        public sealed record BatchSongEntry(
            string TrackId,
            string Title,
            string Mp3SourcePath,
            int LoopMs,
            string? SourceStamp,
            bool AlreadyInDest = false);

        public static string TrackId(string stageId) => "bgm_v09b_" + stageId;

        /// <summary>
        /// Saves the longest MP3 in the stage file under Uploaded Songs and lists it on that stage.
        /// Returns false when the file has no MP3.
        /// </summary>
        public static bool Write(string shellRoot, string stageId, string title, string stageSwf)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || string.IsNullOrWhiteSpace(stageId))
                return false;
            var mp3 = BgmPreviewService.TryLargestMp3(stageSwf);
            if (mp3 == null || mp3.Length < 64)
                return false;
            var id = TrackId(stageId);
            var dir = Path.Combine(shellRoot, "expansions", "songs", "Uploaded Songs");
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, id + ".mp3");
            File.WriteAllBytes(file, mp3);
            var shown = string.IsNullOrWhiteSpace(title) ? stageId : title.Trim();
            lock (FileGate)
            {
                MergeSongCache(shellRoot, stageId, id, shown, file);
                MergePlaylist(shellRoot, stageId, id);
            }
            return true;
        }

        public static string SanitizeTrackId(string stageId, string trackId)
        {
            var safeId = MenuSlotService.SanitizeId(trackId);
            var safeStage = MenuSlotService.SanitizeId(stageId);
            if (string.IsNullOrWhiteSpace(safeId))
                safeId = TrackId(stageId);
            if (!safeId.StartsWith("bgm_", StringComparison.OrdinalIgnoreCase))
                safeId = "bgm_" + safeId;
            // Scope generic track IDs (e.g. bgm_music, bgm_theme, bgm_01) by stageId so
            // two imported stages never overwrite each other's MP3 or songcache entry.
            var compactId = safeId.Replace("_", "");
            var compactStage = safeStage.Replace("_", "");
            if (!string.IsNullOrWhiteSpace(compactStage)
                && compactId.IndexOf(compactStage, StringComparison.OrdinalIgnoreCase) < 0)
            {
                var tail = safeId.Substring(4); // after "bgm_"
                safeId = "bgm_" + safeStage + "_" + tail;
            }
            return safeId;
        }

        public static string? TryGetCachedTrackStamp(string shellRoot, string stageId, string trackId, out string? mp3DestPath)
        {
            mp3DestPath = null;
            if (string.IsNullOrWhiteSpace(shellRoot) || string.IsNullOrWhiteSpace(stageId) || string.IsNullOrWhiteSpace(trackId))
                return null;
            var safeId = SanitizeTrackId(stageId, trackId);
            var file = Path.Combine(shellRoot, "expansions", "songs", "Uploaded Songs", safeId + ".mp3");
            if (!File.Exists(file) || new FileInfo(file).Length <= 128)
                return null;
            mp3DestPath = file;
            lock (FileGate)
            {
                var path = Path.Combine(shellRoot, "expansions", "user", "songcache.json");
                var doc = Read(path);
                return (doc["tracks"] as JObject)?[safeId]?["sourceStamp"]?.ToString();
            }
        }

        public static List<string> WriteMp3FilesBatch(string shellRoot, string stageId, IReadOnlyList<BatchSongEntry> entries)
        {
            var installedIds = new List<string>();
            if (string.IsNullOrWhiteSpace(shellRoot) || string.IsNullOrWhiteSpace(stageId) || entries == null || entries.Count == 0)
                return installedIds;

            var dir = Path.Combine(shellRoot, "expansions", "songs", "Uploaded Songs");
            Directory.CreateDirectory(dir);

            var resolved = new List<(string SafeId, string Title, string DestFile, int LoopMs, string? SourceStamp)>(entries.Count);
            foreach (var e in entries)
            {
                if (string.IsNullOrWhiteSpace(e.TrackId) || string.IsNullOrWhiteSpace(e.Mp3SourcePath))
                    continue;
                var safeId = SanitizeTrackId(stageId, e.TrackId);
                var dest = Path.Combine(dir, safeId + ".mp3");
                if (!e.AlreadyInDest)
                {
                    if (!File.Exists(e.Mp3SourcePath))
                        continue;
                    try
                    {
                        File.Copy(e.Mp3SourcePath, dest, overwrite: true);
                    }
                    catch (IOException) when (File.Exists(dest) && new FileInfo(dest).Length > 128)
                    {
                        System.Diagnostics.Debug.WriteLine($"[stage_audio] keep locked existing dest={dest}");
                    }
                }
                else if (!File.Exists(dest))
                {
                    continue;
                }
                var shown = string.IsNullOrWhiteSpace(e.Title) ? safeId : e.Title.Trim();
                resolved.Add((safeId, shown, dest, Math.Max(0, e.LoopMs), e.SourceStamp));
                installedIds.Add(safeId);
            }

            if (resolved.Count == 0)
                return installedIds;

            lock (FileGate)
            {
                var cachePath = Path.Combine(shellRoot, "expansions", "user", "songcache.json");
                var cacheDoc = Read(cachePath);
                if (cacheDoc["tracks"] is not JObject tracks)
                {
                    tracks = new JObject();
                    cacheDoc["tracks"] = tracks;
                }
                var stageArr = new JArray();
                foreach (var r in resolved)
                {
                    var trackEntry = new JObject
                    {
                        ["title"] = r.Title,
                        ["artist"] = "",
                        ["linkage"] = r.SafeId,
                        ["durationMs"] = 0,
                        ["hydrated"] = true,
                        ["file"] = r.DestFile,
                        ["loopMs"] = r.LoopMs,
                        ["sourceStamp"] = r.SourceStamp ?? "",
                        ["renamed"] = true,
                        ["stage"] = stageId,
                        ["swf"] = ""
                    };
                    tracks[r.SafeId] = trackEntry;
                    tracks["bgm_upload_" + r.SafeId] = new JObject(trackEntry)
                    {
                        ["linkage"] = "bgm_upload_" + r.SafeId
                    };
                    stageArr.Add(r.SafeId);
                }
                var cacheStages = cacheDoc["stages"] as JObject ?? new JObject();
                cacheDoc["stages"] = cacheStages;
                cacheStages[stageId] = stageArr;
                if (cacheDoc["other"] == null)
                    cacheDoc["other"] = new JArray();
                Write(cachePath, cacheDoc);

                var plPath = Path.Combine(shellRoot, "expansions", "user", "playlists.json");
                var plDoc = Read(plPath);
                if (plDoc["version"] == null)
                    plDoc["version"] = 1;
                if (plDoc["stages"] is not JObject plStages)
                {
                    plStages = new JObject();
                    plDoc["stages"] = plStages;
                }
                if (plDoc["custom"] == null)
                    plDoc["custom"] = new JObject();
                var bag = plStages[stageId] as JObject ?? new JObject();
                var plArr = new JArray();
                foreach (var r in resolved)
                    plArr.Add(r.SafeId);
                bag["songs"] = plArr;
                if (bag["freq"] == null)
                    bag["freq"] = new JObject();
                plStages[stageId] = bag;
                Write(plPath, plDoc);
            }

            return installedIds;
        }

        /// <summary>
        /// Copies an MP3 into Uploaded Songs and appends it to that stage's playlist.
        /// </summary>
        public static string? WriteMp3File(
            string shellRoot, string stageId, string trackId, string title, string mp3Path, int loopMs = 0)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || string.IsNullOrWhiteSpace(stageId)
                || string.IsNullOrWhiteSpace(trackId) || string.IsNullOrWhiteSpace(mp3Path)
                || !File.Exists(mp3Path))
                return null;
            var dir = Path.Combine(shellRoot, "expansions", "songs", "Uploaded Songs");
            Directory.CreateDirectory(dir);
            var safeId = SanitizeTrackId(stageId, trackId);
            var file = Path.Combine(dir, safeId + ".mp3");
            File.Copy(mp3Path, file, overwrite: true);
            var shown = string.IsNullOrWhiteSpace(title) ? safeId : title.Trim();
            lock (FileGate)
            {
                MergeSongCache(shellRoot, stageId, safeId, shown, file, loopMs);
                MergePlaylist(shellRoot, stageId, safeId);
            }
            return safeId;
        }

        private static void MergeSongCache(string shellRoot, string stageId, string trackId, string title, string file, int loopMs = 0)
        {
            var path = Path.Combine(shellRoot, "expansions", "user", "songcache.json");
            var doc = Read(path);
            if (doc["tracks"] is not JObject tracks)
            {
                tracks = new JObject();
                doc["tracks"] = tracks;
            }
            tracks[trackId] = new JObject
            {
                ["title"] = title,
                ["artist"] = "",
                ["linkage"] = trackId,
                ["durationMs"] = 0,
                ["hydrated"] = true,
                ["file"] = file,
                ["loopMs"] = Math.Max(0, loopMs),
                ["renamed"] = false,
                ["stage"] = stageId,
                ["swf"] = ""
            };
            var stages = doc["stages"] as JObject ?? new JObject();
            doc["stages"] = stages;
            var list = stages[stageId] as JArray ?? new JArray();
            if (!Contains(list, trackId))
                list.Insert(0, trackId);
            stages[stageId] = list;
            if (doc["other"] == null)
                doc["other"] = new JArray();
            Write(path, doc);
        }

        private static void MergePlaylist(string shellRoot, string stageId, string trackId)
        {
            var path = Path.Combine(shellRoot, "expansions", "user", "playlists.json");
            var doc = Read(path);
            if (doc["version"] == null)
                doc["version"] = 1;
            if (doc["stages"] is not JObject stages)
            {
                stages = new JObject();
                doc["stages"] = stages;
            }
            if (doc["custom"] == null)
                doc["custom"] = new JObject();
            var bag = stages[stageId] as JObject ?? new JObject();
            var songs = bag["songs"] as JArray ?? new JArray();
            if (!Contains(songs, trackId))
                songs.Insert(0, trackId);
            bag["songs"] = songs;
            if (bag["freq"] == null)
                bag["freq"] = new JObject();
            stages[stageId] = bag;
            Write(path, doc);
        }

        private static bool Contains(JArray list, string trackId)
        {
            foreach (var item in list)
            {
                if (string.Equals(item?.ToString(), trackId, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        private static JObject Read(string path)
        {
            if (!File.Exists(path))
                return new JObject();
            try { return JObject.Parse(File.ReadAllText(path)); }
            catch { return new JObject(); }
        }

        private static void Write(string path, JObject doc)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, doc.ToString(Newtonsoft.Json.Formatting.Indented));
        }
    }
}
