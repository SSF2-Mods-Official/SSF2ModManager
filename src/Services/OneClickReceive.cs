using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using SharpCompress.Archives;
using SharpCompress.Common;
using SSF2ModManager.Services.CharacterPorting;
using SSF2ModManager.Services.StagePorting;

namespace SSF2ModManager.Services
{
    public enum OneClickKind
    {
        Pack,
        Stage,
        Character,
        Song,
        Alt,
        /// <summary>Costume source (misc SWF / costume.as) attached to a character id — not a new fighter.</summary>
        Costume,
        Buddy,
        AudioPack
    }

    public sealed class OneClickItem
    {
        public OneClickKind Kind { get; init; }
        public string RelativePath { get; init; } = "";
        public string FullPath { get; init; } = "";
        public string? Id { get; init; }
        public string Note { get; set; } = "";
        public bool Selected { get; set; } = true;
        /// <summary>The name stored in the file (stage or character); null for songs.</summary>
        public string? OriginalName { get; set; }
        /// <summary>The name the user confirmed. A stage or character file is rewritten when it differs from <see cref="OriginalName"/>.</summary>
        public string? DisplayName { get; set; }
        /// <summary>
        /// False when the source file itself had no embedded display name (only a fallback/mod title);
        /// forces unnamed stages to be shown in the naming step before completion.
        /// </summary>
        public bool? HasExplicitName { get; set; }
        /// <summary>A stage preview the user picked (PNG or JPG); saved as stagepreview.png.</summary>
        public string? PreviewPath { get; set; }
        /// <summary>An alt's files: the resource id each one registers, and its path in the download.</summary>
        public List<(string ResourceId, string Path)> Files { get; init; } = new();
        /// <summary>Classic universe key (vanilla or named slug). Null when pack already set series / classicUniverse.</summary>
        public string? ClassicSeries { get; set; }
        /// <summary>Display name when creating a new shared universe at install.</summary>
        public string? ClassicUniverseNewName { get; set; }
        /// <summary>Partner ids when classicMode.teammates was missing.</summary>
        public List<string>? ClassicPartners { get; set; }
        /// <summary>Folder / song id written by soft-install (Keep dialog uses this for thumbs and remove).</summary>
        public string? InstalledId { get; set; }
        /// <summary>Make Mods builder folder — <see cref="BuilderImportService.CopyCharacterSidecars"/> after place.</summary>
        public string? SidecarDirectory { get; set; }
        /// <summary>Make Mods name-list game id when it differs from <see cref="Id"/>.</summary>
        public string? LinkageOverride { get; set; }
        /// <summary>Set when porting an external stage (Crusade / Rivals of Aether) instead of cloning a native SWF.</summary>
        public ExternalStageSourceKind? ExternalStageKind { get; init; }
        public string? ExternalStageRoot { get; init; }
        public ExternalCharacterSourceKind? ExternalCharacterKind { get; init; }
        public string? ExternalCharacterRoot { get; init; }
        public string? RoaWorkshopId { get; init; }
        public bool UseRoaAetherVariant { get; set; }
        /// <summary>True when this item is an audio-only extra music pack (e.g. from a Crusade stage GameBanana page).</summary>
        public bool IsStageMusicPack { get; init; }
        public string? StageMusicStageHint { get; init; }
        /// <summary>When set in Review Imported Mods, marks this character as an alt (<c>full</c>) or echo (<c>echo</c>) of <see cref="AltParentId"/>.</summary>
        public string? AltParentId { get; set; }
        public string? AltKind { get; set; }
        /// <summary>Original source character id / relative path preserved across keep-mode rebuilds (e.g. "mario" / "DAT357.ssf").</summary>
        public string? SourceCharacterId { get; set; }
        public string? SourceRelativePath { get; set; }

        public string Label
        {
            get
            {
                if (Kind == OneClickKind.Alt)
                    return $"Alt of {Id}: {Path.GetFileName(RelativePath)} ({Files.Count} file(s))";
                if (Kind == OneClickKind.Buddy)
                    return $"Buddy: {DisplayName ?? Id}";
                if (Kind == OneClickKind.AudioPack)
                    return $"Audio Pack: {DisplayName ?? Id}";
                if (Kind == OneClickKind.Song)
                {
                    var song = !string.IsNullOrWhiteSpace(DisplayName) ? DisplayName!.Trim()
                        : !string.IsNullOrWhiteSpace(Id) ? Id!
                        : Path.GetFileName(RelativePath);
                    var songNote = string.IsNullOrWhiteSpace(Note) ? "" : " — " + Note;
                    return "Song: " + song + songNote;
                }
                var name = string.IsNullOrWhiteSpace(Id) ? Path.GetFileName(RelativePath) : Id;
                var note = string.IsNullOrWhiteSpace(Note) ? "" : " — " + Note;
                return Kind + ": " + name + note;
            }
        }
    }

    public sealed class OneClickReceipt
    {
        public string ExtractedRoot { get; init; } = "";
        public bool DeleteExtractOnCleanup { get; init; }
        public bool IsPack { get; set; }
        public string? PackRoot { get; set; }
        public List<OneClickItem> Items { get; init; } = new();
        public int LeftOutNineB { get; set; }
        public int LeftOutOtherVersions { get; set; }
        public int LeftOutUnknown { get; set; }
        /// <summary>Files under a <c>Vanilla</c> folder (the build already has them).</summary>
        public int LeftOutVanilla { get; set; }
        /// <summary>Files under an <c>Announcer</c> folder (global sounds, not a character).</summary>
        public int LeftOutAnnouncer { get; set; }
        /// <summary>Vanilla-ID characters bundled in a modpack that the user may optionally install as Alts.</summary>
        public List<SandboxFmcPackService.VanillaCharacterOption> VanillaCharacterOptions { get; set; } = new();

        public void Cleanup()
        {
            if (!DeleteExtractOnCleanup || string.IsNullOrWhiteSpace(ExtractedRoot))
                return;
            try { Directory.Delete(ExtractedRoot, true); } catch { }
        }
    }

