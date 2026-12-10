using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Text;
using Newtonsoft.Json.Linq;
using SharpCompress.Archives;
using SharpCompress.Common;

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
        Costume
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

        public string Label
        {
            get
            {
                if (Kind == OneClickKind.Alt)
                    return $"Alt of {Id}: {Path.GetFileName(RelativePath)} ({Files.Count} file(s))";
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
            long nextReport = 1024 * 1024;
            int read;
            while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
            {
                await file.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                received += read;
                if (progress != null && received >= nextReport)
                {
                    progress.Report(new DownloadProgress { Received = received, Total = total });
                    nextReport += 1024 * 1024;
                }
            }
            progress?.Report(new DownloadProgress { Received = received, Total = total });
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
                HttpResponseMessage response;
                if (GameBananaUrlHelper.TryExtractFileId(DirectDownloadUrl(archiveUrl), out _))
                {
                    var url = DirectDownloadUrl(archiveUrl);
                    using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    cts.CancelAfter(TimeSpan.FromMinutes(10));
                    response = await SharedHttp.Client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                    response.EnsureSuccessStatusCode();
                }
                else
                {
                    // MediaFire / Drive need one cookie jar for resolve + download.
                    (ownedClient, response) = await HostUrlResolver.OpenDownloadAsync(archiveUrl, cancellationToken);
                }

                using (ownedClient)
                using (response)
                {
                    var total = response.Content.Headers.ContentLength ?? -1;
                    DebugLogger.Log($"[oneclick] download total={total}");
                    progress?.Report(new DownloadProgress { Received = 0, Total = total });
                    await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                    await SaveDownloadAsync(stream, partial, progress, total, cancellationToken);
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

            var hasSandbox = files.Any(f => Segments(f.Rel).Any(IsSandboxSegment));
            var kept = new List<(string Path, string Rel)>();
            foreach (var file in files)
            {
                var nine = Segments(file.Rel).Any(IsNineBSegment);
                var sandbox = Segments(file.Rel).Any(IsSandboxSegment);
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

            AttachCostumeSidecars(receipt);
            PreferOwnSlot(receipt.Items);
            PreferCompanionSongs(receipt.Items);
            return receipt;
        }

        /// <summary>
        /// Pairs nearby <c>costume.as</c> / <c>costumes.json</c> / bare <c>misc.swf</c> with a character in the same folder.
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

            foreach (var character in characters)
            {
                var dir = Path.GetDirectoryName(character.FullPath);
                if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
                    continue;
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
                    var isMiscSwf = (name.Equals("misc.swf", StringComparison.OrdinalIgnoreCase)
                            || name.Equals("misc.ssf", StringComparison.OrdinalIgnoreCase))
                        && ClassifyFile(path, Path.GetRelativePath(receipt.ExtractedRoot, path)) == null;
                    if (!isCostumeAs && !isCostumeJson && !isMiscSwf)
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
                    listed.Add(path);
                    DebugLogger.Log($"[oneclick] kind=costume id={character.Id} via=sidecar selected=1");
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
                items.Add(new OneClickItem
                {
                    Kind = OneClickKind.Character,
                    Id = folder,
                    RelativePath = folder,
                    InstalledId = folder,
                    DisplayName = folder,
                    OriginalName = prev?.OriginalName,
                    HasExplicitName = prev?.HasExplicitName,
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
                    DisplayName = folder,
                    OriginalName = prev?.OriginalName,
                    HasExplicitName = prev?.HasExplicitName,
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
                        info["name"] = item.DisplayName;
                        ExpansionInfo.Save(folder, info);
                        CharacterFolderNormalize.AlignFromDisplayName(folder, out folder);
                        item.InstalledId = Path.GetFileName(folder);
                    }
                    ApplyCharacterClassicMode(shellRoot, folder, item);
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
        /// Groups game files by folder. A folder holding a character whose registered id the build already has is one alt;
        /// every character file in that folder is part of it. Other files in the folder (a mod's own <c>misc</c>) are not
        /// swapped, because the game loads them once for every menu. Vanilla and Announcer folders are left out.
        /// </summary>
        public static AltPlan PlanAlts(
            IEnumerable<(string RelativePath, string? RegisterId, bool IsCharacter)> files,
            ISet<string> takenCharacterIds)
        {
            var plan = new AltPlan();
            var rest = new List<(string RelativePath, string? RegisterId, bool IsCharacter)>();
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
            var usedLabels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var group in rest.GroupBy(f => Path.GetDirectoryName(f.RelativePath.Replace('/', Path.DirectorySeparatorChar)) ?? "",
                         StringComparer.OrdinalIgnoreCase))
            {
                var owner = group.FirstOrDefault(f => f.IsCharacter && f.RegisterId != null && takenCharacterIds.Contains(f.RegisterId));
                var voiced = group.Any(f => AlternateVoicesPlus.ParentId(f.RelativePath) != null);
                if (owner.RegisterId == null && !voiced)
                    continue;
                var members = group.Where(f =>
                    AlternateVoicesPlus.ParentId(f.RelativePath) != null
                    || (f.IsCharacter && !string.IsNullOrWhiteSpace(f.RegisterId))).ToList();
                foreach (var member in members)
                {
                    var parent = AlternateVoicesPlus.ParentId(member.RelativePath) ?? owner.RegisterId;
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
                }
                foreach (var f in group)
                    plan.Claimed.Add(f.RelativePath);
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
            var scanned = new List<(string RelativePath, string? RegisterId, bool IsCharacter)>();
            foreach (var path in Directory.GetFiles(receipt.ExtractedRoot, "*.*", SearchOption.AllDirectories)
                         .Where(p => p.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".swf", StringComparison.OrdinalIgnoreCase)))
            {
                var rel = Path.GetRelativePath(receipt.ExtractedRoot, path);
                var known = AlternateVoicesPlus.ParentId(rel);
                if (known != null)
                {
                    scanned.Add((rel, known, true));
                    continue;
                }
                string? id = null;
                var character = false;
                try
                {
                    var swf = SwfPackage.ToSwf(File.ReadAllBytes(path));
                    id = SwfPackage.RegisterCalls(swf).FirstOrDefault(r => r.Key == "id").Value;
                    character = SwfPackage.IsCharacter(swf);
                }
                catch (Exception ex)
                {
                    DebugLogger.Log($"[oneclick] alts read skip {Path.GetFileName(path)} {ex.Message}");
                }
                scanned.Add((rel, id, character));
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
            if (!File.Exists(archivePath)
                || !Path.GetExtension(archivePath).Equals(".zip", StringComparison.OrdinalIgnoreCase))
                return null;
            using (var zip = ZipFile.OpenRead(archivePath))
            {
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
                        var parent = AlternateVoicesPlus.ParentId(n);
                        if (string.IsNullOrWhiteSpace(parent))
                            continue;
                        var voiceFolder = Path.GetFileName(Path.GetDirectoryName(n.Replace('/', Path.DirectorySeparatorChar)) ?? "");
                        var label = AlternateVoicesPlus.VoiceLabel(voiceFolder);
                        if (string.IsNullOrWhiteSpace(label))
                            label = string.IsNullOrWhiteSpace(voiceFolder)
                                ? Path.GetFileNameWithoutExtension(n)
                                : voiceFolder;
                        planned.Add((entry, parent, label));
                    }
                }
                if (planned.Count == 0)
                    return null;

                var temp = ManagerTemp.NewJob("oneclick");
                Directory.CreateDirectory(temp);
                var receipt = new OneClickReceipt
                {
                    ExtractedRoot = temp,
                    DeleteExtractOnCleanup = true
                };
                var usedLabels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var (entry, parent, rawLabel) in planned)
                {
                    var rel = entry.FullName.Replace('\\', '/');
                    var label = rawLabel;
                    if (!usedLabels.Add(parent + "|" + label))
                        label = label + " " + Path.GetFileNameWithoutExtension(rel);
                    var dest = Path.Combine(temp, rel.Replace('/', Path.DirectorySeparatorChar));
                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    entry.ExtractToFile(dest, overwrite: true);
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
                DebugLogger.Log($"[oneclick] avp fast alts={receipt.Items.Count} via={(useCatalog ? "voicesplus" : "known-list")}");
                return receipt.Items.Count > 0 ? receipt : null;
            }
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
            var keptKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (kind, id) in kept)
            {
                if (!string.IsNullOrWhiteSpace(id))
                    keptKeys.Add(kind + ":" + id);
            }
            var chars = 0;
            var stages = 0;
            var songs = 0;
            foreach (var item in receipt.Items)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var id = (item.InstalledId ?? item.Id ?? "").Trim();
                if (id.Length == 0)
                {
                    result.Skipped++;
                    continue;
                }
                var key = item.Kind + ":" + id;
                // Also match by item.Id alone against kept ids.
                var keptHit = keptKeys.Contains(key)
                    || kept.Any(k => string.Equals(k.Id, id, StringComparison.OrdinalIgnoreCase)
                        && (k.Kind == item.Kind || k.Kind.ToString() == item.Kind.ToString()));
                if (!keptHit || !GameBananaInstalls.ItemExists(shellRoot, item.Kind.ToString(), id))
                {
                    result.Skipped++;
                    continue;
                }
                var dest = LiveSwfPath(shellRoot, item.Kind, id);
                var source = item.Kind == OneClickKind.Alt
                    ? item.Files.FirstOrDefault(f =>
                        string.Equals(f.ResourceId, id, StringComparison.OrdinalIgnoreCase)).Path
                        ?? item.Files.FirstOrDefault().Path
                    : item.FullPath;
                if (string.IsNullOrWhiteSpace(dest) || string.IsNullOrWhiteSpace(source) || !File.Exists(source))
                {
                    result.Skipped++;
                    continue;
                }
                progress?.Report("Updating " + item.Kind + " " + id + "…");
                var bytes = SwfPackage.ToSwf(await File.ReadAllBytesAsync(source, cancellationToken));
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                await File.WriteAllBytesAsync(dest, bytes, cancellationToken);
                try { SwfBitmapSmoothing.DisableInFile(dest); } catch { /* optional */ }
                result.Updated.Add((item.Kind, id));
                if (item.Kind == OneClickKind.Character) chars++;
                else if (item.Kind == OneClickKind.Stage) stages++;
                else if (item.Kind == OneClickKind.Song) songs++;
            }
            // Rewrite record: same kept items under the new fileId.
            var byKind = kept
                .Where(k => GameBananaInstalls.ItemExists(shellRoot, k.Kind.ToString(), k.Id))
                .Select(k => (k.Kind, k.Id))
                .ToList();
            GameBananaInstalls.RecordKept(shellRoot, modId, modName,
                new[] { (newFileId, (IReadOnlyList<(OneClickKind, string)>)byKind) });
            DebugLogger.Log(
                $"[gbinstalls] inplace mod={modId} chars={chars} stages={stages} songs={songs} new=0 skip={result.Skipped}");
            return result;
        }

        /// <summary>Live expansion SWF path for an installed id, or null.</summary>
        public static string? LiveSwfPath(string shellRoot, OneClickKind kind, string id)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || string.IsNullOrWhiteSpace(id))
                return null;
            switch (kind)
            {
                case OneClickKind.Character:
                {
                    var folder = ExpansionInfo.FindFolderById(
                        ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot), id);
                    if (folder == null)
                        return null;
                    var named = Path.Combine(folder, Path.GetFileName(folder) + ".swf");
                    if (File.Exists(named)) return named;
                    var byId = Path.Combine(folder, id + ".swf");
                    if (File.Exists(byId)) return byId;
                    return Directory.GetFiles(folder, "*.swf").FirstOrDefault();
                }
                case OneClickKind.Stage:
                {
                    var folder = ExpansionInfo.FindFolderById(
                        ShellWorkspaceService.StageExpansionsDirectory(shellRoot), id);
                    if (folder == null)
                        return null;
                    var named = Path.Combine(folder, Path.GetFileName(folder) + ".swf");
                    if (File.Exists(named)) return named;
                    var byId = Path.Combine(folder, id + ".swf");
                    if (File.Exists(byId)) return byId;
                    return Directory.GetFiles(folder, "*.swf").FirstOrDefault();
                }
                case OneClickKind.Song:
                    return Path.Combine(shellRoot, "data", "sound", id + ".swf");
                case OneClickKind.Alt:
                {
                    var folder = Path.Combine(
                        ShellWorkspaceService.ExpansionsRoot(shellRoot),
                        id.Replace('/', Path.DirectorySeparatorChar));
                    return Directory.Exists(folder)
                        ? Directory.GetFiles(folder, "*.swf").FirstOrDefault()
                        : null;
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

            var songs = selected.Where(i => i.Kind == OneClickKind.Song).ToList();
            var stages = selected.Where(i => i.Kind == OneClickKind.Stage).ToList();
            var characters = selected.Where(i => i.Kind == OneClickKind.Character).ToList();
            var alts = selected.Where(i => i.Kind == OneClickKind.Alt).ToList();
            var costumes = selected.Where(i => i.Kind == OneClickKind.Costume).ToList();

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
            foreach (var stage in stages)
            {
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
                progress?.Report("Importing character " + (character.Id ?? character.RelativePath) + "…");
                var installName = CharacterInstallName(character, modName);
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
                character.InstalledId = Path.GetFileName(charFolder);
                installed.Add((OneClickKind.Character, character.InstalledId));
            }

            foreach (var costume in costumes)
            {
                progress?.Report("Attaching costumes for " + (costume.Id ?? costume.RelativePath) + "…");
                var pack = FindCharacterPack(shellRoot, costume.Id, installed);
                if (pack == null)
                {
                    DebugLogger.Log($"[oneclick] costume skip id={costume.Id} reason=no-pack");
                    continue;
                }
                await PlaceCostumeAsync(pack, costume.FullPath, costume.Id!, progress, cancellationToken);
                costume.InstalledId = costume.Id;
                installed.Add((OneClickKind.Costume, costume.Id!));
            }

            }
            finally
            {
                foreach (var copy in rewritten.Values)
                {
                    try { Directory.Delete(Path.GetDirectoryName(copy)!, true); } catch { }
                }
            }
            GameBananaInstalls.Record(shellRoot, gameBananaModId, gameBananaFileId, modName, installed);
            ArchiveInstalls.Record(shellRoot, archiveId ?? "", modName, installed);
            DebugLogger.Log(
                $"[oneclick] installed stages={stages.Count} characters={characters.Count} songs={songs.Count} " +
                $"alts={alts.Count} costumes={costumes.Count}");
            return installed;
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

        /// <summary>Writes <c>costumes.json</c> on an expansion pack from a misc SWF or costume.as / json sidecar.</summary>
        public static async Task PlaceCostumeAsync(
            string packDir,
            string sourcePath,
            string characterId,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            Directory.CreateDirectory(packDir);
            var dest = Path.Combine(packDir, "costumes.json");
            var ext = Path.GetExtension(sourcePath);
            if (ext.Equals(".json", StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(sourcePath, dest, overwrite: true);
                progress?.Report("Wrote costumes.json from sidecar.");
                DebugLogger.Log($"[oneclick] costume place id={characterId} via=json");
                return;
            }

            if (ext.Equals(".as", StringComparison.OrdinalIgnoreCase))
            {
                var text = await File.ReadAllTextAsync(sourcePath, cancellationToken);
                var block = CharacterCloneService.ExtractCostumeBlock(text, characterId, characterId)
                    ?? text;
                var json = LivePackRuntimeService.CostumeBlockToJsonArray(block);
                if (json == "[]")
                    json = CharacterCloneService.ToCostumesJson(block, characterId);
                await File.WriteAllTextAsync(dest, json, Encoding.UTF8, cancellationToken);
                progress?.Report("Wrote costumes.json from " + Path.GetFileName(sourcePath) + ".");
                DebugLogger.Log($"[oneclick] costume place id={characterId} via=as");
                return;
            }

            // misc.swf / misc.ssf — export Misc.as and pull the character block.
            var work = ManagerTemp.NewJob("costume");
            try
            {
                var jpexs = new JpexsCliService();
                var swf = SwfPackage.EnsurePlainSwf(sourcePath, work);
                await jpexs.ExportAsync("", swf, work, "script", cancellationToken);
                var miscAs = Directory.GetFiles(work, "Misc.as", SearchOption.AllDirectories).FirstOrDefault()
                    ?? Directory.GetFiles(work, "*.as", SearchOption.AllDirectories)
                        .FirstOrDefault(f => Path.GetFileName(f).Contains("costume", StringComparison.OrdinalIgnoreCase)
                            || Path.GetFileName(f).Equals("Misc.as", StringComparison.OrdinalIgnoreCase));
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
                var id = registers.FirstOrDefault(r => r.Key == "id").Value;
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
            if (!string.IsNullOrWhiteSpace(fileDescription) && !IsHashFileLabel(fileDescription))
                return ChipLabel(fileDescription.Trim().TrimEnd('!'));
            var leaf = Path.GetFileNameWithoutExtension(fileName ?? "");
            if (!string.IsNullOrWhiteSpace(leaf) && !IsHashFileLabel(leaf))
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
                if (fromFolder != null)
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
                    if (!string.IsNullOrWhiteSpace(swfName) && !CharacterFolderNormalize.IsExactPackIdPlaceholder(swfName, item.Id))
                        return swfName!;
                }
                catch { }
            }
            var alone = receipt.Items.Count(i => i.Kind == item.Kind && i.Selected) == 1 && item.Selected;
            if (alone && !string.IsNullOrWhiteSpace(modName))
                return PreferListingOrStored(ChipLabel(modName), item);
            if (!string.IsNullOrWhiteSpace(item.OriginalName))
                return DecodeDisplayLabel(item.OriginalName);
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
            return paths.Any(p =>
            {
                var ext = Path.GetExtension(p);
                return ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".swf", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".zip", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".rar", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".7z", StringComparison.OrdinalIgnoreCase)
                    || Path.GetFileName(p).Equals("ssf2mm-pack.json", StringComparison.OrdinalIgnoreCase);
            });
        }

        private static void ExtractArchiveInto(string archivePath, string destRoot)
        {
            using var archive = ArchiveFactory.OpenArchive(archivePath);
            foreach (var entry in archive.Entries.Where(e => !e.IsDirectory))
            {
                var key = entry.Key?.Replace('/', Path.DirectorySeparatorChar) ?? "";
                if (string.IsNullOrWhiteSpace(key))
                    continue;
                var dest = Path.GetFullPath(Path.Combine(destRoot, key));
                if (!dest.StartsWith(Path.GetFullPath(destRoot), StringComparison.OrdinalIgnoreCase))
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
