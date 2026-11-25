using System;
using System.IO;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Writes a 0.9b stage MP3 as an uploaded song the jukebox and the song HUD already play.
    /// </summary>
    public static class StageSongStore
    {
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
            MergeSongCache(shellRoot, stageId, id, shown, file);
            MergePlaylist(shellRoot, stageId, id);
            return true;
        }

        /// <summary>
        /// Copies an MP3 into Uploaded Songs and appends it to that stage's playlist.
        /// </summary>
        public static string? WriteMp3File(
            string shellRoot, string stageId, string trackId, string title, string mp3Path)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || string.IsNullOrWhiteSpace(stageId)
                || string.IsNullOrWhiteSpace(trackId) || string.IsNullOrWhiteSpace(mp3Path)
                || !File.Exists(mp3Path))
                return null;
            var dir = Path.Combine(shellRoot, "expansions", "songs", "Uploaded Songs");
            Directory.CreateDirectory(dir);
            var safeId = MenuSlotService.SanitizeId(trackId);
            if (string.IsNullOrWhiteSpace(safeId))
                safeId = TrackId(stageId);
            if (!safeId.StartsWith("bgm_", StringComparison.OrdinalIgnoreCase))
                safeId = "bgm_" + safeId;
            var file = Path.Combine(dir, safeId + ".mp3");
            File.Copy(mp3Path, file, overwrite: true);
            var shown = string.IsNullOrWhiteSpace(title) ? safeId : title.Trim();
            MergeSongCache(shellRoot, stageId, safeId, shown, file);
            MergePlaylist(shellRoot, stageId, safeId);
            return safeId;
        }

        private static void MergeSongCache(string shellRoot, string stageId, string trackId, string title, string file)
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
                ["loopMs"] = 0,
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