    /// <summary>
    /// Classifies a GameBanana download and installs the compatible files into the shell.
    /// </summary>
    public static class OneClickReceive
    {
        public static int InstallSelectedVanillaAlts(
            string shellRoot,
            IReadOnlyList<SandboxFmcPackService.VanillaCharacterOption> selected)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || selected == null || selected.Count == 0)
                return 0;
            var installed = 0;
            var pressor = new PressorService();
            foreach (var opt in selected)
            {
                if (string.IsNullOrWhiteSpace(opt.Id) || string.IsNullOrWhiteSpace(opt.SourcePath) || !File.Exists(opt.SourcePath))
                    continue;
                try
                {
                    var swfPath = opt.SourcePath;
                    // Ensure plain SWF if the pack stored an encrypted/compressed .ssf
                    if (swfPath.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase))
                    {
                        var raw = File.ReadAllBytes(swfPath);
                        byte[] plain;
                        try { plain = SwfPackage.ToSwf(raw); }
                        catch { plain = pressor.Decompress(raw, out _); }
                        var tmp = Path.Combine(ManagerTemp.NewJob("vanilla-alt-swf"), opt.Id + ".swf");
                        Directory.CreateDirectory(Path.GetDirectoryName(tmp)!);
                        File.WriteAllBytes(tmp, plain);
                        swfPath = tmp;
                    }
                    CharacterAltsService.Install(
                        shellRoot,
                        0,
                        opt.Id,
                        opt.PackLabel,
                        new[] { (opt.Id, swfPath) },
                        sourceFolderName: opt.PackLabel);
                    DebugLogger.Log($"[oneclick] vanilla_alt installed id={opt.Id} label={opt.PackLabel}");
                    installed++;
                }
                catch (Exception ex)
                {
                    DebugLogger.Log($"[oneclick] vanilla_alt fail id={opt.Id} {ex.Message}");
                }
            }
            return installed;
        }
        public readonly struct DownloadProgress
        {
            public long Received { get; init; }
            public long Total { get; init; }
        }

        /// <summary>GameBanana <c>/dl/{fileId}</c> is the file. <c>/mmdl/</c> is the 1-click page.</summary>
        public static string DirectDownloadUrl(string archiveUrl)
        {
            if (GameBananaUrlHelper.TryExtractFileId(archiveUrl, out var id) && id > 0)
                return "https://gamebanana.com/dl/" + id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return archiveUrl;
        }

        public static string FormatDownload(long received, long total)
        {
            var got = Megabytes(received);
            if (total > 0)
            {
                var pct = (int)Math.Clamp(received * 100.0 / total, 0, 100);
                return $"Downloading… {pct}% ({got} / {Megabytes(total)})";
            }
            return "Downloading… " + got;
        }

        private static string Megabytes(long bytes) =>
            (bytes / (1024.0 * 1024.0)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MB";

        /// <summary>Download Mods open paints the cache and does not wait on GameBanana.</summary>
        public static bool WaitForNetworkBeforePaint => false;

        /// <summary>The file-list scan before the bytes move. Download Mods already has the file.</summary>
        public static bool ShouldScanFileList => false;

        public static string CheckingStatus(int done, int total) => done + "/" + total + " checking";

        public static string FinishedStatus(int addedNew) => addedNew + " new";

        public static string FinishedStatus(int shown, int total, int addedNew) =>
            $"{shown}/{total} - {addedNew} new";

        public static async Task SaveDownloadAsync(
            Stream source,
            string path,
            IProgress<DownloadProgress>? progress,
            long total,
            CancellationToken cancellationToken)
        {
            await using var file = File.Create(path);
            var buffer = new byte[256 * 1024];
            long received = 0;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            long lastReportMs = -1000;
            long lastReportBytes = 0;
            int read;
            while (true)
            {
                using var readCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                readCts.CancelAfter(TimeSpan.FromSeconds(30));
                try
                {
                    read = await source.ReadAsync(buffer, readCts.Token);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    throw new TimeoutException("Download stalled (no data received for 30 seconds).");
                }
                if (read <= 0)
                    break;
                await file.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                received += read;
                if (progress != null && (sw.ElapsedMilliseconds - lastReportMs >= 120 || received - lastReportBytes >= 64 * 1024))
                {
                    progress.Report(new DownloadProgress { Received = received, Total = total });
                    lastReportMs = sw.ElapsedMilliseconds;
                    lastReportBytes = received;
                }
            }
            progress?.Report(new DownloadProgress { Received = received, Total = total });
        }

        private static async Task<bool> TryParallelRangeDownloadAsync(
            HttpClient client,
            Uri finalUri,
            string path,
            long total,
            int chunkCount,
            Uri? referrer,
            IProgress<DownloadProgress>? progress,
            CancellationToken cancellationToken)
        {
            var chunkSize = (total + chunkCount - 1) / chunkCount;
            long received = 0;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            long lastReportMs = -1000;
            var reportLock = new object();

            using var handle = File.OpenHandle(
                path,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                FileOptions.Asynchronous,
                preallocationSize: total);

            var tasks = new List<Task>(chunkCount);
            for (var i = 0; i < chunkCount; i++)
            {
                var start = i * chunkSize;
                if (start >= total)
                    break;
                var end = Math.Min(total - 1, (i + 1) * chunkSize - 1);
                tasks.Add(Task.Run(async () =>
                {
                    var offset = start;
                    const int maxAttempts = 3;
                    for (var attempt = 1; attempt <= maxAttempts; attempt++)
                    {
                        if (offset > end)
                            return;
                        try
                        {
                            using var req = new HttpRequestMessage(HttpMethod.Get, finalUri);
                            req.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(offset, end);
                            if (referrer != null)
                                req.Headers.Referrer = referrer;

                            using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                            connectCts.CancelAfter(TimeSpan.FromSeconds(15));
                            using var resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, connectCts.Token).ConfigureAwait(false);
                            if (resp.StatusCode != System.Net.HttpStatusCode.PartialContent)
                                throw new InvalidOperationException("Range not honored: " + resp.StatusCode);

                            await using var stream = await resp.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                            var buffer = new byte[256 * 1024];
                            while (offset <= end)
                            {
                                using var readCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                                readCts.CancelAfter(TimeSpan.FromSeconds(15));
                                var read = await stream.ReadAsync(buffer, readCts.Token).ConfigureAwait(false);
                                if (read <= 0)
                                    break;
                                var toWrite = (int)Math.Min(read, end - offset + 1);
                                await RandomAccess.WriteAsync(handle, buffer.AsMemory(0, toWrite), offset, cancellationToken).ConfigureAwait(false);
                                offset += toWrite;
                                var now = Interlocked.Add(ref received, toWrite);
                                if (progress != null)
                                {
                                    var elapsed = sw.ElapsedMilliseconds;
                                    if (elapsed - Volatile.Read(ref lastReportMs) >= 120)
                                    {
                                        lock (reportLock)
                                        {
                                            if (elapsed - lastReportMs >= 120)
                                            {
                                                progress.Report(new DownloadProgress { Received = now, Total = total });
                                                lastReportMs = elapsed;
                                            }
                                        }
                                    }
                                }
                            }

                            if (offset > end)
                                return;
                            if (attempt == maxAttempts)
                                throw new IOException($"Incomplete range chunk ({offset - 1}/{end}).");
                        }
                        catch (Exception) when (!cancellationToken.IsCancellationRequested && attempt < maxAttempts)
                        {
                            await Task.Delay(350 * attempt, cancellationToken).ConfigureAwait(false);
                        }
                    }
                }, cancellationToken));
            }

            await Task.WhenAll(tasks).ConfigureAwait(false);
            progress?.Report(new DownloadProgress { Received = received, Total = total });
            return received == total;
        }

        private static readonly Uri GameBananaReferrer = new("https://gamebanana.com/");

        private static HttpRequestMessage CreateGameBananaDownloadRequest(HttpMethod method, string url)
        {
            var req = new HttpRequestMessage(method, url);
            req.Headers.Referrer = GameBananaReferrer;
            req.Headers.Accept.ParseAdd("*/*");
            return req;
        }

        public static async Task<string> DownloadAsync(
            string archiveUrl,
            IProgress<DownloadProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            var temp = ManagerTemp.NewJob("oneclick");
            var partial = Path.Combine(temp, "download.bin");
            try
            {
                HttpClient? ownedClient = null;
                HttpResponseMessage? response = null;
                long total = -1;
                var acceptRanges = false;
                Uri? finalUri = null;
                var isDirectGb = GameBananaUrlHelper.TryExtractFileId(DirectDownloadUrl(archiveUrl), out _);
                if (isDirectGb)
                {
                    var url = DirectDownloadUrl(archiveUrl);
                    // Probe with HEAD first so we get finalUri + Content-Length + Accept-Ranges
                    // without opening and discarding a full 200 OK body stream on throttled filecache nodes.
                    try
                    {
                        using var headCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                        headCts.CancelAfter(TimeSpan.FromSeconds(15));
                        using var headReq = CreateGameBananaDownloadRequest(HttpMethod.Head, url);
                        using var headResp = await SharedHttp.DownloadClient.SendAsync(headReq, HttpCompletionOption.ResponseHeadersRead, headCts.Token);
                        if (headResp.IsSuccessStatusCode)
                        {
                            total = headResp.Content.Headers.ContentLength ?? -1;
                            acceptRanges = headResp.Headers.AcceptRanges.Contains("bytes", StringComparer.OrdinalIgnoreCase);
                            finalUri = headResp.RequestMessage?.RequestUri;
                        }
                    }
                    catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                    {
                        DebugLogger.Log("[oneclick] head probe skip: " + ex.Message);
                    }

                    if (total < 512L * 1024 || !acceptRanges || finalUri == null)
                    {
                        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                        cts.CancelAfter(TimeSpan.FromMinutes(10));
                        using var getReq = CreateGameBananaDownloadRequest(HttpMethod.Get, finalUri?.AbsoluteUri ?? url);
                        response = await SharedHttp.DownloadClient.SendAsync(getReq, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                        response.EnsureSuccessStatusCode();
                        total = response.Content.Headers.ContentLength ?? total;
                        acceptRanges = response.Headers.AcceptRanges.Contains("bytes", StringComparer.OrdinalIgnoreCase);
                        finalUri = response.RequestMessage?.RequestUri ?? finalUri;
                    }
                }
                else
                {
                    // MediaFire / Drive need one cookie jar for resolve + download.
                    (ownedClient, response) = await HostUrlResolver.OpenDownloadAsync(archiveUrl, cancellationToken);
                    total = response.Content.Headers.ContentLength ?? -1;
                    acceptRanges = response.Headers.AcceptRanges.Contains("bytes", StringComparer.OrdinalIgnoreCase);
                    finalUri = response.RequestMessage?.RequestUri;
                }

                DebugLogger.Log($"[oneclick] download total={total} ranges={acceptRanges} host={finalUri?.Host}");
                progress?.Report(new DownloadProgress { Received = 0, Total = total });

                var parallelDone = false;
                if (isDirectGb && total >= 512L * 1024 && acceptRanges && finalUri != null)
                {
                    response?.Dispose();
                    response = null;
                    var chunks = total >= 4L * 1024 * 1024 ? 6
                        : total >= 1536L * 1024 ? 4
                        : 2;
                    try
                    {
                        using var rangeCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                        rangeCts.CancelAfter(TimeSpan.FromMinutes(10));
                        parallelDone = await TryParallelRangeDownloadAsync(
                            SharedHttp.DownloadClient, finalUri, partial, total, chunks, GameBananaReferrer, progress, rangeCts.Token);
                    }
                    catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                    {
                        DebugLogger.Log("[oneclick] parallel range fallback: " + ex.Message);
                        try { if (File.Exists(partial)) File.Delete(partial); } catch { }
                        using var fallbackReq = CreateGameBananaDownloadRequest(HttpMethod.Get, finalUri.AbsoluteUri);
                        response = await SharedHttp.DownloadClient.SendAsync(fallbackReq, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                        response.EnsureSuccessStatusCode();
                    }
                }

                if (!parallelDone)
                {
                    for (var attempt = 0; attempt < 2; attempt++)
                    {
                        if (response == null)
                        {
                            if (HostUrlResolver.HostName(archiveUrl) is "mediafire" or "gdrive" or "dropbox" or "archiveorg")
                            {
                                (ownedClient, response) = await HostUrlResolver.OpenDownloadAsync(archiveUrl, cancellationToken);
                                total = response.Content.Headers.ContentLength ?? total;
                            }
                            else
                            {
                                using var getReq = CreateGameBananaDownloadRequest(HttpMethod.Get, finalUri?.AbsoluteUri ?? DirectDownloadUrl(archiveUrl));
                                response = await SharedHttp.DownloadClient.SendAsync(getReq, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                                response.EnsureSuccessStatusCode();
                            }
                        }

                        var curClient = ownedClient;
                        var curResp = response;
                        ownedClient = null;
                        response = null;
                        try
                        {
                            using (curClient)
                            using (curResp)
                            {
                                var mediaType = curResp.Content.Headers.ContentType?.MediaType ?? "";
                                if (mediaType.Contains("html", StringComparison.OrdinalIgnoreCase))
                                {
                                    var redirUri = curResp.RequestMessage?.RequestUri?.AbsoluteUri ?? "";
                                    var gbMatch = Regex.Match(redirUri, @"gamebanana\.com/mods/download/(\d+)", RegexOptions.IgnoreCase);
                                    if (attempt == 0 && gbMatch.Success && int.TryParse(gbMatch.Groups[1].Value, out var gbModId))
                                    {
                                        try
                                        {
                                            var api = new GameBananaApiClient();
                                            var details = await api.GetModDetailsAsync(gbModId);
                                            var liveFile = details?.Files?.FirstOrDefault(f => !string.IsNullOrWhiteSpace(f.DownloadUrl));
                                            if (details != null && liveFile != null && !string.IsNullOrWhiteSpace(liveFile.DownloadUrl))
                                            {
                                                try { BrowseModsCache.PutDetails(details, details); } catch { }
                                                DebugLogger.Log($"[oneclick] stale gb file redirected to mod={gbModId}, retrying live file={liveFile.Id}");
                                                archiveUrl = liveFile.DownloadUrl!;
                                                finalUri = new Uri(DirectDownloadUrl(archiveUrl));
                                                continue;
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            DebugLogger.Log($"[oneclick] stale gb file recovery failed mod={gbModId}: {ex.Message}");
                                        }
                                    }
                                    throw new InvalidDataException("GameBanana returned an HTML page instead of an archive — the file may have been removed or replaced.");
                                }
                                var dispFile = (curResp.Content.Headers.ContentDisposition?.FileNameStar
                                    ?? curResp.Content.Headers.ContentDisposition?.FileName ?? "").Trim('"');
                                if (dispFile.EndsWith(".dmg", StringComparison.OrdinalIgnoreCase)
                                    || dispFile.EndsWith(".pkg", StringComparison.OrdinalIgnoreCase))
                                {
                                    throw new InvalidDataException(
                                        $"This link points to a macOS installer ({dispFile}), not a Windows archive (.zip / .rar / .7z). Use the Windows download link instead.");
                                }
                                if (dispFile.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                                    || dispFile.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
                                {
                                    throw new InvalidDataException(
                                        $"This link points to a text file ({dispFile}), not a mod archive. Check the mod page description for the real download link.");
                                }
                                await using var stream = await curResp.Content.ReadAsStreamAsync(cancellationToken);
                                await SaveDownloadAsync(stream, partial, progress, total, cancellationToken);
                            }
                            break;
                        }
                        catch (Exception ex) when (attempt == 0 && ex is TimeoutException or IOException && !cancellationToken.IsCancellationRequested)
                        {
                            DebugLogger.Log("[oneclick] download stalled/interrupted, retrying once: " + ex.Message);
                            try { if (File.Exists(partial)) File.Delete(partial); } catch { }
                        }
                    }
                }
                else
                {
                    ownedClient?.Dispose();
                }
            }
            catch
            {
                try { Directory.Delete(temp, true); } catch { }
                throw;
            }

            var ext = ExtensionFromMagic(partial);
            var named = Path.Combine(temp, "download" + ext);
            File.Move(partial, named);
            return named;
        }

        public static OneClickReceipt ClassifyArchive(string archivePath)
        {
            var voices = TryAlternateVoicesPlus(archivePath);
            if (voices != null)
                return voices;

            // Sandbox/FMC client zips — one pack row; do not explode every DAT.
            var packKind = SandboxFmcPackService.TryDetect(archivePath);
            if (packKind != null && !IsSwfOrSsfFile(archivePath))
            {
                var id = SandboxFmcPackService.ItemIdFor(packKind.Value);
                DebugLogger.Log($"[oneclick] pack kind={packKind} id={id}");
                return new OneClickReceipt
                {
                    ExtractedRoot = archivePath,
                    DeleteExtractOnCleanup = false,
                    IsPack = true,
                    PackRoot = archivePath,
                    Items =
                    {
                        new OneClickItem
                        {
                            Kind = OneClickKind.Pack,
                            RelativePath = Path.GetFileName(archivePath),
                            FullPath = archivePath,
                            Id = id,
                            Note = SandboxFmcPackService.NoteFor(packKind.Value),
                            Selected = true,
                            OriginalName = Path.GetFileName(archivePath),
                            DisplayName = Path.GetFileNameWithoutExtension(archivePath)
                        }
                    }
                };
            }

            var temp = ManagerTemp.NewJob("oneclick");
            try
            {
                // Lone .swf/.ssf downloads (common on Drive/MediaFire) are not zip/rar.
                if (IsSwfOrSsfFile(archivePath))
                {
                    var name = Path.GetFileName(archivePath);
                    if (string.IsNullOrWhiteSpace(name) || name.Equals("download.bin", StringComparison.OrdinalIgnoreCase)
                        || name.Equals("download.swf", StringComparison.OrdinalIgnoreCase)
                        || !Path.HasExtension(name))
                        name = "mod.swf";
                    else if (name.EndsWith(".bin", StringComparison.OrdinalIgnoreCase))
                        name = Path.ChangeExtension(name, ".swf");
                    File.Copy(archivePath, Path.Combine(temp, name), overwrite: true);
                    DebugLogger.Log("[oneclick] classify bare-swf name=" + name);
                }
                else if (CrusadeBinUnpacker.CanUnpack(archivePath))
                {
                    var stageDir = Path.Combine(temp, "stage");
                    Directory.CreateDirectory(stageDir);
                    var name = Path.GetFileName(archivePath);
                    if (string.IsNullOrWhiteSpace(name) || name.Equals("download.bin", StringComparison.OrdinalIgnoreCase))
                        name = "crusade_stage.bin";
                    File.Copy(archivePath, Path.Combine(stageDir, name), overwrite: true);
                    DebugLogger.Log("[oneclick] classify bare-crusade-bin name=" + name);
                }
                else
                {
                    ExtractArchiveInto(archivePath, temp);
                    ExtractNestedArchives(temp);
                }
            }
            catch
            {
                try { Directory.Delete(temp, true); } catch { }
                throw;
            }

            var receipt = ClassifyDirectory(temp);
            return new OneClickReceipt
            {
                ExtractedRoot = temp,
                DeleteExtractOnCleanup = true,
                IsPack = receipt.IsPack,
                PackRoot = receipt.PackRoot,
                Items = receipt.Items,
                LeftOutNineB = receipt.LeftOutNineB,
                LeftOutOtherVersions = receipt.LeftOutOtherVersions,
                LeftOutUnknown = receipt.LeftOutUnknown
            };
        }

        public static OneClickReceipt ClassifyDirectory(string extractedRoot)
        {
            var receipt = new OneClickReceipt { ExtractedRoot = extractedRoot };
            if (!Directory.Exists(extractedRoot))
                return receipt;

            var packKind = SandboxFmcPackService.TryDetect(extractedRoot);
            if (packKind != null)
            {
                var id = SandboxFmcPackService.ItemIdFor(packKind.Value);
                receipt.IsPack = true;
                receipt.PackRoot = extractedRoot;
                receipt.Items.Add(new OneClickItem
                {
                    Kind = OneClickKind.Pack,
                    RelativePath = Path.GetFileName(extractedRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)),
                    FullPath = extractedRoot,
                    Id = id,
                    Note = SandboxFmcPackService.NoteFor(packKind.Value),
                    Selected = true,
                    OriginalName = Path.GetFileName(extractedRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)),
                    DisplayName = Path.GetFileName(extractedRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
                });
                DebugLogger.Log($"[oneclick] pack kind={packKind} id={id}");
                return receipt;
            }

            var manifest = FindManifest(extractedRoot);
            if (manifest != null)
            {
                receipt.IsPack = true;
                receipt.PackRoot = Path.GetDirectoryName(manifest);
                receipt.Items.Add(new OneClickItem
                {
                    Kind = OneClickKind.Pack,
                    RelativePath = "ssf2mm-pack.json",
                    FullPath = manifest,
                    Id = "ssf2mm-pack",
                    Note = "Mod Manager 2.0 pack",
                    Selected = true
                });
                DebugLogger.Log("[oneclick] kind=pack id=ssf2mm-pack selected=1");
                return receipt;
            }

            var files = Directory.GetFiles(extractedRoot, "*", SearchOption.AllDirectories)
                .Where(IsSwfName)
                .Select(path => (Path: path, Rel: Path.GetRelativePath(extractedRoot, path)))
                .ToList();

            var hasSandbox = files.Any(f => Segments(f.Rel).Any(IsPreferredVersionSegment));
            var kept = new List<(string Path, string Rel)>();
            foreach (var file in files)
            {
                var nine = Segments(file.Rel).Any(IsNineBSegment);
                var sandbox = Segments(file.Rel).Any(IsPreferredVersionSegment);
                if (hasSandbox && !sandbox)
                {
                    if (nine)
                        receipt.LeftOutNineB++;
                    else
                        receipt.LeftOutOtherVersions++;
                    continue;
                }
                kept.Add(file);
            }

            foreach (var file in kept)
            {
                var item = ClassifyFile(file.Path, file.Rel);
                if (item == null)
                {
                    receipt.LeftOutUnknown++;
                    continue;
                }
                receipt.Items.Add(item);
                DebugLogger.Log($"[oneclick] kind={item.Kind.ToString().ToLowerInvariant()} id={item.Id} selected={(item.Selected ? 1 : 0)}");
            }

            PruneCompanionReplacerArtifacts(receipt);
            AttachCostumeSidecars(receipt);
            PreferOwnSlot(receipt.Items);
            PreferCompanionSongs(receipt.Items);

            if (receipt.Items.Count == 0)
            {
                foreach (var extStage in CrusadeStageParser.DetectStages(extractedRoot)
                             .Concat(RoaStageParser.DetectStages(extractedRoot)))
                {
                    receipt.Items.Add(new OneClickItem
                    {
                        Kind = OneClickKind.Stage,
                        ExternalStageKind = extStage.Kind,
                        ExternalStageRoot = extStage.RootPath,
                        RelativePath = Path.GetRelativePath(extractedRoot, extStage.RootPath),
                        FullPath = extStage.RootPath,
                        Id = extStage.SourceId,
                        OriginalName = extStage.DisplayName,
                        DisplayName = extStage.DisplayName,
                        HasExplicitName = extStage.HasExplicitName,
                        PreviewPath = extStage.PreviewPath,
                        Selected = true,
                        Note = extStage.Kind == ExternalStageSourceKind.Crusade
                            ? "Ported from Super Smash Bros. Crusade (Hazards OFF)"
                            : "Ported from Rivals of Aether (No Hazards)"
                    });
                    DebugLogger.Log($"[oneclick] kind={extStage.Kind} id={extStage.SourceId} name={extStage.DisplayName}");
                }
            }

            if (receipt.Items.Count == 0 && Directory.Exists(extractedRoot))
            {
                foreach (var cfgPath in Directory.GetFiles(extractedRoot, "config.ini", SearchOption.AllDirectories))
                {
                    var modDir = Path.GetDirectoryName(cfgPath);
                    if (string.IsNullOrWhiteSpace(modDir))
                        continue;
                    var buddy = SSF2ModManager.Services.BuddyPorting.RoaBuddyScanner.TryReadBasicBuddy(modDir);
                    if (buddy == null)
                        continue;
                    receipt.Items.Add(new OneClickItem
                    {
                        Kind = OneClickKind.Buddy,
                        RelativePath = Path.GetRelativePath(extractedRoot, modDir),
                        FullPath = modDir,
                        Id = buddy.SuggestedId,
                        OriginalName = buddy.Name,
                        DisplayName = buddy.Name,
                        HasExplicitName = true,
                        PreviewPath = buddy.PreviewPath,
                        Selected = true,
                        Note = "Rivals of Aether Buddy"
                    });
                    DebugLogger.Log($"[oneclick] kind=buddy id={buddy.SuggestedId} name={buddy.Name}");
                }
            }

            if (receipt.Items.Count == 0 && Directory.Exists(extractedRoot))
            {
                var standaloneTracks = CrusadeStageParser.FindStandaloneMusicTracks(extractedRoot, out var stageHint);
                if (standaloneTracks.Count > 0)
                {
                    var packId = !string.IsNullOrWhiteSpace(stageHint) ? stageHint : "stage_music_pack";
                    var trackWord = standaloneTracks.Count == 1 ? "track" : "tracks";
                    receipt.Items.Add(new OneClickItem
                    {
                        Kind = OneClickKind.Song,
                        IsStageMusicPack = true,
                        StageMusicStageHint = stageHint,
                        RelativePath = ".",
                        FullPath = extractedRoot,
                        Id = packId,
                        DisplayName = $"{standaloneTracks.Count} Stage Music {trackWord}",
                        Selected = true,
                        Note = !string.IsNullOrWhiteSpace(stageHint)
                            ? $"Extra stage music pack for {stageHint}"
                            : "Extra stage music pack (attaches to stage from this GameBanana page)"
                    });
                    DebugLogger.Log($"[oneclick] kind=stage-music-pack tracks={standaloneTracks.Count} hint={stageHint ?? "-"}");
                }
            }
            return receipt;
        }

        private static readonly HashSet<string> EngineNonPlayableIds = new(StringComparer.OrdinalIgnoreCase)
        {
            "items", "enemies", "assist", "pokeball", "audio", "misc2", "mappings", "results",
            "classic_mode", "allstar_mode", "event_mode", "targettest", "hrc", "multiman",
            "crystal", "sandbag_mode"
        };

        private static bool IsEngineNonPlayableId(string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return false;
            var t = id.Trim();
            return EngineNonPlayableIds.Contains(t)
                || t.StartsWith("menu_", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsDifferentCharacterName(string? id, string? displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName))
                return false;
            var clean = displayName.Trim();
            if (string.IsNullOrWhiteSpace(id))
                return true;
            return !clean.Equals(id.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private static string? SwfContentHash(string path)
        {
            try
            {
                var swf = SwfPackage.ToSwf(File.ReadAllBytes(path));
                return Convert.ToHexString(SHA256.HashData(swf));
            }
            catch
            {
                return null;
            }
        }

        private static bool HasCostumeSidecarInDir(string? dir)
        {
            if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
                return false;
            try
            {
                foreach (var path in Directory.GetFiles(dir))
                {
                    var name = Path.GetFileName(path);
                    if (name.Equals("costume.as", StringComparison.OrdinalIgnoreCase)
                        || name.Equals("costumes.as", StringComparison.OrdinalIgnoreCase)
                        || name.Equals("Misc.as", StringComparison.OrdinalIgnoreCase)
                        || name.Equals("costumes.json", StringComparison.OrdinalIgnoreCase)
                        || name.Equals("costume.json", StringComparison.OrdinalIgnoreCase)
                        || IsRegisteredMiscFile(path))
                        return true;
                }
            }
            catch { }
            return false;
        }

        /// <summary>
        /// Drops companion vanilla DATs bundled inside Beta character replacer archives
        /// (e.g., <c>restarea</c> All-Star stage, Kirby copy-hat DATs alongside another fighter,
        /// and duplicate/uncompressed copies of the same fighter).
        /// </summary>
        public static void PruneCompanionReplacerArtifacts(OneClickReceipt receipt)
        {
            if (receipt == null || receipt.Items.Count == 0)
                return;

            var hasChar = receipt.Items.Any(i => i.Kind == OneClickKind.Character);
            if (hasChar)
            {
                var removedStages = receipt.Items.RemoveAll(i =>
                    i.Kind == OneClickKind.Stage
                    && string.Equals(i.Id, "restarea", StringComparison.OrdinalIgnoreCase));
                receipt.LeftOutOtherVersions += removedStages;
            }

            // Drop bundled Kirby copy-hat DATs (DAT*.ssf with vanilla name) when the same directory
            // contains another fighter. Standalone Kirby mods stay intact.
            var charsByDir = receipt.Items
                .Where(i => i.Kind == OneClickKind.Character && !string.IsNullOrWhiteSpace(i.Id))
                .GroupBy(i => Path.GetDirectoryName(i.FullPath) ?? "", StringComparer.OrdinalIgnoreCase)
                .ToList();
            var toRemove = new HashSet<OneClickItem>();
            foreach (var dirGroup in charsByDir)
            {
                var hasNonKirby = dirGroup.Any(c => !string.Equals(c.Id, "kirby", StringComparison.OrdinalIgnoreCase));
                if (!hasNonKirby)
                    continue;
                foreach (var c in dirGroup)
                {
                    if (!string.Equals(c.Id, "kirby", StringComparison.OrdinalIgnoreCase))
                        continue;
                    var fileName = Path.GetFileName(c.FullPath);
                    if (Regex.IsMatch(fileName, @"^DAT\d+\.ssf$", RegexOptions.IgnoreCase)
                        && !IsDifferentCharacterName("kirby", c.OriginalName))
                    {
                        toRemove.Add(c);
                    }
                }
            }

            // Deduplicate identical or uncompressed-copy characters sharing the same Id.
            var charsById = receipt.Items
                .Where(i => i.Kind == OneClickKind.Character && !toRemove.Contains(i) && !string.IsNullOrWhiteSpace(i.Id))
                .GroupBy(i => i.Id!.Trim(), StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .ToList();
            foreach (var idGroup in charsById)
            {
                var list = idGroup.ToList();
                var hashes = list.ToDictionary(i => i, i => SwfContentHash(i.FullPath));
                var sidecarDirs = list.ToDictionary(i => i, i => HasCostumeSidecarInDir(Path.GetDirectoryName(i.FullPath)));

                int Score(OneClickItem item)
                {
                    var score = 0;
                    if (sidecarDirs[item]) score += 4;
                    var fileName = Path.GetFileName(item.FullPath);
                    if (!fileName.Contains("uncompressed", StringComparison.OrdinalIgnoreCase)) score += 2;
                    if (Regex.IsMatch(fileName, @"^DAT\d+\.ssf$", RegexOptions.IgnoreCase)) score += 1;
                    return score;
                }

                var best = list.OrderByDescending(Score).First();
                var bestHash = hashes[best];
                var bestUncompressed = Path.GetFileName(best.FullPath).Contains("uncompressed", StringComparison.OrdinalIgnoreCase);

                foreach (var other in list)
                {
                    if (ReferenceEquals(other, best))
                        continue;
                    var sameBytes = bestHash != null && hashes[other] == bestHash;
                    var otherUncompressed = Path.GetFileName(other.FullPath).Contains("uncompressed", StringComparison.OrdinalIgnoreCase);
                    if (sameBytes || (!bestUncompressed && otherUncompressed))
                        toRemove.Add(other);
                }
            }

            if (toRemove.Count > 0)
            {
                var removed = receipt.Items.RemoveAll(toRemove.Contains);
                receipt.LeftOutOtherVersions += removed;
            }
        }

        /// <summary>
        /// True when <paramref name="path"/> is a `.swf`/`.ssf` whose ABC calls
        /// <c>register("id", "misc")</c> (regardless of filename such as <c>DAT67.ssf</c> or <c>misc.swf</c>).
        /// </summary>
        public static bool IsRegisteredMiscFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return false;
            var ext = Path.GetExtension(path);
            if (!ext.Equals(".swf", StringComparison.OrdinalIgnoreCase)
                && !ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase))
                return false;
            try
            {
                var swf = SwfPackage.ToSwf(File.ReadAllBytes(path));
                foreach (var (key, value) in SwfPackage.RegisterCalls(swf))
                {
                    if (string.Equals(key, "id", StringComparison.Ordinal)
                        && string.Equals((value ?? "").Trim(), "misc", StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            catch { /* unreadable or non-SWF */ }
            return false;
        }

        /// <summary>
        /// Pairs nearby <c>costume.as</c> / <c>costumes.json</c> / registered <c>misc</c> SWFs/SSFs
        /// (including version-specific <c>DAT*.ssf</c> files) with characters in the archive.
        /// </summary>
        public static void AttachCostumeSidecars(OneClickReceipt receipt)
        {
            if (string.IsNullOrWhiteSpace(receipt.ExtractedRoot) || !Directory.Exists(receipt.ExtractedRoot))
                return;
            var listed = new HashSet<string>(
                receipt.Items.Select(i => i.FullPath),
                StringComparer.OrdinalIgnoreCase);
            var characters = receipt.Items
                .Where(i => i.Kind == OneClickKind.Character && !string.IsNullOrWhiteSpace(i.Id))
                .ToList();
            if (characters.Count == 0)
                return;

            var miscCache = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            bool CheckMisc(string p)
            {
                if (miscCache.TryGetValue(p, out var cached))
                    return cached;
                var hit = IsRegisteredMiscFile(p);
                miscCache[p] = hit;
                return hit;
            }

            var pairedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var miscFilesInArchive = new List<string>();
            var costumeFilesInArchive = new List<string>();
            var costumeDirsInArchive = new List<string>();
            foreach (var p in Directory.GetFiles(receipt.ExtractedRoot, "*", SearchOption.AllDirectories))
            {
                if (listed.Contains(p))
                    continue;
                if (CheckMisc(p))
                {
                    miscFilesInArchive.Add(p);
                    continue;
                }
                var fname = Path.GetFileName(p);
                var ext = Path.GetExtension(p);
                if (fname.Equals("costume.as", StringComparison.OrdinalIgnoreCase)
                    || fname.Equals("costumes.as", StringComparison.OrdinalIgnoreCase)
                    || fname.Equals("Misc.as", StringComparison.OrdinalIgnoreCase)
                    || fname.Equals("costumes.json", StringComparison.OrdinalIgnoreCase)
                    || fname.Equals("costume.json", StringComparison.OrdinalIgnoreCase)
                    || (ext.Equals(".json", StringComparison.OrdinalIgnoreCase)
                        && (fname.Contains("costume", StringComparison.OrdinalIgnoreCase)
                            || fname.Contains("palette", StringComparison.OrdinalIgnoreCase)))
                    || (ext.Equals(".as", StringComparison.OrdinalIgnoreCase)
                        && (fname.Contains("costume", StringComparison.OrdinalIgnoreCase)
                            || p.IndexOf("char_costume", StringComparison.OrdinalIgnoreCase) >= 0)))
                {
                    costumeFilesInArchive.Add(p);
                }
            }
            foreach (var d in Directory.GetDirectories(receipt.ExtractedRoot, "*", SearchOption.AllDirectories))
            {
                var dname = Path.GetFileName(d);
                if (dname.Equals("costumes", StringComparison.OrdinalIgnoreCase)
                    || dname.Equals("alts", StringComparison.OrdinalIgnoreCase)
                    || dname.Equals("palettes", StringComparison.OrdinalIgnoreCase))
                {
                    if (Directory.GetFiles(d, "*.json", SearchOption.TopDirectoryOnly).Length > 0)
                        costumeDirsInArchive.Add(d);
                }
            }

            foreach (var character in characters)
            {
                var dir = Path.GetDirectoryName(character.FullPath);
                var pairedMiscForChar = false;
                var pairedAnyForChar = false;
                if (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir))
                {
                    foreach (var path in Directory.GetFiles(dir))
                    {
                        if (listed.Contains(path))
                            continue;
                        var name = Path.GetFileName(path);
                        var isCostumeAs = name.Equals("costume.as", StringComparison.OrdinalIgnoreCase)
                            || name.Equals("costumes.as", StringComparison.OrdinalIgnoreCase)
                            || name.Equals("Misc.as", StringComparison.OrdinalIgnoreCase);
                        var isCostumeJson = name.Equals("costumes.json", StringComparison.OrdinalIgnoreCase)
                            || name.Equals("costume.json", StringComparison.OrdinalIgnoreCase);
                        var isMiscSwf = CheckMisc(path);
                        if (!isCostumeAs && !isCostumeJson && !isMiscSwf)
                            continue;
                        var pairKey = character.Id + "|" + path;
                        if (!pairedKeys.Add(pairKey))
                            continue;
                        var rel = Path.GetRelativePath(receipt.ExtractedRoot, path);
                        receipt.Items.Add(new OneClickItem
                        {
                            Kind = OneClickKind.Costume,
                            RelativePath = rel,
                            FullPath = path,
                            Id = character.Id,
                            Selected = true,
                            Note = "Costumes for " + character.Id
                        });
                        if (!isMiscSwf)
                            listed.Add(path);
                        else
                            pairedMiscForChar = true;
                        pairedAnyForChar = true;
                        DebugLogger.Log($"[oneclick] kind=costume id={character.Id} via={(isMiscSwf ? "misc-swf" : "sidecar")} file={rel} selected=1");
                    }
                }

                // Auto-detect bundled costumes/alts in subfolders (e.g. costumes/, alts/, assets/char_costume/<id>.as)
                // or matching character-named costume files anywhere in the archive.
                if (!pairedAnyForChar)
                {
                    var swfStem = Path.GetFileNameWithoutExtension(character.FullPath);
                    var fmcAs = BuilderImportService.FindFmcCharCostumeAs(receipt.ExtractedRoot, character.Id!, swfStem);
                    string? matchedFile = fmcAs;
                    if (string.IsNullOrWhiteSpace(matchedFile) && costumeFilesInArchive.Count > 0)
                    {
                        matchedFile = costumeFilesInArchive.FirstOrDefault(p =>
                        {
                            var stem = Path.GetFileNameWithoutExtension(p);
                            return stem.Equals(character.Id, StringComparison.OrdinalIgnoreCase)
                                || stem.StartsWith(character.Id + "_", StringComparison.OrdinalIgnoreCase)
                                || (!string.IsNullOrWhiteSpace(swfStem) && stem.Equals(swfStem, StringComparison.OrdinalIgnoreCase));
                        });
                        if (matchedFile == null && !string.IsNullOrWhiteSpace(dir))
                        {
                            var prefix = dir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                            matchedFile = costumeFilesInArchive.FirstOrDefault(p =>
                                p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
                        }
                        if (matchedFile == null && characters.Count == 1)
                            matchedFile = costumeFilesInArchive[0];
                    }

                    if (!string.IsNullOrWhiteSpace(matchedFile) && File.Exists(matchedFile))
                    {
                        var pairKey = character.Id + "|" + matchedFile;
                        if (pairedKeys.Add(pairKey))
                        {
                            var rel = Path.GetRelativePath(receipt.ExtractedRoot, matchedFile);
                            receipt.Items.Add(new OneClickItem
                            {
                                Kind = OneClickKind.Costume,
                                RelativePath = rel,
                                FullPath = matchedFile,
                                Id = character.Id,
                                Selected = true,
                                Note = "Costumes for " + character.Id
                            });
                            pairedAnyForChar = true;
                            DebugLogger.Log($"[oneclick] kind=costume id={character.Id} via=archive-costume file={rel} selected=1");
                        }
                    }
                }

                // Also pair a costumes/ or alts/ folder of standalone palette .json files when present.
                if (!pairedAnyForChar && costumeDirsInArchive.Count > 0)
                {
                    string? matchedDir = null;
                    if (!string.IsNullOrWhiteSpace(dir))
                    {
                        var prefix = dir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                        matchedDir = costumeDirsInArchive.FirstOrDefault(d =>
                            d.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
                    }
                    if (matchedDir == null && characters.Count == 1)
                        matchedDir = costumeDirsInArchive[0];
                    if (!string.IsNullOrWhiteSpace(matchedDir))
                    {
                        var pairKey = character.Id + "|" + matchedDir;
                        if (pairedKeys.Add(pairKey))
                        {
                            var rel = Path.GetRelativePath(receipt.ExtractedRoot, matchedDir);
                            receipt.Items.Add(new OneClickItem
                            {
                                Kind = OneClickKind.Costume,
                                RelativePath = rel,
                                FullPath = matchedDir,
                                Id = character.Id,
                                Selected = true,
                                Note = "Costumes for " + character.Id
                            });
                            pairedAnyForChar = true;
                            DebugLogger.Log($"[oneclick] kind=costume id={character.Id} via=costume-dir dir={rel} selected=1");
                        }
                    }
                }

                // If the character is in a different folder than the archive's registered misc SWF/SSF
                // (e.g. uncompressed .ssf in root + DATxx.ssf in a subfolder), pair the archive's misc file too.
                if (!pairedMiscForChar && !pairedAnyForChar && miscFilesInArchive.Count > 0)
                {
                    var miscPath = miscFilesInArchive.FirstOrDefault(p =>
                        p.IndexOf(character.Id!, StringComparison.OrdinalIgnoreCase) >= 0)
                        ?? miscFilesInArchive[0];
                    var pairKey = character.Id + "|" + miscPath;
                    if (pairedKeys.Add(pairKey))
                    {
                        var rel = Path.GetRelativePath(receipt.ExtractedRoot, miscPath);
                        receipt.Items.Add(new OneClickItem
                        {
                            Kind = OneClickKind.Costume,
                            RelativePath = rel,
                            FullPath = miscPath,
                            Id = character.Id,
                            Selected = true,
                            Note = "Costumes for " + character.Id
                        });
                        DebugLogger.Log($"[oneclick] kind=costume id={character.Id} via=misc-archive file={rel} selected=1");
                    }
                }
            }
        }

        /// <summary>Where downloads wait, e.g. %AppData%\SSF2ModManager\temp\oneclick-….</summary>
        public static string TempFolderPattern => Path.Combine(ManagerTemp.Root, "oneclick-…");

        /// <summary>Says where the download is held and that unused files are deleted.</summary>
        public static string TempNote(bool alreadyDeleted) => alreadyDeleted
            ? $"The download was held in {ManagerTemp.Root} and has been deleted."
            : $"The download is held under {ManagerTemp.Root}. Anything you leave unchecked, and the download itself, is deleted when you install or cancel.";

        /// <summary>The text above the confirm list (legacy pre-install wording).</summary>
        public static string ReceiptIntro(OneClickReceipt receipt)
        {
            var lines = new List<string> { "Choose what to install into SSF2 Shell." };
            if (receipt.Items.Any(i => !i.Selected && i.Note == "Replaces a built-in stage"))
                lines.Add("This mod also includes a version that replaces a built-in stage. It starts unchecked so your stage list stays as it is.");
            if (receipt.LeftOutNineB > 0)
                lines.Add($"{receipt.LeftOutNineB} file(s) made for SSF2 0.9b were left out because this download also has a Sandbox version.");
            if (receipt.LeftOutOtherVersions > 0)
                lines.Add($"{receipt.LeftOutOtherVersions} file(s) for other SSF2 versions were skipped. The Sandbox version is listed instead.");
            if (receipt.Items.Any(i => i.Kind == OneClickKind.Alt))
                lines.Add("Alts load in place of a character you already have. On Character Select, put your token on the character and press jump to switch between the original and each alt.");
            if (receipt.LeftOutVanilla > 0)
                lines.Add($"{receipt.LeftOutVanilla} file(s) in the mod's Vanilla folder were skipped because SSF2 Shell already has them.");
            if (receipt.LeftOutAnnouncer > 0)
                lines.Add($"{receipt.LeftOutAnnouncer} announcer/sound file(s) were skipped.");
            lines.Add(TempNote(false));
            return string.Join("\n\n", lines);
        }

        /// <summary>Text above the Keep dialog after soft-install + soft extract.</summary>
        public static string KeepIntro(OneClickReceipt receipt)
        {
            var lines = new List<string>
            {
                "Imported into SSF2 Shell. Uncheck anything you do not want to keep.",
                "Previews are the real CSS select chip and stage camera shot. Names come from the pack."
            };
            if (receipt.LeftOutNineB > 0)
                lines.Add($"{receipt.LeftOutNineB} 0.9b file(s) were skipped.");
            if (receipt.LeftOutOtherVersions > 0)
                lines.Add($"{receipt.LeftOutOtherVersions} other-version file(s) were skipped.");
            return string.Join("\n\n", lines);
        }

        /// <summary>Text when the dialog is only for packs that still need a display name.</summary>
        public static string NameIntro(OneClickReceipt receipt)
        {
            var lines = new List<string>
            {
                "These packs still need a name in game. Already-named imports stayed.",
                "Previews are the real CSS select chip and stage camera shot."
            };
            if (receipt.LeftOutNineB > 0)
                lines.Add($"{receipt.LeftOutNineB} 0.9b file(s) were skipped.");
            if (receipt.LeftOutOtherVersions > 0)
                lines.Add($"{receipt.LeftOutOtherVersions} other-version file(s) were skipped.");
            return string.Join("\n\n", lines);
        }

        /// <summary>
        /// True when <paramref name="displayName"/> is empty or the exact pack linkage id
        /// (not a real Title Case / mappings name).
        /// </summary>
        public static bool NeedsNaming(string? displayName, string? packId) =>
            CharacterFolderNormalize.IsExactPackIdPlaceholder(displayName, packId);

        /// <summary>
        /// Keep dialog default: only character / stage / alt rows that still need a name.
        /// Mutates <paramref name="receipt"/>.Items when filtering. Returns the rows to show.
        /// </summary>
        public static List<OneClickItem> FilterKeepNeedsNaming(
            string shellRoot, OneClickReceipt receipt, IEnumerable<OneClickItem> items)
        {
            var all = items.ToList();
            var need = new List<OneClickItem>();
            foreach (var item in all)
            {
                if (item.Kind is not (OneClickKind.Character or OneClickKind.Stage or OneClickKind.Alt))
                    continue;
                if (string.IsNullOrWhiteSpace(item.InstalledId))
                    continue;
                if (item.Kind == OneClickKind.Stage && item.HasExplicitName == false)
                {
                    need.Add(item);
                    continue;
                }
                var folder = ResolveKeepFolder(shellRoot, item);
                var packId = item.InstalledId;
                try
                {
                    if (Directory.Exists(folder))
                    {
                        var info = ExpansionInfo.Load(folder);
                        var id = info["id"]?.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(id))
                            packId = id!;
                        var name = info["name"]?.ToString()?.Trim()
                            ?? info["displayName"]?.ToString()?.Trim()
                            ?? item.DisplayName;
                        if (!NeedsNaming(name, packId))
                            continue;
                    }
                    else if (!NeedsNaming(item.DisplayName, packId))
                        continue;
                }
                catch
                {
                    if (!NeedsNaming(item.DisplayName, packId))
                        continue;
                }
                need.Add(item);
            }
            receipt.Items.Clear();
            receipt.Items.AddRange(need);
            DebugLogger.Log($"[oneclick] keep naming n={need.Count} of={all.Count}");
            return need;
        }

        public static string ResolveKeepFolder(string shellRoot, OneClickItem item)
        {
            if (item.Kind == OneClickKind.Character)
                return Path.Combine(ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot), item.InstalledId!);
            if (item.Kind == OneClickKind.Stage)
                return Path.Combine(ShellWorkspaceService.StageExpansionsDirectory(shellRoot), item.InstalledId!);
            if (Path.IsPathRooted(item.InstalledId))
                return item.InstalledId!;
            return Path.Combine(
                ShellWorkspaceService.ExpansionsRoot(shellRoot),
                item.InstalledId!.Replace('/', Path.DirectorySeparatorChar));
        }

        /// <summary>Fills <see cref="OneClickItem.DisplayName"/> from the file / mod title before soft-install.</summary>
        public static void FillDefaultDisplayNames(OneClickReceipt receipt, string? modName)
        {
            foreach (var item in receipt.Items)
            {
                if (!item.Selected)
                    continue;
                if (string.IsNullOrWhiteSpace(item.DisplayName))
                    item.DisplayName = DefaultDisplayName(receipt, item, modName);
            }
        }

        /// <summary>
        /// After soft extract, refresh display names from pack <c>info.json</c> and resolve preview PNG paths.
        /// </summary>
        public static void RefreshKeepPresentation(string shellRoot, IEnumerable<OneClickItem> items)
        {
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.InstalledId))
                    continue;
                if (item.Kind == OneClickKind.Character)
                {
                    var folder = Path.Combine(ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot), item.InstalledId);
                    TryApplyPackName(item, folder);
                    item.PreviewPath = ResolveCharacterPreview(folder);
                }
                else if (item.Kind == OneClickKind.Stage)
                {
                    var folder = Path.Combine(ShellWorkspaceService.StageExpansionsDirectory(shellRoot), item.InstalledId);
                    TryApplyPackName(item, folder);
                    item.PreviewPath = ResolveStagePreview(folder);
                }
                else if (item.Kind == OneClickKind.Alt)
                {
                    var folder = Path.IsPathRooted(item.InstalledId)
                        ? item.InstalledId
                        : Path.Combine(
                            ShellWorkspaceService.ExpansionsRoot(shellRoot),
                            item.InstalledId.Replace('/', Path.DirectorySeparatorChar));
                    TryApplyPackName(item, folder);
                    item.PreviewPath = ResolveCharacterPreview(folder);
                }
            }
        }

        private static string? ResolveCharacterPreview(string folder)
        {
            if (!Directory.Exists(folder))
                return null;
            var select = Path.Combine(folder, "assets", "select.png");
            if (File.Exists(select))
                return select;
            var cached = CharacterSelectPreviewService.TryGetCachedPreview(folder);
            if (!string.IsNullOrWhiteSpace(cached) && File.Exists(cached))
                return cached;
            // Soft extract may leave charselect / select_src before assets/select.png.
            foreach (var rel in new[]
            {
                Path.Combine("assets", "charselect.png"),
                Path.Combine("assets", "select_src.png"),
                "select.png",
                "charselect.png"
            })
            {
                var p = Path.Combine(folder, rel);
                if (File.Exists(p))
                    return p;
            }
            return null;
        }

        private static string? ResolveStagePreview(string folder)
        {
            if (!Directory.Exists(folder))
                return null;
            var preview = Path.Combine(folder, "stagepreview.png");
            if (File.Exists(preview))
                return preview;
            var swf = Directory.GetFiles(folder, "*.swf").FirstOrDefault()
                ?? Directory.GetFiles(folder, "*.ssf").FirstOrDefault();
            var beside = ShellStageCloneService.PreviewBesideSwf(swf);
            if (!string.IsNullOrWhiteSpace(beside) && File.Exists(beside))
                return beside;
            foreach (var name in new[] { "preview.png", "stage.png", "thumb.png" })
            {
                var p = Path.Combine(folder, name);
                if (File.Exists(p))
                    return p;
            }
            return null;
        }

        /// <summary>
        /// Sandbox/FMC pack install returns placed folders for soft extract; Keep must list those
        /// (and alts), not the bare pack row. Replaces <paramref name="receipt"/>.Items when content exists.
        /// </summary>
        public static List<OneClickItem> ExpandKeepItemsFromPlaced(
            string shellRoot,
            OneClickReceipt receipt,
            IReadOnlyList<(OneClickKind Kind, string Id)> placed)
        {
            var chars = placed
                .Where(p => p.Kind == OneClickKind.Character && !string.IsNullOrWhiteSpace(p.Id))
                .Select(p => p.Id)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
                .ToList();
            var stages = placed
                .Where(p => p.Kind == OneClickKind.Stage && !string.IsNullOrWhiteSpace(p.Id))
                .Select(p => p.Id)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
                .ToList();
            var alts = placed
                .Where(p => p.Kind == OneClickKind.Alt && !string.IsNullOrWhiteSpace(p.Id))
                .Select(p => p.Id)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (chars.Count == 0 && stages.Count == 0 && alts.Count == 0)
                return receipt.Items.ToList();

            var prevItems = receipt.Items.ToList();
            OneClickItem? MatchPrev(OneClickKind kind, string folder) =>
                prevItems.FirstOrDefault(p => p.Kind == kind
                    && (string.Equals(p.InstalledId, folder, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(p.Id, folder, StringComparison.OrdinalIgnoreCase)));

            var items = new List<OneClickItem>();
            foreach (var folder in chars)
            {
                var prev = MatchPrev(OneClickKind.Character, folder);
                var folderPath = Path.Combine(ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot), folder);
                string? infoName = null;
                string? infoSourceChar = null;
                try
                {
                    if (Directory.Exists(folderPath))
                    {
                        var info = ExpansionInfo.Load(folderPath);
                        infoName = info["name"]?.ToString()?.Trim();
                        infoSourceChar = info["sourceCharacter"]?.ToString()?.Trim();
                    }
                }
                catch { }
                var shownName = !string.IsNullOrWhiteSpace(infoName)
                    ? infoName!
                    : (!string.IsNullOrWhiteSpace(prev?.DisplayName) ? prev!.DisplayName : folder);
                items.Add(new OneClickItem
                {
                    Kind = OneClickKind.Character,
                    Id = folder,
                    RelativePath = folder,
                    InstalledId = folder,
                    DisplayName = shownName,
                    OriginalName = prev?.OriginalName,
                    HasExplicitName = prev?.HasExplicitName,
                    SourceCharacterId = !string.IsNullOrWhiteSpace(infoSourceChar) ? infoSourceChar : (prev?.SourceCharacterId ?? prev?.Id),
                    SourceRelativePath = prev?.SourceRelativePath ?? prev?.RelativePath,
                    Selected = true
                });
            }
            foreach (var folder in stages)
            {
                var prev = MatchPrev(OneClickKind.Stage, folder);
                items.Add(new OneClickItem
                {
                    Kind = OneClickKind.Stage,
                    Id = folder,
                    RelativePath = folder,
                    InstalledId = folder,
                    DisplayName = !string.IsNullOrWhiteSpace(prev?.DisplayName) ? prev!.DisplayName : folder,
                    OriginalName = prev?.OriginalName,
                    HasExplicitName = prev?.HasExplicitName,
                    ExternalStageKind = prev?.ExternalStageKind,
                    ExternalStageRoot = prev?.ExternalStageRoot,
                    RoaWorkshopId = prev?.RoaWorkshopId,
                    Selected = true
                });
            }
            foreach (var rel in alts)
            {
                var leaf = Path.GetFileName(rel.Replace('/', Path.DirectorySeparatorChar));
                var owner = leaf;
                try
                {
                    var folder = Path.IsPathRooted(rel)
                        ? rel
                        : Path.Combine(
                            ShellWorkspaceService.ExpansionsRoot(shellRoot),
                            rel.Replace('/', Path.DirectorySeparatorChar));
                    var parent = ExpansionInfo.Load(folder)["alts"]?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(parent))
                        owner = parent!;
                }
                catch { /* keep leaf */ }
                items.Add(new OneClickItem
                {
                    Kind = OneClickKind.Alt,
                    Id = owner,
                    RelativePath = rel,
                    InstalledId = rel,
                    DisplayName = leaf,
                    OriginalName = leaf,
                    Selected = true,
                    Note = "pack alt"
                });
            }

            receipt.Items.Clear();
            receipt.Items.AddRange(items);
            DebugLogger.Log(
                $"[oneclick] keep expand chars={chars.Count} stages={stages.Count} alts={alts.Count}");
            return items;
        }

        private static void TryApplyPackName(OneClickItem item, string folder)
        {
            if (!Directory.Exists(folder))
                return;
            try
            {
                var name = ExpansionInfo.Load(folder)["name"]?.ToString()
                    ?? ExpansionInfo.Load(folder)["displayName"]?.ToString();
                if (!string.IsNullOrWhiteSpace(name))
                {
                    item.OriginalName = DecodeStoredDisplayName(name) ?? name.Trim();
                    item.DisplayName = item.OriginalName;
                }
            }
            catch { /* ignore */ }
        }

        /// <summary>Removes soft-installed rows the user unchecked (or Cancel undo).</summary>
        public static int RemoveInstalled(string shellRoot, IEnumerable<OneClickItem> items)
        {
            var n = 0;
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.InstalledId))
                    continue;
                try
                {
                    if (UninstallItems.DeleteInstalled(shellRoot, item.Kind, item.InstalledId!))
                    {
                        n++;
                        DebugLogger.Log($"[oneclick] keep remove kind={item.Kind} id={item.InstalledId}");
                    }
                }
                catch (Exception ex)
                {
                    DebugLogger.Log($"[oneclick] keep remove fail id={item.InstalledId} {ex.Message}");
                }
            }
            return n;
        }

        /// <summary>Applies Keep-dialog name / classic picks onto already soft-installed packs.</summary>
        public static async Task ApplyKeepEditsAsync(
            string shellRoot,
            IEnumerable<OneClickItem> kept,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            JObject? mappings = null;
            MappingsEditService? mappingsEdit = null;
            foreach (var item in kept)
            {
                if (string.IsNullOrWhiteSpace(item.InstalledId))
                    continue;
                if (item.Kind == OneClickKind.Character)
                {
                    var folder = Path.Combine(ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot), item.InstalledId);
                    if (!Directory.Exists(folder))
                        continue;
                    if (!string.IsNullOrWhiteSpace(item.DisplayName))
                    {
                        var info = ExpansionInfo.Load(folder);
                        var oldId = info["id"]?.ToString()?.Trim();
                        var portedFrom = info["portedFrom"]?.ToString()?.Trim() ?? "";
                        info["name"] = item.DisplayName;
                        ExpansionInfo.Save(folder, info);
                        CharacterFolderNormalize.AlignFromDisplayName(folder, out folder);
                        item.InstalledId = Path.GetFileName(folder);

                        var newInfo = ExpansionInfo.Load(folder);
                        var newId = newInfo["id"]?.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(oldId) && !string.IsNullOrWhiteSpace(newId)
                            && !string.Equals(oldId, newId, StringComparison.Ordinal))
                        {
                            var swf = Directory.GetFiles(folder, "*.swf").FirstOrDefault();
                            if (!string.IsNullOrEmpty(swf))
                            {
                                if (portedFrom.StartsWith("RivalsOfAether", StringComparison.OrdinalIgnoreCase))
                                {
                                    ExternalStageCompiler.RenameSwfStringsInFile(swf, new Dictionary<string, string>(StringComparer.Ordinal)
                                    {
                                        [oldId!] = newId!,
                                        [oldId + "_Ext"] = newId + "_Ext",
                                        [oldId + "_Proj"] = newId + "_Proj"
                                    });
                                }
                                else
                                {
                                    SwfLinkageNormalizer.NormalizeCharacterSwf(swf, newId!, out _);
                                }
                            }
                            newInfo["selectFromHead"] = "id=" + newId + (portedFrom.StartsWith("RivalsOfAether", StringComparison.OrdinalIgnoreCase) ? " pa=192x192" : "");
                            ExpansionInfo.Save(folder, newInfo);
                            QueueCssPendingCharacter(shellRoot, mappings, newId!, oldId);
                        }
                        var assetsDir = Path.Combine(folder, "assets");
                        if (File.Exists(Path.Combine(assetsDir, CssSelectChipPng.SelectSrcFileName)))
                        {
                            try { CssSelectChipPng.WriteSelectChip(assetsDir, item.DisplayName); } catch { }
                        }
                        try { RosterScale.RosterIndexService.RebuildFromFolders(shellRoot); } catch { }
                    }
                    ApplyCharacterClassicMode(shellRoot, folder, item);
                    if (!string.IsNullOrWhiteSpace(item.AltKind) && !string.IsNullOrWhiteSpace(item.AltParentId))
                    {
                        if (!CharacterAltIdentity.ParentExists(shellRoot, item.AltParentId))
                        {
                            DebugLogger.Log($"[oneclick] skip MarkAsAlt — parent '{item.AltParentId}' does not exist; keeping standalone folder={folder}");
                            try { RosterScale.RosterIndexService.RebuildFromFolders(shellRoot); } catch { }
                        }
                        else try
                        {
                            var altKind = string.Equals(item.AltKind, CharacterAltsService.AltKindEcho, StringComparison.OrdinalIgnoreCase)
                                ? CharacterAltsService.AltKindEcho
                                : CharacterAltsService.AltKindFull;
                            if (string.Equals(altKind, CharacterAltsService.AltKindFull, StringComparison.OrdinalIgnoreCase))
                            {
                                var origPrefix = ".orig_" + item.AltParentId! + ".";
                                var origFile = Directory.GetFiles(folder)
                                    .FirstOrDefault(f => Path.GetFileName(f).StartsWith(origPrefix, StringComparison.OrdinalIgnoreCase));
                                if (!string.IsNullOrWhiteSpace(origFile) && File.Exists(origFile))
                                {
                                    var ext = Path.GetExtension(origFile);
                                    foreach (var existing in Directory.GetFiles(folder)
                                        .Where(f => !Path.GetFileName(f).StartsWith(".orig_", StringComparison.OrdinalIgnoreCase)
                                            && (f.EndsWith(".swf", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase))))
                                    {
                                        try { File.Delete(existing); } catch { }
                                    }
                                    var targetPath = Path.Combine(folder, item.AltParentId! + ext);
                                    File.Move(origFile, targetPath, overwrite: true);
                                    var preInfo = ExpansionInfo.Load(folder);
                                    preInfo.Remove("id");
                                    ExpansionInfo.Save(folder, preInfo);
                                    DebugLogger.Log($"[oneclick] restored orig alt file={Path.GetFileName(targetPath)} folder={folder}");
                                }
                            }
                            CharacterAltsService.MarkAsAlt(shellRoot, folder, item.AltParentId!, altKind);
                            if (!string.IsNullOrWhiteSpace(item.DisplayName))
                            {
                                var altInfo = ExpansionInfo.Load(folder);
                                altInfo["name"] = item.DisplayName!.Trim();
                                ExpansionInfo.Save(folder, altInfo);
                            }
                            try { RosterScale.RosterIndexService.RebuildFromFolders(shellRoot); } catch { }
                        }
                        catch (Exception altErr)
                        {
                            DebugLogger.Log($"[oneclick] MarkAsAlt failed folder={folder}: {altErr.Message}");
                        }
                    }
                    try
                    {
                        foreach (var leftover in Directory.GetFiles(folder, ".orig_*"))
                        {
                            try { File.Delete(leftover); } catch { }
                        }
                    }
                    catch { }
                }
                else if (item.Kind == OneClickKind.Stage)
                {
                    var folder = Path.Combine(ShellWorkspaceService.StageExpansionsDirectory(shellRoot), item.InstalledId);
                    if (!Directory.Exists(folder))
                        continue;
                    if (!string.IsNullOrWhiteSpace(item.DisplayName))
                    {
                        var info = ExpansionInfo.Load(folder);
                        info["name"] = item.DisplayName;
                        ExpansionInfo.Save(folder, info);
                        mappingsEdit ??= new MappingsEditService();
                        mappings ??= await mappingsEdit.LoadDocumentAsync(shellRoot, exportIfMissing: false, cancellationToken: cancellationToken);
                        if (mappings != null)
                        {
                            var linkageId = ExpansionInfo.Load(folder)["id"]?.ToString()
                                ?? ShellCharacterCloneService.ExpansionGameId(item.InstalledId!);
                            NameStage(mappings, item.InstalledId!, linkageId!, item.DisplayName!, null);
                        }
                    }
                    var linkage = ExpansionInfo.Load(folder)["id"]?.ToString()
                        ?? ShellCharacterCloneService.ExpansionGameId(item.InstalledId!);
                    ApplyStageClassicUniverse(shellRoot, folder, linkage, item);
                }
                else if (item.Kind == OneClickKind.Alt)
                {
                    var folder = ResolveKeepFolder(shellRoot, item);
                    if (!Directory.Exists(folder))
                        continue;
                    if (!string.IsNullOrWhiteSpace(item.DisplayName))
                    {
                        var info = ExpansionInfo.Load(folder);
                        info["name"] = item.DisplayName;
                        ExpansionInfo.Save(folder, info);
                    }
                    if (string.IsNullOrWhiteSpace(item.AltKind))
                    {
                        try
                        {
                            CharacterAltsService.ClearAlt(shellRoot, folder);
                            try { RosterScale.RosterIndexService.RebuildFromFolders(shellRoot); } catch { }
                        }
                        catch (Exception clrErr)
                        {
                            DebugLogger.Log($"[oneclick] ClearAlt failed folder={folder}: {clrErr.Message}");
                        }
                    }
                    else if (!string.IsNullOrWhiteSpace(item.AltParentId))
                    {
                        if (!CharacterAltIdentity.ParentExists(shellRoot, item.AltParentId))
                        {
                            DebugLogger.Log($"[oneclick] skip MarkAsAlt(alt) — parent '{item.AltParentId}' does not exist; converting to standalone folder={folder}");
                            try
                            {
                                CharacterAltsService.ClearAlt(shellRoot, folder);
                                try { RosterScale.RosterIndexService.RebuildFromFolders(shellRoot); } catch { }
                            }
                            catch (Exception clrErr)
                            {
                                DebugLogger.Log($"[oneclick] ClearAlt(orphan) failed folder={folder}: {clrErr.Message}");
                            }
                        }
                        else try
                        {
                            var altKind = string.Equals(item.AltKind, CharacterAltsService.AltKindEcho, StringComparison.OrdinalIgnoreCase)
                                ? CharacterAltsService.AltKindEcho
                                : CharacterAltsService.AltKindFull;
                            CharacterAltsService.MarkAsAlt(shellRoot, folder, item.AltParentId!, altKind);
                        }
                        catch (Exception altErr)
                        {
                            DebugLogger.Log($"[oneclick] MarkAsAlt(alt) failed folder={folder}: {altErr.Message}");
                        }
                    }
                }
            }
            if (mappings != null && mappingsEdit != null)
            {
                // Shell merges data/misc/mappings.json at boot — no mappings.swf CommitAsync.
                await mappingsEdit.SaveDocumentAsync(shellRoot, mappings, cancellationToken);
            }
        }

        /// <summary>The error shown instead of an empty confirm list, or null when something can be installed.</summary>
        public static string? NothingToInstallMessage(OneClickReceipt receipt, string? modName = null)
        {
            if (receipt.IsPack || receipt.Items.Count > 0)
                return null;
            var name = string.IsNullOrWhiteSpace(modName) ? "This mod" : modName;
            var lines = new List<string> { name + " can't be installed in SSF2 Shell. None of its files are supported.", "" };
            if (receipt.LeftOutNineB > 0)
                lines.Add($"• {receipt.LeftOutNineB} file(s) are made for SSF2 0.9b and were left out because this download also has a Sandbox version.");
            if (receipt.LeftOutUnknown > 0)
                lines.Add($"• {receipt.LeftOutUnknown} file(s) aren't a character, stage or song the manager recognizes.");
            if (receipt.LeftOutNineB == 0 && receipt.LeftOutUnknown == 0)
                lines.Add("• The download has no SSF2 game files (.ssf or .swf).");
            lines.Add("");
            lines.Add("SSF2 Shell is built on SSF2 Beta 1.4.0.1. Check the mod's GameBanana page for a Beta 1.4 version.");
            lines.Add("");
            lines.Add(TempNote(true));
            DebugLogger.Log($"[oneclick] nothing to install nineb={receipt.LeftOutNineB} unknown={receipt.LeftOutUnknown}");
            return string.Join("\n", lines);
        }

        public sealed class AltPlan
        {
            public List<(string Folder, string CharacterId, List<(string ResourceId, string Path)> Files)> Alts { get; } = new();
            public int Vanilla { get; set; }
            public int Announcer { get; set; }
            /// <summary>Paths that belong to an alt, the Vanilla folder, or an announcer folder.</summary>
            public HashSet<string> Claimed { get; } = new(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Groups game files by folder. A folder holding a character whose registered id the build already has is an alt
        /// ONLY when it looks like a true alt (same character display name or explicit alt/voice/skin folder) — NOT a
        /// standalone new character built over a vanilla slot (e.g. X over Mega Man).
        /// Vanilla and Announcer folders are left out.
        /// </summary>
        public static AltPlan PlanAlts(
            IEnumerable<(string RelativePath, string? RegisterId, bool IsCharacter)> files,
            ISet<string> takenCharacterIds) =>
            PlanAlts(files.Select(f => (f.RelativePath, f.RegisterId, (string?)null, f.IsCharacter)), takenCharacterIds);

        public static AltPlan PlanAlts(
            IEnumerable<(string RelativePath, string? RegisterId, string? DisplayName, bool IsCharacter)> files,
            ISet<string> takenCharacterIds)
        {
            var plan = new AltPlan();
            var rest = new List<(string RelativePath, string? RegisterId, string? DisplayName, bool IsCharacter)>();
            foreach (var f in files)
            {
                var parts = f.RelativePath.Replace('\\', '/').Split('/');
                var dirs = parts.Take(parts.Length - 1).ToList();
                if (dirs.Any(d => d.Equals("Vanilla", StringComparison.OrdinalIgnoreCase)))
                {
                    plan.Vanilla++;
                    plan.Claimed.Add(f.RelativePath);
                    continue;
                }
                if (dirs.Any(d => d.Contains("Announcer", StringComparison.OrdinalIgnoreCase)))
                {
                    plan.Announcer++;
                    plan.Claimed.Add(f.RelativePath);
                    continue;
                }
                rest.Add(f);
            }

            static string CompactAlphaNum(string? s)
            {
                if (string.IsNullOrWhiteSpace(s)) return "";
                var sb = new System.Text.StringBuilder(s.Length);
                foreach (var c in s)
                    if (char.IsLetterOrDigit(c))
                        sb.Append(char.ToLowerInvariant(c));
                return sb.ToString();
            }

            static bool IsExplicitAltPath(string relPath)
            {
                var parts = relPath.Replace('\\', '/').Split('/');
                foreach (var p in parts.Take(parts.Length - 1))
                {
                    var low = p.ToLowerInvariant();
                    if (low.Contains("voice") || low.Contains("alt") || low.Contains("skin")
                        || low.Contains("costume") || low.Contains("recolor"))
                        return true;
                }
                return false;
            }

            static bool IsDifferentCharacterName(string? registerId, string? displayName)
            {
                if (string.IsNullOrWhiteSpace(registerId) || string.IsNullOrWhiteSpace(displayName))
                    return false;
                var idKey = CompactAlphaNum(registerId);
                // Strip parenthetical variant suffix like "Mega Man (Classic)" -> "Mega Man"
                var baseDisplay = displayName.Trim();
                var paren = baseDisplay.IndexOf('(');
                if (paren > 0)
                    baseDisplay = baseDisplay[..paren].Trim();
                var nameKey = CompactAlphaNum(baseDisplay);
                if (idKey.Length == 0 || nameKey.Length == 0)
                    return false;
                return !string.Equals(idKey, nameKey, StringComparison.Ordinal);
            }

            var usedLabels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var group in rest.GroupBy(f => Path.GetDirectoryName(f.RelativePath.Replace('/', Path.DirectorySeparatorChar)) ?? "",
                         StringComparer.OrdinalIgnoreCase))
            {
                var hasStandaloneNewChar = group.Any(f =>
                    f.IsCharacter
                    && AlternateVoicesPlus.ParentId(f.RelativePath) == null
                    && !IsExplicitAltPath(f.RelativePath)
                    && IsDifferentCharacterName(f.RegisterId, f.DisplayName));

                var members = new List<(string RelativePath, string? RegisterId, string? DisplayName, bool IsCharacter)>();
                foreach (var f in group)
                {
                    if (!f.IsCharacter)
                        continue;
                    var voiceParent = AlternateVoicesPlus.ParentId(f.RelativePath);
                    if (voiceParent != null)
                    {
                        members.Add(f);
                        continue;
                    }
                    if (string.IsNullOrWhiteSpace(f.RegisterId) || !takenCharacterIds.Contains(f.RegisterId))
                        continue;

                    // Require an explicit alt/voice/skin/costume/recolor path signal before converting
                    // a character file into an Alt. Most Beta character mods (like X over Mega Man) keep
                    // the vanilla register("id") and register("name") inside the SWF and should install
                    // as standalone characters unless explicitly packaged as an alt/skin/voice.
                    if (!IsExplicitAltPath(f.RelativePath))
                        continue;

                    if (IsDifferentCharacterName(f.RegisterId, f.DisplayName))
                        continue;

                    // If this folder holds a standalone new character, don't turn bundled Kirby copy-hat DATs into Kirby alts.
                    if (hasStandaloneNewChar && f.RegisterId.Equals("kirby", StringComparison.OrdinalIgnoreCase))
                    {
                        plan.Claimed.Add(f.RelativePath);
                        continue;
                    }

                    members.Add(f);
                }

                if (members.Count == 0)
                    continue;

                foreach (var member in members)
                {
                    var parent = AlternateVoicesPlus.ParentId(member.RelativePath) ?? member.RegisterId;
                    if (string.IsNullOrWhiteSpace(parent))
                        continue;
                    var voiceFolder = Path.GetFileName(group.Key);
                    var label = AlternateVoicesPlus.VoiceLabel(voiceFolder);
                    if (string.IsNullOrWhiteSpace(label))
                        label = string.IsNullOrWhiteSpace(voiceFolder)
                            ? Path.GetFileNameWithoutExtension(member.RelativePath)
                            : voiceFolder;
                    if (!usedLabels.Add(parent + "|" + label))
                        label = label + " " + Path.GetFileNameWithoutExtension(member.RelativePath);
                    plan.Alts.Add((Path.Combine(group.Key, label), parent, new List<(string, string)> { (parent, member.RelativePath) }));
                    plan.Claimed.Add(member.RelativePath);
                }
            }
            return plan;
        }

        /// <summary>Character ids in the build: mappings <c>character</c> keys and <c>expansions/character</c> folders.</summary>
        public static async Task<HashSet<string>> TakenCharacterIdsAsync(string shellRoot, CancellationToken cancellationToken = default)
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var reserved in ShellCharacterCloneService.ReservedExpansionIds)
                ids.Add(reserved);
            try
            {
                var mappings = await new MappingsEditService().LoadDocumentAsync(shellRoot, exportIfMissing: false, cancellationToken: cancellationToken);
                if (mappings?["character"] is JObject characters)
                    foreach (var prop in characters.Properties())
                        ids.Add(prop.Name);
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[oneclick] alts mappings skip " + ex.Message);
            }
            var expansions = ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot);
            if (Directory.Exists(expansions))
                foreach (var dir in Directory.GetDirectories(expansions))
                    ids.Add(Path.GetFileName(dir));
            return ids;
        }

        /// <summary>Turns files for characters the build already has into alts (see <see cref="PlanAlts"/>).</summary>
        public static void ClassifyAlts(OneClickReceipt receipt, ISet<string> takenCharacterIds)
        {
            if (receipt.IsPack || string.IsNullOrWhiteSpace(receipt.ExtractedRoot) || !Directory.Exists(receipt.ExtractedRoot))
                return;
            if (receipt.Items.Count > 0 && receipt.Items.All(i => i.Kind == OneClickKind.Alt))
                return;
            var scanned = new List<(string RelativePath, string? RegisterId, string? DisplayName, bool IsCharacter)>();
            foreach (var path in Directory.GetFiles(receipt.ExtractedRoot, "*.*", SearchOption.AllDirectories)
                         .Where(p => p.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".swf", StringComparison.OrdinalIgnoreCase)))
            {
                var rel = Path.GetRelativePath(receipt.ExtractedRoot, path);
                var known = AlternateVoicesPlus.ParentId(rel);
                if (known != null)
                {
                    scanned.Add((rel, known, null, true));
                    continue;
                }
                string? id = null;
                string? displayName = null;
                var character = false;
                try
                {
                    var swf = SwfPackage.ToSwf(File.ReadAllBytes(path));
                    var regs = SwfPackage.RegisterCalls(swf);
                    id = regs.FirstOrDefault(r => r.Key == "id").Value;
                    displayName = regs.FirstOrDefault(r => r.Key == "name").Value;
                    character = SwfPackage.IsCharacter(swf);
                    if (character && string.IsNullOrWhiteSpace(displayName))
                    {
                        var (_, identName) = CharacterCloneService.ReadImportIdentity(swf);
                        if (!string.IsNullOrWhiteSpace(identName))
                            displayName = identName;
                    }
                }
                catch (Exception ex)
                {
                    DebugLogger.Log($"[oneclick] alts read skip {Path.GetFileName(path)} {ex.Message}");
                }
                scanned.Add((rel, id, displayName, character));
            }
            var plan = PlanAlts(scanned, takenCharacterIds);
            if (plan.Claimed.Count == 0)
                return;
            receipt.Items.RemoveAll(i => plan.Claimed.Contains(i.RelativePath));
            foreach (var (folder, characterId, files) in plan.Alts)
            {
                receipt.Items.Add(new OneClickItem
                {
                    Kind = OneClickKind.Alt,
                    Id = characterId,
                    RelativePath = folder,
                    FullPath = Path.Combine(receipt.ExtractedRoot, folder),
                    Selected = true,
                    OriginalName = Path.GetFileName(folder),
                    DisplayName = Path.GetFileName(folder),
                    Files = files.Select(f => (f.ResourceId, Path.Combine(receipt.ExtractedRoot, f.Path))).ToList()
                });
            }
            receipt.LeftOutVanilla += plan.Vanilla;
            receipt.LeftOutAnnouncer += plan.Announcer;
            DebugLogger.Log($"[oneclick] alts groups={plan.Alts.Count} vanilla={plan.Vanilla} announcer={plan.Announcer}");
        }

        /// <summary>
        /// Alternate Voices Plus (GameBanana 641874). The character is the folder plus the DAT name,
        /// so the zip is classified from its entry names and only those voice files are extracted.
        /// </summary>
        private static OneClickReceipt? TryAlternateVoicesPlus(string archivePath)
        {
            if (!File.Exists(archivePath))
                return null;

            var ext = Path.GetExtension(archivePath);
            if (ext.Equals(".vpp", StringComparison.OrdinalIgnoreCase))
            {
                using var fs = File.OpenRead(archivePath);
                return BuildAlternateVoicesPlusReceiptFromVpp(fs);
            }

            if (!ext.Equals(".zip", StringComparison.OrdinalIgnoreCase))
                return null;

            using (var zip = ZipFile.OpenRead(archivePath))
            {
                var vppEntry = zip.Entries.FirstOrDefault(e =>
                    Path.GetFileName(e.FullName.Replace('\\', '/')).Equals("voices.vpp", StringComparison.OrdinalIgnoreCase)
                    && !e.FullName.EndsWith("/")
                    && !e.FullName.EndsWith("\\"));
                if (vppEntry != null)
                {
                    using var vppStream = vppEntry.Open();
                    return BuildAlternateVoicesPlusReceiptFromVpp(vppStream);
                }

                var names = zip.Entries.Select(e => e.FullName.Replace('\\', '/')).ToList();
                var catalogEntry = zip.Entries.FirstOrDefault(e =>
                    e.FullName.Replace('\\', '/').EndsWith("voicesplus.json", StringComparison.OrdinalIgnoreCase)
                    && !e.FullName.EndsWith("/")
                    && !e.FullName.EndsWith("\\"));
                IReadOnlyList<(string Character, string Path, string Name)>? catalog = null;
                if (catalogEntry != null)
                {
                    using var catalogStream = catalogEntry.Open();
                    catalog = AlternateVoicesPlus.ReadCatalog(catalogStream);
                }
                var useCatalog = catalog != null && catalog.Count > 0;
                if (!useCatalog
                    && (!names.Any(n => n.Contains("Vanilla Voices", StringComparison.OrdinalIgnoreCase))
                        || !names.Any(n => n.Contains("DLC Voices", StringComparison.OrdinalIgnoreCase))))
                    return null;

                var planned = new List<(ZipArchiveEntry Entry, string Parent, string Label)>();
                var plannedAudio = new Dictionary<(string Category, string PackName), (bool Dedicated, List<(ZipArchiveEntry Entry, string FileName)> Files)>();
                if (useCatalog)
                {
                    foreach (var row in catalog!)
                    {
                        var entry = zip.Entries.FirstOrDefault(e =>
                            e.FullName.Replace('\\', '/').Equals(row.Path, StringComparison.OrdinalIgnoreCase));
                        if (entry == null)
                            continue;
                        planned.Add((entry, row.Character, row.Name));
                    }
                }
                else
                {
                    foreach (var entry in zip.Entries)
                    {
                        var n = entry.FullName.Replace('\\', '/');
                        if (!n.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase)
                            && !n.EndsWith(".swf", StringComparison.OrdinalIgnoreCase))
                            continue;
                        var audioTargets = AlternateVoicesPlus.AudioPackTargets(n);
                        if (audioTargets.Count > 0)
                        {
                            var dedicated = audioTargets.Count == 1;
                            var fileName = Path.GetFileName(n);
                            foreach (var target in audioTargets)
                            {
                                var key = (target.Category, target.PackName);
                                if (!plannedAudio.TryGetValue(key, out var existing))
                                {
                                    plannedAudio[key] = (dedicated, new List<(ZipArchiveEntry, string)> { (entry, fileName) });
                                }
                                else if (dedicated && !existing.Dedicated)
                                {
                                    // Prefer dedicated SFX (Pack) folder over combined Announcer + SFX (Pack).
                                    plannedAudio[key] = (true, new List<(ZipArchiveEntry, string)> { (entry, fileName) });
                                }
                                else if (dedicated == existing.Dedicated)
                                {
                                    existing.Files.Add((entry, fileName));
                                }
                            }
                            continue;
                        }
                        var voiceFolder = AlternateVoicesPlus.VoiceFolderName(n);
                        var label = AlternateVoicesPlus.VoiceLabel(voiceFolder);
                        if (string.IsNullOrWhiteSpace(label))
                            label = string.IsNullOrWhiteSpace(voiceFolder)
                                ? Path.GetFileNameWithoutExtension(n)
                                : voiceFolder;
                        planned.Add((entry, "", label));
                    }
                }
                if (planned.Count == 0 && plannedAudio.Count == 0)
                    return null;

                var temp = ManagerTemp.NewJob("oneclick");
                Directory.CreateDirectory(temp);
                var receipt = new OneClickReceipt
                {
                    ExtractedRoot = temp,
                    DeleteExtractOnCleanup = true
                };
                var usedLabels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var (entry, knownParent, rawLabel) in planned)
                {
                    var rel = entry.FullName.Replace('\\', '/');
                    var dest = Path.Combine(temp, rel.Replace('/', Path.DirectorySeparatorChar));
                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    entry.ExtractToFile(dest, overwrite: true);

                    var parent = !string.IsNullOrWhiteSpace(knownParent)
                        ? knownParent
                        : AlternateVoicesPlus.ResolveParentId(File.ReadAllBytes(dest), rel);
                    if (string.IsNullOrWhiteSpace(parent))
                    {
                        try { File.Delete(dest); } catch { }
                        continue;
                    }

                    var label = rawLabel;
                    if (!usedLabels.Add(parent + "|" + label))
                        label = label + " " + Path.GetFileNameWithoutExtension(rel);
                    receipt.Items.Add(new OneClickItem
                    {
                        Kind = OneClickKind.Alt,
                        Id = parent,
                        RelativePath = rel,
                        FullPath = dest,
                        Selected = true,
                        OriginalName = label,
                        DisplayName = label,
                        Files = new List<(string ResourceId, string Path)> { (parent, dest) }
                    });
                }
                foreach (var (key, group) in plannedAudio)
                {
                    var files = new List<(string ResourceId, string Path)>();
                    var firstRel = "";
                    foreach (var (entry, fileName) in group.Files)
                    {
                        var rel = entry.FullName.Replace('\\', '/');
                        if (string.IsNullOrEmpty(firstRel))
                            firstRel = rel;
                        var dest = Path.Combine(temp, rel.Replace('/', Path.DirectorySeparatorChar));
                        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                        entry.ExtractToFile(dest, overwrite: true);
                        files.Add((fileName, dest));
                    }
                    var prettyCat = key.Category == "announcer" ? "Announcer" : "SFX";
                    receipt.Items.Add(new OneClickItem
                    {
                        Kind = OneClickKind.AudioPack,
                        Id = $"{key.Category}/{key.PackName}",
                        RelativePath = firstRel,
                        FullPath = files[0].Path,
                        Selected = true,
                        OriginalName = key.PackName,
                        DisplayName = $"{prettyCat} ({key.PackName})",
                        Files = files
                    });
                }
                DebugLogger.Log($"[oneclick] avp fast items={receipt.Items.Count} (audio={plannedAudio.Count}) via={(useCatalog ? "voicesplus" : "dynamic")}");
                return receipt.Items.Count > 0 ? receipt : null;
            }
        }

        private static OneClickReceipt? BuildAlternateVoicesPlusReceiptFromVpp(Stream vppStream)
        {
            var archive = VoicesPlusVppArchive.Read(vppStream);
            if (archive.Entries.Length == 0)
                return null;

            var planned = new List<(VoicesPlusVppArchive.VppEntry Entry, string Label)>();
            var plannedAudio = new Dictionary<(string Category, string PackName), (bool Dedicated, List<(VoicesPlusVppArchive.VppEntry Entry, string FileName)> Files)>();

            foreach (var entry in archive.Entries)
            {
                var n = (entry.RelativePath ?? "").Replace('\\', '/').TrimStart('/');
                if (!n.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase)
                    && !n.EndsWith(".swf", StringComparison.OrdinalIgnoreCase))
                    continue;

                var audioTargets = AlternateVoicesPlus.AudioPackTargets(n);
                if (audioTargets.Count > 0)
                {
                    var dedicated = audioTargets.Count == 1;
                    var fileName = Path.GetFileName(n);
                    foreach (var target in audioTargets)
                    {
                        var key = (target.Category, target.PackName);
                        if (!plannedAudio.TryGetValue(key, out var existing))
                        {
                            plannedAudio[key] = (dedicated, new List<(VoicesPlusVppArchive.VppEntry, string)> { (entry, fileName) });
                        }
                        else if (dedicated && !existing.Dedicated)
                        {
                            plannedAudio[key] = (true, new List<(VoicesPlusVppArchive.VppEntry, string)> { (entry, fileName) });
                        }
                        else if (dedicated == existing.Dedicated)
                        {
                            existing.Files.Add((entry, fileName));
                        }
                    }
                    continue;
                }

                var voiceFolder = AlternateVoicesPlus.VoiceFolderName(n);
                var label = AlternateVoicesPlus.VoiceLabel(voiceFolder);
                if (string.IsNullOrWhiteSpace(label))
                    label = string.IsNullOrWhiteSpace(voiceFolder)
                        ? Path.GetFileNameWithoutExtension(n)
                        : voiceFolder;
                planned.Add((entry, label));
            }

            if (planned.Count == 0 && plannedAudio.Count == 0)
                return null;

            var temp = ManagerTemp.NewJob("oneclick");
            var fullTemp = Path.GetFullPath(temp);
            Directory.CreateDirectory(fullTemp);

            var fighterResults = new (string Rel, string Dest, string Parent, string Label)?[planned.Count];
            Parallel.For(0, planned.Count, i =>
            {
                var (entry, rawLabel) = planned[i];
                var rel = (entry.RelativePath ?? "").Replace('\\', '/').TrimStart('/');
                var dest = Path.GetFullPath(Path.Combine(fullTemp, rel.Replace('/', Path.DirectorySeparatorChar)));
                if (!dest.StartsWith(fullTemp, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Invalid path in VPP1 archive: " + entry.RelativePath);

                var bytes = VoicesPlusVppArchive.MaterializeEntry(entry, archive.TagPool);
                var parent = AlternateVoicesPlus.ResolveParentId(bytes, rel);
                if (string.IsNullOrWhiteSpace(parent))
                    return;

                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.WriteAllBytes(dest, bytes);
                fighterResults[i] = (rel, dest, parent, rawLabel);
            });

            var receipt = new OneClickReceipt
            {
                ExtractedRoot = fullTemp,
                DeleteExtractOnCleanup = true
            };

            var usedLabels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in fighterResults)
            {
                if (item == null)
                    continue;
                var (rel, dest, parent, label) = item.Value;
                if (!usedLabels.Add(parent + "|" + label))
                    label = label + " " + Path.GetFileNameWithoutExtension(rel);
                receipt.Items.Add(new OneClickItem
                {
                    Kind = OneClickKind.Alt,
                    Id = parent,
                    RelativePath = rel,
                    FullPath = dest,
                    Selected = true,
                    OriginalName = label,
                    DisplayName = label,
                    Files = new List<(string ResourceId, string Path)> { (parent, dest) }
                });
            }

            foreach (var (key, group) in plannedAudio)
            {
                var files = new List<(string ResourceId, string Path)>();
                var firstRel = "";
                foreach (var (entry, fileName) in group.Files)
                {
                    var rel = (entry.RelativePath ?? "").Replace('\\', '/').TrimStart('/');
                    if (string.IsNullOrEmpty(firstRel))
                        firstRel = rel;
                    var dest = Path.GetFullPath(Path.Combine(fullTemp, rel.Replace('/', Path.DirectorySeparatorChar)));
                    if (!dest.StartsWith(fullTemp, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Invalid path in VPP1 archive: " + entry.RelativePath);
                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    var bytes = VoicesPlusVppArchive.MaterializeEntry(entry, archive.TagPool);
                    File.WriteAllBytes(dest, bytes);
                    files.Add((fileName, dest));
                }
                var prettyCat = key.Category == "announcer" ? "Announcer" : "SFX";
                receipt.Items.Add(new OneClickItem
                {
                    Kind = OneClickKind.AudioPack,
                    Id = $"{key.Category}/{key.PackName}",
                    RelativePath = firstRel,
                    FullPath = files[0].Path,
                    Selected = true,
                    OriginalName = key.PackName,
                    DisplayName = $"{prettyCat} ({key.PackName})",
                    Files = files
                });
            }

            DebugLogger.Log($"[oneclick] avp fast items={receipt.Items.Count} (audio={plannedAudio.Count}) via=vpp");
            return receipt.Items.Count > 0 ? receipt : null;
        }

        /// <summary>The error shown before download when GameBanana's file list has no SSF2 game files.</summary>
        public static string NothingInFileListMessage(IReadOnlyList<string> paths, string? modName = null)
        {
            var name = string.IsNullOrWhiteSpace(modName) ? "This mod" : modName;
            var shown = paths.Take(8).Select(p => "• " + p).ToList();
            if (paths.Count > shown.Count)
                shown.Add($"• … and {paths.Count - shown.Count} more");
            return name + " can't be installed in SSF2 Shell. GameBanana lists no SSF2 game files (.ssf or .swf) in it:\n\n"
                + string.Join("\n", shown)
                + "\n\nNothing was downloaded.";
        }

        /// <summary>
        /// Free song ids stay. A taken id remaps via <see cref="PreferredSongLinkage"/> then
        /// <see cref="ShellCharacterCloneService.NextFreeLinkage"/> (songName when present, else …2).
        /// </summary>
        public static Dictionary<string, string> PlanSongIds(IEnumerable<string> bundled, IEnumerable<string> taken) =>
            PlanSongIds((bundled ?? Array.Empty<string>()).Select(id => (id, (string?)null)), taken);

        /// <summary>
        /// Same as <see cref="PlanSongIds(IEnumerable{string}, IEnumerable{string})"/> but prefers
        /// each song's id3 <c>songName</c> when the stock id is taken.
        /// </summary>
        public static Dictionary<string, string> PlanSongIds(
            IEnumerable<(string Id, string? SongName)> bundled,
            IEnumerable<string> taken)
        {
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var id in taken ?? Array.Empty<string>())
            {
                if (!string.IsNullOrWhiteSpace(id))
                    used.Add(id.Trim());
            }
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (raw, songName) in bundled ?? Array.Empty<(string, string?)>())
            {
                var id = (raw ?? "").Trim();
                if (string.IsNullOrWhiteSpace(id) || !IsSongLinkage(id))
                    continue;
                if (!used.Contains(id))
                {
                    used.Add(id);
                    continue;
                }
                var via = string.IsNullOrWhiteSpace(songName) ? "suffix" : "songName";
                var preferred = PreferredSongLinkage(songName, id);
                var assigned = ShellCharacterCloneService.NextFreeLinkage(used, preferred);
                used.Add(assigned);
                map[id] = assigned;
                DebugLogger.Log($"[oneclick] song map from={id} to={assigned} via={via}");
            }
            return map;
        }

        /// <summary>Beta music ids are <c>bgm_…</c> or the compact <c>bgm…</c> form some packs use.</summary>
        public static bool IsSongLinkage(string? id) =>
            !string.IsNullOrWhiteSpace(id)
            && id.StartsWith("bgm", StringComparison.OrdinalIgnoreCase)
            && id.Length > 3;

        /// <summary>
        /// Linkage preferred for a remapped pack song: sanitized id3 <c>songName</c> as <c>bgm_*</c>,
        /// or the file's own id when the name is empty.
        /// </summary>
        public static string PreferredSongLinkage(string? songName, string fallbackId)
        {
            fallbackId = (fallbackId ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(songName))
            {
                try
                {
                    var sanitized = MenuSlotService.SanitizeId(songName);
                    if (!sanitized.StartsWith("bgm_", StringComparison.OrdinalIgnoreCase))
                        sanitized = "bgm_" + sanitized;
                    return sanitized;
                }
                catch
                {
                    /* fall through */
                }
            }
            if (string.IsNullOrWhiteSpace(fallbackId))
                throw new ArgumentException("Song id is required.", nameof(fallbackId));
            if (!fallbackId.StartsWith("bgm_", StringComparison.OrdinalIgnoreCase))
                return "bgm_" + MenuSlotService.SanitizeId(fallbackId);
            return fallbackId;
        }

        public sealed class InPlaceUpdateResult
        {
            public List<(OneClickKind Kind, string Id)> Updated { get; } = new();
            public int Skipped { get; set; }
        }

        /// <summary>
        /// Overwrite SWFs for kept character/stage/song ids present in the archive.
        /// Does not soft-extract or reinstall scrapped / new ids.
        /// Log: <c>[gbinstalls] inplace mod= chars= stages= new=0 skip=</c>
        /// </summary>
        public static async Task<InPlaceUpdateResult> ApplyInPlaceUpdateAsync(
            string shellRoot,
            OneClickReceipt receipt,
            int modId,
            int newFileId,
            string? modName,
            IReadOnlyCollection<(OneClickKind Kind, string Id)> kept,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            var result = new InPlaceUpdateResult();
            if (string.IsNullOrWhiteSpace(shellRoot) || receipt == null)
                return result;

            static string NormalizeMatchKey(string s)
            {
                var sb = new System.Text.StringBuilder(s.Length);
                foreach (var c in s)
                {
                    if (char.IsLetterOrDigit(c))
                        sb.Append(char.ToLowerInvariant(c));
                }
                return sb.ToString();
            }

            // Build list of existing kept items and their info.json linkage ids.
            var existingKept = new List<(OneClickKind Kind, string Id, string LinkageId)>();
            foreach (var (kind, id) in kept)
            {
                if (string.IsNullOrWhiteSpace(id))
                    continue;
                if (!GameBananaInstalls.ItemExists(shellRoot, kind.ToString(), id))
                    continue;
                var linkage = "";
                if (kind == OneClickKind.Character)
                {
                    var folder = ExpansionInfo.FindFolderById(
                        ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot), id);
                    if (folder != null)
                        linkage = ExpansionInfo.Load(folder)["id"]?.ToString()?.Trim() ?? "";
                }
                else if (kind == OneClickKind.Stage)
                {
                    var folder = ExpansionInfo.FindFolderById(
                        ShellWorkspaceService.StageExpansionsDirectory(shellRoot), id);
                    if (folder != null)
                        linkage = ExpansionInfo.Load(folder)["id"]?.ToString()?.Trim() ?? "";
                }
                existingKept.Add((kind, id, linkage));
            }

            // Match incoming receipt items to kept items:
            // 1) exact id or info.json linkage id, 2) normalized id, 3) 1-to-1 same-kind fallback
            // (handles DATxx.ssf over-vanilla mods and renamed files in GameBanana updates).
            var matchedPairs = new List<(OneClickItem Item, (OneClickKind Kind, string Id, string LinkageId) Target)>();
            var usedKept = new HashSet<int>();
            var unmatchedItems = new List<OneClickItem>();

            foreach (var item in receipt.Items)
            {
                var rawId = (item.InstalledId ?? item.Id ?? "").Trim();
                var rawNorm = NormalizeMatchKey(rawId);
                var hitIdx = -1;

                // Pass 1: exact match on kept id or kept info.json linkage id
                for (var i = 0; i < existingKept.Count; i++)
                {
                    if (usedKept.Contains(i) || existingKept[i].Kind != item.Kind)
                        continue;
                    if (string.Equals(existingKept[i].Id, rawId, StringComparison.OrdinalIgnoreCase)
                        || (!string.IsNullOrWhiteSpace(existingKept[i].LinkageId)
                            && string.Equals(existingKept[i].LinkageId, rawId, StringComparison.OrdinalIgnoreCase)))
                    {
                        hitIdx = i;
                        break;
                    }
                }

                // Pass 2: normalized match (e.g. "ssf2_spider_man" vs "ssf2 spider-man")
                if (hitIdx < 0 && rawNorm.Length > 0)
                {
                    for (var i = 0; i < existingKept.Count; i++)
                    {
                        if (usedKept.Contains(i) || existingKept[i].Kind != item.Kind)
                            continue;
                        if (string.Equals(NormalizeMatchKey(existingKept[i].Id), rawNorm, StringComparison.Ordinal)
                            || (!string.IsNullOrWhiteSpace(existingKept[i].LinkageId)
                                && string.Equals(NormalizeMatchKey(existingKept[i].LinkageId), rawNorm, StringComparison.Ordinal)))
                        {
                            hitIdx = i;
                            break;
                        }
                    }
                }

                if (hitIdx >= 0)
                {
                    usedKept.Add(hitIdx);
                    matchedPairs.Add((item, existingKept[hitIdx]));
                }
                else
                {
                    unmatchedItems.Add(item);
                }
            }

            // Pass 3: 1-to-1 same-kind fallback (e.g. DAT36.ssf classified as "captainfalcon"
            // updating a single kept Character "ssf2 spider-man" from the same GameBanana mod).
            foreach (var kindGroup in unmatchedItems.GroupBy(i => i.Kind))
            {
                var incomingOfKind = kindGroup.ToList();
                var remainingKeptIdx = Enumerable.Range(0, existingKept.Count)
                    .Where(i => !usedKept.Contains(i) && existingKept[i].Kind == kindGroup.Key)
                    .ToList();
                if (incomingOfKind.Count == 1 && remainingKeptIdx.Count == 1)
                {
                    var idx = remainingKeptIdx[0];
                    usedKept.Add(idx);
                    matchedPairs.Add((incomingOfKind[0], existingKept[idx]));
                    DebugLogger.Log(
                        $"[gbinstalls] inplace fallback-match mod={modId} kind={kindGroup.Key} incoming={incomingOfKind[0].Id} target={existingKept[idx].Id}");
                }
                else
                {
                    result.Skipped += incomingOfKind.Count;
                }
            }

            var chars = 0;
            var stages = 0;
            var songs = 0;
            CharacterCloneService? cloneService = null;
            JpexsCliService? jpexsService = null;

            foreach (var (item, target) in matchedPairs)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var targetId = target.Id;
                var dest = LiveSwfPath(shellRoot, target.Kind, targetId);
                if (target.Kind == OneClickKind.Stage && item.ExternalStageKind != null)
                {
                    if (string.IsNullOrWhiteSpace(dest))
                    {
                        result.Skipped++;
                        continue;
                    }
                    var sourceRoot = item.ExternalStageRoot ?? item.FullPath;
                    if (string.IsNullOrWhiteSpace(sourceRoot) || (!File.Exists(sourceRoot) && !Directory.Exists(sourceRoot)))
                    {
                        result.Skipped++;
                        continue;
                    }
                    var rawDisplay = !string.IsNullOrWhiteSpace(item.DisplayName)
                        ? item.DisplayName!.Trim()
                        : !string.IsNullOrWhiteSpace(item.OriginalName)
                            ? item.OriginalName!.Trim()
                            : targetId;
                    var work = ManagerTemp.NewJob("port-stage-update");
                    try
                    {
                        progress?.Report("Updating " + target.Kind + " " + targetId + "…");
                        var spec = item.ExternalStageKind switch
                        {
                            ExternalStageSourceKind.Crusade => CrusadeStageParser.Parse(sourceRoot, work, rawDisplay),
                            ExternalStageSourceKind.RivalsOfAether when sourceRoot.StartsWith("vanilla:", StringComparison.OrdinalIgnoreCase)
                                => RoaVanillaStageExtractor.ExtractStage(sourceRoot, work, rawDisplay),
                            ExternalStageSourceKind.RivalsOfAether => RoaStageParser.Parse(sourceRoot, work, rawDisplay, item.UseRoaAetherVariant),
                            _ => throw new NotSupportedException($"Unsupported external stage kind: {item.ExternalStageKind}")
                        };
                        var stageFolder = ExpansionInfo.FindFolderById(
                            ShellWorkspaceService.StageExpansionsDirectory(shellRoot), targetId);
                        var stageInfo = stageFolder != null ? ExpansionInfo.Load(stageFolder) : new JObject();
                        var linkageId = !string.IsNullOrWhiteSpace(target.LinkageId)
                            ? target.LinkageId
                            : stageInfo["id"]?.ToString()?.Trim();
                        if (string.IsNullOrWhiteSpace(linkageId))
                            linkageId = spec.SourceId;
                        var musicIds = await StageAudioImporter.ImportTracksAsync(
                            shellRoot, linkageId!, spec.MusicTracks, progress, cancellationToken).ConfigureAwait(false);
                        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                        await ExternalStageCompiler.CompileAsync(
                            shellRoot, spec, linkageId!, musicIds, dest, progress, cancellationToken).ConfigureAwait(false);
                    }
                    finally
                    {
                        try { Directory.Delete(work, true); } catch { }
                    }
                    result.Updated.Add((target.Kind, targetId));
                    stages++;
                    continue;
                }

                var source = item.Kind == OneClickKind.Alt
                    ? item.Files.FirstOrDefault(f =>
                        string.Equals(f.ResourceId, targetId, StringComparison.OrdinalIgnoreCase)).Path
                        ?? item.Files.FirstOrDefault().Path
                    : item.FullPath;
                if (string.IsNullOrWhiteSpace(dest) || string.IsNullOrWhiteSpace(source) || !File.Exists(source))
                {
                    result.Skipped++;
                    continue;
                }

                progress?.Report("Updating " + target.Kind + " " + targetId + "…");
                var bytes = SwfPackage.ToSwf(await File.ReadAllBytesAsync(source, cancellationToken));

                if (target.Kind == OneClickKind.Character)
                {
                    SwfApiScan.EnsureClean(bytes, Path.GetFileName(source));
                    var targetFolder = ExpansionInfo.FindFolderById(
                        ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot), targetId);
                    var infoObj = targetFolder != null ? ExpansionInfo.Load(targetFolder) : new JObject();
                    var isAltPack = CharacterAltsService.IsAltPack(infoObj);
                    var targetLinkage = !string.IsNullOrWhiteSpace(target.LinkageId)
                        ? target.LinkageId
                        : infoObj["id"]?.ToString()?.Trim() ?? "";
                    var displayName = infoObj["name"]?.ToString()?.Trim();
                    var (sourceLinkage, _) = CharacterCloneService.ReadImportIdentity(bytes);

                    if (!isAltPack
                        && !string.IsNullOrWhiteSpace(targetLinkage)
                        && CharacterCloneService.IsPlainLinkage(sourceLinkage)
                        && !targetLinkage.Equals(sourceLinkage, StringComparison.OrdinalIgnoreCase))
                    {
                        var work = Path.Combine(Path.GetTempPath(), "ssf2mm-char-update-" + Guid.NewGuid().ToString("N"));
                        Directory.CreateDirectory(work);
                        try
                        {
                            var prepared = Path.Combine(work, "prepared.swf");
                            await File.WriteAllBytesAsync(prepared, bytes, cancellationToken);
                            cloneService ??= new CharacterCloneService();
                            progress?.Report($"Renaming linkage {sourceLinkage} → {targetLinkage}…");
                            var cloned = await cloneService.CloneAsync(new CharacterCloneRequest
                            {
                                SourcePath = prepared,
                                OldName = sourceLinkage!,
                                NewName = targetLinkage,
                                OutputDirectory = work,
                                DisplayName = string.IsNullOrWhiteSpace(displayName) ? targetId : displayName
                            }, progress, cancellationToken);
                            bytes = await File.ReadAllBytesAsync(cloned.OutputSwfPath, cancellationToken);
                        }
                        finally
                        {
                            try { Directory.Delete(work, true); } catch { }
                        }
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    await File.WriteAllBytesAsync(dest, bytes, cancellationToken);
                    try { SwfBitmapSmoothing.DisableInFile(dest); } catch { /* optional */ }
                    try
                    {
                        jpexsService ??= new JpexsCliService();
                        await SwfNineBApiStub.ApplyInFileAsync(jpexsService, dest, cancellationToken, progress);
                    }
                    catch { /* optional */ }
                    try
                    {
                        await SwfNineBSsf2Event.ApplyInFileAsync(dest, cancellationToken: cancellationToken);
                    }
                    catch { /* optional */ }
                }
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    await File.WriteAllBytesAsync(dest, bytes, cancellationToken);
                    try { SwfBitmapSmoothing.DisableInFile(dest); } catch { /* optional */ }
                }

                result.Updated.Add((target.Kind, targetId));
                if (target.Kind == OneClickKind.Character) chars++;
                else if (target.Kind == OneClickKind.Stage) stages++;
                else if (target.Kind == OneClickKind.Song) songs++;
            }

            // Only advance fileId in gamebanana-installs.json when at least one item was actually updated.
            if (result.Updated.Count > 0)
            {
                var byKind = kept
                    .Where(k => GameBananaInstalls.ItemExists(shellRoot, k.Kind.ToString(), k.Id))
                    .Select(k => (k.Kind, k.Id))
                    .ToList();
                GameBananaInstalls.RecordKept(shellRoot, modId, modName,
                    new[] { (newFileId, (IReadOnlyList<(OneClickKind, string)>)byKind) });
            }
            DebugLogger.Log(
                $"[gbinstalls] inplace mod={modId} chars={chars} stages={stages} songs={songs} new=0 skip={result.Skipped}");
            return result;
        }

        /// <summary>Live expansion SWF (or SSF for full-alt characters) path for an installed id, or null.</summary>
        public static string? LiveSwfPath(string shellRoot, OneClickKind kind, string id)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || string.IsNullOrWhiteSpace(id))
                return null;
            static string? FindFolderMedia(string folder, string id)
            {
                var folderName = Path.GetFileName(folder);
                foreach (var ext in new[] { ".swf", ".ssf" })
                {
                    var named = Path.Combine(folder, folderName + ext);
                    if (File.Exists(named)) return named;
                    var byId = Path.Combine(folder, id + ext);
                    if (File.Exists(byId)) return byId;
                    var any = Directory.GetFiles(folder, "*" + ext).FirstOrDefault();
                    if (any != null) return any;
                }
                return null;
            }
            switch (kind)
            {
                case OneClickKind.Character:
                {
                    var folder = ExpansionInfo.FindFolderById(
                        ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot), id);
                    return folder == null ? null : FindFolderMedia(folder, id);
                }
                case OneClickKind.Stage:
                {
                    var folder = ExpansionInfo.FindFolderById(
                        ShellWorkspaceService.StageExpansionsDirectory(shellRoot), id);
                    return folder == null ? null : FindFolderMedia(folder, id);
                }
                case OneClickKind.Song:
                    return Path.Combine(shellRoot, "data", "sound", id + ".swf");
                case OneClickKind.Alt:
                {
                    var folder = Path.Combine(
                        ShellWorkspaceService.ExpansionsRoot(shellRoot),
                        id.Replace('/', Path.DirectorySeparatorChar));
                    return Directory.Exists(folder) ? FindFolderMedia(folder, id) : null;
                }
                default:
                    return null;
            }
        }

        public static async Task<IReadOnlyList<(OneClickKind Kind, string Id)>> InstallAsync(
            string shellRoot,
            OneClickReceipt receipt,
            IReadOnlyList<OneClickItem> chosen,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default,
            int gameBananaModId = 0,
            int gameBananaFileId = 0,
            string? modName = null,
            string? archiveId = null,
            string? creator = null,
            string? description = null,
            string? downloadUrl = null,
            string? youtubeId = null)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || !Directory.Exists(shellRoot))
                throw new DirectoryNotFoundException("SSF2 Shell build folder was not found.");
            var selected = (chosen ?? Array.Empty<OneClickItem>()).Where(i => i.Selected).ToList();
            if (selected.Count == 0)
                throw new InvalidOperationException("Nothing was selected.");
            var installed = new List<(OneClickKind Kind, string Id)>();
            var stamp = BuildStamp(modName, creator, description, downloadUrl, gameBananaModId, youtubeId, archiveId);

            if (selected.Any(i => i.Kind == OneClickKind.Pack))
            {
                var sandboxItems = selected
                    .Where(i => i.Kind == OneClickKind.Pack && SandboxFmcPackService.IsPackItemId(i.Id))
                    .ToList();
                if (sandboxItems.Count > 0)
                {
                    foreach (var packItem in sandboxItems)
                    {
                        var src = !string.IsNullOrWhiteSpace(packItem.FullPath) && (File.Exists(packItem.FullPath) || Directory.Exists(packItem.FullPath))
                            ? packItem.FullPath
                            : receipt.PackRoot ?? receipt.ExtractedRoot;
                        progress?.Report("Installing " + (packItem.DisplayName ?? packItem.Id) + "…");
                        var result = await SandboxFmcPackService.InstallAsync(
                            shellRoot, src, progress, cancellationToken);
                        packItem.InstalledId = packItem.Id;
                        installed.Add((OneClickKind.Pack, packItem.Id ?? "sandbox-pack"));
                        // Soft extract needs real expansion folders — pack row ids alone early-out.
                        foreach (var folder in result.PlacedCharacters)
                            installed.Add((OneClickKind.Character, folder));
                        foreach (var folder in result.PlacedStages)
                            installed.Add((OneClickKind.Stage, folder));
                        foreach (var folder in result.PlacedAlts)
                            installed.Add((OneClickKind.Alt, folder));
                        if (result.VanillaCharacterOptions.Count > 0)
                            receipt.VanillaCharacterOptions.AddRange(result.VanillaCharacterOptions);
                        DebugLogger.Log(
                            $"[oneclick] pack kind={result.Kind} chars={result.Characters} stages={result.Stages} " +
                            $"songs={result.Songs} skip={result.SkippedVanilla} ms={result.ElapsedMs} " +
                            $"soft_chars={result.PlacedCharacters.Count} soft_stages={result.PlacedStages.Count} " +
                            $"soft_alts={result.PlacedAlts.Count}");
                    }
                    GameBananaInstalls.Record(shellRoot, gameBananaModId, gameBananaFileId, modName, installed);
                    ArchiveInstalls.Record(shellRoot, archiveId ?? "", modName, installed);
                    return installed;
                }

                var root = receipt.PackRoot ?? receipt.ExtractedRoot;
                progress?.Report("Installing pack…");
                var placed = ModPackageService.DeployExtracted(shellRoot, root, includeSingleGenericMod: true);
                foreach (var pack in placed)
                {
                    StampInfo(pack.Dest, stamp);
                    var packId = Path.GetRelativePath(ShellWorkspaceService.ExpansionsRoot(shellRoot), pack.Dest);
                    foreach (var packItem in selected.Where(i => i.Kind == OneClickKind.Pack))
                        packItem.InstalledId = packId;
                    installed.Add((OneClickKind.Pack, packId));
                }
                GameBananaInstalls.Record(shellRoot, gameBananaModId, gameBananaFileId, modName, installed);
                ArchiveInstalls.Record(shellRoot, archiveId ?? "", modName, installed);
                DebugLogger.Log($"[oneclick] installed stages=0 characters=0 songs=0 packs={placed.Count}");
                await PaletteCacheWarmService.WarmInstalledAsync(shellRoot, placed, progress, cancellationToken);
                return installed;
            }

            var stageMusicPacks = selected.Where(i => i.Kind == OneClickKind.Song && i.IsStageMusicPack).ToList();
            var songs = selected.Where(i => i.Kind == OneClickKind.Song && !i.IsStageMusicPack).ToList();
            var stages = selected.Where(i => i.Kind == OneClickKind.Stage).ToList();
            var characters = selected.Where(i => i.Kind == OneClickKind.Character).ToList();
            var alts = selected.Where(i => i.Kind == OneClickKind.Alt).ToList();
            var costumes = selected.Where(i => i.Kind == OneClickKind.Costume).ToList();
            var buddies = selected.Where(i => i.Kind == OneClickKind.Buddy).ToList();
            var audioPacks = selected.Where(i => i.Kind == OneClickKind.AudioPack).ToList();

            foreach (var audioPack in audioPacks)
            {
                var idParts = (audioPack.Id ?? "").Split('/', 2);
                var category = idParts.Length == 2 && idParts[0].Equals("sfx", StringComparison.OrdinalIgnoreCase)
                    ? "sfx"
                    : "announcer";
                var packName = idParts.Length == 2 && !string.IsNullOrWhiteSpace(idParts[1])
                    ? idParts[1].Trim()
                    : (audioPack.OriginalName ?? "Custom");
                var safeName = string.Concat(packName.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)).Trim();
                if (string.IsNullOrWhiteSpace(safeName))
                    safeName = "Custom";
                var folder = Path.Combine(ShellWorkspaceService.ExpansionsRoot(shellRoot), category, safeName);
                Directory.CreateDirectory(folder);
                progress?.Report($"Installing {category} pack {packName}…");
                var srcFiles = audioPack.Files.Count > 0
                    ? audioPack.Files.Select(f => f.Path)
                    : (string.IsNullOrWhiteSpace(audioPack.FullPath) ? Enumerable.Empty<string>() : new[] { audioPack.FullPath });
                foreach (var src in srcFiles)
                {
                    if (string.IsNullOrWhiteSpace(src) || !File.Exists(src))
                        continue;
                    var ext = Path.GetExtension(src);
                    if (ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase) || ext.Equals(".swf", StringComparison.OrdinalIgnoreCase))
                    {
                        var destSwf = Path.Combine(folder, Path.GetFileNameWithoutExtension(src) + ".swf");
                        try
                        {
                            var swfBytes = SwfPackage.ToSwf(await File.ReadAllBytesAsync(src, cancellationToken).ConfigureAwait(false));
                            await File.WriteAllBytesAsync(destSwf, swfBytes, cancellationToken).ConfigureAwait(false);
                        }
                        catch
                        {
                            File.Copy(src, Path.Combine(folder, Path.GetFileName(src)), overwrite: true);
                        }
                    }
                    else
                    {
                        File.Copy(src, Path.Combine(folder, Path.GetFileName(src)), overwrite: true);
                    }
                }
                var info = ExpansionInfo.Load(folder);
                info["name"] = packName;
                info["category"] = category;
                if (gameBananaModId > 0)
                    info["gamebanana"] = gameBananaModId;
                ExpansionInfo.Save(folder, info);
                var installedRel = $"{category}/{safeName}";
                audioPack.InstalledId = installedRel;
                installed.Add((OneClickKind.AudioPack, installedRel));
                DebugLogger.Log($"[oneclick] audiopack category={category} name={safeName} files={audioPack.Files.Count}");
            }

            foreach (var buddyItem in buddies)
            {
                progress?.Report($"Installing buddy {buddyItem.DisplayName ?? buddyItem.Id}…");
                var info = new SSF2ModManager.Services.BuddyPorting.RoaWorkshopBuddyInfo
                {
                    WorkshopId = buddyItem.Id ?? "buddy",
                    FolderPath = buddyItem.FullPath,
                    Name = buddyItem.DisplayName ?? buddyItem.Id ?? "Buddy",
                    PreviewPath = buddyItem.PreviewPath
                };
                var buddyId = await SSF2ModManager.Services.BuddyPorting.RoaBuddyImporter
                    .ImportAsync(shellRoot, info, cancellationToken)
                    .ConfigureAwait(false);
                buddyItem.InstalledId = buddyId;
                installed.Add((OneClickKind.Buddy, buddyId));
            }

            foreach (var alt in alts)
            {
                var name = alt.DisplayName == null
                    ? CharacterAltsService.NameFromFolder(alt.OriginalName ?? "", alt.Id)
                    : string.IsNullOrWhiteSpace(alt.DisplayName) ? null : alt.DisplayName.Trim();
                progress?.Report($"Adding alt {name ?? alt.Id}…");
                // Owner character SWF only — multi-DAT folders must not UrlOverride other fighters.
                var source = alt.Files.FirstOrDefault(f =>
                    string.Equals(f.ResourceId, alt.Id, StringComparison.OrdinalIgnoreCase)).Path
                    ?? alt.Files.FirstOrDefault().Path;
                if (string.IsNullOrWhiteSpace(source) || !File.Exists(source))
                    throw new FileNotFoundException("Alt SWF missing for " + alt.Id);
                var folder = CharacterAltsService.Install(
                    shellRoot, gameBananaModId, alt.Id!, name,
                    new[] { (alt.Id!, source) }, alt.OriginalName);
                DebugLogger.Log($"[oneclick] alt kind=full id={alt.Id} folder={folder}");
                alt.InstalledId = folder;
                installed.Add((OneClickKind.Alt, folder));
            }

            var mappingsEdit = new MappingsEditService();
            JObject? mappings = null;
            try
            {
                mappings = await mappingsEdit.LoadDocumentAsync(shellRoot, exportIfMissing: false, cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[oneclick] mappings skip " + ex.Message);
            }

            var taken = TakenSongIds(shellRoot, mappings);
            var map = PlanSongIds(
                songs.Select(s => (s.Id ?? "", s.DisplayName ?? s.OriginalName)),
                taken);
            var rewritten = new Dictionary<OneClickItem, string>();
            var clone = new CharacterCloneService();
            try
            {
            foreach (var item in stages.Concat(characters))
            {
                if (item.ExternalStageKind != null || item.ExternalCharacterKind != null)
                    continue;
                var pairs = new List<(string From, string To)>();
                if (item.Kind == OneClickKind.Stage && map.Count > 0)
                {
                    var bytes = SwfPackage.ToSwf(await File.ReadAllBytesAsync(item.FullPath, cancellationToken));
                    pairs.AddRange(map.Where(kv => IndexOfAscii(bytes, kv.Key) >= 0).Select(kv => (kv.Key, kv.Value)));
                }
                // Character display names go through ImportIntoShellAsync(displayNameOverride).
                // Ident-rewriting them as I-pairs can collide Sound vs document (Error #2136).
                var rename = item.Kind == OneClickKind.Character ? null : NamePair(item);
                if (item.Kind == OneClickKind.Character
                    && NamePair(item) != null)
                    DebugLogger.Log(
                        $"[oneclick] rename skip Character id={item.Id} reason=display-via-import " +
                        $"stored={item.OriginalName} shown={item.DisplayName}");
                else if (rename != null)
                    pairs.Add(rename.Value);
                else if (item.Kind == OneClickKind.Character && !string.IsNullOrWhiteSpace(item.DisplayName)
                    && !item.DisplayName.Equals(item.OriginalName, StringComparison.Ordinal))
                    DebugLogger.Log($"[oneclick] rename skip {item.Kind} id={item.Id} reason=no-display-name-in-file stored={item.OriginalName}");
                if (pairs.Count == 0)
                    continue;
                progress?.Report(rename != null
                    ? $"Naming {item.Id} \"{rename.Value.To}\"…"
                    : "Pointing the stage at the imported songs…");
                var work = ManagerTemp.NewJob("rewrite");
                rewritten[item] = await clone.RewritePairsAsync(item.FullPath, work, pairs, cancellationToken);
                DebugLogger.Log($"[oneclick] rewrite {item.Kind} id={item.Id} pairs={pairs.Count} rename={(rename != null ? 1 : 0)}");
            }

            foreach (var song in songs)
            {
                var sourceId = song.Id ?? "";
                var id = sourceId;
                if (map.TryGetValue(sourceId, out var assigned))
                    id = assigned;
                progress?.Report("Importing song " + id + "…");
                await PlaceSongAsync(shellRoot, song.FullPath, id, sourceId, mappings, clone, cancellationToken);
                song.InstalledId = id;
                installed.Add((OneClickKind.Song, id));
            }

            var stageImport = new ShellStageCloneService();
            var named = 0;
            var externalStages = stages.Where(s => s.ExternalStageKind != null).ToList();
            if (externalStages.Count > 0)
            {
                await ExternalStageCompiler.PrewarmTemplateAsync(shellRoot, cancellationToken);
                var extGate = new object();
                using var extSem = new SemaphoreSlim(3, 3);
                var extTasks = externalStages.Select(async stage =>
                {
                    await extSem.WaitAsync(cancellationToken);
                    try
                    {
                        var portRes = await InstallExternalStageAsync(
                            shellRoot, stage, mappings, stamp, progress, cancellationToken, extGate);
                        lock (extGate)
                        {
                            foreach (var songId in portRes.MusicTrackIds)
                                installed.Add((OneClickKind.Song, songId));
                            if (portRes.NamedInMappings)
                                named++;
                            stage.InstalledId = portRes.FolderName;
                            installed.Add((OneClickKind.Stage, portRes.FolderName));
                        }
                    }
                    finally
                    {
                        extSem.Release();
                    }
                });
                await Task.WhenAll(extTasks);
            }

            foreach (var stage in stages)
            {
                if (stage.ExternalStageKind != null)
                    continue;
                progress?.Report("Importing stage " + (stage.Id ?? stage.RelativePath) + "…");
                var path = rewritten.TryGetValue(stage, out var swapped) ? swapped : stage.FullPath;
                var dest = await stageImport.ImportIntoShellAsync(
                    shellRoot, path, ShellStageCloneService.PreviewBesideSwf(stage.FullPath),
                    progress, cancellationToken, skipFla: true,
                    displayName: stage.DisplayName);
                // Listing thumbs stay out of stagepreview.png — soft extract captures the match camera.
                DebugLogger.Log($"[oneclick] preview stage={stage.Id} from=none");
                var folderName = Path.GetFileName(dest);
                var stageStamp = stamp;
                if (!string.IsNullOrWhiteSpace(stage.DisplayName))
                    stageStamp = CloneStamp(stamp, name: stage.DisplayName, displayName: stage.DisplayName);
                StampInfo(dest, stageStamp);
                var linkageId = ExpansionInfo.Load(dest)["id"]?.ToString();
                if (string.IsNullOrWhiteSpace(linkageId))
                    linkageId = ShellCharacterCloneService.ExpansionGameId(folderName);
                if (!string.IsNullOrWhiteSpace(stage.DisplayName) && mappings != null)
                {
                    NameStage(mappings, folderName, linkageId!, stage.DisplayName!, stage.FullPath);
                    named++;
                }
                ApplyStageClassicUniverse(shellRoot, dest, linkageId!, stage);
                stage.InstalledId = folderName;
                installed.Add((OneClickKind.Stage, folderName));
            }

            if (mappings != null && (songs.Count > 0 || named > 0))
            {
                await mappingsEdit.SaveDocumentAsync(shellRoot, mappings, cancellationToken);
                DebugLogger.Log($"[oneclick] map save songs={songs.Count} stages={named}");
            }

            var characterImport = new ShellCharacterCloneService();
            foreach (var character in characters)
            {
                if (character.ExternalCharacterKind != null)
                {
                    var charFolderName = await InstallExternalCharacterAsync(
                        shellRoot, character, mappings, stamp, progress, cancellationToken);
                    character.InstalledId = charFolderName;
                    installed.Add((OneClickKind.Character, charFolderName));
                    continue;
                }
                progress?.Report("Importing character " + (character.Id ?? character.RelativePath) + "…");
                string? forcedVanillaName = null;
                var vanillaMatch = CharacterAltIdentity.TryFindVanillaCharacter(shellRoot, character);
                if (vanillaMatch != null)
                {
                    character.SourceCharacterId = vanillaMatch.Value.Id;
                    if (character.HasExplicitName != true)
                    {
                        var vName = vanillaMatch.Value.DisplayName;
                        var modTitle = (modName ?? "").Trim();
                        var useVanillaName = string.IsNullOrWhiteSpace(modTitle)
                            || IsJunkDisplayName(modTitle)
                            || IsChangelogOrFileNote(modTitle)
                            || (!string.IsNullOrWhiteSpace(vName)
                                && Regex.IsMatch(modTitle, @"\b" + Regex.Escape(vName) + @"\b", RegexOptions.IgnoreCase));
                        if (useVanillaName && !string.IsNullOrWhiteSpace(vName))
                        {
                            character.DisplayName = vName;
                            forcedVanillaName = vName;
                        }
                    }
                }
                var installName = forcedVanillaName ?? CharacterInstallName(character, modName);
                if (IsHashFileLabel(character.DisplayName) || IsHashFileLabel(installName))
                    DebugLogger.Log($"[oneclick] rename skip Character id={character.Id} reason=hash-filename stored={character.DisplayName}");
                character.DisplayName = installName;
                var path = rewritten.TryGetValue(character, out var swapped) ? swapped : character.FullPath;
                var result = await characterImport.ImportIntoShellAsync(
                    shellRoot, path, progress, cancellationToken, skipFla: true, skipAssets: true,
                    displayNameOverride: character.DisplayName,
                    linkageOverride: character.LinkageOverride);
                var charStamp = stamp;
                if (!string.IsNullOrWhiteSpace(character.DisplayName))
                    charStamp = CloneStamp(stamp, name: character.DisplayName, displayName: character.DisplayName);
                var charFolder = result.ExpansionFolder;
                StampInfo(charFolder, charStamp);
                if (!string.IsNullOrWhiteSpace(character.SourceCharacterId))
                {
                    try
                    {
                        var srcInfo = ExpansionInfo.Load(charFolder);
                        srcInfo["sourceCharacter"] = character.SourceCharacterId;
                        ExpansionInfo.Save(charFolder, srcInfo);
                    }
                    catch { }
                    try
                    {
                        if (!string.IsNullOrWhiteSpace(character.FullPath) && File.Exists(character.FullPath))
                        {
                            var origDest = Path.Combine(
                                charFolder,
                                ".orig_" + character.SourceCharacterId + Path.GetExtension(character.FullPath));
                            File.Copy(character.FullPath, origDest, overwrite: true);
                        }
                    }
                    catch { }
                }
                charFolder = CharacterFolderNormalize.PlaceDownloaded(
                    charFolder, Path.GetDirectoryName(character.FullPath));
                if (!string.IsNullOrWhiteSpace(character.SidecarDirectory))
                {
                    var copied = BuilderImportService.CopyCharacterSidecars(
                        character.SidecarDirectory, charFolder);
                    if (copied > 0)
                        DebugLogger.Log($"[oneclick] sidecars id={character.Id} n={copied}");
                }
                ApplyCharacterClassicMode(shellRoot, charFolder, character);
                var charLinkage = ExpansionInfo.Load(charFolder)["id"]?.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(charLinkage))
                    QueueCssPendingCharacter(shellRoot, mappings, charLinkage!);
                character.InstalledId = Path.GetFileName(charFolder);
                installed.Add((OneClickKind.Character, character.InstalledId));
            }

            foreach (var costume in costumes)
            {
                progress?.Report("Attaching costumes for " + (costume.Id ?? costume.RelativePath) + "…");
                string? pack = null;
                // If this costume's source character (e.g. "megaman") was cloned/renamed in this batch
                // (e.g. InstalledId = "X"), target the newly installed folder while still reading
                // costume.Id ("megaman") from Misc.as.
                var matchedChar = characters.FirstOrDefault(c =>
                    !string.IsNullOrWhiteSpace(c.Id)
                    && c.Id.Equals(costume.Id, StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrWhiteSpace(c.InstalledId));
                if (matchedChar != null)
                {
                    var candidate = Path.Combine(
                        ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot),
                        matchedChar.InstalledId!);
                    if (Directory.Exists(candidate))
                        pack = candidate;
                }
                pack ??= FindCharacterPack(shellRoot, costume.Id, installed);
                if (pack == null)
                {
                    DebugLogger.Log($"[oneclick] costume skip id={costume.Id} reason=no-pack");
                    continue;
                }
                await PlaceCostumeAsync(pack, costume.FullPath, costume.Id!, progress, cancellationToken);
                costume.InstalledId = matchedChar?.InstalledId ?? costume.Id;
                installed.Add((OneClickKind.Costume, costume.InstalledId!));
            }

            }
            finally
            {
                foreach (var copy in rewritten.Values)
                {
                    try { Directory.Delete(Path.GetDirectoryName(copy)!, true); } catch { }
                }
            }
            foreach (var pack in stageMusicPacks)
            {
                var tracks = CrusadeStageParser.FindStandaloneMusicTracks(pack.FullPath, out var hint);
                if (tracks.Count == 0)
                    continue;
                var targetStageId = GameBananaInstalls.TryFindStageIdForMod(shellRoot, gameBananaModId);
                if (string.IsNullOrWhiteSpace(targetStageId))
                    targetStageId = TryFindInstalledStageIdByHint(shellRoot, pack.StageMusicStageHint ?? hint);
                if (string.IsNullOrWhiteSpace(targetStageId))
                    targetStageId = !string.IsNullOrWhiteSpace(pack.StageMusicStageHint ?? hint)
                        ? (pack.StageMusicStageHint ?? hint)!
                        : "uploaded";

                progress?.Report($"Adding {tracks.Count} music track(s) to stage {targetStageId}…");
                var importedIds = await StageAudioImporter.ImportTracksAsync(
                    shellRoot, targetStageId, tracks, progress, cancellationToken).ConfigureAwait(false);
                if (importedIds.Count > 0)
                    pack.InstalledId = importedIds[0];
                foreach (var tid in importedIds)
                    installed.Add((OneClickKind.Song, tid));
                DebugLogger.Log($"[oneclick] stage-music-pack mod={gameBananaModId} stage={targetStageId} imported={importedIds.Count}");
            }

            GameBananaInstalls.Record(shellRoot, gameBananaModId, gameBananaFileId, modName, installed);
            ArchiveInstalls.Record(shellRoot, archiveId ?? "", modName, installed);
            if (characters.Count > 0)
            {
                try { RosterScale.RosterIndexService.RebuildFromFolders(shellRoot); } catch { }
            }
            DebugLogger.Log(
                $"[oneclick] installed stages={stages.Count} characters={characters.Count} songs={songs.Count} " +
                $"alts={alts.Count} costumes={costumes.Count}");
            return installed;
        }

        private static string? TryFindInstalledStageIdByHint(string shellRoot, string? hint)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || string.IsNullOrWhiteSpace(hint))
                return null;
            var stagesDir = Path.Combine(shellRoot, "expansions", "stages");
            if (!Directory.Exists(stagesDir))
                return null;
            var cleanHint = MenuSlotService.SanitizeId(hint);
            foreach (var dir in Directory.GetDirectories(stagesDir))
            {
                var folderName = Path.GetFileName(dir);
                var infoPath = Path.Combine(dir, "info.json");
                string? infoId = null;
                if (File.Exists(infoPath))
                {
                    try
                    {
                        infoId = JObject.Parse(File.ReadAllText(infoPath))["id"]?.ToString()?.Trim();
                    }
                    catch { /* ignore */ }
                }
                if (string.Equals(folderName, hint, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(MenuSlotService.SanitizeId(folderName), cleanHint, StringComparison.OrdinalIgnoreCase)
                    || (!string.IsNullOrWhiteSpace(infoId) && (
                        string.Equals(infoId, hint, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(MenuSlotService.SanitizeId(infoId), cleanHint, StringComparison.OrdinalIgnoreCase))))
                {
                    return !string.IsNullOrWhiteSpace(infoId) ? infoId : folderName;
                }
            }
            return null;
        }

        private static async Task<string> InstallExternalCharacterAsync(
            string shellRoot,
            OneClickItem character,
            JObject? mappings,
            ExpansionInfo.Stamp? stamp,
            IProgress<string>? progress,
            CancellationToken cancellationToken)
        {
            var sourceRoot = character.ExternalCharacterRoot ?? character.FullPath;
            var rawDisplay = !string.IsNullOrWhiteSpace(character.DisplayName)
                ? character.DisplayName!.Trim()
                : !string.IsNullOrWhiteSpace(character.OriginalName)
                    ? character.OriginalName!.Trim()
                    : (character.Id ?? "Ported Fighter");

            var work = ManagerTemp.NewJob("port-char-parse");
            try
            {
                progress?.Report($"Parsing {rawDisplay}…");
                var spec = character.ExternalCharacterKind == ExternalCharacterSourceKind.RivalsOfAetherVanilla
                    || sourceRoot.StartsWith("vanilla:", StringComparison.OrdinalIgnoreCase)
                    ? RoaVanillaCharacterExtractor.ExtractCharacter(sourceRoot, work, rawDisplay)
                    : RoaCharacterParser.Parse(sourceRoot, work, rawDisplay);

                var folderName = CharacterCloneService.SanitizeExpansionFolderName(spec.DisplayName);
                var charsRoot = ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot);
                var existing = FindExistingRoaCharFolder(charsRoot, character.RoaWorkshopId);
                if (!string.IsNullOrWhiteSpace(existing))
                {
                    folderName = existing!;
                }
                else if (CharacterFolderNormalize.IsVanillaRosterId(ShellCharacterCloneService.ExpansionGameId(folderName)))
                {
                    folderName = CharacterCloneService.SanitizeExpansionFolderName(spec.DisplayName + " (RoA)");
                }

                var linkageId = ShellCharacterCloneService.ExpansionGameId(folderName);
                var destDir = await ExternalCharacterCompiler.CompileIntoExpansionAsync(
                    shellRoot, spec, folderName, linkageId, progress, cancellationToken).ConfigureAwait(false);

                if (stamp != null)
                {
                    var charStamp = CloneStamp(stamp, name: spec.DisplayName, displayName: spec.DisplayName);
                    StampInfo(destDir, charStamp);
                }

                // Queue character for automatic CSS placement on next CSS load
                QueueCssPendingCharacter(shellRoot, mappings, linkageId);
                return folderName;
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { }
            }
        }

        private static string? FindExistingRoaCharFolder(string charsRoot, string? roaWorkshopId)
        {
            if (string.IsNullOrWhiteSpace(roaWorkshopId) || !Directory.Exists(charsRoot))
                return null;
            foreach (var dir in Directory.GetDirectories(charsRoot))
            {
                var infoPath = Path.Combine(dir, "info.json");
                if (!File.Exists(infoPath)) continue;
                try
                {
                    var obj = JObject.Parse(File.ReadAllText(infoPath));
                    if (string.Equals(obj["roaWorkshopId"]?.ToString(), roaWorkshopId, StringComparison.OrdinalIgnoreCase))
                        return Path.GetFileName(dir);
                }
                catch { }
            }
            return null;
        }

        public static void QueueCssPendingCharacter(
            string shellRoot, JObject? mappings, string linkageId, string? oldIdToReplace = null)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || string.IsNullOrWhiteSpace(linkageId))
                return;
            try
            {
                var pendingPath = Path.Combine(ShellWorkspaceService.StateDirectory(shellRoot), "css-pending.json");
                Directory.CreateDirectory(Path.GetDirectoryName(pendingPath)!);
                var doc = File.Exists(pendingPath) ? JObject.Parse(File.ReadAllText(pendingPath)) : new JObject();
                var addArr = doc["add"] as JArray ?? new JArray();
                if (!addArr.Any(x => string.Equals(x?.ToString(), linkageId, StringComparison.Ordinal)))
                    addArr.Add(linkageId);
                doc["add"] = addArr;

                if (!string.IsNullOrWhiteSpace(oldIdToReplace) && !string.Equals(oldIdToReplace, linkageId, StringComparison.Ordinal))
                {
                    var renObj = doc["rename"] as JObject ?? new JObject();
                    renObj[oldIdToReplace!] = linkageId;
                    doc["rename"] = renObj;
                }
                File.WriteAllText(pendingPath, doc.ToString(Newtonsoft.Json.Formatting.Indented));
            }
            catch { }

            try
            {
                if (mappings?["character_select_screen"]?["rows"] is JArray mRows && mRows.Count > 0)
                {
                    var all = mRows.OfType<JArray>().SelectMany(r => r.Select(v => v?.ToString() ?? "")).ToHashSet(StringComparer.OrdinalIgnoreCase);
                    if (!all.Contains(linkageId) && mRows[^1] is JArray lastRow)
                        lastRow.Add(linkageId);
                }
            }
            catch { }
        }

        private static async Task<(string FolderName, bool NamedInMappings, List<string> MusicTrackIds)> InstallExternalStageAsync(
            string shellRoot,
            OneClickItem stage,
            JObject? mappings,
            ExpansionInfo.Stamp? stamp,
            IProgress<string>? progress,
            CancellationToken cancellationToken,
            object? syncGate = null)
        {
            var sourceRoot = stage.ExternalStageRoot ?? stage.FullPath;
            var rawDisplay = !string.IsNullOrWhiteSpace(stage.DisplayName)
                ? stage.DisplayName!.Trim()
                : !string.IsNullOrWhiteSpace(stage.OriginalName)
                    ? stage.OriginalName!.Trim()
                    : (stage.Id ?? "Ported Stage");

            var work = ManagerTemp.NewJob("port-stage-parse");
            try
            {
                progress?.Report($"Parsing {rawDisplay}…");
                var spec = stage.ExternalStageKind switch
                {
                    ExternalStageSourceKind.Crusade => CrusadeStageParser.Parse(sourceRoot, work, rawDisplay),
                    ExternalStageSourceKind.RivalsOfAether when sourceRoot.StartsWith("vanilla:", StringComparison.OrdinalIgnoreCase)
                        => RoaVanillaStageExtractor.ExtractStage(sourceRoot, work, rawDisplay),
                    ExternalStageSourceKind.RivalsOfAether => RoaStageParser.Parse(sourceRoot, work, rawDisplay, stage.UseRoaAetherVariant),
                    _ => throw new NotSupportedException($"Unsupported external stage kind: {stage.ExternalStageKind}")
                };

                var stagesRoot = ShellWorkspaceService.StageExpansionsDirectory(shellRoot);
                string? linkageId = null;
                string? folderName = null;
                string dest;
                var gate = syncGate ?? new object();
                lock (gate)
                {
                    if (!string.IsNullOrWhiteSpace(stage.RoaWorkshopId) && Directory.Exists(stagesRoot))
                    {
                        foreach (var existingDir in Directory.GetDirectories(stagesRoot))
                        {
                            var infoPath = Path.Combine(existingDir, "info.json");
                            if (!File.Exists(infoPath))
                                continue;
                            try
                            {
                                var existingInfo = JObject.Parse(File.ReadAllText(infoPath));
                                if (string.Equals(existingInfo["roaWorkshopId"]?.ToString(), stage.RoaWorkshopId, StringComparison.OrdinalIgnoreCase))
                                {
                                    var existingId = existingInfo["id"]?.ToString()?.Trim();
                                    if (!string.IsNullOrWhiteSpace(existingId) && CharacterCloneService.IsPlainLinkage(existingId))
                                    {
                                        linkageId = existingId;
                                        folderName = Path.GetFileName(existingDir);
                                        break;
                                    }
                                }
                            }
                            catch { }
                        }
                    }

                    if (linkageId != null && folderName != null)
                    {
                        dest = Path.Combine(stagesRoot, folderName);
                    }
                    else
                    {
                        var taken = ShellStageCloneService.TakenStageIds(shellRoot, mappings ?? new JObject());
                        (linkageId, folderName) = ShellStageCloneService.ResolveImportPlacement(
                            spec.DisplayName, spec.SourceId, taken);
                        dest = Path.Combine(stagesRoot, folderName);
                        while (Directory.Exists(dest))
                        {
                            taken.Add(linkageId);
                            (linkageId, folderName) = ShellStageCloneService.ResolveImportPlacement(
                                spec.DisplayName, spec.SourceId, taken);
                            dest = Path.Combine(stagesRoot, folderName);
                        }
                    }
                    Directory.CreateDirectory(dest);
                }

                var musicIds = await StageAudioImporter.ImportTracksAsync(
                    shellRoot, linkageId, spec.MusicTracks, progress, cancellationToken).ConfigureAwait(false);

                var swfDest = Path.Combine(dest, folderName + ".swf");
                await ExternalStageCompiler.CompileAsync(
                    shellRoot, spec, linkageId, musicIds, swfDest, progress, cancellationToken).ConfigureAwait(false);

                var previewDest = Path.Combine(dest, "stagepreview.png");
                var previewSrc = !string.IsNullOrWhiteSpace(stage.PreviewPath) && File.Exists(stage.PreviewPath)
                    ? stage.PreviewPath
                    : spec.PreviewImagePath;
                var hasStaticStageVisuals = spec.Ledges.Count > 0
                    || spec.SoftPlatformMasks.Count > 0
                    || spec.WorldSprites.Any(ws => ws.RoaLayerIndex != 7 && !ws.ManagedByGml);
                if (stage.ExternalStageKind == ExternalStageSourceKind.RivalsOfAether
                    && ((spec.WorldSprites.Any(ws => ws.RoaLayerIndex == 7) && hasStaticStageVisuals)
                        || string.IsNullOrWhiteSpace(previewSrc)
                        || !File.Exists(previewSrc)))
                {
                    StageImageProcessor.RenderStagePreviewPng(spec, previewDest);
                }
                else
                {
                    if (!string.IsNullOrWhiteSpace(previewSrc) && File.Exists(previewSrc))
                    {
                        try
                        {
                            using var bmp = new System.Drawing.Bitmap(previewSrc);
                            bmp.Save(previewDest, System.Drawing.Imaging.ImageFormat.Png);
                        }
                        catch
                        {
                            File.Copy(previewSrc, previewDest, overwrite: true);
                        }
                    }
                    else
                    {
                        StageImageProcessor.RenderStagePreviewPng(spec, previewDest);
                    }
                }

                var info = new JObject
                {
                    ["name"] = spec.DisplayName,
                    ["id"] = linkageId,
                    ["type"] = "Stage",
                    ["enabled"] = true,
                    ["portedFrom"] = stage.ExternalStageKind.ToString()
                };
                if (!string.IsNullOrWhiteSpace(spec.Author))
                    info["creator"] = spec.Author;
                if (!string.IsNullOrWhiteSpace(stage.RoaWorkshopId))
                    info["roaWorkshopId"] = stage.RoaWorkshopId;

                var portSourceId = !string.IsNullOrWhiteSpace(stage.RoaWorkshopId)
                    ? stage.RoaWorkshopId
                    : stamp?.GameBananaModId > 0
                        ? stamp.GameBananaModId.ToString(System.Globalization.CultureInfo.InvariantCulture)
                        : spec.SourceId;
                var portSourceUrl = !string.IsNullOrWhiteSpace(stage.RoaWorkshopId)
                    ? PortedContentService.SteamWorkshopUrl(stage.RoaWorkshopId)
                    : stamp?.GameBananaModId > 0
                        ? $"https://gamebanana.com/mods/{stamp.GameBananaModId}"
                        : stamp?.DownloadUrl;
                var portAuthor = !string.IsNullOrWhiteSpace(spec.Author) ? spec.Author : stamp?.Creator;
                PortedContentService.StampStagePort(
                    info,
                    stage.ExternalStageKind.Value,
                    portSourceId,
                    portSourceUrl,
                    portAuthor,
                    spec.DisplayName);

                await File.WriteAllTextAsync(
                    Path.Combine(dest, "info.json"),
                    info.ToString(Newtonsoft.Json.Formatting.Indented),
                    cancellationToken).ConfigureAwait(false);

                if (stamp != null)
                {
                    var stageStamp = CloneStamp(stamp, name: spec.DisplayName, displayName: spec.DisplayName);
                    StampInfo(dest, stageStamp);
                }

                var namedInMappings = false;
                if (mappings != null)
                {
                    lock (gate)
                    {
                        NameStage(mappings, folderName, linkageId, spec.DisplayName, swfDest);
                    }
                    namedInMappings = true;
                }
                ApplyStageClassicUniverse(shellRoot, dest, linkageId, stage);
                DebugLogger.Log($"[oneclick] ported stage kind={stage.ExternalStageKind} id={linkageId} folder={folderName} music={musicIds.Count}");
                return (folderName, namedInMappings, musicIds);
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { }
            }
        }

        private static string? FindCharacterPack(
            string shellRoot,
            string? characterId,
            IReadOnlyList<(OneClickKind Kind, string Id)> installed)
        {
            if (string.IsNullOrWhiteSpace(characterId))
                return null;
            foreach (var (kind, id) in installed)
            {
                if (kind != OneClickKind.Character)
                    continue;
                if (!id.Equals(characterId, StringComparison.OrdinalIgnoreCase)
                    && !ShellCharacterCloneService.ExpansionGameId(id)
                        .Equals(characterId, StringComparison.OrdinalIgnoreCase))
                    continue;
                var folder = Path.Combine(ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot), id);
                if (Directory.Exists(folder))
                    return folder;
            }
            var root = ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot);
            if (!Directory.Exists(root))
                return null;
            foreach (var dir in Directory.GetDirectories(root))
            {
                var folderName = Path.GetFileName(dir);
                var gameId = ShellCharacterCloneService.ExpansionGameId(folderName);
                if (folderName.Equals(characterId, StringComparison.OrdinalIgnoreCase)
                    || gameId.Equals(characterId, StringComparison.OrdinalIgnoreCase))
                    return dir;
                try
                {
                    var infoId = ExpansionInfo.Load(dir)["id"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(infoId)
                        && infoId.Equals(characterId, StringComparison.OrdinalIgnoreCase))
                        return dir;
                }
                catch { /* ignore */ }
            }
            return null;
        }

        /// <summary>Writes <c>costumes.json</c> on an expansion pack from a misc SWF, costume.as, json sidecar, or folder of costume json files.</summary>
        public static async Task PlaceCostumeAsync(
            string packDir,
            string sourcePath,
            string characterId,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            Directory.CreateDirectory(packDir);
            var dest = Path.Combine(packDir, "costumes.json");
            if (Directory.Exists(sourcePath))
            {
                var merged = new JArray();
                foreach (var jf in Directory.GetFiles(sourcePath, "*.json", SearchOption.TopDirectoryOnly)
                             .OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase))
                {
                    try
                    {
                        var tok = JToken.Parse(await File.ReadAllTextAsync(jf, cancellationToken));
                        if (tok is JArray arr)
                        {
                            foreach (var el in arr)
                                if (el is JObject) merged.Add(el);
                        }
                        else if (tok is JObject jo)
                        {
                            var nested = jo["costumes"] as JArray ?? jo["costume_data"] as JArray;
                            if (nested != null)
                            {
                                foreach (var el in nested)
                                    if (el is JObject) merged.Add(el);
                            }
                            else if (jo["paletteSwap"] != null || jo["colors"] != null || jo["type"] != null)
                            {
                                merged.Add(jo);
                            }
                        }
                    }
                    catch { }
                }
                if (merged.Count > 0)
                {
                    BuilderImportService.StripCostumeVaultLabels(merged);
                    await File.WriteAllTextAsync(dest, merged.ToString(Newtonsoft.Json.Formatting.Indented), Encoding.UTF8, cancellationToken);
                    progress?.Report($"Wrote costumes.json ({merged.Count} costumes) from folder.");
                    DebugLogger.Log($"[oneclick] costume place id={characterId} via=dir count={merged.Count}");
                }
                return;
            }
            var ext = Path.GetExtension(sourcePath);
            if (ext.Equals(".json", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var raw = await File.ReadAllTextAsync(sourcePath, cancellationToken);
                    var tok = JToken.Parse(raw);
                    if (tok is JObject jo && jo["costumes"] == null && jo["costume_data"] == null
                        && (jo["paletteSwap"] != null || jo["colors"] != null))
                    {
                        var arr = new JArray { jo };
                        BuilderImportService.StripCostumeVaultLabels(arr);
                        await File.WriteAllTextAsync(dest, arr.ToString(Newtonsoft.Json.Formatting.Indented), Encoding.UTF8, cancellationToken);
                    }
                    else
                    {
                        if (tok is JArray arr)
                            BuilderImportService.StripCostumeVaultLabels(arr);
                        else if (tok is JObject obj)
                            BuilderImportService.StripCostumeVaultLabels(obj["costumes"] as JArray ?? obj["costume_data"] as JArray);
                        await File.WriteAllTextAsync(dest, tok.ToString(Newtonsoft.Json.Formatting.Indented), Encoding.UTF8, cancellationToken);
                    }
                }
                catch
                {
                    File.Copy(sourcePath, dest, overwrite: true);
                }
                progress?.Report("Wrote costumes.json from sidecar.");
                DebugLogger.Log($"[oneclick] costume place id={characterId} via=json");
                return;
            }

            if (ext.Equals(".as", StringComparison.OrdinalIgnoreCase))
            {
                var srcDir = Path.GetDirectoryName(sourcePath);
                var metalPath = string.IsNullOrWhiteSpace(srcDir)
                    ? null
                    : new[] { Path.Combine(srcDir, "metal.as"), Path.Combine(srcDir, "!MetalPalette.as") }
                        .FirstOrDefault(File.Exists);
                var text = await File.ReadAllTextAsync(sourcePath, cancellationToken);
                var block = CharacterCloneService.ExtractCostumeBlock(text, characterId, characterId)
                    ?? text;
                var json = LivePackRuntimeService.CostumeBlockToJsonArray(block);
                if (json == "[]")
                    json = CharacterCloneService.ToCostumesJson(block, characterId);
                try
                {
                    var list = JArray.Parse(json);
                    BuilderImportService.StripCostumeVaultLabels(list);
                    JObject? metalObj = null;
                    if (!string.IsNullOrWhiteSpace(metalPath))
                    {
                        var mRaw = (await File.ReadAllTextAsync(metalPath, cancellationToken)).Trim();
                        if (mRaw.StartsWith("{", StringComparison.Ordinal))
                            metalObj = JObject.Parse(mRaw);
                    }
                    if (metalObj != null)
                    {
                        var wrapped = new JObject { ["costumes"] = list, ["metal"] = metalObj };
                        json = wrapped.ToString(Newtonsoft.Json.Formatting.Indented);
                    }
                    else
                    {
                        json = list.ToString(Newtonsoft.Json.Formatting.Indented);
                    }
                }
                catch { }
                await File.WriteAllTextAsync(dest, json, Encoding.UTF8, cancellationToken);
                progress?.Report("Wrote costumes.json from " + Path.GetFileName(sourcePath) + ".");
                DebugLogger.Log($"[oneclick] costume place id={characterId} via=as");
                return;
            }

            // Registered misc SWF/SSF (e.g. misc.swf, DAT67.ssf) — export Misc.as and pull the character block.
            var work = ManagerTemp.NewJob("costume");
            try
            {
                var jpexs = new JpexsCliService();
                var swf = SwfPackage.EnsurePlainSwf(sourcePath, work);
                try
                {
                    await jpexs.ExportScriptClassAsync("", swf, work, "Misc", cancellationToken);
                }
                catch { /* fall back to full script export if document class isn't named Misc */ }
                var miscAs = Directory.GetFiles(work, "Misc.as", SearchOption.AllDirectories).FirstOrDefault();
                if (miscAs == null)
                {
                    await jpexs.ExportAsync("", swf, work, "script", cancellationToken);
                    miscAs = Directory.GetFiles(work, "Misc.as", SearchOption.AllDirectories).FirstOrDefault()
                        ?? Directory.GetFiles(work, "*.as", SearchOption.AllDirectories)
                            .FirstOrDefault(f => Path.GetFileName(f).Contains("costume", StringComparison.OrdinalIgnoreCase)
                                || Path.GetFileName(f).Equals("Misc.as", StringComparison.OrdinalIgnoreCase));
                }
                if (miscAs == null)
                {
                    DebugLogger.Log($"[oneclick] costume skip id={characterId} reason=no-misc-as");
                    progress?.Report("No Misc.as in costume SWF — skipped.");
                    return;
                }
                var text = await File.ReadAllTextAsync(miscAs, cancellationToken);
                var block = CharacterCloneService.ExtractCostumeBlock(text, characterId, characterId);
                if (string.IsNullOrEmpty(block))
                    block = text;
                var json = LivePackRuntimeService.CostumeBlockToJsonArray(block);
                if (json == "[]")
                    json = CharacterCloneService.ToCostumesJson(block, characterId);
                await File.WriteAllTextAsync(dest, json, Encoding.UTF8, cancellationToken);
                progress?.Report("Wrote costumes.json from misc SWF.");
                DebugLogger.Log($"[oneclick] costume place id={characterId} via=misc-swf");
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { /* ignore */ }
            }
        }

        /// <summary>
        /// (stored name, confirmed name) for a character whose file stores a display name the user changed.
        /// Stages are named through mappings (<see cref="NameStage"/>). A stored name equal to the id is the
        /// linkage, and rewriting it would rename the id.
        /// </summary>
        public static (string From, string To)? NamePair(OneClickItem item)
        {
            if (item.Kind != OneClickKind.Character)
                return null;
            var from = item.OriginalName?.Trim();
            var to = item.DisplayName?.Trim();
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to) || from.Equals(to, StringComparison.Ordinal))
                return null;
            if (!string.IsNullOrEmpty(item.Id) && from.Equals(item.Id, StringComparison.Ordinal))
                return null;
            return (from, to);
        }

        /// <summary>
        /// Sets <c>stage[linkageId].name</c>, which <c>StageSelectMenu.displayName</c> reads before it falls back to the id.
        /// A new entry points at <c>expansions/stages/&lt;folder&gt;/&lt;folder&gt;.swf</c> (SWF matches folder name).
        /// </summary>
        public static void NameStage(
            JObject mappings,
            string folderName,
            string linkageId,
            string name,
            string? sourceFile = null)
        {
            folderName = (folderName ?? "").Trim();
            linkageId = (linkageId ?? "").Trim();
            if (string.IsNullOrWhiteSpace(linkageId))
                linkageId = folderName;
            var existing = (mappings["stage"] as JObject)?[linkageId] as JObject;
            if (existing != null)
            {
                var current = existing["name"]?.ToString() ?? "";
                var incoming = (name ?? "").Trim();
                var keepDisplay = incoming.Equals(linkageId, StringComparison.OrdinalIgnoreCase)
                    && current.Length > 0
                    && !current.Equals(linkageId, StringComparison.OrdinalIgnoreCase);
                if (!keepDisplay && incoming.Length > 0)
                    existing["name"] = incoming;
                DebugLogger.Log($"[oneclick] stage name id={linkageId} entry=existing");
                return;
            }
            string? guid = null;
            if (!string.IsNullOrWhiteSpace(sourceFile) && File.Exists(sourceFile))
            {
                try { guid = SwfPackage.RegisterCalls(File.ReadAllBytes(sourceFile)).FirstOrDefault(r => r.Key == "guid").Value; }
                catch { }
            }
            var folder = string.IsNullOrWhiteSpace(folderName) ? linkageId : folderName;
            MappingsEditService.UpsertEntry(
                mappings, "stage", linkageId,
                $"expansions/stages/{folder}/{folder}.swf", name: name, guid: guid);
            DebugLogger.Log($"[oneclick] stage name id={linkageId} folder={folder} entry=new guid={(guid != null ? 1 : 0)}");
        }

        /// <summary>
        /// Put a stock stage row back to <c>&lt;id&gt;.swf</c> when a pack path was saved on it.
        /// </summary>
        public static void RestoreStockStageFile(JObject mappings, string id, string? displayName = null)
        {
            id = (id ?? "").Trim();
            var row = (mappings["stage"] as JObject)?[id] as JObject;
            if (row == null)
                return;
            var file = (row["file"]?.ToString() ?? "").Replace('\\', '/');
            if (file.StartsWith("expansions/stages/", StringComparison.OrdinalIgnoreCase))
            {
                row["file"] = id + ".swf";
                DebugLogger.Log($"[oneclick] stage stock restore id={id} file={id}.swf");
            }
            if (UseStageDisplayName(row["name"]?.ToString(), id, displayName))
            {
                row["name"] = displayName;
                DebugLogger.Log($"[oneclick] stage name id={id} name={displayName}");
            }
        }

        /// <summary>
        /// True when <paramref name="incoming"/> is the display name for this id
        /// and the saved name is missing or still the linkage.
        /// </summary>
        public static bool UseStageDisplayName(string? current, string id, string? incoming)
        {
            id = (id ?? "").Trim();
            incoming = (incoming ?? "").Trim();
            if (incoming.Length == 0 || id.Length == 0)
                return false;
            if (incoming.Equals(id, StringComparison.Ordinal))
                return false;
            var alnum = new string(incoming.Where(char.IsLetterOrDigit).ToArray());
            if (!alnum.Equals(id, StringComparison.OrdinalIgnoreCase))
                return false;
            current = (current ?? "").Trim();
            return current.Length == 0 || current.Equals(id, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Legacy overload: folder and linkage are the same id.</summary>
        public static void NameStage(JObject mappings, string stageId, string name, string? sourceFile = null) =>
            NameStage(mappings, stageId, stageId, name, sourceFile);

        static void ApplyCharacterClassicMode(string shellRoot, string folder, OneClickItem character)
        {
            var series = character.ClassicSeries;
            if (string.Equals(series, ClassicUniverses.NewKey, StringComparison.Ordinal)
                || (!string.IsNullOrWhiteSpace(character.ClassicUniverseNewName)
                    && (string.IsNullOrWhiteSpace(series) || series == ClassicUniverses.NewKey)))
            {
                series = ClassicUniverses.Upsert(
                    shellRoot, null, character.ClassicUniverseNewName ?? "Universe",
                    Array.Empty<string>());
            }
            if (string.IsNullOrWhiteSpace(series))
                return;
            var partners = character.ClassicPartners;
            ClassicUniverses.WriteCharacterClassicMode(folder, series!, partners);
            DebugLogger.Log($"[oneclick] classic char={Path.GetFileName(folder)} series={series} partners={(partners?.Count ?? 0)}");
        }

        static void ApplyStageClassicUniverse(string shellRoot, string folder, string stageId, OneClickItem stage)
        {
            var key = stage.ClassicSeries;
            if (string.Equals(key, ClassicUniverses.NewKey, StringComparison.Ordinal)
                || (!string.IsNullOrWhiteSpace(stage.ClassicUniverseNewName)
                    && (string.IsNullOrWhiteSpace(key) || key == ClassicUniverses.NewKey)))
            {
                key = ClassicUniverses.Upsert(
                    shellRoot, null, stage.ClassicUniverseNewName ?? stage.DisplayName ?? stageId,
                    new[] { stageId });
            }
            else if (!string.IsNullOrWhiteSpace(key))
            {
                ClassicUniverses.AppendStage(shellRoot, key!, stageId);
            }
            if (string.IsNullOrWhiteSpace(key))
                return;
            ClassicUniverses.WriteStageClassicUniverse(folder, key!);
            DebugLogger.Log($"[oneclick] classic stage={stageId} universe={key}");
        }

        /// <summary>Fills blank info.json fields (hash, creator, download, gamebanana). Shipped values win.</summary>
        public static void StampInfo(string? folder, ExpansionInfo.Stamp? stamp)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                return;
            try
            {
                ExpansionInfo.FillMissing(folder, stamp);
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[oneclick] info stamp skip " + ex.Message);
            }
        }

        /// <summary>Adds <c>"gamebanana": modId</c> to the folder's info.json when that key is empty.</summary>
        public static void StampGameBananaId(string? folder, int modId)
        {
            if (modId <= 0)
                return;
            StampInfo(folder, new ExpansionInfo.Stamp { GameBananaModId = modId });
        }

        public static ExpansionInfo.Stamp BuildStamp(
            string? modName,
            string? creator,
            string? description,
            string? downloadUrl,
            int gameBananaModId,
            string? youtubeId,
            string? archiveId)
        {
            var download = downloadUrl;
            if (string.IsNullOrWhiteSpace(download) && gameBananaModId > 0)
                download = "https://gamebanana.com/mods/" + gameBananaModId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var yt = youtubeId;
            if (string.IsNullOrWhiteSpace(yt) && !string.IsNullOrWhiteSpace(archiveId))
                yt = archiveId.Trim();
            return new ExpansionInfo.Stamp
            {
                Name = modName,
                Creator = creator,
                Description = TruncateDescription(description),
                DownloadUrl = download,
                GameBananaModId = gameBananaModId,
                YoutubeId = yt
            };
        }

        private static ExpansionInfo.Stamp CloneStamp(
            ExpansionInfo.Stamp stamp, string? name = null, string? displayName = null) =>
            new()
            {
                Name = name ?? stamp.Name,
                Creator = stamp.Creator,
                Description = stamp.Description,
                DownloadUrl = stamp.DownloadUrl,
                GameBananaModId = stamp.GameBananaModId,
                YoutubeId = stamp.YoutubeId,
                DisplayName = displayName ?? stamp.DisplayName,
                LinkageId = stamp.LinkageId,
                SeriesIcon = stamp.SeriesIcon
            };

        public static string TruncateDescription(string? text, int max = 2000)
        {
            if (string.IsNullOrWhiteSpace(text))
                return "";
            var t = text.Trim();
            if (t.Length <= max)
                return t;
            return t[..max].TrimEnd() + "…";
        }

        private static async Task PlaceSongAsync(
            string shellRoot,
            string sourcePath,
            string trackId,
            string sourceId,
            JObject? mappings,
            CharacterCloneService clone,
            CancellationToken cancellationToken)
        {
            var sound = Path.Combine(shellRoot, "data", "sound");
            Directory.CreateDirectory(sound);
            var dest = Path.Combine(sound, trackId + ".swf");
            if (File.Exists(dest)
                && !dest.Equals(Path.GetFullPath(sourcePath), StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Song id '{trackId}' already exists under data/sound. Remap before placing.");
            }

            var placePath = sourcePath;
            if (!string.IsNullOrWhiteSpace(sourceId)
                && !sourceId.Equals(trackId, StringComparison.OrdinalIgnoreCase))
            {
                var work = ManagerTemp.NewJob("songrewrite");
                placePath = await clone.RewritePairsAsync(
                    sourcePath, work, new[] { (sourceId, trackId) }, cancellationToken);
                DebugLogger.Log($"[oneclick] rewrite Song id={sourceId} to={trackId}");
            }

            var bytes = SwfPackage.ToSwf(await File.ReadAllBytesAsync(placePath, cancellationToken));
            await File.WriteAllBytesAsync(dest, bytes, cancellationToken);

            var display = trackId;
            if (SwfQuickScan.TryReadMusicMeta(placePath, out var songName, out _, out _)
                && !string.IsNullOrWhiteSpace(songName))
                display = songName.Trim();

            if (mappings != null)
            {
                var guid = ReadSongGuid(bytes) ?? MappingsEditService.AllocateUniqueGuid(mappings);
                MappingsEditService.UpsertEntry(mappings, "music", trackId, trackId + ".swf", name: display, guid: guid);
            }

            try
            {
                ContentPackService.EnsureRoot(shellRoot);
                var index = ContentPackService.LoadIndex(shellRoot);
                ContentPackService.RegisterMusicPack(index, trackId);
                ContentPackService.SaveIndex(shellRoot, index);
                ContentPackService.SavePack(shellRoot, new ContentPackInfo
                {
                    PackId = trackId,
                    Type = ContentPackType.Music,
                    Name = display,
                    Guid = mappings?["music"]?[trackId]?["guid"]?.ToString() ?? Guid.NewGuid().ToString(),
                    Slot = -1,
                    PlayableId = trackId,
                    ContentRelativePath = trackId + ".swf"
                });
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[oneclick] song pack skip " + ex.Message);
            }
        }

        private static HashSet<string> TakenSongIds(string shellRoot, JObject? mappings = null)
        {
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var sound = Path.Combine(shellRoot, "data", "sound");
            if (Directory.Exists(sound))
            {
                foreach (var file in Directory.GetFiles(sound))
                {
                    var name = Path.GetFileNameWithoutExtension(file);
                    if (IsSongLinkage(name))
                        taken.Add(name);
                }
            }
            if (mappings?["music"] is JObject music)
            {
                foreach (var prop in music.Properties())
                {
                    var id = prop.Name?.Trim() ?? "";
                    if (IsSongLinkage(id))
                        taken.Add(id);
                }
            }
            return taken;
        }

        private static void PreferOwnSlot(List<OneClickItem> items)
        {
            var stages = items.Where(i => i.Kind == OneClickKind.Stage).ToList();
            var own = stages.Where(s => IsOwnSlot(s.RelativePath)).ToList();
            var over = stages.Where(s => IsOverSlot(s.RelativePath)).ToList();
            if (own.Count == 0 || over.Count == 0)
                return;
            foreach (var item in over)
            {
                item.Selected = false;
                item.Note = "Replaces a built-in stage";
            }
            foreach (var item in own)
                item.Note = string.IsNullOrWhiteSpace(item.Note) ? "Adds a new stage" : item.Note;
        }

        /// <summary>When any stage is selected, companion songs stay selected with it.</summary>
        public static void PreferCompanionSongs(IReadOnlyList<OneClickItem> items)
        {
            if (items == null || items.Count == 0)
                return;
            var stageOn = items.Any(i => i.Kind == OneClickKind.Stage && i.Selected);
            if (!stageOn)
                return;
            foreach (var song in items.Where(i => i.Kind == OneClickKind.Song))
                song.Selected = true;
        }

        /// <summary>Classify a single SWF/SSF the same way install-folder / 1-Click does.</summary>
        public static OneClickItem? TryClassifySwf(string path) =>
            ClassifyFile(path, Path.GetFileName(path));

        private static OneClickItem? ClassifyFile(string path, string relative)
        {
            byte[] raw;
            try { raw = File.ReadAllBytes(path); }
            catch { return null; }
            byte[] swf;
            try { swf = SwfPackage.ToSwf(raw); }
            catch { return null; }

            var document = SwfPackage.DocumentClass(raw);
            var flaRoot = SwfPackage.TimelineFlaRoot(document);
            if (SwfPackage.IsTimelineDocument(document) && SwfPackage.IsIgnoredTimelineRoot(flaRoot))
                return null;

            var registers = SwfPackage.RegisterCalls(swf);
            if (registers.Count > 0)
            {
                if (document != null && !SwfPackage.IsBetaDocument(document) && !SwfPackage.IsTimelineDocument(document))
                    return null;
                if (registers.Any(r => r.Key == "mode"))
                    return null;
                var id = registers.FirstOrDefault(r => r.Key == "id").Value;
                if (IsEngineNonPlayableId(id))
                    return null;
                // Beta: register("stage") / register("music") / register("characters") / register("misc") + register("id").
                var kind = registers.Any(r => r.Key == "stage") ? OneClickKind.Stage
                    : registers.Any(r => r.Key == "music") ? OneClickKind.Song
                    : registers.Any(r => r.Key == "misc") ? OneClickKind.Costume
                    : registers.Any(r => r.Key == "characters") || SwfPackage.IsCharacter(swf)
                        ? OneClickKind.Character
                    : (OneClickKind?)null;
                if (kind == null || string.IsNullOrWhiteSpace(id))
                    return null;
                // register("id","misc") alone is not a character id — need a sibling fighter or skip.
                if (kind == OneClickKind.Costume
                    && id.Equals("misc", StringComparison.OrdinalIgnoreCase))
                    return null;
                var origName = kind == OneClickKind.Costume
                    ? null
                    : DecodeStoredDisplayName(StoredName(kind.Value, swf));
                return new OneClickItem
                {
                    Kind = kind.Value, RelativePath = relative, FullPath = path, Id = id, Selected = true,
                    OriginalName = origName,
                    HasExplicitName = kind == OneClickKind.Stage
                        ? (!string.IsNullOrWhiteSpace(origName) && !NeedsNaming(origName, id))
                        : null,
                    Note = kind == OneClickKind.Costume ? "Costumes for " + id : ""
                };
            }

            // 0.9b fighter: {id}_fla.MainTimeline + getChar1 (Knuckles DAT100).
            var ascii = Encoding.ASCII.GetString(swf);
            var nineBFighter = SwfPackage.IsTimelineDocument(document)
                && ascii.Contains("getChar1", StringComparison.Ordinal)
                && !string.IsNullOrWhiteSpace(flaRoot);
            if (nineBFighter)
            {
                var (linkage, shown) = CharacterCloneService.ReadImportIdentity(swf);
                var id = !string.IsNullOrWhiteSpace(flaRoot) ? flaRoot : linkage;
                return new OneClickItem
                {
                    Kind = OneClickKind.Character,
                    RelativePath = relative,
                    FullPath = path,
                    Id = id,
                    Selected = true,
                    OriginalName = DecodeStoredDisplayName(shown)
                };
            }

            var (stageId, stageName) = ShellStageCloneService.ReadStageImportIdentity(swf);
            var stageClip = HasStageClip(swf);
            var nineBStage = SwfPackage.IsTimelineDocument(document)
                && (ascii.Contains("cameraParameters", StringComparison.Ordinal)
                    || ascii.Contains("stageMusic", StringComparison.Ordinal)
                    || stageClip);
            if (SwfPackage.IsStage(swf) || (stageClip && !SwfPackage.IsTimelineDocument(document)) || nineBStage)
            {
                var id = stageId;
                if (string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(flaRoot))
                    id = flaRoot;
                var origStageName = DecodeStoredDisplayName(stageName);
                return new OneClickItem
                {
                    Kind = OneClickKind.Stage,
                    RelativePath = relative,
                    FullPath = path,
                    Id = id,
                    Selected = true,
                    OriginalName = origStageName,
                    HasExplicitName = !string.IsNullOrWhiteSpace(origStageName) && !NeedsNaming(origStageName, id)
                };
            }

            if (SwfPackage.IsCharacter(swf) && (SwfPackage.IsBetaDocument(document) || document == null))
            {
                var (linkage, shown) = CharacterCloneService.ReadImportIdentity(swf);
                return new OneClickItem
                {
                    Kind = OneClickKind.Character,
                    RelativePath = relative,
                    FullPath = path,
                    Id = linkage,
                    Selected = true,
                    OriginalName = DecodeStoredDisplayName(shown)
                };
            }

            if (SwfPackage.IsBetaDocument(document) || Path.GetFileName(path).StartsWith("bgm_", StringComparison.OrdinalIgnoreCase))
            {
                var songId = SongId(path, swf);
                if (songId != null)
                {
                    string? songName = null;
                    if (SwfQuickScan.TryReadMusicMeta(path, out var metaName, out _, out _)
                        && !string.IsNullOrWhiteSpace(metaName))
                        songName = DecodeStoredDisplayName(metaName);
                    return new OneClickItem
                    {
                        Kind = OneClickKind.Song,
                        RelativePath = relative,
                        FullPath = path,
                        Id = songId,
                        Selected = true,
                        OriginalName = songName,
                        DisplayName = songName
                    };
                }
            }

            return null;
        }

        private static string? StoredName(OneClickKind kind, byte[] swf)
        {
            try
            {
                return kind switch
                {
                    OneClickKind.Stage => ShellStageCloneService.ReadStageImportIdentity(swf).DisplayName,
                    OneClickKind.Character => CharacterCloneService.ReadImportIdentity(swf).Item2,
                    _ => null
                };
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// GameBanana / SWF labels sometimes keep URL encoding (<c>Captain%20Chris</c>).
        /// </summary>
        public static string DecodeDisplayLabel(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "";
            var trimmed = name.Trim();
            try
            {
                return Uri.UnescapeDataString(trimmed);
            }
            catch (UriFormatException)
            {
                return trimmed;
            }
        }

        private static string? DecodeStoredDisplayName(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;
            var decoded = DecodeDisplayLabel(name);
            return string.IsNullOrWhiteSpace(decoded) ? null : decoded;
        }

        /// <summary>
        /// The name box's start value. One stage or one character in the download takes a short GameBanana
        /// mod name; a YouTube Archive listing title is cleaned or replaced by the SWF label.
        /// Otherwise the name the file stores; a song prefers id3 <c>songName</c>.
        /// </summary>
        /// <summary>
        /// Label for a queued GameBanana file. A download filename like <c>riku_f0240_17e72</c>
        /// is not a character name; the mod title is.
        /// </summary>
        public static string DownloadJobLabel(string? modName, string? fileDescription, string? fileName)
        {
            if (!string.IsNullOrWhiteSpace(fileDescription)
                && !IsHashFileLabel(fileDescription)
                && !IsJunkDisplayName(fileDescription)
                && !IsChangelogOrFileNote(fileDescription))
                return ChipLabel(fileDescription.Trim().TrimEnd('!'));
            var leaf = Path.GetFileNameWithoutExtension(fileName ?? "");
            if (!string.IsNullOrWhiteSpace(leaf)
                && !IsHashFileLabel(leaf)
                && !IsJunkDisplayName(leaf)
                && !IsChangelogOrFileNote(leaf))
                return ChipLabel(leaf.Replace('_', ' ').Trim());
            return ChipLabel(modName);
        }

        /// <summary>True for <c>riku f0240 17e72</c> / <c>riku_f0240_17e72</c>.</summary>
        public static bool IsHashFileLabel(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;
            var parts = name.Replace('_', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2)
                return false;
            var hex = 0;
            foreach (var part in parts)
            {
                if (part.Length >= 4 && part.All(Uri.IsHexDigit))
                    hex++;
            }
            return hex >= 1 && hex >= parts.Length - 1;
        }

        /// <summary>Drops a trailing version such as <c>(v0.9b)</c>.</summary>
        public static string ChipLabel(string? name)
        {
            var t = DecodeDisplayLabel(name);
            if (string.IsNullOrWhiteSpace(t))
                return "";
            t = System.Text.RegularExpressions.Regex.Replace(
                t,
                @"\s*\((?:v|ver|version)?\s*\d[^)]*\)\s*$",
                "",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase).Trim();
            return t;
        }

        /// <summary>
        /// Name stored for a downloaded character. A hash filename and the linkage id are not it.
        /// </summary>
        public static string CharacterInstallName(OneClickItem item, string? modName)
        {
            var shown = ChipLabel(item.DisplayName);
            var fromFile = ChipLabel(item.OriginalName);
            var fromMod = ChipLabel(modName);
            if (!string.IsNullOrWhiteSpace(item.SourceCharacterId)
                && !string.IsNullOrWhiteSpace(shown)
                && shown.Equals(item.SourceCharacterId, StringComparison.OrdinalIgnoreCase)
                && !shown.Equals(shown.ToLowerInvariant(), StringComparison.Ordinal))
                return shown;
            if (IsUsableCharacterName(shown, item.Id))
                return shown;
            if (IsUsableCharacterName(fromFile, item.Id))
                return fromFile;
            if (IsUsableCharacterName(fromMod, item.Id))
                return fromMod;
            if (!string.IsNullOrWhiteSpace(fromFile) && !IsHashFileLabel(fromFile))
                return fromFile;
            if (!string.IsNullOrWhiteSpace(item.Id) && !IsHashFileLabel(item.Id))
                return item.Id!;
            return shown;
        }

        private static bool IsUsableCharacterName(string? name, string? id)
        {
            if (string.IsNullOrWhiteSpace(name) || IsHashFileLabel(name))
                return false;
            if (!string.IsNullOrWhiteSpace(id) && name.Equals(id, StringComparison.OrdinalIgnoreCase))
                return false;
            return true;
        }

        private static readonly string[] JunkNameSubstrings =
        {
            "extract inside", "extract into", "extract here", "extract to", "put in data", "put inside",
            "copy to data", "copy inside", "drag into", "drop in data", "place in data",
            "inside the data", "data folder"
        };

        private static readonly HashSet<string> JunkNameExact = new(StringComparer.OrdinalIgnoreCase)
        {
            "data", "character", "characters", "stage", "stages", "mod", "mods",
            "file", "files", "ssf2", "new folder", "folder", "release", "download",
            "archive", "pack", "content", "expansions", "expansion", "misc"
        };

        private static readonly string[] ChangelogPrefixPhrases =
        {
            "fix ", "fix:", "fixed ", "fixes ", "bugfix", "bug fix", "hotfix",
            "patch ", "update ", "updated ", "reupload", "re upload", "changelog",
            "made ", "added ", "changed ", "removed ", "reworked ", "nerfed ", "buffed ",
            "v0.", "v1.", "v2.", "version "
        };

        private static readonly string[] ChangelogContainsPhrases =
        {
            "fix for ", "bug fix", "hotfix", "for custom palettes", "custom palettes fix"
        };

        /// <summary>True when a GameBanana file description or filename looks like a changelog note rather than a mod/character name.</summary>
        public static bool IsChangelogOrFileNote(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;
            var norm = Regex.Replace(name.Trim().Replace('_', ' ').Replace('-', ' '), @"\s+", " ");
            foreach (var prefix in ChangelogPrefixPhrases)
            {
                if (norm.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            foreach (var sub in ChangelogContainsPhrases)
            {
                if (norm.Contains(sub, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>True when an archive/folder name is generic installation instructions rather than a character name.</summary>
        public static bool IsJunkDisplayName(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return true;
            var trimmed = name.Trim();
            // GameBanana auto-appended 5-hex hash suffixes on archive names (e.g. standalone_version_7da86).
            if (Regex.IsMatch(trimmed, @"_[0-9a-f]{5}$", RegexOptions.IgnoreCase))
                return true;
            var norm = Regex.Replace(trimmed.Replace('_', ' ').Replace('-', ' '), @"\s+", " ");
            if (JunkNameExact.Contains(norm)
                || norm.Equals("standalone", StringComparison.OrdinalIgnoreCase)
                || norm.Equals("standalone version", StringComparison.OrdinalIgnoreCase))
                return true;
            foreach (var sub in JunkNameSubstrings)
            {
                if (norm.Contains(sub, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public static string DefaultDisplayName(OneClickReceipt receipt, OneClickItem item, string? modName)
        {
            if (item.Kind == OneClickKind.Song)
            {
                if (!string.IsNullOrWhiteSpace(item.DisplayName))
                    return item.DisplayName!.Trim();
                if (!string.IsNullOrWhiteSpace(item.OriginalName))
                    return item.OriginalName!.Trim();
                return item.Id ?? Path.GetFileNameWithoutExtension(item.RelativePath);
            }
            if (item.Kind == OneClickKind.Costume)
                return "Costumes for " + (item.Id ?? Path.GetFileNameWithoutExtension(item.RelativePath));
            if (item.Kind == OneClickKind.Alt)
            {
                var fromFolder = CharacterAltsService.NameFromFolder(item.OriginalName ?? "", item.Id);
                if (fromFolder != null && !IsJunkDisplayName(fromFolder))
                    return DecodeDisplayLabel(fromFolder);
                var onlyAltOfCharacter = receipt.Items.Count(i => i.Kind == OneClickKind.Alt && i.Id == item.Id) == 1;
                return onlyAltOfCharacter && !string.IsNullOrWhiteSpace(modName)
                    ? PreferListingOrStored(DecodeDisplayLabel(modName), item)
                    : "";
            }
            if (item.Kind == OneClickKind.Character && !string.IsNullOrWhiteSpace(item.FullPath) && File.Exists(item.FullPath))
            {
                try
                {
                    var swfName = ExpansionArtIdentity.ResolveFile(item.FullPath, item.Id).DisplayName?.Trim();
                    if (!string.IsNullOrWhiteSpace(swfName) && !IsJunkDisplayName(swfName))
                    {
                        if (!CharacterFolderNormalize.IsExactPackIdPlaceholder(swfName, item.Id))
                            return swfName!;
                        // SWF displayName matches linkage id (e.g. "shadow") — still cleaner than a noisy listing title.
                        if (swfName!.All(c => !char.IsUpper(c)) && swfName.Length > 1)
                            return char.ToUpperInvariant(swfName[0]) + swfName[1..];
                        return swfName;
                    }
                }
                catch { }
            }
            var alone = receipt.Items.Count(i => i.Kind == item.Kind && i.Selected) == 1 && item.Selected;
            if (alone && !string.IsNullOrWhiteSpace(modName) && !IsJunkDisplayName(modName) && !IsChangelogOrFileNote(modName))
                return PreferListingOrStored(ChipLabel(modName), item);
            if (!string.IsNullOrWhiteSpace(item.OriginalName) && !IsJunkDisplayName(item.OriginalName) && !IsChangelogOrFileNote(item.OriginalName))
                return DecodeDisplayLabel(item.OriginalName);
            if (!string.IsNullOrWhiteSpace(modName) && !IsJunkDisplayName(modName) && !IsChangelogOrFileNote(modName))
                return ChipLabel(modName);
            return item.Id ?? Path.GetFileNameWithoutExtension(item.RelativePath);
        }

        /// <summary>
        /// True when <paramref name="name"/> looks like a YouTube / Archive video title, not a chip label.
        /// </summary>
        public static bool IsListingTitle(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;
            var t = name.Trim();
            if (t.Length >= 48)
                return true;
            if (t.StartsWith('[') && t.Contains("]:", StringComparison.Ordinal))
                return true;
            if (t.Contains("Mod Release", StringComparison.OrdinalIgnoreCase))
                return true;
            if (t.Contains("[SSF2", StringComparison.OrdinalIgnoreCase))
                return true;
            return false;
        }

        /// <summary>
        /// Strips <c>[tag]</c> prefixes and trailing <c>Mod Release</c> fluff from an Archive listing title.
        /// </summary>
        public static string CleanListingTitle(string? name)
        {
            var t = DecodeDisplayLabel(name);
            if (string.IsNullOrWhiteSpace(t))
                return "";
            while (true)
            {
                t = t.Trim();
                if (t.Length == 0 || t[0] != '[')
                    break;
                var close = t.IndexOf(']');
                if (close < 0)
                    break;
                t = t[(close + 1)..].TrimStart(':', ' ', '-', '–');
            }
            foreach (var suffix in new[] { " Mod Release!", " Mod Release", " Release!", " Release" })
            {
                if (t.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                {
                    t = t[..^suffix.Length].Trim();
                    break;
                }
            }
            return t.Trim();
        }

        private static string PreferListingOrStored(string modName, OneClickItem item)
        {
            var stored = DecodeDisplayLabel(item.OriginalName);
            if (!IsListingTitle(modName))
                return modName;
            if (IsUsefulDisplayName(stored, item.Id))
                return stored;
            var cleaned = CleanListingTitle(modName);
            if (IsUsefulDisplayName(cleaned, item.Id))
                return cleaned;
            if (!string.IsNullOrWhiteSpace(stored))
                return stored;
            return cleaned.Length > 0 ? cleaned : (item.Id ?? modName);
        }

        private static bool IsUsefulDisplayName(string? name, string? id)
        {
            if (string.IsNullOrWhiteSpace(name) || IsListingTitle(name))
                return false;
            if (string.IsNullOrWhiteSpace(id))
                return true;
            static string Alnum(string s) =>
                new string(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
            var a = Alnum(name);
            var b = Alnum(id);
            if (a.Length == 0 || a != b)
                return true;
            // Same letters as id — keep only when the label has a space or hyphen (Spider-Man).
            return name.IndexOfAny(new[] { ' ', '-' }) >= 0;
        }

        /// <summary>
        /// Preview images for the stage picker: files in the download first, then YouTube thumb under
        /// <c>_youtube</c>, then GameBanana shots under <c>_gamebanana</c>.
        /// </summary>
        public static List<string> PreviewCandidates(OneClickReceipt receipt)
        {
            if (string.IsNullOrWhiteSpace(receipt.ExtractedRoot) || !Directory.Exists(receipt.ExtractedRoot))
                return new List<string>();
            return Directory.GetFiles(receipt.ExtractedRoot, "*.*", SearchOption.AllDirectories)
                .Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                         || f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                         || f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
                         || f.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => IsYoutubeShot(receipt, f) ? 1 : IsGameBananaShot(receipt, f) ? 2 : 0)
                .ThenBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public const string GameBananaShotsFolder = "_gamebanana";
        public const string YoutubeShotsFolder = "_youtube";

        public static bool IsGameBananaShot(OneClickReceipt receipt, string path) =>
            Path.GetRelativePath(receipt.ExtractedRoot, path)
                .StartsWith(GameBananaShotsFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

        public static bool IsYoutubeShot(OneClickReceipt receipt, string path) =>
            Path.GetRelativePath(receipt.ExtractedRoot, path)
                .StartsWith(YoutubeShotsFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

        /// <summary>Downloads <c>hqdefault.jpg</c> for a YouTube video into the receipt's <c>_youtube</c> folder.</summary>
        public static async Task SaveYoutubeThumbAsync(string? youtubeId, OneClickReceipt receipt, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(youtubeId) || string.IsNullOrWhiteSpace(receipt.ExtractedRoot))
                return;
            var id = youtubeId.Trim();
            if (id.Length is < 6 or > 20)
                return;
            var folder = Path.Combine(receipt.ExtractedRoot, YoutubeShotsFolder);
            Directory.CreateDirectory(folder);
            var dest = Path.Combine(folder, "youtube thumbnail.jpg");
            try
            {
                var url = "https://img.youtube.com/vi/" + id + "/hqdefault.jpg";
                var bytes = await SharedHttp.GetByteArrayAsync(url, TimeSpan.FromSeconds(20), ct);
                if (bytes.Length < 100)
                    return;
                await File.WriteAllBytesAsync(dest, bytes, ct);
                DebugLogger.Log($"[oneclick] youtube thumb id={id} bytes={bytes.Length}");
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[oneclick] youtube thumb skip " + ex.Message);
            }
        }

        /// <summary>
        /// False when GameBanana's file list is non-empty and names nothing the manager can install.
        /// </summary>
        public static bool RawListHasGameFiles(IReadOnlyList<string> paths)
        {
            if (paths.Count == 0)
                return true;
            return RawListHasStageOrCharFiles(paths) || paths.Any(p =>
            {
                var ext = Path.GetExtension(p);
                return ext.Equals(".ogg", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".mp3", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".wav", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".flac", StringComparison.OrdinalIgnoreCase);
            });
        }

        /// <summary>
        /// True when GameBanana's file list contains stage, character, or pack archive files
        /// (excluding audio-only extra music packs).
        /// </summary>
        public static bool RawListHasStageOrCharFiles(IReadOnlyList<string> paths)
        {
            if (paths.Count == 0)
                return true;
            return paths.Any(p =>
            {
                var ext = Path.GetExtension(p);
                var file = Path.GetFileName(p);
                return ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".swf", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".zip", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".rar", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".7z", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".bin", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("ssf2mm-pack.json", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("scr_init.txt", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("config.ini", StringComparison.OrdinalIgnoreCase);
            });
        }

        private static bool IsZipArchive(string archivePath)
        {
            if (archivePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                return true;
            try
            {
                Span<byte> head = stackalloc byte[4];
                using var fs = File.OpenRead(archivePath);
                if (fs.Read(head) < 4)
                    return false;
                return head[0] == (byte)'P' && head[1] == (byte)'K'
                    && head[2] == 0x03 && head[3] == 0x04;
            }
            catch
            {
                return false;
            }
        }

        private static void ExtractArchiveInto(string archivePath, string destRoot)
        {
            var fullDestRoot = Path.GetFullPath(destRoot);
            if (IsZipArchive(archivePath))
            {
                try
                {
                    using var zip = ZipFile.OpenRead(archivePath);
                    foreach (var entry in zip.Entries)
                    {
                        if (string.IsNullOrEmpty(entry.Name))
                            continue;
                        var key = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                        if (string.IsNullOrWhiteSpace(key))
                            continue;
                        var dest = Path.GetFullPath(Path.Combine(fullDestRoot, key));
                        if (!dest.StartsWith(fullDestRoot, StringComparison.OrdinalIgnoreCase))
                            continue;
                        var dir = Path.GetDirectoryName(dest);
                        if (dir != null)
                            Directory.CreateDirectory(dir);
                        entry.ExtractToFile(dest, overwrite: true);
                    }
                    return;
                }
                catch
                {
                    // Fall back to SharpCompress for non-standard zips.
                }
            }

            using var archive = ArchiveFactory.OpenArchive(archivePath);
            foreach (var entry in archive.Entries.Where(e => !e.IsDirectory))
            {
                var key = entry.Key?.Replace('/', Path.DirectorySeparatorChar) ?? "";
                if (string.IsNullOrWhiteSpace(key))
                    continue;
                var dest = Path.GetFullPath(Path.Combine(fullDestRoot, key));
                if (!dest.StartsWith(fullDestRoot, StringComparison.OrdinalIgnoreCase))
                    continue;
                var dir = Path.GetDirectoryName(dest);
                if (dir != null)
                    Directory.CreateDirectory(dir);
                entry.WriteToFile(dest, new ExtractionOptions { Overwrite = true });
            }
        }

        /// <summary>Unwraps zip/rar/7z found inside an already-extracted tree (one nesting level at a time, up to 4).</summary>
        public static void ExtractNestedArchives(string root, int maxDepth = 4)
        {
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root) || maxDepth <= 0)
                return;
            var nested = Directory.GetFiles(root, "*.*", SearchOption.AllDirectories)
                .Where(IsNestedArchiveName)
                .ToList();
            foreach (var archivePath in nested)
            {
                var folder = Path.Combine(
                    Path.GetDirectoryName(archivePath)!,
                    Path.GetFileNameWithoutExtension(archivePath) + "_extracted");
                if (Directory.Exists(folder))
                    continue;
                try
                {
                    Directory.CreateDirectory(folder);
                    ExtractArchiveInto(archivePath, folder);
                    DebugLogger.Log("[oneclick] nested archive=" + Path.GetFileName(archivePath));
                    ExtractNestedArchives(folder, maxDepth - 1);
                }
                catch (Exception ex)
                {
                    DebugLogger.Log("[oneclick] nested skip " + Path.GetFileName(archivePath) + " " + ex.Message);
                    try { Directory.Delete(folder, true); } catch { /* ignore */ }
                }
            }
        }

        private static bool IsNestedArchiveName(string path)
        {
            var ext = Path.GetExtension(path);
            return ext.Equals(".zip", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".rar", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".7z", StringComparison.OrdinalIgnoreCase);
        }

        private static bool HasStageClip(byte[] swf)
        {
            foreach (var text in AsciiStrings(swf))
            {
                if (text.Equals("stage_effects", StringComparison.Ordinal))
                    continue;
                if (text.StartsWith("stage_", StringComparison.Ordinal)
                    && text.Length > "stage_".Length
                    && CharacterCloneService.IsPlainLinkage(text["stage_".Length..]))
                    return true;
            }
            return false;
        }

        private static string? SongId(string path, byte[] swf)
        {
            var file = Path.GetFileNameWithoutExtension(path);
            if (file.StartsWith("bgm_", StringComparison.OrdinalIgnoreCase)
                && CharacterCloneService.IsPlainLinkage(file))
                return file;
            foreach (var text in AsciiStrings(swf))
            {
                if (text.StartsWith("bgm_", StringComparison.OrdinalIgnoreCase)
                    && CharacterCloneService.IsPlainLinkage(text))
                    return text;
            }
            return null;
        }

        private static IEnumerable<string> AsciiStrings(byte[] bytes)
        {
            var i = 0;
            while (i < bytes.Length)
            {
                if (bytes[i] >= 32 && bytes[i] < 127)
                {
                    var start = i;
                    while (i < bytes.Length && bytes[i] >= 32 && bytes[i] < 127)
                        i++;
                    if (i - start >= 2 && i - start <= 80)
                        yield return Encoding.ASCII.GetString(bytes, start, i - start);
                }
                else
                {
                    i++;
                }
            }
        }

        private static int IndexOfAscii(byte[] haystack, string needle)
        {
            var bytes = Encoding.ASCII.GetBytes(needle);
            for (var i = 0; i <= haystack.Length - bytes.Length; i++)
            {
                if (haystack.AsSpan(i, bytes.Length).SequenceEqual(bytes))
                    return i;
            }
            return -1;
        }

        private static string? FindManifest(string extractedRoot)
        {
            var direct = Path.Combine(extractedRoot, "ssf2mm-pack.json");
            var path = File.Exists(direct)
                ? direct
                : Directory.GetFiles(extractedRoot, "ssf2mm-pack.json", SearchOption.AllDirectories).FirstOrDefault();
            if (path == null)
                return null;
            try
            {
                var obj = JObject.Parse(File.ReadAllText(path));
                return obj["format"]?.ToString() == "ssf2mm-pack" ? path : null;
            }
            catch
            {
                return null;
            }
        }

        private static bool IsSwfName(string path)
        {
            var ext = Path.GetExtension(path);
            return ext.Equals(".swf", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase);
        }

        private static IEnumerable<string> Segments(string relative) =>
            relative.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);

        private static bool IsSandboxSegment(string segment) =>
            segment.Contains("sandbox", StringComparison.OrdinalIgnoreCase);

        private static bool IsBetaFmcSegment(string segment) =>
            segment.Contains("beta", StringComparison.OrdinalIgnoreCase)
            && segment.Contains("fmc", StringComparison.OrdinalIgnoreCase);

        private static bool IsPreferredVersionSegment(string segment) =>
            IsSandboxSegment(segment) || IsBetaFmcSegment(segment);

        /// <summary>
        /// Guid the game validates against mappings PassKey.
        /// Sandbox/FMC songs often keep a stock ABC <c>guid</c> string and the real key on
        /// <c>Main_bgm_*$&lt;key&gt;</c> — prefer that document-class form when present.
        /// Scans bytes only (no full-file string) so large BGM SWFs stay cheap.
        /// </summary>
        public static string? ReadSongGuid(byte[] swf)
        {
            if (swf == null || swf.Length < 8)
                return null;
            var fromMain = TryReadMainDocumentGuid(swf);
            if (!string.IsNullOrWhiteSpace(fromMain))
                return fromMain;
            var key = Encoding.ASCII.GetBytes("guid");
            string? last = null;
            for (var i = 0; i < swf.Length - key.Length - 2; i++)
            {
                if (swf[i] != key.Length)
                    continue;
                if (!swf.AsSpan(i + 1, key.Length).SequenceEqual(key))
                    continue;
                var p = i + 1 + key.Length;
                if (p >= swf.Length)
                    continue;
                var len = swf[p];
                if (len == 0 || len >= 128 || p + 1 + len > swf.Length)
                    continue;
                var text = Encoding.ASCII.GetString(swf, p + 1, len);
                if (text.All(c => c >= 32 && c < 127))
                    last = text;
            }
            return last;
        }

        /// <summary>
        /// PassKey on pack songs: <c>Main.as$N$key</c> (e.g. cellgames) or <c>Main_bgm_*$key</c>.
        /// Never prefer a bare ABC <c>guid</c> string when a document-class key exists.
        /// </summary>
        private static string? TryReadMainDocumentGuid(byte[] swf)
        {
            // Main.as$28$ce603df1-… — document-class PassKey (bgm_cellgames).
            var fromAs = TryReadAfterNeedle(swf, Encoding.ASCII.GetBytes("Main.as$"), afterDigitsThenDollar: true);
            if (!string.IsNullOrWhiteSpace(fromAs))
                return fromAs;
            // Main_bgm_name$key
            return TryReadAfterNeedle(swf, Encoding.ASCII.GetBytes("Main_bgm_"), afterDigitsThenDollar: false);
        }

        private static string? TryReadAfterNeedle(byte[] swf, byte[] needle, bool afterDigitsThenDollar)
        {
            string? last = null;
            for (var i = 0; i <= swf.Length - needle.Length - 10; i++)
            {
                if (!swf.AsSpan(i, needle.Length).SequenceEqual(needle))
                    continue;
                var j = i + needle.Length;
                if (afterDigitsThenDollar)
                {
                    // skip frame/script digits then '$'
                    while (j < swf.Length && swf[j] is (>= (byte)'0' and <= (byte)'9'))
                        j++;
                    if (j >= swf.Length || swf[j] != (byte)'$')
                        continue;
                    j++;
                }
                else
                {
                    while (j < swf.Length)
                    {
                        var c = swf[j];
                        if (c == (byte)'$')
                            break;
                        if (!(c is (>= (byte)'A' and <= (byte)'Z')
                            or (>= (byte)'a' and <= (byte)'z')
                            or (>= (byte)'0' and <= (byte)'9')
                            or (byte)'_'))
                        {
                            j = -1;
                            break;
                        }
                        j++;
                    }
                    if (j < 0 || j >= swf.Length || swf[j] != (byte)'$')
                        continue;
                    j++;
                }
                var start = j;
                var end = start;
                while (end < swf.Length && end - start < 80)
                {
                    var c = swf[end];
                    if (c is (>= (byte)'A' and <= (byte)'Z')
                        or (>= (byte)'a' and <= (byte)'z')
                        or (>= (byte)'0' and <= (byte)'9')
                        or (byte)'-')
                    {
                        end++;
                        continue;
                    }
                    break;
                }
                if (end - start >= 8)
                    last = TrimAbcPassKey(Encoding.ASCII.GetString(swf, start, end - start));
            }
            return last;
        }

        /// <summary>
        /// Document-class keys sit next to the following ABC string's length byte
        /// (e.g. <c>…edbcell6The Final…</c> → <c>…edbcell</c>).
        /// </summary>
        private static string TrimAbcPassKey(string key)
        {
            if (string.IsNullOrEmpty(key) || key.Length < 8)
                return key;
            // digit + Uppercase = length byte + next string title
            for (var i = 8; i < key.Length - 1; i++)
            {
                if (key[i] is >= '1' and <= '9'
                    && key[i + 1] is >= 'A' and <= 'Z'
                    && i > 0
                    && char.IsLetter(key[i - 1]))
                {
                    return key.Substring(0, i);
                }
            }
            return key;
        }

        private static bool IsNineBSegment(string segment)
        {
            var n = new string(segment.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
            return n is "9b" or "v9b" or "09b" or "v09b";
        }

        private static bool IsOwnSlot(string relative) =>
            Segments(relative).Any(s =>
                s.Contains("own", StringComparison.OrdinalIgnoreCase)
                && s.Contains("slot", StringComparison.OrdinalIgnoreCase));

        private static bool IsOverSlot(string relative) =>
            Segments(relative).Any(s => s.StartsWith("over", StringComparison.OrdinalIgnoreCase));

        /// <summary>Flash SWF (FWS/CWS/ZWS) or a path already named .swf/.ssf.</summary>
        public static bool IsSwfOrSsfFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return false;
            var ext = Path.GetExtension(path);
            if (ext.Equals(".swf", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase))
                return true;
            var head = new byte[3];
            using var stream = File.OpenRead(path);
            if (stream.Read(head, 0, 3) < 3)
                return false;
            return head[1] == (byte)'W' && head[2] == (byte)'S'
                && (head[0] == (byte)'F' || head[0] == (byte)'C' || head[0] == (byte)'Z');
        }

        private static string ExtensionFromMagic(string path)
        {
            var head = new byte[8];
            using var stream = File.OpenRead(path);
            var n = stream.Read(head, 0, head.Length);
            if (n >= 2 && head[0] == (byte)'P' && head[1] == (byte)'K')
                return ".zip";
            if (n >= 4 && head[0] == (byte)'R' && head[1] == (byte)'a' && head[2] == (byte)'r')
                return ".rar";
            if (n >= 6 && head[0] == (byte)'7' && head[1] == (byte)'z')
                return ".7z";
            if (n >= 3 && head[1] == (byte)'W' && head[2] == (byte)'S'
                && (head[0] == (byte)'F' || head[0] == (byte)'C' || head[0] == (byte)'Z'))
                return ".swf";
            return ".bin";
        }
    }
}
