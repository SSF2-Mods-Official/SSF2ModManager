using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    public class StagePlaylistInfo
    {
        public string StageId { get; set; } = "";
        public string StageSwfPath { get; set; } = "";
        public List<string> TrackIds { get; set; } = new();
    }

    /// <summary>
    /// Create music SWFs from MP3 + edit stage Main register("music", [...]) playlists.
    /// </summary>
    public class MusicEditService
    {
        private readonly JpexsCliService _jpexs;
        private readonly MappingsEditService _mappings;
        private readonly CharacterCloneService _clone;

        public MusicEditService(
            JpexsCliService? jpexs = null,
            MappingsEditService? mappings = null,
            CharacterCloneService? clone = null)
        {
            _jpexs = jpexs ?? new JpexsCliService();
            _mappings = mappings ?? new MappingsEditService(_jpexs);
            _clone = clone ?? new CharacterCloneService(_jpexs);
        }

        public static string? FindSoundFolder(string installRoot)
        {
            var p = Path.Combine(installRoot, "data", "sound");
            return Directory.Exists(p) ? p : null;
        }

        public static string? PickTemplateMusicSwf(string installRoot)
        {
            var sound = FindSoundFolder(installRoot);
            if (sound == null) return null;
            foreach (var prefer in new[] { "bgm_battlefield.swf", "bgm_menu.swf", "bgm_results.swf" })
            {
                var full = Path.Combine(sound, prefer);
                if (File.Exists(full)) return full;
            }
            return Directory.GetFiles(sound, "bgm_*.swf").OrderBy(f => new FileInfo(f).Length).FirstOrDefault();
        }

        public static string? ResolveStageSwfPath(string installRoot, JObject mappingsDoc, string stageId) =>
            MappingsEditService.ResolveEntrySwfPath(installRoot, mappingsDoc, "stage", stageId);

        public static string? ResolveCharacterSwfPath(string installRoot, JObject mappingsDoc, string characterId) =>
            MappingsEditService.ResolveEntrySwfPath(installRoot, mappingsDoc, "character", characterId);

        public async Task<StagePlaylistInfo> LoadStagePlaylistAsync(
            string installRoot,
            JObject mappingsDoc,
            string stageId,
            string? jpexsPath = null,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            var full = ResolveStageSwfPath(installRoot, mappingsDoc, stageId)
                ?? throw new FileNotFoundException($"Stage SWF not found for '{stageId}'.");
            progress?.Report($"Reading playlist: {stageId}…");
            var tracks = await ReadPlaylistAsync(full, jpexsPath, cancellationToken);
            return new StagePlaylistInfo
            {
                StageId = stageId,
                StageSwfPath = full,
                TrackIds = tracks
            };
        }

        public async Task<List<string>> ReadPlaylistAsync(
            string stageSwfPath,
            string? jpexsPath = null,
            CancellationToken cancellationToken = default)
        {
            var work = Path.Combine(Path.GetTempPath(), "ssf2mm-playlist-r-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                await _jpexs.ExportAsync(jpexsPath ?? "", stageSwfPath, work, "script", cancellationToken);
                var mainAs = FindPlaylistMainScript(work)
                    ?? throw new InvalidOperationException("Stage Main.as not found.");
                return ParseMusicRegister(await File.ReadAllTextAsync(mainAs, cancellationToken));
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { /* ignore */ }
            }
        }

        public async Task WritePlaylistAsync(
            string stageSwfPath,
            IReadOnlyList<string> trackIds,
            string? jpexsPath = null,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            var work = Path.Combine(Path.GetTempPath(), "ssf2mm-playlist-w-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                progress?.Report($"Updating playlist in {Path.GetFileName(stageSwfPath)}…");
                EnsureBackup(stageSwfPath);

                // Export into work root so FFDec creates work/scripts/Main.as (same as ReadPlaylistAsync).
                await _jpexs.ExportAsync(jpexsPath ?? "", stageSwfPath, work, "script", cancellationToken);
                var mainAs = FindPlaylistMainScript(work)
                    ?? throw new InvalidOperationException("Stage Main.as not found for playlist edit.");
                var text = await File.ReadAllTextAsync(mainAs, cancellationToken);
                var arrayLiteral = BuildMusicArrayLiteral(trackIds);
                var rewritten = RewriteMusicRegisterInText(text, arrayLiteral);
                if (rewritten.Equals(text, StringComparison.Ordinal))
                    throw new InvalidOperationException(
                        $"Could not locate register(\"music\", […]) playlist in {Path.GetFileName(mainAs)}.");

                // Sanity: rewritten playlist must parse back to the same ids.
                var parsed = ParseMusicRegister(rewritten);
                if (parsed.Count != trackIds.Count ||
                    !parsed.SequenceEqual(trackIds, StringComparer.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        $"Playlist rewrite validation failed (wrote {parsed.Count} ids, expected {trackIds.Count}).");
                }

                await File.WriteAllTextAsync(mainAs, rewritten, cancellationToken);
                // Surgical -replace of Main only. Bulk -importScript / xml2swf corrupts stage SWFs (match crashes).
                var outSwf = Path.Combine(work, "stage-out.swf");
                await _jpexs.ReplaceAsync(jpexsPath ?? "", stageSwfPath, outSwf, "Main", mainAs, cancellationToken);
                if (!File.Exists(outSwf))
                    throw new InvalidOperationException("FFDec -replace Main did not produce an output stage SWF.");
                File.Copy(outSwf, stageSwfPath, overwrite: true);
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { /* ignore */ }
            }
        }

        /// <summary>
        /// Read existing playlist, append track if missing, write back (never replaces whole list blindly).
        /// </summary>
        public async Task AppendTrackToStageAsync(
            string installRoot,
            JObject mappingsDoc,
            string stageId,
            string trackId,
            string? jpexsPath = null,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            // Content-pack runtime: sidecar playlists.json only — never mutate stage Main.
            if (SlotPoolService.IsReady(installRoot) || File.Exists(ContentPackService.IndexPath(installRoot)))
            {
                progress?.Report($"Attaching '{trackId}' to stage '{stageId}' via playlists.json (no stage SWF rewrite)…");
                ContentPackService.AttachTrackToStagePlaylist(installRoot, stageId, trackId);
                var pack = ContentPackService.LoadPack(installRoot, trackId);
                if (pack != null && pack.Type == ContentPackType.Music)
                {
                    if (!pack.AttachToStages.Contains(stageId, StringComparer.OrdinalIgnoreCase))
                        pack.AttachToStages.Add(MenuSlotService.SanitizeId(stageId));
                    ContentPackService.SavePack(installRoot, pack);
                }
                var packs = new ContentPackService();
                await packs.CommitPacksAsync(installRoot, mappingsDoc, jpexsPath, progress, cancellationToken);
                return;
            }

            var path = ResolveStageSwfPath(installRoot, mappingsDoc, stageId)
                ?? throw new FileNotFoundException($"Stage SWF not found for '{stageId}'.");
            progress?.Report($"Reading current playlist for {stageId}…");
            var tracks = await ReadPlaylistAsync(path, jpexsPath, cancellationToken);
            if (tracks.Count == 0)
            {
                progress?.Report(
                    $"Warning: no tracks parsed from {stageId}; refusing to overwrite with a single song. " +
                    "Open Manage playlists and set the list manually.");
                throw new InvalidOperationException(
                    $"Could not read existing playlist for '{stageId}'. " +
                    "Refusing to replace it with only the new track. Use Manage stage playlists to edit safely.");
            }

            if (!tracks.Contains(trackId, StringComparer.OrdinalIgnoreCase))
                tracks.Add(trackId);
            await WritePlaylistAsync(path, tracks, jpexsPath, progress, cancellationToken);
        }

        public async Task<List<StagePlaylistInfo>> LoadAllStagePlaylistsAsync(
            string installRoot,
            JObject mappingsDoc,
            string? jpexsPath = null,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            var list = new List<StagePlaylistInfo>();
            if (mappingsDoc["stage"] is not JObject stages) return list;
            foreach (var prop in stages.Properties())
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    list.Add(await LoadStagePlaylistAsync(
                        installRoot, mappingsDoc, prop.Name, jpexsPath, progress, cancellationToken));
                }
                catch
                {
                    var path = ResolveStageSwfPath(installRoot, mappingsDoc, prop.Name);
                    if (path == null) continue;
                    list.Add(new StagePlaylistInfo
                    {
                        StageId = prop.Name,
                        StageSwfPath = path,
                        TrackIds = new List<string>()
                    });
                }
            }
            return list.OrderBy(s => s.StageId, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public static List<string> ParseMusicRegister(string text)
        {
            var ids = new List<string>();
            // register("music", [ ... ]);  — not register("music", "bgm_x") on music SWFs
            var m = Regex.Match(
                text,
                @"register\s*\(\s*[""']music[""']\s*,\s*\[(?<body>[\s\S]*?)\]\s*\)",
                RegexOptions.IgnoreCase);
            if (!m.Success) return ids;

            // FFDec export uses {"id":"bgm_x"}; source often uses {id: "bgm_x"}
            foreach (Match idM in Regex.Matches(
                         m.Groups["body"].Value,
                         @"(?:[""']id[""']|id)\s*:\s*[""'](?<id>[^""']+)[""']",
                         RegexOptions.IgnoreCase))
            {
                var id = idM.Groups["id"].Value.Trim();
                if (id.Length > 0) ids.Add(id);
            }
            return ids;
        }

        /// <summary>
        /// Compact JSON-ish array matching FFDec-exported stage Main.as style.
        /// </summary>
        public static string BuildMusicArrayLiteral(IReadOnlyList<string> trackIds)
        {
            if (trackIds.Count == 0) return "[]";
            var parts = trackIds.Select(id => $"{{\"id\":\"{EscapeAs(id)}\"}}");
            return "[" + string.Join(",", parts) + "]";
        }

        public static string RewriteMusicRegisterInText(string text, string arrayLiteral)
        {
            var rx = new Regex(
                @"register\s*\(\s*[""']music[""']\s*,\s*\[[\s\S]*?\]\s*\)",
                RegexOptions.IgnoreCase);
            if (!rx.IsMatch(text)) return text;
            return rx.Replace(text, $"register(\"music\",{arrayLiteral})", 1);
        }

        public static string PatchMusicMetadataInText(
            string text, string trackId, string guid, int musicLoopMs, string songName, string artist)
        {
            var loop = Math.Max(0, musicLoopMs);
            var name = EscapeAs(songName ?? "");
            var art = EscapeAs(artist ?? "");
            var id = EscapeAs(trackId ?? "");
            var g = EscapeAs(guid ?? "");

            text = Regex.Replace(
                text,
                @"register\s*\(\s*[""']id[""']\s*,\s*[""'][^""']+[""']\s*\)",
                $"register(\"id\",\"{id}\")",
                RegexOptions.IgnoreCase);

            text = Regex.Replace(
                text,
                @"register\s*\(\s*[""']guid[""']\s*,\s*[""'][^""']+[""']\s*\)",
                $"register(\"guid\",\"{g}\")",
                RegexOptions.IgnoreCase);

            text = Regex.Replace(
                text,
                @"register\s*\(\s*[""']musicLoop[""']\s*,\s*\d+\s*\)",
                $"register(\"musicLoop\",{loop})",
                RegexOptions.IgnoreCase);

            // Music SWF uses register("music", "bgm_id") — string, not array.
            text = Regex.Replace(
                text,
                @"register\s*\(\s*[""']music[""']\s*,\s*[""'][^""']+[""']\s*\)",
                $"register(\"music\",\"{id}\")",
                RegexOptions.IgnoreCase);

            // Quoted-key style from FFDec: {"songName":"X","artist":"Y"}
            text = Regex.Replace(
                text,
                @"register\s*\(\s*[""']id3[""']\s*,\s*\{[\s\S]*?\}\s*\)",
                $"register(\"id3\",{{\n            \"songName\":\"{name}\",\n            \"artist\":\"{art}\"\n         }})",
                RegexOptions.IgnoreCase);

            return text;
        }

        /// <summary>
        /// Trim (optional) + resample to 44.1 kHz stereo MP3 for Flash sound replace.
        /// Requires the bundled <c>runtime/ffmpeg</c> copy.
        /// </summary>
        public static async Task<string> PrepareMp3ForFlashAsync(
            string mp3Path,
            string workRoot,
            IProgress<string>? progress,
            CancellationToken cancellationToken,
            int trimStartMs = 0,
            int? trimEndMs = null)
        {
            Directory.CreateDirectory(workRoot);
            // Copy to a safe ASCII temp path (spaces/# break some tooling).
            var safeIn = Path.Combine(workRoot, "input" + Path.GetExtension(mp3Path));
            if (string.IsNullOrWhiteSpace(Path.GetExtension(safeIn)))
                safeIn += ".mp3";
            File.Copy(mp3Path, safeIn, overwrite: true);
            var safeOut = Path.Combine(workRoot, "flash44100.mp3");

            var ffmpeg = FindFfmpeg()
                ?? throw new InvalidOperationException(
                    "ffmpeg was not found. The bundled copy under 'runtime\\ffmpeg\\' is missing. " +
                    "Reinstall SSF2 Mod Manager or run scripts\\deps\\fetch-native-tools.ps1 " +
                    "(Flash needs 44.1 kHz MP3 — 48 kHz imports fail).");

            if (trimStartMs < 0) trimStartMs = 0;
            if (trimEndMs is { } end && end > 0 && end <= trimStartMs)
                throw new ArgumentException("Trim end must be greater than trim start.", nameof(trimEndMs));

            var startSec = trimStartMs / 1000.0;
            var args = new StringBuilder();
            args.Append("-y ");
            if (trimStartMs > 0)
                args.Append(System.Globalization.CultureInfo.InvariantCulture, $"-ss {startSec:0.###} ");
            args.Append(System.Globalization.CultureInfo.InvariantCulture, $"-i \"{safeIn}\" ");
            if (trimEndMs is { } trimEnd && trimEnd > 0)
            {
                var durSec = (trimEnd - trimStartMs) / 1000.0;
                args.Append(System.Globalization.CultureInfo.InvariantCulture, $"-t {durSec:0.###} ");
            }
            args.Append("-ar 44100 -ac 2 -c:a libmp3lame -q:a 2 ");
            args.Append(System.Globalization.CultureInfo.InvariantCulture, $"\"{safeOut}\"");

            progress?.Report(trimStartMs > 0 || trimEndMs is > 0
                ? "Trimming and resampling MP3 to 44.1 kHz…"
                : "Resampling MP3 to 44.1 kHz for Flash…");

            var psi = new ProcessStartInfo
            {
                FileName = ffmpeg,
                Arguments = args.ToString(),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi)
                ?? throw new InvalidOperationException("Failed to start ffmpeg.");
            var stderr = await proc.StandardError.ReadToEndAsync(cancellationToken);
            await proc.WaitForExitAsync(cancellationToken);
            if (proc.ExitCode != 0 || !File.Exists(safeOut))
            {
                throw new InvalidOperationException(
                    "ffmpeg failed to prepare MP3 for Flash.\n" + stderr.Trim());
            }
            return safeOut;
        }

        /// <summary>Bundled <c>runtime/ffmpeg</c> only. PATH / WinGet installs are ignored on purpose.</summary>
        public static string? FindFfmpeg() => AppPaths.FfmpegExe;

        public static bool HasBundledFfmpeg() => AppPaths.FfmpegExe != null;

        private static string? FindPlaylistMainScript(string root)
        {
            // Prefer a script that contains the playlist array form register("music", [ ... ]).
            var asFiles = Directory.GetFiles(root, "*.as", SearchOption.AllDirectories);
            foreach (var f in asFiles.OrderBy(f => Path.GetFileName(f).Equals("Main.as", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                                     .ThenBy(f => f.Length))
            {
                try
                {
                    var t = File.ReadAllText(f);
                    if (Regex.IsMatch(t, @"register\s*\(\s*[""']music[""']\s*,\s*\[", RegexOptions.IgnoreCase))
                        return f;
                }
                catch { /* ignore */ }
            }
            return FindMainScript(root);
        }

        private static string? FindMainScript(string root) =>
            Directory.GetFiles(root, "Main.as", SearchOption.AllDirectories)
                .OrderBy(f => f.Length)
                .FirstOrDefault()
            ?? Directory.GetFiles(root, "*.as", SearchOption.AllDirectories)
                .FirstOrDefault(f =>
                {
                    try
                    {
                        var t = File.ReadAllText(f);
                        return t.Contains("register(\"music\"", StringComparison.Ordinal)
                               || t.Contains("register('music'", StringComparison.Ordinal);
                    }
                    catch { return false; }
                });

        private static void EnsureBackup(string path)
        {
            var bak = path + ".ssf2mm.bak";
            if (!File.Exists(bak) && File.Exists(path))
                File.Copy(path, bak);
        }

        private static string EscapeAs(string s) =>
            (s ?? "").Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
    }
}
