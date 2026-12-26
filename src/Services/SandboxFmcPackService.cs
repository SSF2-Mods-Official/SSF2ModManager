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

        public sealed record VanillaCharacterOption(
            string Id,
            string DisplayName,
            string SourcePath,
            string PackLabel);

        public sealed class InstallResult
        {
            public PackKind Kind { get; init; }
            public int Characters { get; init; }
            public int Stages { get; init; }
            public int Songs { get; init; }
            public int SkippedVanilla { get; init; }
            public long ElapsedMs { get; init; }
            /// <summary>Expansion folder names for Soft extract (new characters only — not alts).</summary>
            public IReadOnlyList<string> PlacedCharacters { get; init; } = Array.Empty<string>();
            /// <summary>Expansion folder names for Soft extract stagepreview capture.</summary>
            public IReadOnlyList<string> PlacedStages { get; init; } = Array.Empty<string>();
            /// <summary>Alt pack paths relative to expansions/ (Keep + uninstall).</summary>
            public IReadOnlyList<string> PlacedAlts { get; init; } = Array.Empty<string>();
            /// <summary>Vanilla-ID characters in the pack that the user may optionally install as Alts.</summary>
            public IReadOnlyList<VanillaCharacterOption> VanillaCharacterOptions { get; init; } = Array.Empty<VanillaCharacterOption>();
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
                workRoot = UnwrapSingleRoot(workRoot);
                EnsureAirAlias(workRoot);
                var packMap = PackMappingsFinder.Find(workRoot)
                    ?? throw new InvalidOperationException("Could not find mappings in that pack.");
                var shellMap = LoadShellMappings(shellRoot);
                // Pack mappings already split beta (`character` / `stage`) vs 0.9b (`character_9b`).
                // Row `name` is the Keep / SSS label — do not substitute the id.
                var charDelta = DeltaRows(packMap.Document, shellMap, "character")
                    .Concat(DeltaRows(packMap.Document, shellMap, "character_9b")
                        .Select(r => WithShellCharacterFallback(r, shellMap)))
                    .GroupBy(r => r.Id, StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First())
                    .ToList();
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
                    // Also pull the pack's misc DAT (for Misc.as costumes) when plaintext misc.ssf isn't already extracted.
                    if (FindMiscSwfPath(workRoot, packMap.Document) == null)
                    {
                        var miscDat = FindMiscDatNameFromManifest(workRoot)
                            ?? (packMap.Document["misc"] as JObject)?["misc"]?["file_pub"]?.ToString();
                        if (!string.IsNullOrWhiteSpace(miscDat))
                            need.Add(Path.GetFileName(miscDat));
                    }
                    if (need.Count > 0)
                    {
                        DebugLogger.Log($"[pack_install] extract dats n={need.Count}");
                        progress?.Report($"Extracting {need.Count} changed DAT(s)…");
                        await Task.Run(() => ExtractMatching(packPath, tempJob, (name, _) =>
                            need.Contains(Path.GetFileName(name))), cancellationToken)
                            .ConfigureAwait(false);
                        DebugLogger.Log($"[pack_install] extract dats done n={need.Count}");
                    }
                }

                var dataDir = FindDataDir(workRoot);
                var chars = 0;
                var stages = 0;
                var songs = 0;
                var placedChars = new List<string>();
                var charMappingIds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                var placedStages = new List<string>();
                var stageMappingIds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                var placedAlts = new List<string>();
                var vanillaOptions = new List<VanillaCharacterOption>();
                var packLabel = Path.GetFileNameWithoutExtension(packPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                if (string.IsNullOrWhiteSpace(packLabel))
                    packLabel = "Modpack";
                string? vanillaStageDir = null;
                foreach (var row in charDelta.Where(r => r.Same))
                {
                    if (IsNonRosterCharacter(row.Id) || IsMarkerId(row.Id))
                        continue;
                    var existingSwf = FindPackCharacterFile(workRoot, dataDir, row);
                    if (string.IsNullOrWhiteSpace(existingSwf) || !File.Exists(existingSwf))
                        continue;
                    var srcPath = existingSwf;
                    if (tempJob != null)
                    {
                        vanillaStageDir ??= ManagerTemp.NewJob("pack-vanilla-alts");
                        Directory.CreateDirectory(vanillaStageDir);
                        var staged = Path.Combine(vanillaStageDir, row.Id + Path.GetExtension(existingSwf));
                        try
                        {
                            File.Copy(existingSwf, staged, overwrite: true);
                            srcPath = staged;
                        }
                        catch { continue; }
                    }
                    var shown = PackRowDisplayName(row.PackRow, row.Id);
                    vanillaOptions.Add(new VanillaCharacterOption(row.Id, shown, srcPath, packLabel));
                }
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
                    var shown = PackRowDisplayName(row.PackRow, row.Id);
                    progress?.Report("Character " + shown + "…");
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
                            shellRoot, 0, row.Id, shown + " (pack)",
                            new[] { (row.Id, swf) }, sourceFolderName: row.Id, altDefault: true);
                        var altDest = Path.Combine(ShellWorkspaceService.ExpansionsRoot(shellRoot), folder);
                        BuilderImportService.InstallFmcCharCostume(workRoot, row.Id, altDest, swf);
                        placedAlts.Add(folder);
                        DebugLogger.Log($"[pack_install] alt id={row.Id} name={shown} folder={folder}");
                    }
                    else
                    {
                        var dest = await PlaceNewCharacterAsync(
                            shellRoot, row.Id, swf, shown, progress, cancellationToken).ConfigureAwait(false);
                        BuilderImportService.InstallFmcCharCostume(workRoot, row.Id, dest, swf);
                        var charLeaf = Path.GetFileName(dest);
                        placedChars.Add(charLeaf);
                        charMappingIds[charLeaf] = row.Id;
                        DebugLogger.Log($"[pack_install] char id={row.Id} name={shown} folder={charLeaf}");
                    }
                    chars++;
                }

                MappingsEditService? mapsEdit = null;
                JObject? mapsDoc = null;
                async Task EnsureMapsAsync()
                {
                    if (mapsDoc != null)
                        return;
                    mapsEdit = new MappingsEditService();
                    mapsDoc = await mapsEdit.LoadDocumentAsync(
                        shellRoot, exportIfMissing: true, cancellationToken: cancellationToken)
                        .ConfigureAwait(false);
                }

                var stageNames = 0;
                foreach (var row in stageDelta)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    string? stageDest = null;
                    string? sourceSwf = null;
                    if (!row.Same)
                    {
                        var packName = PackRowDisplayName(row.PackRow, row.Id);
                        progress?.Report("Stage " + packName + "…");
                        var swf = await ResolveSwfAsync(
                            workRoot, dataDir, row, "stage", pressor, cancellationToken);
                        if (swf == null)
                        {
                            DebugLogger.Log("[pack_install] stage miss id=" + row.Id);
                            continue;
                        }
                        sourceSwf = swf;
                        // Folder + SWF leaf = display name; info.id stays the linkage.
                        stageDest = PlaceNewStage(shellRoot, swf, packName);
                        if (stageDest != null)
                        {
                            var stageLeaf = Path.GetFileName(stageDest);
                            placedStages.Add(stageLeaf);
                            stageMappingIds[stageLeaf] = row.Id;
                            DebugLogger.Log(
                                $"[pack_install] stage id={row.Id} name={packName} via=place folder={stageLeaf}");
                            stages++;
                        }
                    }
                    else
                    {
                        stageDest = FindStageFolderByLinkage(shellRoot, row.Id);
                    }
                    if (stageDest == null)
                        continue;
                    var shown = PackRowDisplayName(row.PackRow, row.Id);
                    var storedId = ExpansionInfo.Load(stageDest)["id"]?.ToString() ?? row.Id;
                    storedId = ParkStockStageId(shellRoot, storedId, stageDest);
                    ApplyStageDisplayName(stageDest, storedId, shown);
                    await EnsureMapsAsync().ConfigureAwait(false);
                    OneClickReceive.NameStage(
                        mapsDoc!, Path.GetFileName(stageDest), storedId, shown, sourceSwf);
                    if (!string.Equals(storedId, row.Id, StringComparison.OrdinalIgnoreCase))
                        OneClickReceive.RestoreStockStageFile(mapsDoc!, row.Id, shown);
                    stageNames++;
                }

                foreach (var row in musicDelta.Where(r => !r.Same))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    progress?.Report("Song " + row.Id + "…");
                    var swf = await ResolveSwfAsync(
                        workRoot, dataDir, row, "music", pressor, cancellationToken)
                        .ConfigureAwait(false);
                    if (swf == null)
                    {
                        DebugLogger.Log("[pack_install] song miss id=" + row.Id);
                        continue;
                    }
                    await EnsureMapsAsync().ConfigureAwait(false);
                    var packGuid = row.PackRow["guid"]?.ToString();
                    PlaceSong(shellRoot, row.Id, swf, packGuid, mapsDoc);
                    DebugLogger.Log($"[pack_install] song id={row.Id}");
                    songs++;
                }
                if (mapsDoc != null && mapsEdit != null)
                {
                    progress?.Report("Saving pack names…");
                    // Shell loads data/misc/mappings.json at boot — no mappings.swf rewrite.
                    await mapsEdit.SaveDocumentAsync(shellRoot, mapsDoc, cancellationToken)
                        .ConfigureAwait(false);
                    DebugLogger.Log(
                        $"[pack_install] map save stages={stageNames} songs={songs}");
                }

                var treeChars = await InstallTreeCharactersAsync(
                    shellRoot, workRoot, progress, placedChars, placedAlts, charMappingIds, cancellationToken).ConfigureAwait(false);
                chars += treeChars;
                stages += InstallTreeStages(shellRoot, workRoot, shellMap, packMap.Document, progress, placedStages);
                songs += InstallWorkshopMusic(shellRoot, workRoot, shellMap, progress);

                var loose = await InstallLooseDataSwfs(
                    shellRoot, workRoot, shellMap, progress, charMappingIds, cancellationToken);
                chars += loose.Chars;
                stages += loose.Stages;
                songs += loose.Songs;
                skipped += loose.Skipped;
                placedChars.AddRange(loose.PlacedCharacters);
                placedStages.AddRange(loose.PlacedStages);
                placedAlts.AddRange(loose.PlacedAlts);

                placedChars = placedChars.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                placedStages = placedStages.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                placedAlts = placedAlts.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

                if (kind == PackKind.FmcBeta || kind == PackKind.FmcNineB)
                {
                    progress?.Report("Stamping FMC misc art…");
                    FmcMiscArt.StampFromPack(
                        workRoot, shellRoot, placedChars.Concat(placedAlts).ToList(), placedStages, progress, stageMappingIds, charMappingIds);
                }

                await InstallMiscCostumesAsync(
                    workRoot, shellRoot, packMap.Document, placedChars, placedAlts, charMappingIds, progress, cancellationToken)
                    .ConfigureAwait(false);

                sw.Stop();
                DebugLogger.Log(
                    $"[pack_install] done kind={kind} chars={chars} stages={stages} songs={songs} " +
                    $"skip={skipped} ms={sw.ElapsedMilliseconds} soft_chars={placedChars.Count} " +
                    $"soft_stages={placedStages.Count} soft_alts={placedAlts.Count}");
                progress?.Report($"Pack done — {chars} chars, {stages} stages, {songs} songs.");
                return new InstallResult
                {
                    Kind = kind,
                    Characters = chars,
                    Stages = stages,
                    Songs = songs,
                    SkippedVanilla = skipped,
                    ElapsedMs = sw.ElapsedMilliseconds,
                    PlacedCharacters = placedChars,
                    PlacedStages = placedStages,
                    PlacedAlts = placedAlts,
                    VanillaCharacterOptions = vanillaOptions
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
            root = UnwrapSingleRoot(root);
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
            var clean = names.Where(n => !IsMacOsJunkEntry(n)).ToList();
            bool Has(string fragment) =>
                clean.Any(n => n.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0);
            if (Has("assets/config/mappings.json"))
                return PackKind.FmcBeta;
            var voicePack = clean.Any(n => n.Contains("Voices/", StringComparison.OrdinalIgnoreCase)
                                           || n.Contains("Voices\\", StringComparison.OrdinalIgnoreCase));
            if (Has("Sandbox.exe") || Has("SSF2 Sandbox.exe") || Has("META-INF/AIR/version.xml")
                || Has("workshop/")
                || (!voicePack && clean.Count(n => Regex.IsMatch(Path.GetFileName(n), @"^DAT\d+\.ssf$", RegexOptions.IgnoreCase)) > 20))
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

        private static string? FindPackCharacterFile(string workRoot, string? dataDir, DeltaRow row)
        {
            var rel = row.PackRow["file"]?.ToString() ?? row.PackRow["file_pub"]?.ToString() ?? "";
            var leaf = string.IsNullOrWhiteSpace(rel) ? row.Id + ".ssf" : Path.GetFileName(rel);
            var stem = Path.GetFileNameWithoutExtension(leaf);
            var candidates = new List<string>
            {
                Path.Combine(workRoot, "data", "character", leaf),
                Path.Combine(workRoot, "data", "character", stem + ".swf"),
                Path.Combine(workRoot, "data", "character", stem + ".ssf"),
                Path.Combine(workRoot, "workshop", "character", stem, leaf),
                Path.Combine(workRoot, "workshop", "character", stem, stem + ".swf"),
                Path.Combine(workRoot, "character", leaf)
            };
            if (!string.IsNullOrWhiteSpace(dataDir))
            {
                candidates.Add(Path.Combine(dataDir!, "character", row.Id + ".swf"));
                candidates.Add(Path.Combine(dataDir!, "character", row.Id + ".ssf"));
            }
            foreach (var cand in candidates)
            {
                if (!string.IsNullOrWhiteSpace(cand) && File.Exists(cand))
                    return cand;
            }
            return null;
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

        private static async Task<string> PlaceNewCharacterAsync(
            string shellRoot,
            string id,
            string swfPath,
            string? displayName = null,
            IProgress<string>? progress = null,
            CancellationToken ct = default)
        {
            var root = ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot);
            Directory.CreateDirectory(root);
            // Prefer caller label, else SWF displayName (Gohan), else linkage id.
            var shown = !string.IsNullOrWhiteSpace(displayName) ? displayName!.Trim() : "";
            if (CharacterFolderNormalize.IsExactPackIdPlaceholder(shown, id))
            {
                try
                {
                    var fromSwf = ExpansionArtIdentity.ResolveFile(swfPath, id).DisplayName?.Trim();
                    if (!string.IsNullOrWhiteSpace(fromSwf)
                        && !CharacterFolderNormalize.IsExactPackIdPlaceholder(fromSwf, id))
                        shown = fromSwf!;
                }
                catch { /* keep shown */ }
            }
            if (string.IsNullOrWhiteSpace(shown))
                shown = id;
            var baseFolder = CharacterCloneService.SanitizeExpansionFolderName(shown);
            if (string.IsNullOrWhiteSpace(baseFolder))
                baseFolder = CharacterCloneService.SanitizeExpansionFolderName(id);
            if (string.IsNullOrWhiteSpace(baseFolder))
                baseFolder = id;

            // Never clobber an existing different character mod that shares this folder or id.
            // If an existing folder already has the exact same SWF bytes, reuse it in place.
            var inHash = FileSha256Hex(swfPath);
            var existingSameHash = FindExistingCharacterBySwfHash(root, inHash);
            if (existingSameHash != null)
            {
                return existingSameHash;
            }

            var folderName = baseFolder;
            var targetId = id;
            var needsClone = HasDifferentCharacterCollision(root, folderName, targetId);
            if (needsClone)
            {
                var n = 2;
                while (Directory.Exists(Path.Combine(root, baseFolder + " " + n))
                    || HasCharacterWithId(root, id + "_" + n))
                {
                    n++;
                }
                folderName = baseFolder + " " + n;
                targetId = id + "_" + n;
            }

            var dest = Path.Combine(root, folderName);
            Directory.CreateDirectory(dest);
            var target = Path.Combine(dest, folderName + ".swf");

            if (needsClone)
            {
                progress?.Report($"Cloning {shown} → {folderName} ({targetId})…");
                var cloneWork = ManagerTemp.NewJob("pack-char-clone");
                Directory.CreateDirectory(cloneWork);
                try
                {
                    var cloner = new CharacterCloneService();
                    var res = await cloner.CloneAsync(new CharacterCloneRequest
                    {
                        SourcePath = swfPath,
                        OldName = id,
                        NewName = targetId,
                        DisplayName = shown,
                        OutputDirectory = cloneWork
                    }, progress, ct).ConfigureAwait(false);
                    if (!string.IsNullOrWhiteSpace(res.OutputSwfPath) && File.Exists(res.OutputSwfPath))
                    {
                        File.Copy(res.OutputSwfPath, target, overwrite: true);
                        DebugLogger.Log($"[pack_install] char clone {id} -> {targetId} folder={folderName}");
                    }
                    else
                    {
                        File.Copy(swfPath, target, overwrite: true);
                    }
                }
                catch (Exception ex)
                {
                    DebugLogger.Log($"[pack_install] char clone fallback {id}->{targetId}: {ex.Message}");
                    File.Copy(swfPath, target, overwrite: true);
                }
                finally
                {
                    try { Directory.Delete(cloneWork, recursive: true); } catch { /* ignore */ }
                }
            }
            else
            {
                File.Copy(swfPath, target, overwrite: true);
            }

            var info = ExpansionInfo.Load(dest);
            info["id"] = targetId;
            info["name"] = shown;
            info.Remove("displayName");
            ExpansionInfo.Save(dest, info);
            return dest;
        }

        private static string FileSha256Hex(string path)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            using var fs = File.OpenRead(path);
            return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");
        }

        private static string? FindExistingCharacterBySwfHash(string charRoot, string shaHex)
        {
            if (string.IsNullOrWhiteSpace(shaHex) || !Directory.Exists(charRoot))
                return null;
            foreach (var dir in Directory.GetDirectories(charRoot))
            {
                var info = ExpansionInfo.Load(dir);
                if (!string.IsNullOrWhiteSpace(info["alts"]?.ToString()))
                    continue;
                var swf = ExpansionInfo.FindPrimarySwf(dir);
                if (swf == null || !File.Exists(swf))
                    continue;
                try
                {
                    if (string.Equals(FileSha256Hex(swf), shaHex, StringComparison.OrdinalIgnoreCase))
                        return dir;
                }
                catch { /* ignore */ }
            }
            return null;
        }

        private static bool HasDifferentCharacterCollision(string charRoot, string folderName, string id)
        {
            var exactDir = Path.Combine(charRoot, folderName);
            if (Directory.Exists(exactDir) && ExpansionInfo.FindPrimarySwf(exactDir) != null)
                return true;
            return HasCharacterWithId(charRoot, id);
        }

        private static bool HasCharacterWithId(string charRoot, string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !Directory.Exists(charRoot))
                return false;
            foreach (var dir in Directory.GetDirectories(charRoot))
            {
                var info = ExpansionInfo.Load(dir);
                if (!string.IsNullOrWhiteSpace(info["alts"]?.ToString()))
                    continue;
                var existingId = info["id"]?.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(existingId)
                    && existingId.Equals(id, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Fast pack stage place: keep SWF linkage as <c>info.id</c> (no clone rename / API scan).
        /// Folder and SWF leaf use <paramref name="displayName"/> (pack mappings <c>name</c>).
        /// A folder that already has this linkage is overwritten in place.
        /// </summary>
        public static string? PlaceNewStage(
            string shellRoot,
            string swfPath,
            string? displayName = null,
            string? preferredFolder = null)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || !Directory.Exists(shellRoot))
                return null;
            if (string.IsNullOrWhiteSpace(swfPath) || !File.Exists(swfPath))
                return null;
            var bytes = SwfPackage.ToSwf(File.ReadAllBytes(swfPath));
            if (SwfPackage.IsCharacter(bytes))
                return null;
            var (linkage, shownFromSwf) = ShellStageCloneService.ReadStageImportIdentity(bytes);
            if (string.IsNullOrWhiteSpace(linkage) || !CharacterCloneService.IsPlainLinkage(linkage))
                return null;
            var shown = !string.IsNullOrWhiteSpace(displayName)
                ? displayName!.Trim()
                : (!string.IsNullOrWhiteSpace(shownFromSwf) ? shownFromSwf! : linkage);
            // preferredFolder only when caller must force a leaf; default is the display name.
            var folderSeed = !string.IsNullOrWhiteSpace(preferredFolder) ? preferredFolder!.Trim() : shown;
            var folderName = CharacterCloneService.SanitizeExpansionFolderName(folderSeed);
            if (string.IsNullOrWhiteSpace(folderName))
                folderName = CharacterCloneService.SanitizeExpansionFolderName(linkage);
            if (string.IsNullOrWhiteSpace(folderName))
                folderName = linkage;
            var root = ShellWorkspaceService.StageExpansionsDirectory(shellRoot);
            Directory.CreateDirectory(root);
            var existing = FindStageFolderByLinkage(shellRoot, linkage);
            var dest = existing ?? Path.Combine(root, folderName!);
            if (existing == null && Directory.Exists(dest))
            {
                string? existingId = null;
                try { existingId = ExpansionInfo.Load(dest)["id"]?.ToString(); }
                catch { /* ignore */ }
                if (string.IsNullOrWhiteSpace(existingId)
                    || !existingId.Equals(linkage, StringComparison.OrdinalIgnoreCase))
                {
                    // Different stage already owns this folder name — pick a free leaf.
                    var n = 2;
                    while (Directory.Exists(dest))
                    {
                        dest = Path.Combine(root, folderName + " " + n);
                        n++;
                    }
                }
                // Same linkage: overwrite in place so Soft extract still receives the folder.
            }
            Directory.CreateDirectory(dest);
            var swfDest = Path.Combine(dest, Path.GetFileName(dest) + ".swf");
            File.WriteAllBytes(swfDest, bytes);
            var preview = ShellStageCloneService.PreviewBesideSwf(swfPath);
            if (!string.IsNullOrWhiteSpace(preview) && File.Exists(preview))
                File.Copy(preview, Path.Combine(dest, "stagepreview.png"), overwrite: true);
            var storedId = ParkStockStageId(shellRoot, linkage, dest);
            var info = new JObject
            {
                ["name"] = shown,
                ["id"] = storedId,
                ["type"] = "Stage",
                ["enabled"] = true
            };
            File.WriteAllText(Path.Combine(dest, "info.json"), info.ToString(Newtonsoft.Json.Formatting.Indented));
            return dest;
        }

        /// <summary>Pack mappings row <c>name</c>, else the resource id.</summary>
        public static string PackRowDisplayName(JObject packRow, string id)
        {
            var name = packRow["name"]?.ToString()?.Trim();
            return string.IsNullOrWhiteSpace(name) ? id : name!;
        }

        private static DeltaRow WithShellCharacterFallback(DeltaRow row, JObject shellMap)
        {
            if (row.ShellHasId)
                return row;
            var stock = (shellMap["character"] as JObject)?[row.Id] as JObject;
            if (stock == null)
                return row;
            return new DeltaRow
            {
                Id = row.Id,
                PackRow = row.PackRow,
                ShellHasId = true,
                Same = RowsMatch(row.PackRow, stock)
            };
        }

        /// <summary>
        /// <c>data/stage/&lt;id&gt;.swf</c> keeps that id. The pack gets the next free id
        /// (<c>finaldestination</c> → <c>finaldestination2</c>).
        /// </summary>
        public static string ParkStockStageId(string shellRoot, string linkage, string? destFolder = null)
        {
            linkage = (linkage ?? "").Trim();
            if (string.IsNullOrWhiteSpace(linkage) || !IsStockStageSwf(shellRoot, linkage))
                return linkage;
            var stem = System.Text.RegularExpressions.Regex.Replace(linkage, @"\d+$", "");
            if (string.IsNullOrEmpty(stem))
                stem = linkage;
            for (var n = 2; n < 100; n++)
            {
                var id = stem + n;
                if (IsStockStageSwf(shellRoot, id))
                    continue;
                var owner = FindStageFolderByLinkage(shellRoot, id);
                if (owner == null
                    || (!string.IsNullOrWhiteSpace(destFolder)
                        && string.Equals(
                            Path.GetFullPath(owner),
                            Path.GetFullPath(destFolder),
                            StringComparison.OrdinalIgnoreCase)))
                {
                    DebugLogger.Log($"[pack_install] stage id park from={linkage} to={id}");
                    return id;
                }
            }
            return linkage + "2";
        }

        private static bool IsStockStageSwf(string shellRoot, string id) =>
            !string.IsNullOrWhiteSpace(shellRoot)
            && !string.IsNullOrWhiteSpace(id)
            && File.Exists(Path.Combine(shellRoot, "data", "stage", id + ".swf"));

        private static string? FindStageFolderByLinkage(string shellRoot, string linkage)
        {
            var root = ShellWorkspaceService.StageExpansionsDirectory(shellRoot);
            if (!Directory.Exists(root) || string.IsNullOrWhiteSpace(linkage))
                return null;
            var direct = Path.Combine(root, linkage);
            if (Directory.Exists(direct))
                return direct;
            foreach (var dir in Directory.GetDirectories(root))
            {
                try
                {
                    var id = ExpansionInfo.Load(dir)["id"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(id)
                        && id.Equals(linkage, StringComparison.OrdinalIgnoreCase))
                        return dir;
                }
                catch { /* next */ }
            }
            return null;
        }

        private static void ApplyStageDisplayName(string dest, string linkage, string shown)
        {
            var info = ExpansionInfo.Load(dest);
            info["id"] = linkage;
            info["name"] = shown;
            info.Remove("displayName");
            ExpansionInfo.Save(dest, info);
        }

        /// <param name="mapsDoc">
        /// When set, only upsert into this document (caller saves JSON once). When null, load + save
        /// immediately — used by loose SWF installs that place a single song.
        /// </param>
        private static void PlaceSong(
            string shellRoot, string id, string swfPath, string? packGuid = null, JObject? mapsDoc = null)
        {
            var sound = Path.Combine(shellRoot, "data", "sound");
            Directory.CreateDirectory(sound);
            var dest = Path.Combine(sound, id + ".swf");
            var bytes = SwfPackage.ToSwf(File.ReadAllBytes(swfPath));
            File.WriteAllBytes(dest, bytes);
            // Shell validates register("guid") against Resource PassKey — overlay registers music from JSON.
            var guid = OneClickReceive.ReadSongGuid(bytes)
                       ?? (!string.IsNullOrWhiteSpace(packGuid) ? packGuid!.Trim() : null);
            try
            {
                if (mapsDoc != null)
                {
                    if (string.IsNullOrWhiteSpace(guid))
                        guid = MappingsEditService.AllocateUniqueGuid(mapsDoc);
                    MappingsEditService.UpsertEntry(
                        mapsDoc, "music", id, id + ".swf", name: id, guid: guid);
                    DebugLogger.Log($"[pack_install] song id={id} guid=1");
                }
                else
                {
                    var maps = new MappingsEditService();
                    var doc = maps.LoadDocumentAsync(shellRoot, exportIfMissing: true)
                        .ConfigureAwait(false).GetAwaiter().GetResult();
                    if (string.IsNullOrWhiteSpace(guid))
                        guid = MappingsEditService.AllocateUniqueGuid(doc);
                    MappingsEditService.UpsertEntry(
                        doc, "music", id, id + ".swf", name: id, guid: guid);
                    maps.SaveDocumentAsync(shellRoot, doc)
                        .ConfigureAwait(false).GetAwaiter().GetResult();
                    DebugLogger.Log($"[pack_install] song id={id} guid=1");
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[pack_install] song map skip " + ex.Message);
            }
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

        private static async Task<int> InstallTreeCharactersAsync(
            string shellRoot, string workRoot, IProgress<string>? progress,
            List<string> placedChars, List<string> placedAlts,
            Dictionary<string, string> charMappingIds,
            CancellationToken ct)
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
                    ct.ThrowIfCancellationRequested();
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
                        placedAlts.Add(rel);
                        DebugLogger.Log($"[pack_install] alt id={id} via=tree");
                    }
                    else
                    {
                        dest = await PlaceNewCharacterAsync(
                            shellRoot, id, swf, name, progress, ct).ConfigureAwait(false);
                        var charLeaf = Path.GetFileName(dest);
                        placedChars.Add(charLeaf);
                        charMappingIds[charLeaf] = id;
                        DebugLogger.Log($"[pack_install] char id={id} via=tree folder={charLeaf}");
                    }
                    var sidecars = BuilderImportService.InstallUsableCharacterSidecars(dir, dest);
                    // FMC Beta: assets/char_costume wins over missing/empty workshop costumes.as.
                    if (BuilderImportService.InstallFmcCharCostume(workRoot, id, dest, swf))
                        sidecars++;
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

        private static int InstallTreeStages(
            string shellRoot, string workRoot, JObject shellMap, JObject packDoc, IProgress<string>? progress, List<string> placedStages)
        {
            var n = 0;
            var shellStages = shellMap["stage"] as JObject ?? new JObject();
            var seenStems = new HashSet<string>(placedStages, StringComparer.OrdinalIgnoreCase);
            // Exclude stages already declared in the pack's mappings so we don't re-install
            // them as loose files and overwrite their display names / info.json ids.
            if (packDoc["stage"] is JObject packStages)
            {
                foreach (var prop in packStages.Properties())
                {
                    seenStems.Add(prop.Name);
                    if (prop.Value is JObject row)
                    {
                        foreach (var fKey in new[] { "file", "file_pub" })
                        {
                            var f = row[fKey]?.ToString();
                            if (!string.IsNullOrWhiteSpace(f))
                                seenStems.Add(Path.GetFileNameWithoutExtension(f));
                        }
                    }
                }
            }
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
                    var dest = PlaceNewStage(shellRoot, swf, name);
                    if (dest == null)
                        continue;
                    placedStages.Add(Path.GetFileName(dest));
                    seenStems.Add(name);
                    DebugLogger.Log($"[pack_install] stage id={name} via=place folder={Path.GetFileName(dest)}");
                    n++;
                }

                // Also catch unmapped custom stage files sitting directly in data/stage/ (e.g. fnaf.ssf).
                foreach (var file in Directory.GetFiles(tree, "*.ssf").Concat(Directory.GetFiles(tree, "*.swf")))
                {
                    var leaf = Path.GetFileName(file);
                    if (IsMacOsJunkEntry(leaf))
                        continue;
                    var stem = Path.GetFileNameWithoutExtension(leaf);
                    if (string.IsNullOrWhiteSpace(stem)
                        || shellStages[stem] != null
                        || seenStems.Contains(stem))
                        continue;
                    try
                    {
                        var item = OneClickReceive.TryClassifySwf(file);
                        if (item == null || item.Kind != OneClickKind.Stage)
                            continue;
                        var display = !string.IsNullOrWhiteSpace(item.OriginalName) ? item.OriginalName! : stem;
                        progress?.Report("Stage " + display + "…");
                        var dest = PlaceNewStage(shellRoot, file, display);
                        if (dest == null)
                            continue;
                        placedStages.Add(Path.GetFileName(dest));
                        seenStems.Add(stem);
                        DebugLogger.Log($"[pack_install] stage id={item.Id ?? stem} via=tree-file folder={Path.GetFileName(dest)}");
                        n++;
                    }
                    catch (Exception ex)
                    {
                        DebugLogger.Log($"[pack_install] tree-stage skip {leaf} {ex.Message}");
                    }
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

        private static readonly HashSet<string> GenericSwfStems = new(StringComparer.OrdinalIgnoreCase)
        {
            "data", "character", "main", "fighter", "char", "pack", "swf"
        };

        /// <summary>
        /// Pack id must match SWF <c>register("id")</c> or GUID sync fails.
        /// Workshop folders ship <c>data.swf</c> — never use that stem; read linkage from the file.
        /// Folder name is display only (<c>Black Len</c> → id <c>len</c>).
        /// </summary>
        private static string GuessId(string folder, string folderName)
        {
            try
            {
                var info = ExpansionInfo.Load(folder);
                var id = info["id"]?.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(id)
                    && !GenericSwfStems.Contains(id)
                    && !id.Equals("data", StringComparison.OrdinalIgnoreCase))
                    return id;
            }
            catch { /* ignore */ }

            var swf = ExpansionInfo.FindPrimarySwf(folder)
                ?? Directory.GetFiles(folder, "*.swf").FirstOrDefault()
                ?? Directory.GetFiles(folder, "*.ssf").FirstOrDefault();
            if (swf != null)
            {
                try
                {
                    var bytes = SwfPackage.ToSwf(File.ReadAllBytes(swf));
                    var (linkage, _) = CharacterCloneService.ReadImportIdentity(bytes);
                    if (!string.IsNullOrWhiteSpace(linkage)
                        && CharacterCloneService.IsPlainLinkage(linkage)
                        && !GenericSwfStems.Contains(linkage))
                        return linkage!;
                }
                catch { /* fall through */ }

                var stem = Path.GetFileNameWithoutExtension(swf);
                if (!string.IsNullOrWhiteSpace(stem) && stem.Length < 40 && !GenericSwfStems.Contains(stem))
                    return stem;
            }

            try
            {
                var fromFolder = ShellCharacterCloneService.ExpansionGameId(
                    CharacterCloneService.SanitizeExpansionFolderName(folderName));
                if (!string.IsNullOrWhiteSpace(fromFolder) && !GenericSwfStems.Contains(fromFolder))
                    return fromFolder;
            }
            catch { /* fall through */ }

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
                    || file.Equals("misc.ssf", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("misc.swf", StringComparison.OrdinalIgnoreCase)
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

        private static async Task<(int Chars, int Stages, int Songs, int Skipped, List<string> PlacedCharacters, List<string> PlacedStages, List<string> PlacedAlts)> InstallLooseDataSwfs(
            string shellRoot,
            string workRoot,
            JObject shellMap,
            IProgress<string>? progress,
            Dictionary<string, string> charMappingIds,
            CancellationToken ct)
        {
            var empty = (0, 0, 0, 0, new List<string>(), new List<string>(), new List<string>());
            var data = FindDataDir(workRoot);
            if (string.IsNullOrWhiteSpace(data) || !Directory.Exists(data))
                return empty;

            var files = Directory.EnumerateFiles(data)
                .Where(p => IsLooseDataSwfName("data/" + Path.GetFileName(p), Path.GetFileName(p)))
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (files.Count == 0)
                return empty;

            DebugLogger.Log($"[pack_install] loose scan n={files.Count}");
            var chars = 0;
            var stages = 0;
            var songs = 0;
            var skipped = 0;
            var placedChars = new List<string>();
            var placedStages = new List<string>();
            var placedAlts = new List<string>();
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
                            var rel = CharacterAltsService.Install(
                                shellRoot, 0, id, display,
                                new[] { (id, path) }, sourceFolderName: display, altDefault: true);
                            var altDest = Path.Combine(ShellWorkspaceService.ExpansionsRoot(shellRoot), rel);
                            BuilderImportService.InstallFmcCharCostume(workRoot, id, altDest, path);
                            placedAlts.Add(rel);
                            DebugLogger.Log($"[pack_install] loose kind=Character id={id} via=alt");
                        }
                        else
                        {
                            var dest = await PlaceNewCharacterAsync(
                                shellRoot, id, path, display, progress, ct).ConfigureAwait(false);
                            BuilderImportService.InstallFmcCharCostume(workRoot, id, dest, path);
                            var charLeaf = Path.GetFileName(dest);
                            placedChars.Add(charLeaf);
                            charMappingIds[charLeaf] = id;
                            DebugLogger.Log($"[pack_install] loose kind=Character id={id} folder={charLeaf}");
                        }
                        chars++;
                    }
                    else if (item.Kind == OneClickKind.Stage)
                    {
                        var display = !string.IsNullOrWhiteSpace(item.OriginalName)
                            ? item.OriginalName!
                            : Path.GetFileNameWithoutExtension(name);
                        var dest = PlaceNewStage(shellRoot, path, display);
                        if (dest == null)
                        {
                            skipped++;
                            continue;
                        }
                        placedStages.Add(Path.GetFileName(dest));
                        DebugLogger.Log($"[pack_install] loose kind=Stage id={item.Id} via=place");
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

            return (chars, stages, songs, skipped, placedChars, placedStages, placedAlts);
        }

        private static bool IsMacOsJunkEntry(string entryPath)
        {
            if (string.IsNullOrWhiteSpace(entryPath))
                return true;
            var norm = entryPath.Replace('\\', '/').TrimStart('/');
            if (norm.StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase)
                || norm.IndexOf("/__MACOSX/", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            var file = Path.GetFileName(norm);
            if (file.StartsWith("._", StringComparison.Ordinal)
                || file.Equals(".DS_Store", StringComparison.OrdinalIgnoreCase))
                return true;
            return false;
        }

        /// <summary>
        /// Walks down at most 2 levels when a pack archive wraps everything inside a single top-level folder
        /// (e.g. <c>Project PS (Public)/data/...</c>), ignoring macOS <c>__MACOSX</c> / <c>.DS_Store</c> junk.
        /// </summary>
        private static string UnwrapSingleRoot(string root)
        {
            var cur = root;
            for (var depth = 0; depth < 2; depth++)
            {
                if (!Directory.Exists(cur))
                    break;
                // Stop once we are already at a pack root (data/, assets/, workshop/, META-INF/).
                if (Directory.Exists(Path.Combine(cur, "data"))
                    || Directory.Exists(Path.Combine(cur, "assets"))
                    || Directory.Exists(Path.Combine(cur, "workshop"))
                    || Directory.Exists(Path.Combine(cur, "META-INF")))
                    break;
                var files = Directory.EnumerateFiles(cur)
                    .Where(f => !IsMacOsJunkEntry(Path.GetFileName(f)))
                    .Take(1)
                    .ToList();
                if (files.Count > 0)
                    break;
                var dirs = Directory.EnumerateDirectories(cur)
                    .Where(d => !Path.GetFileName(d).Equals("__MACOSX", StringComparison.OrdinalIgnoreCase))
                    .Take(2)
                    .ToList();
                if (dirs.Count != 1)
                    break;
                cur = dirs[0];
            }
            return cur;
        }

        private static string? FindMiscDatNameFromManifest(string workRoot)
        {
            foreach (var mainName in new[] { "SSF2.swf", "SSF2 Sandbox.swf", "Sandbox.swf" })
            {
                var mainPath = Path.Combine(workRoot, mainName);
                if (!File.Exists(mainPath))
                    continue;
                try
                {
                    var mainBytes = SwfPackage.ToSwf(File.ReadAllBytes(mainPath));
                    var manifest = DatMappingService.TryReadManifest(mainBytes, workRoot);
                    if (manifest == null)
                        continue;
                    var hit = manifest.FirstOrDefault(e =>
                    {
                        var rel = (e.FriendlyRelativePath ?? "").Replace('\\', '/');
                        var leaf = Path.GetFileName(rel);
                        return leaf.Equals("misc.ssf", StringComparison.OrdinalIgnoreCase)
                            || leaf.Equals("misc.swf", StringComparison.OrdinalIgnoreCase);
                    });
                    if (hit != null && !string.IsNullOrWhiteSpace(hit.DatFileName))
                        return hit.DatFileName;
                }
                catch { /* ignore */ }
            }
            return null;
        }

        private static string? FindMiscSwfPath(string workRoot, JObject? packDoc)
        {
            foreach (var rel in new[]
                     {
                         Path.Combine("data", "misc", "misc.ssf"),
                         Path.Combine("data", "misc", "misc.swf"),
                         Path.Combine("misc", "misc.ssf"),
                         Path.Combine("misc", "misc.swf"),
                         "misc.ssf",
                         "misc.swf"
                     })
            {
                var p = Path.Combine(workRoot, rel);
                if (File.Exists(p))
                    return p;
            }
            var miscDat = FindMiscDatNameFromManifest(workRoot)
                ?? (packDoc?["misc"] as JObject)?["misc"]?["file_pub"]?.ToString();
            if (!string.IsNullOrWhiteSpace(miscDat))
            {
                var leaf = Path.GetFileName(miscDat);
                var dataDir = FindDataDir(workRoot);
                foreach (var dir in new[] { dataDir, Path.Combine(workRoot, "data"), workRoot })
                {
                    if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
                        continue;
                    var cand = Path.Combine(dir, leaf);
                    if (File.Exists(cand))
                        return cand;
                }
            }
            return null;
        }

        /// <summary>
        /// Decompiles <c>Misc.as</c> from the pack's <c>misc.ssf</c> / <c>misc.swf</c> once and writes
        /// <c>costumes.json</c> for every installed character / alt that does not already have costumes.
        /// </summary>
        private static async Task<int> InstallMiscCostumesAsync(
            string workRoot,
            string shellRoot,
            JObject packDoc,
            IReadOnlyList<string> placedChars,
            IReadOnlyList<string> placedAlts,
            IReadOnlyDictionary<string, string>? charMappingIds,
            IProgress<string>? progress,
            CancellationToken ct)
        {
            var charRoot = ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot);
            var expRoot = ShellWorkspaceService.ExpansionsRoot(shellRoot);

            var targets = new List<string>();
            foreach (var folder in placedChars)
            {
                var dest = Path.Combine(charRoot, folder);
                if (Directory.Exists(dest) && !HasNonEmptyCostumesJson(dest))
                    targets.Add(dest);
            }
            foreach (var rel in placedAlts)
            {
                var dest = Path.Combine(expRoot, rel);
                if (Directory.Exists(dest) && !HasNonEmptyCostumesJson(dest))
                    targets.Add(dest);
            }
            targets = targets.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (targets.Count == 0)
                return 0;

            var miscPath = FindMiscSwfPath(workRoot, packDoc);
            if (string.IsNullOrWhiteSpace(miscPath) || !File.Exists(miscPath))
                return 0;

            progress?.Report($"Extracting character costumes from {Path.GetFileName(miscPath)}…");
            var work = ManagerTemp.NewJob("pack-misc-costumes");
            Directory.CreateDirectory(work);
            try
            {
                var jpexs = new JpexsCliService();
                var swf = await EnsurePlainSwfAsync(miscPath!, new PressorService(), ct).ConfigureAwait(false);
                try
                {
                    await jpexs.ExportScriptClassAsync("", swf, work, "Misc", ct).ConfigureAwait(false);
                }
                catch { /* fall back to full script export if document class isn't named Misc */ }

                var miscAs = Directory.GetFiles(work, "Misc.as", SearchOption.AllDirectories).FirstOrDefault();
                if (miscAs == null)
                {
                    await jpexs.ExportAsync("", swf, work, "script", ct).ConfigureAwait(false);
                    miscAs = Directory.GetFiles(work, "Misc.as", SearchOption.AllDirectories).FirstOrDefault()
                        ?? Directory.GetFiles(work, "*.as", SearchOption.AllDirectories)
                            .FirstOrDefault(f => Path.GetFileName(f).Contains("costume", StringComparison.OrdinalIgnoreCase));
                }
                if (miscAs == null)
                {
                    DebugLogger.Log($"[pack_install] misc_costumes skip reason=no-misc-as src={Path.GetFileName(miscPath)}");
                    return 0;
                }

                var miscText = await File.ReadAllTextAsync(miscAs, ct).ConfigureAwait(false);
                var wrote = 0;
                foreach (var dest in targets)
                {
                    ct.ThrowIfCancellationRequested();
                    var candidateIds = CandidateCostumeIds(dest);
                    var leaf = Path.GetFileName(dest);
                    if (charMappingIds != null
                        && charMappingIds.TryGetValue(leaf, out var mappedId)
                        && !string.IsNullOrWhiteSpace(mappedId)
                        && !candidateIds.Contains(mappedId, StringComparer.OrdinalIgnoreCase))
                    {
                        candidateIds.Insert(0, mappedId);
                    }
                    foreach (var cid in candidateIds)
                    {
                        var block = CharacterCloneService.ExtractCostumeBlock(miscText, cid, cid);
                        if (string.IsNullOrWhiteSpace(block))
                            continue;
                        var json = LivePackRuntimeService.CostumeBlockToJsonArray(block);
                        if (string.IsNullOrWhiteSpace(json) || json.Trim() == "[]")
                            json = CharacterCloneService.ToCostumesJson(block, cid);
                        if (string.IsNullOrWhiteSpace(json) || json.Trim() == "[]")
                            continue;
                        await File.WriteAllTextAsync(
                            Path.Combine(dest, "costumes.json"), json, System.Text.Encoding.UTF8, ct).ConfigureAwait(false);
                        wrote++;
                        DebugLogger.Log($"[pack_install] misc_costumes id={cid} folder={Path.GetFileName(dest)}");
                        break;
                    }
                }
                DebugLogger.Log($"[pack_install] misc_costumes wrote={wrote}/{targets.Count} from={Path.GetFileName(miscPath)}");
                return wrote;
            }
            catch (Exception ex)
            {
                DebugLogger.Log($"[pack_install] misc_costumes fail {ex.Message}");
                return 0;
            }
            finally
            {
                try { Directory.Delete(work, recursive: true); } catch { /* ignore */ }
            }
        }

        private static bool HasNonEmptyCostumesJson(string folder)
        {
            var p = Path.Combine(folder, "costumes.json");
            if (!File.Exists(p))
                return false;
            try
            {
                var raw = File.ReadAllText(p).Trim();
                if (raw.Length <= 2 || raw == "[]")
                    return false;
                // Auto-generated hue-shift stubs have empty paletteSwap.colors/replacements on
                // every entry — treat them as missing so real misc.ssf costumes overwrite them.
                var arr = JArray.Parse(raw);
                foreach (var item in arr)
                {
                    if (item is not JObject obj)
                        continue;
                    if (obj["paletteSwap"] is JObject ps)
                    {
                        if (ps["colors"] is JArray cols && cols.Count > 0)
                            return true;
                        if (ps["replacements"] is JArray reps && reps.Count > 0)
                            return true;
                    }
                    if (obj["paletteSwapPA"] is JObject ppa)
                    {
                        if (ppa["colors"] is JArray pcols && pcols.Count > 0)
                            return true;
                        if (ppa["replacements"] is JArray preps && preps.Count > 0)
                            return true;
                    }
                }
                return false;
            }
            catch { return false; }
        }

        private static List<string> CandidateCostumeIds(string folder)
        {
            var ids = new List<string>();
            void Add(string? v)
            {
                var s = v?.Trim();
                if (!string.IsNullOrWhiteSpace(s)
                    && !ids.Contains(s, StringComparer.OrdinalIgnoreCase))
                    ids.Add(s);
            }
            try
            {
                var info = ExpansionInfo.Load(folder);
                Add(info["id"]?.ToString());
                Add(info["character"]?.ToString());
            }
            catch { /* ignore */ }
            Add(MenuSlotService.SanitizeId(Path.GetFileName(folder)));
            return ids;
        }

        private static void ExtractMatching(string archivePath, string dest, Func<string, long, bool> want)
        {
            if (Path.GetExtension(archivePath).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            {
                using var zip = ZipFile.OpenRead(archivePath);
                foreach (var e in zip.Entries)
                {
                    if (string.IsNullOrEmpty(e.Name) || IsMacOsJunkEntry(e.FullName) || !want(e.FullName, e.Length))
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
                if (IsMacOsJunkEntry(key) || !want(key, e.Size))
                    continue;
                var outPath = Path.Combine(dest, key.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
                e.WriteToFile(outPath, new ExtractionOptions { Overwrite = true });
            }
        }
    }
}
