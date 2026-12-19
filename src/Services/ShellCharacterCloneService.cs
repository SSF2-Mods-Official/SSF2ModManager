using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    public class ShellRosterCharacter
    {
        public string Id { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public string SwfPath { get; set; } = "";
        public string Label =>
            string.IsNullOrWhiteSpace(DisplayName) ? Id : $"{DisplayName}  ({Id})";
    }

    public class ShellCharacterCloneResult
    {
        public string ExpansionFolder { get; set; } = "";
        public string FighterSwfPath { get; set; } = "";
        public string? FlaPath { get; set; }
        public CharacterCloneResult? Clone { get; set; }
        public List<string> Notes { get; set; } = new();
    }

    public sealed class ImportCloneAssetChoice
    {
        public string Path { get; init; } = "";
        public string FileName { get; init; } = "";
        public string DisplayName { get; init; } = "";
        public string SourceId { get; init; } = "";
        public bool KeepOldAssets { get; set; }
    }

    /// <summary>
    /// Clones an in-game Shell fighter into <c>expansions/character/{id}</c>
    /// using JPEXS only for identifier rename + FLA export.
    /// </summary>
    public class ShellCharacterCloneService
    {
        public const string TemplateDonorId = "buu";

        private readonly CharacterCloneService _clone;
        private readonly JpexsCliService _jpexs;
        private readonly MappingsEditService _mappings;

        /// <summary>
        /// Linkages reserved by in-flight parallel imports (folder may not exist yet).
        /// </summary>
        private static readonly ConcurrentDictionary<string, byte> ClaimedLinkages =
            new(StringComparer.OrdinalIgnoreCase);

        private static readonly object ImportClaimLock = new();

        public ShellCharacterCloneService(
            CharacterCloneService? clone = null,
            JpexsCliService? jpexs = null,
            MappingsEditService? mappings = null)
        {
            _jpexs = jpexs ?? new JpexsCliService();
            _clone = clone ?? new CharacterCloneService(_jpexs);
            _mappings = mappings ?? new MappingsEditService(_jpexs);
        }

        public static List<ShellRosterCharacter> ListPlayableCharacters(string installRoot, JObject mappings)
        {
            var list = new List<ShellRosterCharacter>();
            if (string.IsNullOrWhiteSpace(installRoot) || mappings == null)
                return list;

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var id in MappingsEditService.GetCssRows(mappings).SelectMany(r => r))
            {
                if (!TryAddRosterCharacter(installRoot, mappings, id, seen, list))
                    continue;
            }

            if (mappings["character"] is JObject cat)
            {
                foreach (var prop in cat.Properties())
                    TryAddRosterCharacter(installRoot, mappings, prop.Name, seen, list);
            }

            var charDir = ShellWorkspaceService.CharacterDirectory(installRoot);
            if (Directory.Exists(charDir))
            {
                foreach (var swf in Directory.GetFiles(charDir, "*.swf").Concat(Directory.GetFiles(charDir, "*.ssf")))
                {
                    var id = Path.GetFileNameWithoutExtension(swf);
                    if (!seen.Add(id)) continue;
                    if (MappingsEditService.IsPlaceholderId(id)) continue;
                    var name = mappings["character"]?[id]?["name"]?.ToString();
                    list.Add(new ShellRosterCharacter
                    {
                        Id = id,
                        DisplayName = string.IsNullOrWhiteSpace(name) ? id : name!,
                        SwfPath = swf
                    });
                }
            }

            return list
                .OrderBy(c => c.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(c => c.Id, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static bool TryAddRosterCharacter(
            string installRoot,
            JObject mappings,
            string id,
            HashSet<string> seen,
            List<ShellRosterCharacter> list)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            if (MappingsEditService.IsPlaceholderId(id)) return false;
            if (id.Equals("random", StringComparison.OrdinalIgnoreCase)) return false;
            if (!seen.Add(id)) return false;

            var swf = MappingsEditService.ResolveEntrySwfPath(installRoot, mappings, "character", id);
            if (string.IsNullOrWhiteSpace(swf) || !File.Exists(swf))
                return false;

            var name = mappings["character"]?[id]?["name"]?.ToString();
            if (string.IsNullOrWhiteSpace(name)) name = id;
            list.Add(new ShellRosterCharacter
            {
                Id = id,
                DisplayName = name!,
                SwfPath = swf
            });
            return true;
        }

        public async Task<JObject> LoadMappingsAsync(string installRoot, CancellationToken cancellationToken = default) =>
            await _mappings.LoadDocumentAsync(installRoot, exportIfMissing: false, cancellationToken: cancellationToken);

        /// <summary>
        /// Folder name shown on disk (spaces kept). Real Expansions derives the
        /// fighter id with <c>folder.name.replace(/[^a-zA-Z0-9_]/g, "_")</c>.
        /// </summary>
        public static string ExpansionFolderName(string? displayName, string characterName)
        {
            var raw = !string.IsNullOrWhiteSpace(displayName) ? displayName : characterName;
            return CharacterCloneService.SanitizeExpansionFolderName(raw);
        }

        /// <summary>
        /// Game ids expansions must not claim. Classic metal-match / announcer use <c>metal</c>.
        /// </summary>
        public static readonly string[] ReservedExpansionIds = { "metal" };

        /// <summary>True when <paramref name="id"/> is reserved for engine/Classic tokens.</summary>
        public static bool IsReservedExpansionId(string? id) =>
            !string.IsNullOrWhiteSpace(id)
            && ReservedExpansionIds.Any(r => r.Equals(id.Trim(), StringComparison.OrdinalIgnoreCase));

        /// <summary>Real Expansions game id from an expansion folder name.</summary>
        public static string ExpansionGameId(string folderName)
        {
            var id = Regex.Replace(folderName ?? "", @"[^a-zA-Z0-9_]", "_");
            if (string.IsNullOrWhiteSpace(id) || id.All(c => c == '_'))
                throw new ArgumentException("Character name did not produce a usable id.");
            if (char.IsDigit(id[0])) id = "c" + id;
            return id;
        }

        /// <summary>Stock fighters live in data/character. Only those have a costumes block to copy.</summary>
        public static bool IsDataCharacterFile(string sourceSwf)
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(sourceSwf ?? ""));
            while (!string.IsNullOrEmpty(dir))
            {
                var parent = Path.GetDirectoryName(dir);
                if (Path.GetFileName(dir).Equals("character", StringComparison.OrdinalIgnoreCase)
                    && parent != null
                    && Path.GetFileName(parent).Equals("data", StringComparison.OrdinalIgnoreCase))
                    return true;
                dir = parent;
            }
            return false;
        }

        public static string? TakenNameMessage(
            IEnumerable<ShellRosterCharacter> roster,
            string displayName,
            string linkageId,
            string? ignoreFolderId = null)
        {
            displayName = (displayName ?? "").Trim();
            linkageId = (linkageId ?? "").Trim();
            if (string.IsNullOrWhiteSpace(displayName) && string.IsNullOrWhiteSpace(linkageId))
                return null;
            string newId;
            try
            {
                var folder = !string.IsNullOrWhiteSpace(linkageId)
                    ? CharacterCloneService.SanitizeExpansionFolderName(linkageId)
                    : ExpansionFolderName(displayName, linkageId);
                newId = ExpansionGameId(folder);
            }
            catch
            {
                return null;
            }

            foreach (var fighter in roster ?? Array.Empty<ShellRosterCharacter>())
            {
                if (string.IsNullOrWhiteSpace(fighter.Id)) continue;
                if (!string.IsNullOrWhiteSpace(ignoreFolderId)
                    && fighter.Id.Equals(ignoreFolderId, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (fighter.Id.Equals(newId, StringComparison.OrdinalIgnoreCase))
                    return $"Cannot use — '{newId}' is already taken by {fighter.DisplayName}.";
                if (!string.IsNullOrWhiteSpace(displayName)
                    && displayName.Equals(fighter.DisplayName, StringComparison.OrdinalIgnoreCase))
                    return $"Cannot use — '{fighter.DisplayName}' is already taken.";
            }

            return null;
        }

        public async Task<ShellCharacterCloneResult> CloneIntoShellAsync(
            string installRoot,
            string sourceId,
            string characterName,
            string displayName,
            string? jpexsPath = null,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default,
            string? folderOverride = null,
            bool skipFla = true,
            bool keepOldAssets = false)
        {
            if (string.IsNullOrWhiteSpace(installRoot) || !Directory.Exists(installRoot))
                throw new DirectoryNotFoundException("SSF2 Shell build folder was not found.");

            var folderName = !string.IsNullOrWhiteSpace(folderOverride)
                ? CharacterCloneService.SanitizeExpansionFolderName(folderOverride)
                : ExpansionFolderName(displayName, characterName);
            var newId = ExpansionGameId(folderName);
            var shown = string.IsNullOrWhiteSpace(displayName) ? folderName : displayName.Trim();
            sourceId = (sourceId ?? "").Trim();
            if (string.IsNullOrWhiteSpace(sourceId))
                throw new ArgumentException("Pick a character already in the game to clone.", nameof(sourceId));
            if (sourceId.Equals(newId, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("New character name must differ from the source character.");

            progress?.Report("Loading roster…");
            var mappings = await LoadMappingsAsync(installRoot, cancellationToken);
            var source = ListPlayableCharacters(installRoot, mappings)
                .FirstOrDefault(c => c.Id.Equals(sourceId, StringComparison.OrdinalIgnoreCase))
                ?? throw new FileNotFoundException(
                    $"Source character '{sourceId}' is not on disk in this Shell build.");

            var expansions = ShellWorkspaceService.ExpansionsDirectory(installRoot);
            Directory.CreateDirectory(expansions);
            var destFolder = Path.Combine(expansions, folderName);
            if (Directory.Exists(destFolder))
                TryDeleteDirectory(destFolder);

            var work = Path.Combine(Path.GetTempPath(), "ssf2mm-shell-clone-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                progress?.Report($"Renaming {source.Id} → {newId} with JPEXS…");
                var takenNames = await Task.Run(() => CollectTakenSymbolNames(installRoot), cancellationToken);
                var clone = await _clone.CloneAsync(new CharacterCloneRequest
                {
                    SourcePath = source.SwfPath,
                    OldName = source.Id,
                    NewName = newId,
                    OutputDirectory = work,
                    JpexsPath = jpexsPath,
                    DisplayName = shown,
                    TakenNames = takenNames
                }, progress, cancellationToken);

                progress?.Report("Copying expansion template…");
                var folder = InstallExpansionFromTemplate(
                    ShellWorkspaceService.TemplateDirectory(installRoot),
                    destFolder,
                    newId,
                    shown,
                    clone.OutputSwfPath,
                    keepOldAssets ? sourceId : null);
                var fighter = Path.Combine(folder, newId + ".swf");

                var smoothed = await Task.Run(() => SwfBitmapSmoothing.DisableInFile(fighter), cancellationToken);
                if (smoothed > 0)
                    progress?.Report("Turned off bitmap smoothing on " + smoothed + " fill(s).");
                var (stubPatched, siteLockStripped) = await ApplyFighterScriptPatchesAsync(
                    _jpexs, fighter, cancellationToken, progress);
                try
                {
                    if (await SwfNineBSsf2Event.ApplyInFileAsync(fighter, cancellationToken: cancellationToken))
                        progress?.Report("Merged default-package SSF2Event for 0.9b timelines.");
                }
                catch (Exception ssf2Ex)
                {
                    progress?.Report("SSF2Event merge skipped: " + ssf2Ex.Message);
                }

                var result = new ShellCharacterCloneResult
                {
                    ExpansionFolder = folder,
                    FighterSwfPath = fighter,
                    Clone = clone
                };
                result.Notes.AddRange(clone.Notes);
                result.Notes.Add($"Expansion folder: {folder}");
                if (smoothed > 0)
                    result.Notes.Add("Turned off bitmap smoothing on " + smoothed + " fill(s).");
                if (stubPatched)
                    result.Notes.Add("Updated embedded SSF2API stub for 0.9b (listeners/timers).");
                if (siteLockStripped)
                    result.Notes.Add("Removed site-lock overlay from initAPI.");
                if (keepOldAssets)
                    result.Notes.Add($"Keeping {sourceId}'s stock, costumes, and Classic / All-Star art.");

                Directory.CreateDirectory(Path.Combine(folder, "assets"));
                progress?.Report("Writing costumes.json, stock.png, and announcer.mp3…");
                await Task.WhenAll(
                    LivePackRuntimeService.WriteLiveCostumesJsonAsync(
                        installRoot, sourceId, newId, folder, jpexsPath, progress, cancellationToken),
                    EnsureDonorStockPngAsync(
                        installRoot, sourceId, folder, jpexsPath, progress, cancellationToken),
                    EnsureAnnouncerMp3Async(folder, shown, progress, cancellationToken));

                if (!skipFla)
                {
                    var flaSw = Stopwatch.StartNew();
                    var fla = await ExportCharacterFlaAsync(
                        fighter, folder, newId, jpexsPath, progress, cancellationToken);
                    result.FlaPath = fla;
                    result.Notes.Add($"FLA: {fla} ({flaSw.Elapsed.TotalSeconds:0.0}s)");
                }

                progress?.Report("Done.");
                try { CreditsService.Update(installRoot); } catch { }
                return result;
            }
            finally
            {
                try { Directory.Delete(work, recursive: true); } catch { /* ignore */ }
            }
        }

        /// <summary>
        /// Exports the editable CS6 FLA for a cloned character into <c>&lt;folder&gt;\FLA\&lt;newId&gt;.fla</c>.
        /// Safe to run concurrently with <see cref="SoftExtractService.RunAsync"/> because it only reads
        /// the fighter SWF and writes exclusively under <c>FLA\</c>.
        /// </summary>
        public async Task<string> ExportCharacterFlaAsync(
            string fighterSwfPath,
            string expansionFolder,
            string newId,
            string? jpexsPath = null,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            var flaDir = Path.Combine(expansionFolder, "FLA");
            Directory.CreateDirectory(flaDir);
            var flaSw = Stopwatch.StartNew();
            progress?.Report($"Exporting FLA ({newId}.fla)…");
            await _jpexs.ExportFlaAsync(
                jpexsPath ?? "", fighterSwfPath, flaDir, "cs6", cancellationToken,
                outputBaseName: newId, progress: progress, characterPretty: true);
            var fla = Path.Combine(flaDir, newId + ".fla");
            if (!File.Exists(fla) && !Directory.Exists(fla))
                fla = Path.Combine(flaDir, "FLA1", newId + ".fla");
            if (!File.Exists(fla) && !Directory.Exists(fla))
            {
                throw new InvalidOperationException(
                    $"FLA export did not produce {newId}.fla under {flaDir}.");
            }
            progress?.Report($"FLA export done ({flaSw.Elapsed.TotalSeconds:0.0}s)…");
            return fla;
        }

        public static string? CloneInsteadMessage(IEnumerable<ShellRosterCharacter> roster, string linkage)
        {
            var hit = roster.FirstOrDefault(c => c.Id.Equals(linkage, StringComparison.OrdinalIgnoreCase));
            if (hit == null)
                return null;
            var shown = string.IsNullOrWhiteSpace(hit.DisplayName) ? hit.Id : hit.DisplayName;
            return $"This file uses the linkage \"{linkage}\", which is already in the game ({shown}). Clone that character instead of importing this file.";
        }

        /// <summary>
        /// Paths chosen in the character import dialog, in that order. A blank path is dropped. The same path twice is kept once.
        /// </summary>
        public static List<string> SelectedImportPaths(IEnumerable<string>? picked)
        {
            var list = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var raw in picked ?? Array.Empty<string>())
            {
                var path = (raw ?? "").Trim();
                if (path.Length == 0)
                    continue;
                if (!seen.Add(path))
                    continue;
                list.Add(path);
            }
            return list;
        }

        /// <summary>
        /// Next free game id. <c>donkeykong</c> taken becomes <c>donkeykong2</c>, then <c>donkeykong3</c>.
        /// </summary>
        public static string NextFreeLinkage(IEnumerable<string> taken, string linkage)
        {
            linkage = (linkage ?? "").Trim();
            if (string.IsNullOrWhiteSpace(linkage))
                throw new ArgumentException("Linkage is required.", nameof(linkage));
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var id in taken ?? Array.Empty<string>())
            {
                if (!string.IsNullOrWhiteSpace(id))
                    used.Add(id.Trim());
            }
            if (!used.Contains(linkage))
                return linkage;
            for (var n = 2; n < 10000; n++)
            {
                var candidate = linkage + n.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (!used.Contains(candidate))
                    return candidate;
            }
            throw new InvalidOperationException($"No free linkage for '{linkage}'.");
        }

        /// <summary>
        /// Game id preferred for import: from the display name, not the file's embedded linkage.
        /// Display <c>Amy</c> → <c>Amy</c> even when the file still says <c>sonic</c>.
        /// </summary>
        public static string PreferredLinkage(string? displayName, string? sourceLinkageFallback = null)
        {
            var folder = ExpansionFolderName(displayName, sourceLinkageFallback ?? "character");
            return ExpansionGameId(folder);
        }

        /// <summary>
        /// Linkage to install as. Keeps the file's own id when it is free so a fancy display
        /// name (Captain Cristiano) does not force a rename that can collide Sound vs document.
        /// When the file id is taken (stock <c>sonic</c>), falls back to <see cref="PreferredLinkage"/>.
        /// </summary>
        public static string ChooseImportLinkage(
            string? fileLinkage,
            string? displayName,
            IEnumerable<string>? taken,
            string? linkageOverride = null)
        {
            if (!string.IsNullOrWhiteSpace(linkageOverride)
                && CharacterCloneService.IsPlainLinkage(linkageOverride.Trim()))
                return linkageOverride.Trim();

            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var id in taken ?? Array.Empty<string>())
            {
                if (!string.IsNullOrWhiteSpace(id))
                    used.Add(id.Trim());
            }

            var file = (fileLinkage ?? "").Trim();
            if (CharacterCloneService.IsPlainLinkage(file) && !used.Contains(file))
                return file;

            var preferred = PreferredLinkage(displayName, file);
            if (!CharacterCloneService.IsPlainLinkage(preferred))
                preferred = PreferredLinkage(displayName, file);
            return preferred;
        }

        /// <summary>
        /// Expansion folder on disk. Matches the display name when the assigned id is that
        /// name's game id; a numbered id (<c>Amy2</c>) uses the id as the folder.
        /// </summary>
        public static string ImportFolderName(string? displayName, string assignedLinkage)
        {
            assignedLinkage = (assignedLinkage ?? "").Trim();
            if (string.IsNullOrWhiteSpace(assignedLinkage))
                throw new ArgumentException("Assigned linkage is required.", nameof(assignedLinkage));
            var baseFolder = ExpansionFolderName(displayName, assignedLinkage);
            var baseId = ExpansionGameId(baseFolder);
            if (baseId.Equals(assignedLinkage, StringComparison.OrdinalIgnoreCase))
                return baseFolder;
            return CharacterCloneService.SanitizeExpansionFolderName(assignedLinkage);
        }

        /// <summary>
        /// The playable id whose art a file is a clone of. A free linkage that is not
        /// a numbered copy of a playable id is not a clone.
        /// </summary>
        public static string? CloneAssetSource(string? linkage, IEnumerable<string>? taken)
        {
            linkage = (linkage ?? "").Trim();
            if (string.IsNullOrWhiteSpace(linkage))
                return null;
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var id in taken ?? Array.Empty<string>())
            {
                if (!string.IsNullOrWhiteSpace(id))
                    used.Add(id.Trim());
            }
            if (used.Contains(linkage))
                return used.First(id => id.Equals(linkage, StringComparison.OrdinalIgnoreCase));
            var match = Regex.Match(linkage, @"^(.*?)(\d+)$");
            if (!match.Success)
                return null;
            var baseId = match.Groups[1].Value;
            if (string.IsNullOrEmpty(baseId))
                return null;
            if (!int.TryParse(match.Groups[2].Value, out var n) || n < 2)
                return null;
            foreach (var id in used)
            {
                if (id.Equals(baseId, StringComparison.OrdinalIgnoreCase))
                    return id;
            }
            return null;
        }

        public static List<ImportCloneAssetChoice> CloneAssetChoices(
            IEnumerable<ImportCloneAssetChoice> files,
            IEnumerable<string> taken)
        {
            var list = new List<ImportCloneAssetChoice>();
            foreach (var file in files ?? Array.Empty<ImportCloneAssetChoice>())
            {
                var source = CloneAssetSource(file.SourceId, taken);
                if (string.IsNullOrWhiteSpace(source))
                    continue;
                list.Add(new ImportCloneAssetChoice
                {
                    Path = file.Path,
                    FileName = string.IsNullOrWhiteSpace(file.FileName) ? Path.GetFileName(file.Path) : file.FileName,
                    DisplayName = string.IsNullOrWhiteSpace(file.DisplayName) ? source : file.DisplayName,
                    SourceId = source
                });
            }
            return list;
        }

        public static void ApplyOldAssets(JObject meta, string? oldAssetId)
        {
            if (meta == null || string.IsNullOrWhiteSpace(oldAssetId))
                return;
            meta["oldassets"] = true;
            meta["oldassetid"] = oldAssetId.Trim();
        }

        public static List<string> TakenLinkageIds(string installRoot, JObject mappings)
        {
            var ids = new List<string>();
            foreach (var r in ReservedExpansionIds)
                ids.Add(r);
            foreach (var fighter in ListPlayableCharacters(installRoot, mappings))
            {
                if (!string.IsNullOrWhiteSpace(fighter.Id))
                    ids.Add(fighter.Id);
            }
            var expansions = ShellWorkspaceService.ExpansionsDirectory(installRoot);
            if (!Directory.Exists(expansions))
                return ids;
            foreach (var dir in Directory.GetDirectories(expansions))
            {
                var name = Path.GetFileName(dir);
                if (name.Equals("template", StringComparison.OrdinalIgnoreCase))
                    continue;
                try
                {
                    ids.Add(ExpansionGameId(name));
                }
                catch (ArgumentException)
                {
                }
            }
            return ids;
        }

        private static readonly ConcurrentDictionary<string, (long Length, long LastWriteTicks, string[] Symbols)>
            SymbolClassCache = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Combines the 0.9b SSF2API stub update and initAPI site-lock strip into at most
        /// one FFDec <c>-selectclass -export script</c> and one <c>-replace</c> JVM launch.
        /// </summary>
        internal static async Task<(bool StubPatched, bool SiteLockStripped)> ApplyFighterScriptPatchesAsync(
            JpexsCliService jpexs,
            string swfPath,
            CancellationToken cancellationToken,
            IProgress<string>? progress)
        {
            if (jpexs == null || string.IsNullOrWhiteSpace(swfPath) || !File.Exists(swfPath))
                return (false, false);

            var checkStub = SwfNineBApiStub.MayContainStub(swfPath);
            var checkLock = SwfSiteLockStrip.MayContain(swfPath);
            if (!checkStub && !checkLock)
                return (false, false);

            var selectClasses = new List<string>(4);
            if (checkStub)
            {
                selectClasses.Add(SwfNineBApiStub.ScriptClassName);
                selectClasses.Add(SwfNineBApiStub.DefaultPackageClassName);
            }
            if (checkLock)
            {
                selectClasses.Add("SSF2Asset");
                selectClasses.Add("Main");
            }

            var work = Path.Combine(Path.GetTempPath(), "ssf2mm-fighter-patch-" + Guid.NewGuid().ToString("N"));
            var exportDir = Path.Combine(work, "scripts");
            Directory.CreateDirectory(exportDir);
            var sizeBytes = new FileInfo(swfPath).Length;
            var stepSeconds = Math.Clamp(12 + (int)(sizeBytes / (1024 * 1024)), 12, 90);
            using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            budget.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(stepSeconds * 3, 30, 180)));
            var ct = budget.Token;
            try
            {
                progress?.Report("Checking fighter scripts (SSF2API / site lock)…");
                await jpexs.ExportScriptClassAsync(
                    "", swfPath, exportDir, string.Join(",", selectClasses), ct,
                    timeout: TimeSpan.FromSeconds(stepSeconds));

                var replacements = new List<(string ClassName, string FilePath)>();
                var stubPatched = false;
                var siteLockStripped = false;

                if (checkStub)
                {
                    var stubFiles = Directory.GetFiles(exportDir, "SSF2API.as", SearchOption.AllDirectories);
                    var candidates = new List<(string ClassName, string Path)>();
                    var coreStub = stubFiles.FirstOrDefault(p =>
                        p.Replace('\\', '/').EndsWith("ssf2api/core/SSF2API.as", StringComparison.OrdinalIgnoreCase));
                    if (coreStub != null)
                        candidates.Add((SwfNineBApiStub.ScriptClassName, coreStub));
                    var defaultStub = stubFiles.FirstOrDefault(p =>
                        !p.Replace('\\', '/').Contains("/ssf2api/", StringComparison.OrdinalIgnoreCase));
                    if (defaultStub != null)
                        candidates.Add((SwfNineBApiStub.DefaultPackageClassName, defaultStub));

                    foreach (var (cls, path) in candidates)
                    {
                        var text = await File.ReadAllTextAsync(path, ct);
                        var (next, changed) = SwfNineBApiStub.PatchSource(text);
                        if (!changed)
                            continue;
                        await File.WriteAllTextAsync(path, next, ct);
                        replacements.Add((cls, path));
                        stubPatched = true;
                        break;
                    }
                }

                if (checkLock)
                {
                    foreach (var cls in new[] { "SSF2Asset", "Main" })
                    {
                        var script = Directory.GetFiles(exportDir, cls + ".as", SearchOption.AllDirectories)
                            .FirstOrDefault();
                        if (script == null || !File.Exists(script))
                            continue;
                        var text = await File.ReadAllTextAsync(script, ct);
                        var (next, changed) = SwfSiteLockStrip.PatchSource(text);
                        if (!changed)
                            continue;
                        await File.WriteAllTextAsync(script, next, ct);
                        replacements.Add((cls, script));
                        siteLockStripped = true;
                        break;
                    }
                }

                if (replacements.Count == 0)
                    return (false, false);

                var outSwf = Path.Combine(work, "patched.swf");
                progress?.Report(stubPatched && siteLockStripped
                    ? "Patching SSF2API stub and removing site lock…"
                    : stubPatched
                        ? "Writing FMC 9b SSF2API stub…"
                        : "Removing site-lock overlay from initAPI…");
                await jpexs.ReplaceManyAsync("", swfPath, outSwf, replacements, ct);
                if (!File.Exists(outSwf))
                    throw new InvalidOperationException("Fighter script patch produced no SWF.");
                File.Copy(outSwf, swfPath, overwrite: true);
                return (stubPatched, siteLockStripped);
            }
            catch (Exception ex) when (ex is OperationCanceledException or TimeoutException)
            {
                progress?.Report("Fighter script patch skipped: timed out");
                return (false, false);
            }
            catch (Exception ex)
            {
                progress?.Report("Fighter script patch skipped: " + ex.Message);
                return (false, false);
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { /* ignore */ }
            }
        }

        /// <summary>
        /// Symbol-class names exported by stock characters and other expansions.
        /// A clone renames a class in the new file when that exact name is already here.
        /// </summary>
        public static HashSet<string> CollectTakenSymbolNames(string installRoot)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrWhiteSpace(installRoot) || !Directory.Exists(installRoot))
                return names;

            var files = new List<string>();
            CollectSwfPaths(files, ShellWorkspaceService.CharacterDirectory(installRoot));
            var expansions = ShellWorkspaceService.CharacterExpansionsDirectory(installRoot);
            if (Directory.Exists(expansions))
            {
                foreach (var dir in Directory.GetDirectories(expansions))
                {
                    if (Path.GetFileName(dir).Equals("template", StringComparison.OrdinalIgnoreCase))
                        continue;
                    CollectSwfPaths(files, dir);
                }
            }
            if (files.Count == 0)
                return names;

            var results = new string[files.Count][];
            Parallel.For(0, files.Count, new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount, 2, 8)
            }, i =>
            {
                results[i] = ReadSymbolClassNamesCached(files[i]);
            });

            foreach (var list in results)
            {
                if (list == null)
                    continue;
                foreach (var name in list)
                    names.Add(name);
            }
            return names;
        }

        private static void CollectSwfPaths(List<string> dest, string directory)
        {
            if (!Directory.Exists(directory))
                return;
            foreach (var path in Directory.EnumerateFiles(directory))
            {
                var ext = Path.GetExtension(path);
                if (ext.Equals(".swf", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase))
                    dest.Add(path);
            }
        }

        private static string[] ReadSymbolClassNamesCached(string path)
        {
            FileInfo fi;
            try
            {
                fi = new FileInfo(path);
                if (!fi.Exists)
                    return Array.Empty<string>();
            }
            catch (IOException)
            {
                return Array.Empty<string>();
            }

            var ticks = fi.LastWriteTimeUtc.Ticks;
            var length = fi.Length;
            if (SymbolClassCache.TryGetValue(path, out var cached)
                && cached.Length == length
                && cached.LastWriteTicks == ticks)
                return cached.Symbols;

            byte[] bytes;
            try
            {
                bytes = File.ReadAllBytes(path);
            }
            catch (IOException)
            {
                return Array.Empty<string>();
            }

            var set = new HashSet<string>(StringComparer.Ordinal);
            foreach (var name in SwfPackage.SymbolClassNames(bytes))
            {
                if (string.IsNullOrEmpty(name))
                    continue;
                set.Add(name);
                var cut = Math.Max(name.LastIndexOf('.'), name.LastIndexOf(':'));
                if (cut >= 0 && cut + 1 < name.Length)
                    set.Add(name[(cut + 1)..]);
            }
            var arr = set.ToArray();
            SymbolClassCache[path] = (length, ticks, arr);
            return arr;
        }

        public async Task<ShellCharacterCloneResult> ImportIntoShellAsync(
            string installRoot,
            string sourceSwf,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default,
            bool skipFla = true,
            bool keepOldAssets = false,
            string? displayNameOverride = null,
            string? linkageOverride = null,
            bool applyBaseCostumeRecolor = true,
            string? costumeSourcePath = null,
            bool skipAssets = false)
        {
            if (string.IsNullOrWhiteSpace(installRoot) || !Directory.Exists(installRoot))
                throw new DirectoryNotFoundException("SSF2 Shell build folder was not found.");
            if (string.IsNullOrWhiteSpace(sourceSwf) || !File.Exists(sourceSwf))
                throw new FileNotFoundException("Character file was not found.", sourceSwf);

            progress?.Report("Security audit…");
            var rawBytes = await File.ReadAllBytesAsync(sourceSwf, cancellationToken);
            SwfApiScan.EnsureClean(rawBytes, Path.GetFileName(sourceSwf));

            progress?.Report("Reading character…");
            var swfBytes = SwfPackage.ToSwf(rawBytes);
            if (SwfPackage.IsStage(swfBytes))
                throw new InvalidDataException("That file is a stage. Use Import a stage.");
            var (fileLinkage, fileDisplay) = CharacterCloneService.ReadImportIdentity(swfBytes);
            if (!CharacterCloneService.IsPlainLinkage(fileLinkage) || string.IsNullOrWhiteSpace(fileDisplay))
                throw new InvalidDataException("Could not read a character linkage from that file.");

            var shown = !string.IsNullOrWhiteSpace(displayNameOverride)
                ? displayNameOverride.Trim()
                : fileDisplay!.Trim();
            if (string.IsNullOrWhiteSpace(shown))
                shown = fileLinkage!;
            // Prefer SWF Title Case when the import identity still matches the bare linkage.
            if (CharacterFolderNormalize.IsExactPackIdPlaceholder(shown, fileLinkage))
            {
                try
                {
                    var fromArt = ExpansionArtIdentity.Resolve(swfBytes, fileLinkage).DisplayName?.Trim();
                    if (!string.IsNullOrWhiteSpace(fromArt)
                        && !CharacterFolderNormalize.IsExactPackIdPlaceholder(fromArt, fileLinkage))
                        shown = fromArt!;
                }
                catch { /* keep shown */ }
            }

            var mappings = await LoadMappingsAsync(installRoot, cancellationToken);
            var sourceLinkage = fileLinkage!;
            var expansions = ShellWorkspaceService.ExpansionsDirectory(installRoot);
            Directory.CreateDirectory(expansions);

            string assigned;
            string? assetSource;
            string destFolder;
            string folderName;
            lock (ImportClaimLock)
            {
                var taken = TakenLinkageIds(installRoot, mappings);
                foreach (var claimed in ClaimedLinkages.Keys)
                    taken.Add(claimed);
                // Also treat existing expansion folder names as taken ids.
                foreach (var dir in Directory.Exists(expansions)
                             ? Directory.GetDirectories(expansions)
                             : Array.Empty<string>())
                {
                    var name = Path.GetFileName(dir);
                    if (string.IsNullOrWhiteSpace(name) || name.StartsWith("_", StringComparison.Ordinal))
                        continue;
                    try { taken.Add(ExpansionGameId(name)); } catch { /* skip */ }
                }
                var preferred = ChooseImportLinkage(sourceLinkage, shown, taken, linkageOverride);
                assetSource = CloneAssetSource(sourceLinkage, taken);
                assigned = NextFreeLinkage(taken, preferred);
                folderName = ImportFolderName(shown, assigned);
                DebugLogger.Log(
                    $"[import] linkage file={sourceLinkage} chosen={assigned} preferred={preferred} " +
                    $"via={(assigned.Equals(sourceLinkage, StringComparison.OrdinalIgnoreCase) ? "file" : "rename")} " +
                    $"folder={folderName}");
                // Bump until both the game id and the folder path are free.
                while (Directory.Exists(Path.Combine(expansions, folderName))
                       || ClaimedLinkages.ContainsKey(assigned))
                {
                    taken.Add(assigned);
                    assigned = NextFreeLinkage(taken, preferred);
                    folderName = ImportFolderName(shown, assigned);
                }
                ClaimedLinkages[assigned] = 1;
                destFolder = Path.Combine(expansions, folderName);
            }

            var work = Path.Combine(Path.GetTempPath(), "ssf2mm-char-import-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                string produced;
                var takenSymbols = await Task.Run(() => CollectTakenSymbolNames(installRoot), cancellationToken);
                var collidingLinkage = CharacterCloneService.FindCollidingPrimaryLinkage(swfBytes, takenSymbols);
                var renameById = !assigned.Equals(sourceLinkage, StringComparison.OrdinalIgnoreCase);
                var needsRename = renameById || !string.IsNullOrWhiteSpace(collidingLinkage);
                if (needsRename)
                {
                    var renameFrom = renameById ? sourceLinkage : collidingLinkage!;
                    if (!renameById)
                        DebugLogger.Log($"[import] linkage-collision from={renameFrom} to={assigned}");
                    var prepared = Path.Combine(work, "prepared.swf");
                    await File.WriteAllBytesAsync(prepared, swfBytes, cancellationToken);
                    progress?.Report($"Renaming linkage {renameFrom} → {assigned}…");
                    var clone = await _clone.CloneAsync(new CharacterCloneRequest
                    {
                        SourcePath = prepared,
                        OldName = renameFrom,
                        NewName = assigned,
                        OutputDirectory = work,
                        DisplayName = shown,
                        TakenNames = takenSymbols
                    }, progress, cancellationToken);
                    produced = clone.OutputSwfPath;
                }
                else
                {
                    if (rawBytes.Length >= 3 && rawBytes[0] == (byte)'F' && rawBytes[1] == (byte)'W' && rawBytes[2] == (byte)'S')
                    {
                        produced = sourceSwf;
                    }
                    else
                    {
                        var prepared = Path.Combine(work, "prepared.swf");
                        await File.WriteAllBytesAsync(prepared, swfBytes, cancellationToken);
                        produced = prepared;
                    }
                    progress?.Report("Copying character…");
                }
                var newId = assigned;

                progress?.Report("Copying expansion template…");
                var useOld = keepOldAssets && !string.IsNullOrWhiteSpace(assetSource);
                var folder = InstallExpansionFromTemplate(
                    ShellWorkspaceService.TemplateDirectory(installRoot),
                    destFolder,
                    newId!,
                    shown!,
                    produced,
                    useOld ? assetSource : null);
                var fighter = Path.Combine(folder, newId + ".swf");
                var smoothed = SwfBitmapSmoothing.DisableInFile(fighter);
                if (smoothed > 0)
                    progress?.Report("Turned off bitmap smoothing on " + smoothed + " fill(s).");
                var stubPatched = false;
                try
                {
                    stubPatched = await SwfNineBApiStub.ApplyInFileAsync(
                        _jpexs, fighter, cancellationToken, progress);
                }
                catch (Exception stubEx)
                {
                    progress?.Report("SSF2API stub skipped: " + stubEx.Message);
                }
                try
                {
                    if (await SwfNineBSsf2Event.ApplyInFileAsync(fighter, cancellationToken: cancellationToken))
                        progress?.Report("Merged default-package SSF2Event for 0.9b timelines.");
                }
                catch (Exception ssf2Ex)
                {
                    progress?.Report("SSF2Event merge skipped: " + ssf2Ex.Message);
                }
                var siteLockStripped = false;
                try
                {
                    siteLockStripped = await SwfSiteLockStrip.ApplyInFileAsync(
                        _jpexs, fighter, cancellationToken, progress);
                }
                catch (Exception lockEx)
                {
                    progress?.Report("Site-lock strip skipped: " + lockEx.Message);
                }

                if (skipAssets)
                {
                    progress?.Report("Assets bootstrap skipped (download install).");
                }
                else
                {
                    try
                    {
                        progress?.Report("Filling assets.swf from fighter art…");
                        await ExpansionAssetsBootstrap.ApplyAsync(
                            folder, fighter, shown!, null, progress, cancellationToken,
                            applyBaseCostumeRecolor, costumeSourcePath);
                    }
                    catch (Exception artEx)
                    {
                        progress?.Report("Assets bootstrap skipped: " + artEx.Message);
                    }
                }
                var result = new ShellCharacterCloneResult
                {
                    ExpansionFolder = folder,
                    FighterSwfPath = fighter
                };
                result.Notes.Add($"Expansion folder: {folder}");
                if (smoothed > 0)
                    result.Notes.Add("Turned off bitmap smoothing on " + smoothed + " fill(s).");
                if (stubPatched)
                    result.Notes.Add("Updated embedded SSF2API stub for 0.9b (listeners/timers).");
                if (siteLockStripped)
                    result.Notes.Add("Removed site-lock overlay from initAPI.");
                if (renameById)
                    result.Notes.Add($"Linkage {sourceLinkage} was renamed to {assigned}. Display name stays \"{shown}\".");
                else if (!string.IsNullOrWhiteSpace(collidingLinkage))
                    result.Notes.Add($"Colliding linkage {collidingLinkage} was renamed to {assigned}. Display name stays \"{shown}\".");
                if (useOld)
                    result.Notes.Add($"Keeping {assetSource}'s stock, costumes, and Classic / All-Star art.");

                if (IsDataCharacterFile(sourceSwf))
                {
                    progress?.Report("Writing costumes.json and stock.png…");
                    await Task.WhenAll(
                        LivePackRuntimeService.WriteLiveCostumesJsonAsync(
                            installRoot, sourceLinkage, newId!, folder, null, progress, cancellationToken),
                        EnsureDonorStockPngAsync(
                            installRoot, sourceLinkage, folder, null, progress, cancellationToken));
                }

                if (!skipFla)
                {
                    var flaDir = Path.Combine(folder, "FLA");
                    Directory.CreateDirectory(flaDir);
                    progress?.Report($"Exporting FLA ({newId}.fla)…");
                    await _jpexs.ExportFlaAsync(
                        "", fighter, flaDir, "cs6", cancellationToken,
                        outputBaseName: newId, progress: progress, characterPretty: true);
                    var fla = Path.Combine(flaDir, newId + ".fla");
                    if (!File.Exists(fla) && !Directory.Exists(fla))
                        fla = Path.Combine(flaDir, "FLA1", newId + ".fla");
                    if (!File.Exists(fla) && !Directory.Exists(fla))
                    {
                        throw new InvalidOperationException(
                            $"FLA export did not produce {newId}.fla under {flaDir}.");
                    }
                    result.FlaPath = fla;
                }
                progress?.Report("Done.");
                try { CreditsService.Update(installRoot); } catch { }
                return result;
            }
            finally
            {
                ClaimedLinkages.TryRemove(assigned, out _);
                try { Directory.Delete(work, recursive: true); } catch { }
            }
        }

        /// <summary>
        /// Exports the donor character's stock icon (<c>{donorId}_stock</c> from misc2) to
        /// <c>&lt;destFolder&gt;\assets\stock.png</c> if not already present.
        /// </summary>
        public async Task<bool> EnsureDonorStockPngAsync(
            string installRoot,
            string donorId,
            string destFolder,
            string? jpexsPath = null,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(installRoot) || string.IsNullOrWhiteSpace(donorId) ||
                string.IsNullOrWhiteSpace(destFolder) || !Directory.Exists(destFolder))
                return false;

            var assetsDir = Path.Combine(destFolder, "assets");
            Directory.CreateDirectory(assetsDir);
            var stockDest = Path.Combine(assetsDir, "stock.png");
            if (File.Exists(stockDest) && new FileInfo(stockDest).Length > 0)
                return true;

            var tempDir = Path.Combine(Path.GetTempPath(), "ssf2mm-stock-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                var assetService = new CharacterAssetService(_jpexs);
                var bulk = await assetService.ExportSlotsBulkAsync(
                    installRoot, donorId, new[] { "stock" }, tempDir, jpexsPath, progress, cancellationToken)
                    .ConfigureAwait(false);
                if (bulk.TryGetValue("stock", out var info) &&
                    !string.IsNullOrWhiteSpace(info.PngPath) &&
                    File.Exists(info.PngPath) &&
                    new FileInfo(info.PngPath).Length > 0)
                {
                    File.Copy(info.PngPath, stockDest, overwrite: true);
                    return true;
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Log($"[Clone] stock.png export skipped for {donorId}: {ex.Message}");
            }
            finally
            {
                try { Directory.Delete(tempDir, recursive: true); } catch { }
            }
            return false;
        }

        /// <summary>
        /// Copies the Shell expansion template, swaps in the cloned fighter, and
        /// renames <c>assets_buu</c> files to the new character id.
        /// </summary>
        public static async Task EnsureAnnouncerMp3Async(
            string destFolder,
            string displayName,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(destFolder) || !Directory.Exists(destFolder))
                return;
            var mp3Path = Path.Combine(destFolder, "announcer.mp3");
            if (File.Exists(mp3Path) && new FileInfo(mp3Path).Length > 0)
                return;

            progress?.Report("Generating announcer.mp3…");
            var ffmpeg = AppPaths.FfmpegExe;
            var spoken = Regex.Replace(displayName ?? "", @"[^A-Za-z0-9\s\-']", " ").Trim();
            var tempWav = Path.Combine(Path.GetTempPath(), "ssf2mm-announcer-" + Guid.NewGuid().ToString("N") + ".wav");
            try
            {
                if (!string.IsNullOrWhiteSpace(ffmpeg) && File.Exists(ffmpeg) && !string.IsNullOrWhiteSpace(spoken))
                {
                    var safeText = spoken.Replace("'", "''");
                    var psScript =
                        $"Add-Type -AssemblyName System.Speech; " +
                        $"$s = New-Object System.Speech.Synthesis.SpeechSynthesizer; " +
                        $"$s.SetOutputToWaveFile('{tempWav.Replace("'", "''")}'); " +
                        $"$s.Speak('{safeText}'); $s.Dispose()";
                    var ttsPsi = new ProcessStartInfo("powershell.exe",
                        "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + psScript + "\"")
                    {
                        CreateNoWindow = true,
                        UseShellExecute = false
                    };
                    using (var tts = Process.Start(ttsPsi))
                    {
                        if (tts != null)
                            await tts.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
                    }
                    if (File.Exists(tempWav) && new FileInfo(tempWav).Length > 0)
                    {
                        // Flash/AIR Sound.loadCompressedDataFromByteArray decodes 44.1kHz stereo CBR MP3
                        // without ID3v2 or Xing headers reliably (22.05kHz VBR mono with ID3v2.4 can fail silently).
                        var encPsi = new ProcessStartInfo(ffmpeg,
                            $"-y -i \"{tempWav}\" -ar 44100 -ac 2 -codec:a libmp3lame -b:a 128k -write_xing 0 -id3v2_version 0 \"{mp3Path}\"")
                        {
                            CreateNoWindow = true,
                            UseShellExecute = false
                        };
                        using var enc = Process.Start(encPsi);
                        if (enc != null)
                            await enc.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
                        if (File.Exists(mp3Path) && new FileInfo(mp3Path).Length > 0)
                            return;
                    }
                }

                if (!string.IsNullOrWhiteSpace(ffmpeg) && File.Exists(ffmpeg))
                {
                    var silPsi = new ProcessStartInfo(ffmpeg,
                        $"-y -f lavfi -i anullsrc=r=44100:cl=stereo -t 0.4 -ar 44100 -ac 2 -codec:a libmp3lame -b:a 128k -write_xing 0 -id3v2_version 0 \"{mp3Path}\"")
                    {
                        CreateNoWindow = true,
                        UseShellExecute = false
                    };
                    using var sil = Process.Start(silPsi);
                    if (sil != null)
                        await sil.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
                    if (File.Exists(mp3Path) && new FileInfo(mp3Path).Length > 0)
                        return;
                }
            }
            catch
            {
                /* fall back to minimal silent MP3 frame below */
            }
            finally
            {
                try { if (File.Exists(tempWav)) File.Delete(tempWav); } catch { }
            }

            // Valid minimal MPEG1 Layer3 128kbps 44.1kHz mono silent frame (417 bytes)
            var frame = new byte[417];
            frame[0] = 0xFF;
            frame[1] = 0xFB;
            frame[2] = 0x90;
            frame[3] = 0xC4;
            await File.WriteAllBytesAsync(mp3Path, frame, cancellationToken).ConfigureAwait(false);
        }

        public static string InstallExpansionFromTemplate(
            string? templateDir,
            string destFolder,
            string characterId,
            string displayName,
            string clonedSwfPath,
            string? oldAssetId = null)
        {
            if (string.IsNullOrWhiteSpace(destFolder))
                throw new ArgumentException("Destination folder is required.", nameof(destFolder));
            if (string.IsNullOrWhiteSpace(clonedSwfPath) || !File.Exists(clonedSwfPath))
                throw new FileNotFoundException("Cloned character SWF not found.", clonedSwfPath);

            var id = ExpansionGameId(characterId);
            var shown = string.IsNullOrWhiteSpace(displayName) ? id : displayName.Trim();

            if (Directory.Exists(destFolder))
                TryDeleteDirectory(destFolder);

            if (!string.IsNullOrWhiteSpace(templateDir) && Directory.Exists(templateDir))
                CopyDirectory(templateDir, destFolder);
            else
                Directory.CreateDirectory(destFolder);

            // Drop donor fighter and assets.swf — UI art lives under assets/ (PNGs), not a second SWF.
            foreach (var swf in Directory.GetFiles(destFolder, "*.swf"))
                File.Delete(swf);

            var destSwf = Path.Combine(destFolder, id + ".swf");
            File.Copy(clonedSwfPath, destSwf, overwrite: true);

            ExpansionInfo.WriteCssFields(destFolder, shown, id, oldAssetId: oldAssetId);
            CharacterFolderNormalize.UpgradePlaceholderNameFromSwf(destFolder);
            return destFolder;
        }

        public static void RenameTemplateAssets(string folder, string oldId, string newId)
        {
            if (!Directory.Exists(folder) || string.IsNullOrWhiteSpace(oldId) || string.IsNullOrWhiteSpace(newId))
                return;
            if (oldId.Equals(newId, StringComparison.OrdinalIgnoreCase))
                return;

            var prefix = "assets_" + oldId;
            foreach (var file in Directory.GetFiles(folder))
            {
                var name = Path.GetFileName(file);
                if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    continue;
                var rest = name[prefix.Length..];
                var dest = Path.Combine(folder, "assets_" + newId + rest);
                if (File.Exists(dest)) File.Delete(dest);
                File.Move(file, dest);
            }

            foreach (var dir in Directory.GetDirectories(folder))
            {
                var name = Path.GetFileName(dir);
                if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    continue;
                var rest = name[prefix.Length..];
                var dest = Path.Combine(Path.GetDirectoryName(dir)!, "assets_" + newId + rest);
                if (Directory.Exists(dest)) Directory.Delete(dest, recursive: true);
                Directory.Move(dir, dest);
            }
        }

        public static void CopyDirectory(string source, string dest)
        {
            Directory.CreateDirectory(dest);
            foreach (var file in Directory.GetFiles(source))
                File.Copy(file, Path.Combine(dest, Path.GetFileName(file)), overwrite: true);
            foreach (var dir in Directory.GetDirectories(source))
                CopyDirectory(dir, Path.Combine(dest, Path.GetFileName(dir)));
        }

        public static void TryDeleteDirectory(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
                return;
            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
            {
                try
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                    File.Delete(file);
                }
                catch { /* locked */ }
            }

            foreach (var dir in Directory.EnumerateDirectories(path, "*", SearchOption.AllDirectories)
                         .OrderByDescending(d => d.Length))
            {
                try { Directory.Delete(dir, recursive: false); } catch { /* locked */ }
            }

            try { Directory.Delete(path, recursive: true); } catch { /* locked */ }
        }
    }
}
