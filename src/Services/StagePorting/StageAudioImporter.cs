using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace SSF2ModManager.Services.StagePorting
{
    /// <summary>
    /// Transcodes <see cref="PortedAudioTrack"/> files (.ogg/.wav/.mp3, with optional intro concatenation)
    /// into MP3s in parallel and registers them on the stage playlist via <see cref="StageSongStore"/>.
    /// </summary>
    public static class StageAudioImporter
    {
        private static readonly Regex DurationRegex = new(
            @"Duration:\s*(\d+):(\d+):(\d+(?:\.\d+)?)",
            RegexOptions.Compiled);
        private static readonly Regex SampleRateRegex = new(
            @"Audio:[^\r\n]*?,\s*(\d+)\s*Hz",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly byte[] VorbisIdMagic = { 0x01, (byte)'v', (byte)'o', (byte)'r', (byte)'b', (byte)'i', (byte)'s' };
        private static readonly byte[] VorbisCommentMagic = { 0x03, (byte)'v', (byte)'o', (byte)'r', (byte)'b', (byte)'i', (byte)'s' };
        private static readonly byte[] OggSPageMagic = { (byte)'O', (byte)'g', (byte)'g', (byte)'S' };

        public sealed record OggMetadata(
            int SampleRate,
            string? Title,
            string? Artist,
            long LoopStartSamples,
            long LoopLengthSamples,
            long LoopEndSamples);

        /// <summary>
        /// Reads Vorbis sample rate and comment tags (TITLE, ARTIST, LOOPSTART, LOOPLENGTH, LOOPEND)
        /// directly from the beginning of an .ogg file without spawning ffmpeg.
        /// </summary>
        public static OggMetadata? TryReadOggMetadata(string oggPath)
        {
            if (string.IsNullOrWhiteSpace(oggPath) || !File.Exists(oggPath))
                return null;
            if (!Path.GetExtension(oggPath).Equals(".ogg", StringComparison.OrdinalIgnoreCase))
                return null;
            try
            {
                using var fs = new FileStream(oggPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (fs.Length < 40)
                    return null;
                var headLen = (int)Math.Min(65536, fs.Length);
                var head = new byte[headLen];
                var readHead = fs.Read(head, 0, headLen);
                var span = head.AsSpan(0, readHead);

                var sampleRate = 0;
                var idIdx = span.IndexOf(VorbisIdMagic);
                if (idIdx >= 0 && idIdx + 16 <= readHead)
                {
                    var sr = BinaryPrimitives.ReadUInt32LittleEndian(span.Slice(idIdx + 12, 4));
                    if (sr >= 8000 && sr <= 192000)
                        sampleRate = (int)sr;
                }

                string? title = null;
                string? artist = null;
                long loopStart = 0;
                long loopLength = 0;
                long loopEnd = 0;

                var cmtIdx = span.IndexOf(VorbisCommentMagic);
                if (cmtIdx >= 0 && cmtIdx + 15 <= readHead)
                {
                    var pos = cmtIdx + 7;
                    var vendorLen = (int)BinaryPrimitives.ReadUInt32LittleEndian(span.Slice(pos, 4));
                    pos += 4;
                    if (vendorLen >= 0 && pos + vendorLen + 4 <= readHead)
                    {
                        pos += vendorLen;
                        var count = (int)BinaryPrimitives.ReadUInt32LittleEndian(span.Slice(pos, 4));
                        pos += 4;
                        count = Math.Min(count, 128);
                        for (var i = 0; i < count && pos + 4 <= readHead; i++)
                        {
                            var len = (int)BinaryPrimitives.ReadUInt32LittleEndian(span.Slice(pos, 4));
                            pos += 4;
                            if (len <= 0 || pos + len > readHead)
                                break;
                            var entry = System.Text.Encoding.UTF8.GetString(head, pos, len);
                            pos += len;
                            var eq = entry.IndexOf('=');
                            if (eq <= 0)
                                continue;
                            var key = entry[..eq].Trim();
                            var val = entry[(eq + 1)..].Trim();
                            if (string.IsNullOrEmpty(val))
                                continue;
                            if (key.Equals("TITLE", StringComparison.OrdinalIgnoreCase))
                                title ??= val;
                            else if (key.Equals("ARTIST", StringComparison.OrdinalIgnoreCase))
                                artist ??= val;
                            else if (key.Equals("LOOPSTART", StringComparison.OrdinalIgnoreCase) && long.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out var ls) && ls > 0)
                                loopStart = ls;
                            else if (key.Equals("LOOPLENGTH", StringComparison.OrdinalIgnoreCase) && long.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out var ll) && ll > 0)
                                loopLength = ll;
                            else if (key.Equals("LOOPEND", StringComparison.OrdinalIgnoreCase) && long.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out var le) && le > 0)
                                loopEnd = le;
                        }
                    }
                }

                return new OggMetadata(sampleRate, title, artist, loopStart, loopLength, loopEnd);
            }
            catch
            {
                return null;
            }
        }

        public static int TryReadOggDurationMs(string oggPath)
        {
            if (string.IsNullOrWhiteSpace(oggPath) || !File.Exists(oggPath))
                return 0;
            try
            {
                using var fs = new FileStream(oggPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (fs.Length < 40)
                    return 0;

                var headLen = (int)Math.Min(8192, fs.Length);
                var head = new byte[headLen];
                var readHead = fs.Read(head, 0, headLen);
                var vorbisIdx = head.AsSpan(0, readHead).IndexOf(VorbisIdMagic);
                if (vorbisIdx < 0 || vorbisIdx + 16 > readHead)
                    return 0;
                var sampleRate = BinaryPrimitives.ReadUInt32LittleEndian(head.AsSpan(vorbisIdx + 12, 4));
                if (sampleRate < 8000 || sampleRate > 192000)
                    return 0;

                var tailOffset = Math.Max(0, fs.Length - 65536);
                fs.Position = tailOffset;
                var tailLen = (int)(fs.Length - tailOffset);
                var tail = new byte[tailLen];
                var totalRead = 0;
                while (totalRead < tailLen)
                {
                    var n = fs.Read(tail, totalRead, tailLen - totalRead);
                    if (n <= 0) break;
                    totalRead += n;
                }
                var span = tail.AsSpan(0, totalRead);
                for (var pos = totalRead - 14; pos >= 0; pos--)
                {
                    if (span.Slice(pos, 4).SequenceEqual(OggSPageMagic))
                    {
                        var granule = BinaryPrimitives.ReadInt64LittleEndian(span.Slice(pos + 6, 8));
                        if (granule > 0)
                            return (int)Math.Round(granule * 1000.0 / sampleRate);
                    }
                }
            }
            catch
            {
                /* fallback to ffmpeg */
            }
            return 0;
        }

        private static string BuildSourceStamp(string mainPath, string? introPath)
        {
            var fi = new FileInfo(mainPath);
            var s = $"{fi.Length}:{fi.LastWriteTimeUtc.Ticks}";
            if (!string.IsNullOrWhiteSpace(introPath) && File.Exists(introPath))
            {
                var ii = new FileInfo(introPath);
                s += $"|{ii.Length}:{ii.LastWriteTimeUtc.Ticks}";
            }
            return s;
        }

        public static async Task<List<string>> ImportTracksAsync(
            string shellRoot,
            string stageLinkageId,
            IReadOnlyList<PortedAudioTrack> tracks,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || string.IsNullOrWhiteSpace(stageLinkageId) || tracks == null || tracks.Count == 0)
                return new List<string>();

            var ffmpeg = AppPaths.FfmpegExe;
            var tempDir = ManagerTemp.NewJob("stage-audio");
            var slots = new StageSongStore.BatchSongEntry?[tracks.Count];
            var maxParallel = Math.Clamp(Environment.ProcessorCount, 2, 8);
            using var sem = new SemaphoreSlim(maxParallel, maxParallel);
            var done = 0;

            try
            {
                var tasks = new List<Task>(tracks.Count);
                for (var i = 0; i < tracks.Count; i++)
                {
                    var idx = i;
                    var track = tracks[i];
                    tasks.Add(Task.Run(async () =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        if (string.IsNullOrWhiteSpace(track.FilePath) || !File.Exists(track.FilePath))
                            return;

                        var rawTrackId = $"bgm_{stageLinkageId}_{idx + 1}";
                        var hasIntro = !string.IsNullOrWhiteSpace(track.IntroFilePath) && File.Exists(track.IntroFilePath);
                        var oggMeta = TryReadOggMetadata(track.FilePath);
                        var sampleRate = oggMeta?.SampleRate > 0 ? oggMeta.SampleRate : 0;

                        var loopStartSamples = track.LoopStartSamples > 0
                            ? track.LoopStartSamples
                            : (oggMeta?.LoopStartSamples ?? 0);
                        var loopEndSamples = track.LoopEndSamples > 0
                            ? track.LoopEndSamples
                            : (oggMeta?.LoopEndSamples > 0
                                ? oggMeta.LoopEndSamples
                                : (oggMeta is { LoopStartSamples: > 0, LoopLengthSamples: > 0 }
                                    ? oggMeta.LoopStartSamples + oggMeta.LoopLengthSamples
                                    : 0));

                        if (sampleRate <= 0 && (loopStartSamples > 0 || loopEndSamples > 0)
                            && !string.IsNullOrWhiteSpace(ffmpeg) && File.Exists(ffmpeg))
                        {
                            sampleRate = await ProbeSampleRateAsync(ffmpeg, track.FilePath, cancellationToken).ConfigureAwait(false);
                        }
                        if (sampleRate <= 0)
                            sampleRate = 44100;

                        var loopMs = track.LoopStartMs;
                        if (hasIntro)
                        {
                            var introMs = TryReadOggDurationMs(track.IntroFilePath!);
                            if (introMs > 0)
                                loopMs = introMs;
                        }
                        else if (loopStartSamples > 0)
                        {
                            loopMs = (int)Math.Round(loopStartSamples * 1000.0 / sampleRate);
                        }

                        var loopEndMs = track.LoopEndMs;
                        if (!hasIntro && loopEndSamples > 0)
                            loopEndMs = (int)Math.Round(loopEndSamples * 1000.0 / sampleRate);
                        var shouldTrimEnd = !hasIntro && loopEndMs > Math.Max(loopMs + 500, 1000);

                        var stamp = BuildSourceStamp(track.FilePath, hasIntro ? track.IntroFilePath : null)
                            + (shouldTrimEnd ? $"|end:{loopEndMs}" : "");
                        var cachedStamp = StageSongStore.TryGetCachedTrackStamp(shellRoot, stageLinkageId, rawTrackId, out var existingDest);
                        if (string.Equals(cachedStamp, stamp, StringComparison.Ordinal) && existingDest != null)
                        {
                            if (hasIntro && loopMs <= 0 && !string.IsNullOrWhiteSpace(ffmpeg) && File.Exists(ffmpeg))
                                loopMs = await ProbeDurationMsAsync(ffmpeg, track.IntroFilePath!, cancellationToken).ConfigureAwait(false);
                            slots[idx] = new StageSongStore.BatchSongEntry(rawTrackId, track.Title, existingDest, loopMs, stamp, AlreadyInDest: true);
                            var nCached = Interlocked.Increment(ref done);
                            progress?.Report($"Stage music ({nCached}/{tracks.Count}): {track.Title}");
                            return;
                        }

                        var mp3ToWrite = track.FilePath;
                        var needsTranscode = !Path.GetExtension(track.FilePath).Equals(".mp3", StringComparison.OrdinalIgnoreCase)
                            || hasIntro
                            || shouldTrimEnd;
                        if (needsTranscode)
                        {
                            if (string.IsNullOrWhiteSpace(ffmpeg) || !File.Exists(ffmpeg))
                            {
                                DebugLogger.Log($"[stage_audio] skip {track.Title}: ffmpeg not found");
                                return;
                            }

                            await sem.WaitAsync(cancellationToken).ConfigureAwait(false);
                            try
                            {
                                var outMp3 = Path.Combine(tempDir, $"track_{idx}.mp3");
                                if (hasIntro)
                                {
                                    if (loopMs <= 0)
                                    {
                                        var introMs = await ProbeDurationMsAsync(ffmpeg, track.IntroFilePath!, cancellationToken).ConfigureAwait(false);
                                        if (introMs > 0)
                                            loopMs = introMs;
                                    }
                                    var ok = await ConcatToMp3Async(ffmpeg, track.IntroFilePath!, track.FilePath, outMp3, cancellationToken).ConfigureAwait(false);
                                    if (!ok) return;
                                }
                                else
                                {
                                    var ok = await ConvertToMp3Async(ffmpeg, track.FilePath, outMp3, shouldTrimEnd ? loopEndMs : 0, cancellationToken).ConfigureAwait(false);
                                    if (!ok) return;
                                }
                                mp3ToWrite = outMp3;
                            }
                            finally
                            {
                                sem.Release();
                            }
                        }

                        slots[idx] = new StageSongStore.BatchSongEntry(rawTrackId, track.Title, mp3ToWrite, loopMs, stamp, AlreadyInDest: false);
                        var nDone = Interlocked.Increment(ref done);
                        progress?.Report($"Imported stage music ({nDone}/{tracks.Count}): {track.Title}");
                    }, cancellationToken));
                }

                await Task.WhenAll(tasks).ConfigureAwait(false);

                var entries = new List<StageSongStore.BatchSongEntry>(tracks.Count);
                foreach (var s in slots)
                {
                    if (s != null)
                        entries.Add(s);
                }
                return StageSongStore.WriteMp3FilesBatch(shellRoot, stageLinkageId, entries);
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        private static async Task<int> ProbeDurationMsAsync(string ffmpeg, string path, CancellationToken ct)
        {
            var psi = new ProcessStartInfo
            {
                FileName = ffmpeg,
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };
            psi.ArgumentList.Add("-hide_banner");
            psi.ArgumentList.Add("-i");
            psi.ArgumentList.Add(path);

            using var proc = Process.Start(psi);
            if (proc == null) return 0;
            var err = await proc.StandardError.ReadToEndAsync(ct).ConfigureAwait(false);
            await proc.WaitForExitAsync(ct).ConfigureAwait(false);
            var m = DurationRegex.Match(err);
            if (!m.Success) return 0;
            var h = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            var min = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            var sec = double.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
            return (int)Math.Round(((h * 3600) + (min * 60) + sec) * 1000.0);
        }

        private static async Task<int> ProbeSampleRateAsync(string ffmpeg, string path, CancellationToken ct)
        {
            var psi = new ProcessStartInfo
            {
                FileName = ffmpeg,
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };
            psi.ArgumentList.Add("-hide_banner");
            psi.ArgumentList.Add("-i");
            psi.ArgumentList.Add(path);

            using var proc = Process.Start(psi);
            if (proc == null) return 0;
            var err = await proc.StandardError.ReadToEndAsync(ct).ConfigureAwait(false);
            await proc.WaitForExitAsync(ct).ConfigureAwait(false);
            var m = SampleRateRegex.Match(err);
            return m.Success && int.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var hz) && hz >= 8000 && hz <= 192000
                ? hz
                : 0;
        }

        private static async Task<bool> ConvertToMp3Async(string ffmpeg, string src, string destMp3, int trimEndMs, CancellationToken ct)
        {
            var psi = new ProcessStartInfo
            {
                FileName = ffmpeg,
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };
            psi.ArgumentList.Add("-y");
            psi.ArgumentList.Add("-i");
            psi.ArgumentList.Add(src);
            if (trimEndMs > 0)
            {
                psi.ArgumentList.Add("-t");
                psi.ArgumentList.Add((trimEndMs / 1000.0).ToString("0.###", CultureInfo.InvariantCulture));
            }
            psi.ArgumentList.Add("-vn");
            psi.ArgumentList.Add("-codec:a");
            psi.ArgumentList.Add("libmp3lame");
            psi.ArgumentList.Add("-q:a");
            psi.ArgumentList.Add("4");
            psi.ArgumentList.Add("-compression_level");
            psi.ArgumentList.Add("7");
            psi.ArgumentList.Add(destMp3);

            using var proc = Process.Start(psi);
            if (proc == null) return false;
            _ = proc.StandardError.ReadToEndAsync(ct);
            await proc.WaitForExitAsync(ct).ConfigureAwait(false);
            return proc.ExitCode == 0 && File.Exists(destMp3);
        }

        private static async Task<bool> ConcatToMp3Async(string ffmpeg, string intro, string loop, string destMp3, CancellationToken ct)
        {
            var psi = new ProcessStartInfo
            {
                FileName = ffmpeg,
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };
            psi.ArgumentList.Add("-y");
            psi.ArgumentList.Add("-i");
            psi.ArgumentList.Add(intro);
            psi.ArgumentList.Add("-i");
            psi.ArgumentList.Add(loop);
            psi.ArgumentList.Add("-filter_complex");
            psi.ArgumentList.Add("[0:a][1:a]concat=n=2:v=0:a=1[outa]");
            psi.ArgumentList.Add("-map");
            psi.ArgumentList.Add("[outa]");
            psi.ArgumentList.Add("-codec:a");
            psi.ArgumentList.Add("libmp3lame");
            psi.ArgumentList.Add("-q:a");
            psi.ArgumentList.Add("4");
            psi.ArgumentList.Add("-compression_level");
            psi.ArgumentList.Add("7");
            psi.ArgumentList.Add(destMp3);

            using var proc = Process.Start(psi);
            if (proc == null) return false;
            _ = proc.StandardError.ReadToEndAsync(ct);
            await proc.WaitForExitAsync(ct).ConfigureAwait(false);
            return proc.ExitCode == 0 && File.Exists(destMp3);
        }
    }
}
