using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using SharpCompress.Archives;
using SharpCompress.Common;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Fast Sandbox / FMC pack install: compare pack mappings to Shell, place only new/changed
    /// rows, then copy workshop / data character·stage trees. See Dev Wiki sandbox-fmc-pack-install.
    /// </summary>
    public static class SandboxFmcPackService
    {
        public enum PackKind
        {
            Sandbox,
            FmcNineB,
            FmcBeta
        }

        public sealed class InstallResult
        {
            public PackKind Kind { get; init; }
            public int Characters { get; init; }
            public int Stages { get; init; }
            public int Songs { get; init; }
            public int SkippedVanilla { get; init; }
            public long ElapsedMs { get; init; }
        }

        public static bool IsPackItemId(string? id) =>
            !string.IsNullOrWhiteSpace(id)
            && (id.Equals("sandbox-pack", StringComparison.OrdinalIgnoreCase)
                || id.Equals("fmc-pack", StringComparison.OrdinalIgnoreCase)
                || id.Equals("fmc-beta-pack", StringComparison.OrdinalIgnoreCase));

        public static string ItemIdFor(PackKind kind) => kind switch
        {
            PackKind.Sandbox => "sandbox-pack",
            PackKind.FmcBeta => "fmc-beta-pack",
            _ => "fmc-pack"
        };

        public static string NoteFor(PackKind kind) => kind switch
        {
            PackKind.Sandbox => "Sandbox pack (mappings delta)",
            PackKind.FmcBeta => "FMC Beta pack (mappings delta)",
            _ => "FMC pack (mappings delta)"
        };

        /// <summary>Folder or archive. Null when this is not a Sandbox/FMC client pack.</summary>
        public static PackKind? TryDetect(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;
            if (Directory.Exists(path))
                return DetectFolder(path);
            if (!File.Exists(path))
                return null;
            var ext = Path.GetExtension(path);
            if (ext.Equals(".zip", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".rar", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".7z", StringComparison.OrdinalIgnoreCase))
                return DetectArchive(path);
            return null;
        }

        public static async Task<InstallResult> InstallAsync(
            string shellRoot,
            string packPath,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || !Directory.Exists(shellRoot))
                throw new DirectoryNotFoundException("SSF2 Shell build folder was not found.");
            var kind = TryDetect(packPath)
                ?? throw new InvalidOperationException("Not a Sandbox/FMC pack: " + packPath);

            var sw = Stopwatch.StartNew();
            DebugLogger.Log($"[pack_install] start kind={kind} src={Path.GetFileName(packPath)}");
            progress?.Report("Reading pack mappings…");

            string workRoot;
            string? tempJob = null;
            if (Directory.Exists(packPath))
            {
                workRoot = packPath;
            }
            else
            {
                tempJob = ManagerTemp.NewJob("pack-install");
                Directory.CreateDirectory(tempJob);
                progress?.Report("Extracting pack mapping bits…");
                await Task.Run(() => ExtractMappingAndTrees(packPath, tempJob), cancellationToken);
                workRoot = tempJob;
            }

            try
            {
                EnsureAirAlias(workRoot);
                var packMap = PackMappingsFinder.Find(workRoot)
                    ?? throw new InvalidOperationException("Could not find mappings in that pack.");
                var shellMap = LoadShellMappings(shellRoot);
                var charDelta = DeltaRows(packMap.Document, shellMap, "character").ToList();
                var stageDelta = DeltaRows(packMap.Document, shellMap, "stage").ToList();
                var musicDelta = DeltaRows(packMap.Document, shellMap, "music").ToList();
                var skipped = charDelta.Count(r => r.Same) + stageDelta.Count(r => r.Same)
                    + musicDelta.Count(r => r.Same);

                if (tempJob != null)
                {
                    bool WantChar(DeltaRow r)
                    {
                        if (r.Same || IsNonRosterCharacter(r.Id) || IsMarkerId(r.Id))
                            return false;
                        if (!r.ShellHasId && kind == PackKind.Sandbox)
                            return false;
                        return true;
                    }
                    var need = charDelta.Where(WantChar)
                        .Concat(stageDelta.Where(r => !r.Same && !IsMarkerId(r.Id)))
                        .Concat(musicDelta.Where(r => !r.Same && !IsMarkerId(r.Id)))
                        .Select(r => Path.GetFileName(r.PackRow["file_pub"]?.ToString() ?? ""))
                        .Where(n => !string.IsNullOrWhiteSpace(n))
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);
                    if (need.Count > 0)
                    {
                        progress?.Report($"Extracting {need.Count} changed DAT(s)…");
                        await Task.Run(() => ExtractMatching(packPath, tempJob, (name, _) =>
                            need.Contains(Path.GetFileName(name))), cancellationToken);
                    }
                }

                var dataDir = FindDataDir(workRoot);
                var chars = 0;
                var stages = 0;
                var songs = 0;
                var pressor = new PressorService();

                foreach (var row in charDelta.Where(r => !r.Same))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (IsNonRosterCharacter(row.Id))
                    {
                        skipped++;
                        DebugLogger.Log("[pack_install] skip non-roster id=" + row.Id);
                        continue;
                    }
                    // Sandbox client maps list stock Beta fighters Shell may omit (sora, etc.).
                    // Those are vanilla — only changed stock ids become default alts. New fighters
                    // come from workshop/data/character trees (and from FMC mapping deltas).
                    if (!row.ShellHasId && kind == PackKind.Sandbox)
                    {
                        skipped++;
                        DebugLogger.Log("[pack_install] skip vanilla-gap id=" + row.Id);
                        continue;
                    }
                    progress?.Report("Character " + row.Id + "…");
                    var swf = await ResolveSwfAsync(
                        workRoot, dataDir, row, "character", pressor, cancellationToken);
                    if (swf == null)
                    {
                        DebugLogger.Log("[pack_install] char miss id=" + row.Id);
                        continue;
                    }
                    if (row.ShellHasId)
                    {
                        var folder = CharacterAltsService.Install(
                            shellRoot, 0, row.Id, row.Id + " (pack)",
                            new[] { (row.Id, swf) }, sourceFolderName: row.Id, altDefault: true);
                        DebugLogger.Log($"[pack_install] alt id={row.Id} folder={folder}");
                    }
                    else
                    {
                        PlaceNewCharacter(shellRoot, row.Id, swf);
                        DebugLogger.Log($"[pack_install] char id={row.Id}");
                    }
                    chars++;
                }

                var stageImport = new ShellStageCloneService();
                foreach (var row in stageDelta.Where(r => !r.Same))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    progress?.Report("Stage " + row.Id + "…");
                    var swf = await ResolveSwfAsync(
                        workRoot, dataDir, row, "stage", pressor, cancellationToken);
                    if (swf == null)
                    {
                        DebugLogger.Log("[pack_install] stage miss id=" + row.Id);
                        continue;
                    }
                    await stageImport.ImportIntoShellAsync(
                        shellRoot, swf, null, progress, cancellationToken, skipFla: true,
                        displayName: row.Id);
                    DebugLogger.Log($"[pack_install] stage id={row.Id}");
                    stages++;
                }

                foreach (var row in musicDelta.Where(r => !r.Same))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    progress?.Report("Song " + row.Id + "…");
                    var swf = await ResolveSwfAsync(
                        workRoot, dataDir, row, "music", pressor, cancellationToken);
                    if (swf == null)
                    {
                        DebugLogger.Log("[pack_install] song miss id=" + row.Id);
                        continue;
                    }
                    PlaceSong(shellRoot, row.Id, swf);
                    DebugLogger.Log($"[pack_install] song id={row.Id}");
                    songs++;
                }

                chars += InstallTreeCharacters(shellRoot, workRoot, progress);
                stages += await InstallTreeStages(shellRoot, workRoot, progress, cancellationToken);
                songs += InstallWorkshopMusic(shellRoot, workRoot, shellMap, progress);

                var loose = await InstallLooseDataSwfs(
                    shellRoot, workRoot, shellMap, progress, cancellationToken);
                chars += loose.Chars;
                stages += loose.Stages;
                songs += loose.Songs;
                skipped += loose.Skipped;

                sw.Stop();
                DebugLogger.Log(
                    $"[pack_install] done kind={kind} chars={chars} stages={stages} songs={songs} " +
                    $"skip={skipped} ms={sw.ElapsedMilliseconds}");
                progress?.Report($"Pack done — {chars} chars, {stages} stages, {songs} songs.");
                return new InstallResult
                {
                    Kind = kind,
                    Characters = chars,
                    Stages = stages,
                    Songs = songs,
                    SkippedVanilla = skipped,
                    ElapsedMs = sw.ElapsedMilliseconds
                };
            }
            finally
            {
                if (tempJob != null)
                {
                    try { Directory.Delete(tempJob, recursive: true); } catch { /* ignore */ }
                }
            }
        }

        private static PackKind? DetectFolder(string root)
        {
            if (File.Exists(Path.Combine(root, "assets", "config", "mappings.json")))
                return PackKind.FmcBeta;
            if (Directory.Exists(Path.Combine(root, "workshop"))
                || File.Exists(Path.Combine(root, "Sandbox.exe"))
                || File.Exists(Path.Combine(root, "SSF2 Sandbox.exe"))
                || File.Exists(Path.Combine(root, "META-INF", "AIR", "version.xml")))
                return PackKind.Sandbox;
            var data = Path.Combine(root, "data");
            if (!Directory.Exists(data))
                return null;
            var hasDat = Directory.EnumerateFiles(data, "DAT*.ssf").Any();
            var hasChar = Directory.Exists(Path.Combine(data, "character"));
            var hasStage = Directory.Exists(Path.Combine(data, "stage"));
            if (hasDat && (File.Exists(Path.Combine(root, "SSF2.swf")) || hasChar))
            {
                if (hasChar && hasStage && !hasDat)
                    return PackKind.FmcNineB;
                if (hasDat)
                    return PackKind.Sandbox;
            }
            if (hasChar && hasStage)
                return PackKind.FmcNineB;
            return null;
        }

        private static PackKind? DetectArchive(string archivePath)
        {
            try
            {
                if (Path.GetExtension(archivePath).Equals(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    using var zip = ZipFile.OpenRead(archivePath);
                    var names = zip.Entries.Select(e => e.FullName.Replace('\\', '/')).ToList();
                    return DetectFromEntryNames(names);
                }
                using var archive = ArchiveFactory.OpenArchive(archivePath);
                var keys = archive.Entries.Where(e => !e.IsDirectory).Select(e => (e.Key ?? "").Replace('\\', '/')).ToList();
                return DetectFromEntryNames(keys);
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[pack_install] detect archive fail " + ex.Message);
                return null;
            }
        }

        private static PackKind? DetectFromEntryNames(IReadOnlyList<string> names)
        {
            bool Has(string fragment) =>
                names.Any(n => n.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0);
            if (Has("assets/config/mappings.json"))
                return PackKind.FmcBeta;
            if (Has("Sandbox.exe") || Has("SSF2 Sandbox.exe") || Has("META-INF/AIR/version.xml")
                || Has("workshop/") || names.Count(n => Regex.IsMatch(Path.GetFileName(n), @"^DAT\d+\.ssf$", RegexOptions.IgnoreCase)) > 20)
                return PackKind.Sandbox;
            if (Has("data/character/") && Has("data/stage/"))
                return PackKind.FmcNineB;
            return null;
        }

        private static JObject LoadShellMappings(string shellRoot)
        {
            foreach (var rel in new[]
                     {
                         Path.Combine("data", "misc", "mappings.json"),
                         Path.Combine("assets", "config", "mappings.json")
                     })
            {
                var path = Path.Combine(shellRoot, rel);
                if (!File.Exists(path))
                    continue;
                try
                {
                    return JObject.Parse(File.ReadAllText(path));
                }
                catch (Exception ex)
                {
                    DebugLogger.Log("[pack_install] shell map fail " + ex.Message);
                }
            }
            var hit = PackMappingsFinder.Find(shellRoot);
            return hit?.Document ?? new JObject();
        }

        private sealed class DeltaRow
        {
            public string Id { get; init; } = "";
            public JObject PackRow { get; init; } = new();
            public bool ShellHasId { get; init; }
            public bool Same { get; init; }
        }

        private static IEnumerable<DeltaRow> DeltaRows(JObject packDoc, JObject shellDoc, string category)
        {
            var packCat = packDoc[category] as JObject ?? new JObject();
            var shellCat = shellDoc[category] as JObject ?? new JObject();
            foreach (var prop in packCat.Properties())
            {
                if (prop.Value is not JObject row)
                    continue;
                if (IsMarkerId(prop.Name))
                    continue;
                var shellRow = shellCat[prop.Name] as JObject;
                var shellHas = shellRow != null;
                var same = shellHas && RowsMatch(row, shellRow!);
                yield return new DeltaRow
                {
                    Id = prop.Name,
                    PackRow = row,
                    ShellHasId = shellHas,
                    Same = same
                };
            }
        }

        /// <summary>FMC uses fake mapping keys like <c>>>> BETA_MARKS</c> / <c>locked1</c> as section labels.</summary>
        private static bool IsMarkerId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return true;
            if (id.StartsWith(">>>", StringComparison.Ordinal))
                return true;
            if (id.StartsWith("locked", StringComparison.OrdinalIgnoreCase)
                && id.Length <= 10)
                return true;
            return false;
        }

        /// <summary>Boss / training / empty slots — never install as CSS fighters from a pack map.</summary>
        private static bool IsNonRosterCharacter(string id)
        {
            switch (id.Trim().ToLowerInvariant())
            {
                case "masterhand":
                case "crazyhand":
                case "dummies":
                case "dummy":
                case "sandbag":
                case "empty1":
                case "empty2":
                case "empty3":
                case "random":
                    return true;
                default:
                    return false;
            }
        }

        private static bool RowsMatch(JObject pack, JObject shell)
        {
            var pg = pack["guid"]?.ToString();
            var sg = shell["guid"]?.ToString();
            if (!string.IsNullOrWhiteSpace(pg) && !string.IsNullOrWhiteSpace(sg)
                && pg.Equals(sg, StringComparison.OrdinalIgnoreCase))
                return true;
            var pp = pack["file_pub"]?.ToString();
            var sp = shell["file_pub"]?.ToString();
            if (!string.IsNullOrWhiteSpace(pp) && !string.IsNullOrWhiteSpace(sp)
                && Path.GetFileName(pp).Equals(Path.GetFileName(sp), StringComparison.OrdinalIgnoreCase))
                return true;
            return false;
        }

        private static async Task<string?> ResolveSwfAsync(
            string workRoot,
            string? dataDir,
            DeltaRow row,
            string category,
            PressorService pressor,
            CancellationToken ct)
        {
            // Prefer already-extracted friendly file under data/{character|stage|sound}/ or workshop.
            var file = row.PackRow["file"]?.ToString();
            if (!string.IsNullOrWhiteSpace(file))
            {
                var leaf = Path.GetFileName(file);
                var stem = Path.GetFileNameWithoutExtension(leaf);
                foreach (var cand in CandidateFriendlyPaths(workRoot, category, leaf, stem))
                {
                    if (File.Exists(cand))
                        return await EnsurePlainSwfAsync(cand, pressor, ct);
                }
            }

            var pub = row.PackRow["file_pub"]?.ToString();
            if (string.IsNullOrWhiteSpace(pub))
                return null;
            var datName = Path.GetFileName(pub);
            foreach (var dir in new[] { dataDir, Path.Combine(workRoot, "data"), workRoot })
            {
                if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
                    continue;
                var datPath = Path.Combine(dir, datName);
                if (!File.Exists(datPath))
                    continue;
                try
                {
                    return await EnsurePlainSwfAsync(datPath, pressor, ct);
                }
                catch (Exception ex)
                {
                    DebugLogger.Log($"[pack_install] decompress fail {datName} {ex.Message}");
                }
            }
            return null;
        }

        private static IEnumerable<string> CandidateFriendlyPaths(
            string root, string category, string leaf, string stem)
        {
            var buckets = category switch
            {
                "character" => new[] { "character", Path.Combine("workshop", "character") },
                "stage" => new[] { "stage", "stages", Path.Combine("workshop", "stage") },
                "music" => new[] { "sound", "music", Path.Combine("workshop", "music") },
                _ => new[] { category }
            };
            foreach (var b in buckets)
            {
                yield return Path.Combine(root, "data", b, leaf);
                yield return Path.Combine(root, "data", b, stem + ".swf");
                yield return Path.Combine(root, "data", b, stem + ".ssf");
                yield return Path.Combine(root, b, leaf);
                yield return Path.Combine(root, b, stem, leaf);
                yield return Path.Combine(root, b, stem, stem + ".swf");
            }
        }

        private static async Task<string> EnsurePlainSwfAsync(
            string path, PressorService pressor, CancellationToken ct)
        {
            var raw = await File.ReadAllBytesAsync(path, ct);
            byte[] swf;
            try { swf = SwfPackage.ToSwf(raw); }
            catch
            {
                swf = pressor.Decompress(raw, out _);
            }
            if (path.EndsWith(".swf", StringComparison.OrdinalIgnoreCase)
                && swf.Length == raw.Length)
                return path;
            var outPath = Path.Combine(Path.GetDirectoryName(path)!, Path.GetFileNameWithoutExtension(path) + ".swf");
            if (File.Exists(outPath) && outPath.Equals(path, StringComparison.OrdinalIgnoreCase))
            {
                // Write beside as unpacked
                outPath = Path.Combine(ManagerTemp.NewJob("pack-swf"), Path.GetFileNameWithoutExtension(path) + ".swf");
            }
            Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
            await File.WriteAllBytesAsync(outPath, swf, ct);
            return outPath;
        }

        private static string PlaceNewCharacter(string shellRoot, string id, string swfPath, string? displayName = null)
        {
            var root = ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot);
            Directory.CreateDirectory(root);
            var shown = !string.IsNullOrWhiteSpace(displayName) ? displayName! : id;
            var folderName = CharacterCloneService.SanitizeExpansionFolderName(shown);
            if (string.IsNullOrWhiteSpace(folderName))
                folderName = CharacterCloneService.SanitizeExpansionFolderName(id);
            if (string.IsNullOrWhiteSpace(folderName))
                folderName = id;
            var dest = Path.Combine(root, folderName);
            Directory.CreateDirectory(dest);
            var target = Path.Combine(dest, id + ".swf");
            File.Copy(swfPath, target, overwrite: true);
            var info = ExpansionInfo.Load(dest);
            info["id"] = id;
            info["name"] = shown;
            info["displayName"] = shown;
            ExpansionInfo.Save(dest, info);
            return dest;
        }

        private static void PlaceSong(string shellRoot, string id, string swfPath)
        {
            var sound = Path.Combine(shellRoot, "data", "sound");
            Directory.CreateDirectory(sound);
            var dest = Path.Combine(sound, id + ".swf");
            var bytes = SwfPackage.ToSwf(File.ReadAllBytes(swfPath));
            File.WriteAllBytes(dest, bytes);
            try
            {
                ContentPackService.EnsureRoot(shellRoot);
                var index = ContentPackService.LoadIndex(shellRoot);
                ContentPackService.RegisterMusicPack(index, id);
                ContentPackService.SaveIndex(shellRoot, index);
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[pack_install] song pack skip " + ex.Message);
            }
        }

        private static int InstallTreeCharacters(string shellRoot, string workRoot, IProgress<string>? progress)
        {
            var n = 0;
            foreach (var tree in new[]
                     {
                         Path.Combine(workRoot, "workshop", "character"),
                         Path.Combine(workRoot, "data", "character")
                     })
            {
                if (!Directory.Exists(tree))
                    continue;
                foreach (var dir in Directory.GetDirectories(tree))
                {
                    var name = Path.GetFileName(dir);
                    if (name.StartsWith("_", StringComparison.Ordinal) || name.StartsWith("!", StringComparison.Ordinal)
                        || name.Equals("template", StringComparison.OrdinalIgnoreCase))
                        continue;
                    var swf = ExpansionInfo.FindPrimarySwf(dir)
                        ?? Directory.GetFiles(dir, "*.swf").FirstOrDefault()
                        ?? Directory.GetFiles(dir, "*.ssf").FirstOrDefault()
                        ?? Directory.GetFiles(dir, "data.swf").FirstOrDefault()
                        ?? Directory.GetFiles(dir, "data.ssf").FirstOrDefault();
                    if (swf == null)
                        continue;
                    progress?.Report("Workshop character " + name + "…");
                    var id = GuessId(dir, name);
                    string dest;
                    if (ShellHasCharacterId(shellRoot, id))
                    {
                        var rel = CharacterAltsService.Install(
                            shellRoot, 0, id, name,
                            new[] { (id, swf) }, sourceFolderName: name, altDefault: true);
                        dest = Path.Combine(ShellWorkspaceService.ExpansionsRoot(shellRoot), rel);
                        DebugLogger.Log($"[pack_install] alt id={id} via=tree");
                    }
                    else
                    {
                        dest = PlaceNewCharacter(shellRoot, id, swf, name);
                        DebugLogger.Log($"[pack_install] char id={id} via=tree");
                    }
                    var sidecars = BuilderImportService.InstallUsableCharacterSidecars(dir, dest);
                    DebugLogger.Log($"[pack_install] sidecars id={id} n={sidecars} folder={Path.GetFileName(dest)}");
                    n++;
                }
            }
            return n;
        }

        /// <summary>
        /// <c>workshop/music/&lt;Stage Name&gt;/*.mp3</c> → Uploaded Songs + that stage's playlist.
        /// </summary>
        private static int InstallWorkshopMusic(
            string shellRoot, string workRoot, JObject shellMap, IProgress<string>? progress)
        {
            var musicRoot = Path.Combine(workRoot, "workshop", "music");
            if (!Directory.Exists(musicRoot))
                return 0;
            var tracks = 0;
            foreach (var stageDir in Directory.GetDirectories(musicRoot))
            {
                var folderName = Path.GetFileName(stageDir);
                if (folderName.StartsWith("_", StringComparison.Ordinal)
                    || folderName.Equals("Menu", StringComparison.OrdinalIgnoreCase))
                {
                    // Menu MP3s stay for a later menu-music path; stage playlists only here.
                    continue;
                }
                var stageId = ResolveStageId(shellRoot, shellMap, folderName);
                if (string.IsNullOrWhiteSpace(stageId))
                {
                    DebugLogger.Log("[pack_install] music skip stage=" + folderName + " reason=no-stage-id");
                    continue;
                }
                var mp3s = Directory.GetFiles(stageDir, "*.mp3")
                    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                if (mp3s.Count == 0)
                    continue;
                progress?.Report($"Workshop music {folderName} ({mp3s.Count})…");
                var placed = 0;
                for (var i = 0; i < mp3s.Count; i++)
                {
                    var mp3 = mp3s[i];
                    var title = Path.GetFileNameWithoutExtension(mp3);
                    var trackId = "bgm_sbx_" + MenuSlotService.SanitizeId(stageId) + "_"
                        + MenuSlotService.SanitizeId(title);
                    if (string.IsNullOrWhiteSpace(MenuSlotService.SanitizeId(title)))
                        trackId = "bgm_sbx_" + MenuSlotService.SanitizeId(stageId) + "_" + (i + 1);
                    var id = StageSongStore.WriteMp3File(shellRoot, stageId!, trackId, title, mp3);
                    if (id != null)
                        placed++;
                }
                DebugLogger.Log($"[pack_install] music stage={stageId} tracks={placed}");
                tracks += placed;
            }
            return tracks;
        }

        private static string? ResolveStageId(string shellRoot, JObject shellMap, string folderName)
        {
            var want = MenuSlotService.SanitizeId(folderName);
            if (shellMap["stage"] is JObject stages)
            {
                if (stages[want] != null)
                    return want;
                foreach (var p in stages.Properties())
                {
                    var name = p.Value?["name"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(name)
                        && (name.Equals(folderName, StringComparison.OrdinalIgnoreCase)
                            || MenuSlotService.SanitizeId(name).Equals(want, StringComparison.OrdinalIgnoreCase)))
                        return p.Name;
                    if (p.Name.Equals(want, StringComparison.OrdinalIgnoreCase))
                        return p.Name;
                }
            }
            var expansions = ShellWorkspaceService.StageExpansionsDirectory(shellRoot);
            if (Directory.Exists(expansions))
            {
                foreach (var dir in Directory.GetDirectories(expansions))
                {
                    var leaf = Path.GetFileName(dir);
                    if (leaf.Equals(folderName, StringComparison.OrdinalIgnoreCase)
                        || MenuSlotService.SanitizeId(leaf).Equals(want, StringComparison.OrdinalIgnoreCase))
                        return ShellCharacterCloneService.ExpansionGameId(leaf);
                    try
                    {
                        var info = ExpansionInfo.Load(dir);
                        var id = info["id"]?.ToString();
                        var shown = info["displayName"]?.ToString() ?? info["name"]?.ToString();
                        if (!string.IsNullOrWhiteSpace(shown)
                            && shown.Equals(folderName, StringComparison.OrdinalIgnoreCase)
                            && !string.IsNullOrWhiteSpace(id))
                            return id;
                    }
                    catch { /* ignore */ }
                }
            }
            return string.IsNullOrWhiteSpace(want) ? null : want;
        }

        private static async Task<int> InstallTreeStages(
            string shellRoot, string workRoot, IProgress<string>? progress, CancellationToken ct)
        {
            var n = 0;
            var stageImport = new ShellStageCloneService();
            foreach (var tree in new[]
                     {
                         Path.Combine(workRoot, "workshop", "stage"),
                         Path.Combine(workRoot, "data", "stage")
                     })
            {
                if (!Directory.Exists(tree))
                    continue;
                foreach (var dir in Directory.GetDirectories(tree))
                {
                    var name = Path.GetFileName(dir);
                    if (name.StartsWith("_", StringComparison.Ordinal) || name.StartsWith("!", StringComparison.Ordinal))
                        continue;
                    var swf = ExpansionInfo.FindPrimarySwf(dir)
                        ?? Directory.GetFiles(dir, "*.swf").FirstOrDefault()
                        ?? Directory.GetFiles(dir, "*.ssf").FirstOrDefault();
                    if (swf == null)
                        continue;
                    progress?.Report("Workshop stage " + name + "…");
                    await stageImport.ImportIntoShellAsync(
                        shellRoot, swf, null, progress, ct, skipFla: true, displayName: name);
                    DebugLogger.Log($"[pack_install] stage id={name} via=tree");
                    n++;
                }
            }
            return n;
        }

        private static bool ShellHasCharacterId(string shellRoot, string id)
        {
            var map = LoadShellMappings(shellRoot);
            if (map["character"] is JObject chars && chars[id] != null)
                return true;
            // Built-in stock set from mappings is enough; expansions already there still get alts.
            return false;
        }

        private static string GuessId(string folder, string folderName)
        {
            try
            {
                var info = ExpansionInfo.Load(folder);
                var id = info["id"]?.ToString();
                if (!string.IsNullOrWhiteSpace(id))
                    return id.Trim();
            }
            catch { /* ignore */ }
            var swf = ExpansionInfo.FindPrimarySwf(folder);
            if (swf != null)
            {
                var stem = Path.GetFileNameWithoutExtension(swf);
                if (!string.IsNullOrWhiteSpace(stem) && stem.Length < 40)
                    return stem;
            }
            return MenuSlotService.SanitizeId(folderName);
        }

        private static string? FindDataDir(string root)
        {
            var d = Path.Combine(root, "data");
            if (Directory.Exists(d))
                return d;
            foreach (var sub in Directory.Exists(root) ? Directory.GetDirectories(root) : Array.Empty<string>())
            {
                var nested = Path.Combine(sub, "data");
                if (Directory.Exists(nested))
                    return nested;
            }
            return Directory.Exists(d) ? d : null;
        }

        private static void EnsureAirAlias(string root)
        {
            var dest = Path.Combine(root, "SSF2.swf");
            if (File.Exists(dest))
                return;
            var src = Path.Combine(root, "META-INF", "AIR", "version.xml");
            if (!File.Exists(src))
                return;
            try
            {
                var head = new byte[3];
                using (var fs = File.OpenRead(src))
                {
                    if (fs.Read(head, 0, 3) < 3) return;
                }
                var sig = System.Text.Encoding.ASCII.GetString(head);
                if (sig is "FWS" or "CWS" or "ZWS")
                    File.Copy(src, dest, overwrite: false);
            }
            catch { /* ignore */ }
        }

        /// <summary>Mapping / AIR / workshop / plaintext trees + loose Sandbox SWFs — not the full DAT set.</summary>
        private static void ExtractMappingAndTrees(string archivePath, string dest)
        {
            ExtractMatching(archivePath, dest, (name, length) =>
            {
                var norm = name.Replace('\\', '/');
                var file = Path.GetFileName(name);
                if (file.Equals("mappings.json", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("Mappings.json", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("mappings.ssf", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("SSF2.swf", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("version.xml", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("application.xml", StringComparison.OrdinalIgnoreCase))
                    return true;
                if (norm.Contains("workshop/", StringComparison.OrdinalIgnoreCase)
                    && (file.EndsWith(".swf", StringComparison.OrdinalIgnoreCase)
                        || file.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase)
                        || file.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)
                        || file.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                        || file.EndsWith(".as", StringComparison.OrdinalIgnoreCase)
                        || file.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                        || file.Equals("info.json", StringComparison.OrdinalIgnoreCase)
                        || string.IsNullOrEmpty(file)))
                    return true;
                if (norm.Contains("data/character/", StringComparison.OrdinalIgnoreCase)
                    || norm.Contains("data/stage/", StringComparison.OrdinalIgnoreCase))
                    return true;
                // Sandbox dumps custom SWFs next to DAT## (V9B*, SBX*, …).
                if (IsLooseDataSwfName(norm, file))
                    return true;
                if (Regex.IsMatch(file, @"^DAT\d+\.ssf$", RegexOptions.IgnoreCase)
                    && length > 8_000 && length <= 400_000)
                    return true;
                return false;
            });
        }

        /// <summary>
        /// Top-level <c>data/Name.swf</c> that is not a DAT package — Sandbox extras outside mappings.
        /// </summary>
        private static bool IsLooseDataSwfName(string normPath, string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return false;
            var ext = Path.GetExtension(fileName);
            if (!ext.Equals(".swf", StringComparison.OrdinalIgnoreCase)
                && !ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase))
                return false;
            if (Regex.IsMatch(fileName, @"^DAT\d+\.(ssf|swf)$", RegexOptions.IgnoreCase))
                return false;
            if (fileName.Equals("SSF2.swf", StringComparison.OrdinalIgnoreCase))
                return false;
            // Only immediate data/ children (not data/character/…).
            var n = normPath.Replace('\\', '/');
            var slash = n.LastIndexOf('/');
            if (slash < 0)
                return false;
            var parent = slash > 0 ? n[..slash] : "";
            return parent.EndsWith("/data", StringComparison.OrdinalIgnoreCase)
                   || parent.Equals("data", StringComparison.OrdinalIgnoreCase);
        }

        private static async Task<(int Chars, int Stages, int Songs, int Skipped)> InstallLooseDataSwfs(
            string shellRoot,
            string workRoot,
            JObject shellMap,
            IProgress<string>? progress,
            CancellationToken ct)
        {
            var data = FindDataDir(workRoot);
            if (string.IsNullOrWhiteSpace(data) || !Directory.Exists(data))
                return (0, 0, 0, 0);

            var files = Directory.EnumerateFiles(data)
                .Where(p => IsLooseDataSwfName("data/" + Path.GetFileName(p), Path.GetFileName(p)))
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (files.Count == 0)
                return (0, 0, 0, 0);

            DebugLogger.Log($"[pack_install] loose scan n={files.Count}");
            var chars = 0;
            var stages = 0;
            var songs = 0;
            var skipped = 0;
            var stageImport = new ShellStageCloneService();
            var shellChars = shellMap["character"] as JObject ?? new JObject();
            var shellMusic = shellMap["music"] as JObject ?? new JObject();

            foreach (var path in files)
            {
                ct.ThrowIfCancellationRequested();
                var name = Path.GetFileName(path);
                progress?.Report("Loose " + name + "…");
                OneClickItem? item;
                try { item = OneClickReceive.TryClassifySwf(path); }
                catch (Exception ex)
                {
                    DebugLogger.Log($"[pack_install] loose fail {name} {ex.Message}");
                    skipped++;
                    continue;
                }
                if (item == null || string.IsNullOrWhiteSpace(item.Id))
                {
                    skipped++;
                    DebugLogger.Log($"[pack_install] loose skip name={name} reason=unclassified");
                    continue;
                }
                if (item.Kind == OneClickKind.Costume)
                {
                    skipped++;
                    continue;
                }
                if (item.Kind == OneClickKind.Character && IsNonRosterCharacter(item.Id!))
                {
                    skipped++;
                    DebugLogger.Log($"[pack_install] loose skip non-roster id={item.Id}");
                    continue;
                }

                try
                {
                    if (item.Kind == OneClickKind.Character)
                    {
                        var id = item.Id!;
                        var display = !string.IsNullOrWhiteSpace(item.OriginalName)
                            ? item.OriginalName!
                            : Path.GetFileNameWithoutExtension(name);
                        if (shellChars[id] != null)
                        {
                            CharacterAltsService.Install(
                                shellRoot, 0, id, display,
                                new[] { (id, path) }, sourceFolderName: display, altDefault: true);
                            DebugLogger.Log($"[pack_install] loose kind=Character id={id} via=alt");
                        }
                        else
                        {
                            PlaceNewCharacter(shellRoot, id, path);
                            var placed = Path.Combine(
                                ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot),
                                CharacterCloneService.SanitizeExpansionFolderName(id));
                            if (Directory.Exists(placed))
                            {
                                var info = ExpansionInfo.Load(placed);
                                info["name"] = display;
                                info["displayName"] = display;
                                ExpansionInfo.Save(placed, info);
                            }
                            DebugLogger.Log($"[pack_install] loose kind=Character id={id}");
                        }
                        chars++;
                    }
                    else if (item.Kind == OneClickKind.Stage)
                    {
                        var display = !string.IsNullOrWhiteSpace(item.OriginalName)
                            ? item.OriginalName!
                            : Path.GetFileNameWithoutExtension(name);
                        await stageImport.ImportIntoShellAsync(
                            shellRoot, path, null, progress, ct, skipFla: true, displayName: display);
                        DebugLogger.Log($"[pack_install] loose kind=Stage id={item.Id}");
                        stages++;
                    }
                    else if (item.Kind == OneClickKind.Song)
                    {
                        // Stock song id already on Shell — leave vanilla BGM alone.
                        if (shellMusic[item.Id!] != null)
                        {
                            skipped++;
                            DebugLogger.Log($"[pack_install] loose skip song vanilla id={item.Id}");
                            continue;
                        }
                        PlaceSong(shellRoot, item.Id!, path);
                        DebugLogger.Log($"[pack_install] loose kind=Song id={item.Id}");
                        songs++;
                    }
                    else
                    {
                        skipped++;
                    }
                }
                catch (Exception ex)
                {
                    DebugLogger.Log($"[pack_install] loose place fail {name} {ex.Message}");
                    skipped++;
                }
            }

            return (chars, stages, songs, skipped);
        }

        private static void ExtractMatching(string archivePath, string dest, Func<string, long, bool> want)
        {
            if (Path.GetExtension(archivePath).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            {
                using var zip = ZipFile.OpenRead(archivePath);
                foreach (var e in zip.Entries)
                {
                    if (string.IsNullOrEmpty(e.Name) || !want(e.FullName, e.Length))
                        continue;
                    var outPath = Path.Combine(dest, e.FullName.Replace('/', Path.DirectorySeparatorChar));
                    Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
                    e.ExtractToFile(outPath, overwrite: true);
                }
                return;
            }
            using var archive = ArchiveFactory.OpenArchive(archivePath);
            foreach (var e in archive.Entries.Where(x => !x.IsDirectory))
            {
                var key = e.Key ?? "";
                if (!want(key, e.Size))
                    continue;
                var outPath = Path.Combine(dest, key.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
                e.WriteToFile(outPath, new ExtractionOptions { Overwrite = true });
            }
        }
    }
}
