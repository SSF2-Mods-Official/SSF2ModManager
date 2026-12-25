using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services.StagePorting;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Character alts install under <c>expansions/character/</c> with <c>info.json</c>
    /// <c>alts</c> = parent id. Legacy <c>expansions/alts/alts.json</c> is still dual-read.
    /// See Dev Wiki character-alts.
    /// </summary>
    public static class CharacterAltsService
    {
        public const string AltKindFull = "full";
        public const string AltKindVoice = "voice";
        public const string AltKindEcho = "echo";

        /// <summary>Legacy root; new installs do not write here.</summary>
        public static string AltsRoot(string shellRoot) =>
            Path.Combine(ShellWorkspaceService.ExpansionsRoot(shellRoot), "alts");

        public static string IndexPath(string shellRoot) => Path.Combine(AltsRoot(shellRoot), "alts.json");

        public static bool IsAltPack(JObject? info)
        {
            var alts = info?["alts"]?.ToString()?.Trim();
            return !string.IsNullOrWhiteSpace(alts);
        }

        public static bool IsAltPackFolder(string folder) => IsAltPack(ExpansionInfo.Load(folder));

        /// <summary>
        /// Full alt: copy SWF into <c>expansions/character/&lt;name&gt;/</c>, write <c>info.json</c>
        /// with <c>alts</c> + <c>altKind:full</c>. No <c>alts.json</c> row.
        /// </summary>
        public static string Install(string shellRoot, int gameBananaId, string characterId, string? name,
            IReadOnlyList<(string ResourceId, string Path)> files, string? sourceFolderName = null,
            int? costume = null, bool altDefault = false)
        {
            if (string.IsNullOrWhiteSpace(characterId))
                throw new ArgumentException("An alt needs a character id.", nameof(characterId));
            if (files.Count == 0)
                throw new ArgumentException("An alt needs at least one file.", nameof(files));

            var owner = files.FirstOrDefault(f =>
                string.Equals(f.ResourceId, characterId, StringComparison.OrdinalIgnoreCase));
            var source = !string.IsNullOrWhiteSpace(owner.Path) ? owner.Path : files[0].Path;
            if (string.IsNullOrWhiteSpace(source) || !File.Exists(source))
                throw new FileNotFoundException("Alt SWF missing for " + characterId, source);

            return InstallPack(shellRoot, characterId, source, name, sourceFolderName, gameBananaId, costume, AltKindFull, altDefault);
        }

        /// <summary>
        /// Local voice alt from a SWF (Make Mods). Copies the SWF; audio comes from that SWF in-game.
        /// </summary>
        public static string InstallSounds(string shellRoot, string characterId, string sourceSwf, string? name,
            string? sourceFolderName = null, int? costume = null) =>
            InstallPack(shellRoot, characterId, sourceSwf, name, sourceFolderName, 0, costume, AltKindVoice, altDefault: false);

        /// <summary>
        /// One-click / GameBanana voice pack: copy SWF only (<c>altKind:voice</c>). No JPEXS / sounds/ export.
        /// </summary>
        public static Task<string> InstallVoicePackAsync(
            string shellRoot,
            string characterId,
            string sourceSwf,
            string? name,
            string? sourceFolderName = null,
            int gameBananaId = 0,
            int? costume = null,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(
                InstallPack(shellRoot, characterId, sourceSwf, name, sourceFolderName, gameBananaId, costume, AltKindVoice, altDefault: false));
        }

        private static string InstallPack(
            string shellRoot,
            string characterId,
            string sourceSwf,
            string? name,
            string? sourceFolderName,
            int gameBananaId,
            int? costume,
            string altKind,
            bool altDefault)
        {
            if (string.IsNullOrWhiteSpace(characterId))
                throw new ArgumentException("An alt needs a character id.", nameof(characterId));
            if (string.IsNullOrWhiteSpace(sourceSwf) || !File.Exists(sourceSwf))
                throw new FileNotFoundException("Alt SWF not found.", sourceSwf);

            var display = !string.IsNullOrWhiteSpace(name) ? name!.Trim()
                : !string.IsNullOrWhiteSpace(sourceFolderName) && !IsGenericFolderName(sourceFolderName)
                    ? sourceFolderName!.Trim()
                    : characterId + " alt";
            var folderName = CharacterCloneService.SanitizeExpansionFolderName(characterId + " " + display);
            if (string.IsNullOrWhiteSpace(folderName))
                folderName = SafeFolder(characterId + " " + display);

            // Folder is parent id plus display name so two characters can share a voice label.
            var root = ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot);
            Directory.CreateDirectory(root);
            var dest = Path.Combine(root, folderName);
            Directory.CreateDirectory(dest);

            var swfName = PreferSwfName(sourceSwf, characterId);
            var target = Path.Combine(dest, swfName);
            if (!string.Equals(Path.GetFullPath(sourceSwf), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
                File.Copy(sourceSwf, target, overwrite: true);

            WriteAltInfo(dest, characterId, display, gameBananaId, costume, altKind, altDefault);
            var rel = RelativeToExpansions(shellRoot, dest);
            DebugLogger.Log($"[alts] install character={characterId} alt={display} altKind={altKind} default={(altDefault ? 1 : 0)} folder={rel}");
            return rel;
        }

        private static string PreferSwfName(string sourceSwf, string characterId)
        {
            var ext = Path.GetExtension(sourceSwf);
            if (string.IsNullOrWhiteSpace(ext))
                ext = ".swf";
            var baseName = Path.GetFileNameWithoutExtension(sourceSwf);
            if (string.IsNullOrWhiteSpace(baseName)
                || Regex.IsMatch(baseName, @"^DAT\d+$", RegexOptions.IgnoreCase)
                || IsGenericFolderName(baseName))
                return SafeFolder(characterId) + ext.ToLowerInvariant();
            return SafeFolder(baseName) + ext.ToLowerInvariant();
        }

        public static void WriteAltInfo(
            string folder,
            string parentId,
            string? name,
            int gameBananaId,
            int? costume,
            string altKind,
            bool altDefault = false)
        {
            var info = ExpansionInfo.Load(folder);
            var kind = string.Equals(altKind, AltKindEcho, StringComparison.OrdinalIgnoreCase)
                ? AltKindEcho
                : AltKindFull;
            var isEcho = kind == AltKindEcho;
            info["alts"] = parentId;
            info["altKind"] = kind;
            info["shareCostumes"] = !isEcho;
            info["sharePa"] = !isEcho;
            if (!string.IsNullOrWhiteSpace(name))
                info["name"] = name.Trim();
            var scope = !isEcho && costume.HasValue ? "costume" : "all";
            info["scope"] = scope;
            if (!isEcho && costume.HasValue)
                info["costume"] = costume.Value;
            else
                info.Remove("costume");
            if (gameBananaId > 0)
                info["gamebanana"] = gameBananaId;
            if (altDefault)
                info["default"] = true;
            else
                info.Remove("default");
            if (info["enabled"] == null)
                info["enabled"] = true;
            if (isEcho)
            {
                // Echo characters are registered fighters (own PA/stock/costumes/stats), hidden from CSS grid.
                // Prefer the real SWF register("id", ...) linkage id over the folder name so ResourceManager matches!
                var existingId = info["id"]?.ToString()?.Trim();
                var swfId = DetectSwfCharacterId(folder);
                if (!string.IsNullOrWhiteSpace(swfId))
                    info["id"] = swfId;
                else if (string.IsNullOrWhiteSpace(existingId))
                    info["id"] = Path.GetFileName(folder);
            }
            else
            {
                // Preserve real SWF id as originalId if ever converted back to echo/standalone.
                var existingId = info["id"]?.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(existingId) && info["originalId"] == null)
                    info["originalId"] = existingId;
                // Do not register as a roster fighter — omit / clear id so RealExpansionsMod skips via alts.
                info.Remove("id");
            }
            ExpansionInfo.Save(folder, info);
            ExpansionInfo.FillMissing(folder, new ExpansionInfo.Stamp
            {
                Name = name,
                GameBananaModId = gameBananaId
            });
        }

        /// <summary>
        /// Manage Mods hook: mark an existing character folder as an alt or echo of <paramref name="parentId"/>.
        /// <c>full</c> swaps the parent's SWF and shares PA/costumes. <c>echo</c> keeps its own id/PA/costumes.
        /// </summary>
        public static void MarkAsAlt(string shellRoot, string characterFolder, string parentId, string altKind = AltKindFull)
        {
            if (string.IsNullOrWhiteSpace(parentId))
                throw new ArgumentException("An echo needs the character it sits under.", nameof(parentId));
            if (!Directory.Exists(characterFolder))
                throw new DirectoryNotFoundException(characterFolder);
            var trimmedParent = parentId.Trim();
            var charRoot = Path.Combine(shellRoot, "expansions", "character");
            if (Directory.Exists(charRoot))
            {
                foreach (var dir in Directory.GetDirectories(charRoot))
                {
                    var pInfo = ExpansionInfo.Load(dir);
                    var pid = (string?)pInfo["id"] ?? Path.GetFileName(dir);
                    if (string.Equals(pid, trimmedParent, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(Path.GetFileName(dir), trimmedParent, StringComparison.OrdinalIgnoreCase))
                    {
                        var parentAltOf = (string?)pInfo["alts"];
                        if (!string.IsNullOrWhiteSpace(parentAltOf))
                            throw new InvalidOperationException("Cannot make an echo of another echo.");
                    }
                }
            }
            var info = ExpansionInfo.Load(characterFolder);
            var effectiveKind = altKind;
            if (string.Equals(effectiveKind, AltKindFull, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var swfFiles = Directory.GetFiles(characterFolder)
                        .Where(f => !Path.GetFileName(f).StartsWith(".orig_", StringComparison.OrdinalIgnoreCase)
                            && (f.EndsWith(".swf", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase)))
                        .OrderByDescending(f => f.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    var primary = swfFiles.FirstOrDefault();
                    if (!string.IsNullOrWhiteSpace(primary) && File.Exists(primary))
                    {
                        var hasParentSymbol = HasSymbol(primary, trimmedParent);
                        if (!hasParentSymbol && primary.EndsWith(".swf", StringComparison.OrdinalIgnoreCase))
                        {
                            try
                            {
                                var curId = info["id"]?.ToString()?.Trim();
                                if (!string.IsNullOrWhiteSpace(curId) && HasSymbol(primary, curId!))
                                {
                                    ExternalStageCompiler.RenameSwfStringsInFile(
                                        primary,
                                        new Dictionary<string, string>(StringComparer.Ordinal) { [curId!] = trimmedParent });
                                }
                                SwfLinkageNormalizer.NormalizeCharacterSwf(primary, trimmedParent, out _);
                                hasParentSymbol = HasSymbol(primary, trimmedParent);
                            }
                            catch { }
                        }
                        if (!hasParentSymbol)
                        {
                            DebugLogger.Log($"[alts] fallback to echo character={trimmedParent} folder={RelativeToExpansions(shellRoot, characterFolder)} reason=missing-symbol");
                            effectiveKind = AltKindEcho;
                        }
                    }
                }
                catch { }
            }
            var name = (string?)info["name"];
            WriteAltInfo(characterFolder, trimmedParent, name, (int?)info["gamebanana"] ?? 0, null, effectiveKind, altDefault: false);
            try { RosterScale.RosterIndexService.RebuildFromFolders(shellRoot); } catch { }
            DebugLogger.Log($"[alts] mark character={trimmedParent} altKind={effectiveKind} folder={RelativeToExpansions(shellRoot, characterFolder)}");
        }

        private static string? DetectSwfCharacterId(string folder)
        {
            try
            {
                if (!Directory.Exists(folder))
                    return null;
                var primary = Directory.GetFiles(folder)
                    .Where(f => !Path.GetFileName(f).StartsWith(".orig_", StringComparison.OrdinalIgnoreCase)
                        && (f.EndsWith(".swf", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase)))
                    .OrderByDescending(f => f.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase))
                    .FirstOrDefault();
                if (string.IsNullOrWhiteSpace(primary) || !File.Exists(primary))
                    return null;
                var bytes = SwfPackage.ToSwf(File.ReadAllBytes(primary));
                var regId = SwfPackage.RegisterCalls(bytes)
                    .FirstOrDefault(r => string.Equals(r.Key, "id", StringComparison.OrdinalIgnoreCase)
                        && !string.IsNullOrWhiteSpace(r.Value)).Value;
                if (!string.IsNullOrWhiteSpace(regId))
                    return regId.Trim();
            }
            catch { }
            return null;
        }

        private static bool HasSymbol(string swfOrSsfPath, string symbolName)
        {
            try
            {
                var bytes = SwfPackage.ToSwf(File.ReadAllBytes(swfOrSsfPath));
                var map = SwfPackage.SymbolClassMap(bytes);
                return map.Keys.Any(k => k.Equals(symbolName, StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Manage Mods hook: clear <c>alts</c> so the folder is a normal character again.
        /// Restores <c>id</c> from the folder name when <see cref="MarkAsAlt"/> removed it.
        /// </summary>
        public static void ClearAlt(string shellRoot, string characterFolder)
        {
            if (!Directory.Exists(characterFolder))
                throw new DirectoryNotFoundException(characterFolder);
            var info = ExpansionInfo.Load(characterFolder);
            var prevParent = (info["alts"]?.ToString() ?? info["sourceCharacter"]?.ToString() ?? "").Trim();
            info.Remove("alts");
            info.Remove("altKind");
            info.Remove("shareCostumes");
            info.Remove("sharePa");
            var folderName = Path.GetFileName(characterFolder);
            var id = info["id"]?.ToString()?.Trim();
            var origId = info["originalId"]?.ToString()?.Trim();
            var swfId = DetectSwfCharacterId(characterFolder);
            var targetId = !string.IsNullOrWhiteSpace(swfId) && !CharacterFolderNormalize.IsVanillaRosterId(swfId)
                ? swfId!
                : !string.IsNullOrWhiteSpace(id) && !CharacterFolderNormalize.IsVanillaRosterId(id)
                    ? id!
                    : !string.IsNullOrWhiteSpace(origId) && !CharacterFolderNormalize.IsVanillaRosterId(origId)
                        ? origId!
                        : ShellCharacterCloneService.ExpansionGameId(folderName);
            if (string.IsNullOrWhiteSpace(targetId))
                targetId = folderName;
            info["id"] = targetId;
            info.Remove("originalId");

            try
            {
                var swfFiles = Directory.GetFiles(characterFolder)
                    .Where(f => !Path.GetFileName(f).StartsWith(".orig_", StringComparison.OrdinalIgnoreCase)
                        && (f.EndsWith(".swf", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase)))
                    .OrderByDescending(f => f.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                var primary = swfFiles.FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(primary) && File.Exists(primary) && !HasSymbol(primary, targetId))
                {
                    var swfPath = primary;
                    if (primary.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase))
                    {
                        var plain = SwfPackage.ToSwf(File.ReadAllBytes(primary));
                        swfPath = Path.Combine(characterFolder, targetId + ".swf");
                        File.WriteAllBytes(swfPath, plain);
                        try { File.Delete(primary); } catch { }
                    }
                    if (!string.IsNullOrWhiteSpace(prevParent) && HasSymbol(swfPath, prevParent))
                    {
                        ExternalStageCompiler.RenameSwfStringsInFile(
                            swfPath,
                            new Dictionary<string, string>(StringComparer.Ordinal) { [prevParent] = targetId });
                    }
                    SwfLinkageNormalizer.NormalizeCharacterSwf(swfPath, targetId, out _);
                    var sfh = info["selectFromHead"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(sfh)
                        && sfh.StartsWith("id=", StringComparison.OrdinalIgnoreCase)
                        && !sfh.StartsWith("id=" + targetId + " ", StringComparison.OrdinalIgnoreCase)
                        && !sfh.Equals("id=" + targetId, StringComparison.OrdinalIgnoreCase))
                    {
                        var restIdx = sfh.IndexOf(' ');
                        info["selectFromHead"] = restIdx >= 0
                            ? "id=" + targetId + sfh[restIdx..]
                            : "id=" + targetId;
                    }
                    DebugLogger.Log($"[alts] clear normalized folder={RelativeToExpansions(shellRoot, characterFolder)} targetId={targetId}");
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Log($"[alts] clear normalize failed folder={RelativeToExpansions(shellRoot, characterFolder)}: {ex.Message}");
            }

            ExpansionInfo.Save(characterFolder, info);
            try { RosterScale.RosterIndexService.RebuildFromFolders(shellRoot); } catch { }
            DebugLogger.Log($"[alts] clear folder={RelativeToExpansions(shellRoot, characterFolder)}");
        }

        /// <summary>
        /// Convert a legacy <c>files</c> / UrlOverride voice alt into <c>mode:sounds</c> using the owner character SWF.
        /// Legacy path only.
        /// </summary>
        public static async Task MigrateUrlOverrideToSoundsAsync(
            string shellRoot, string characterId, string altFolder, CancellationToken ct = default)
        {
            var swf = AltSoundEditService.FindCharacterSwf(altFolder, characterId)
                ?? Directory.GetFiles(altFolder, "*.swf").FirstOrDefault();
            if (swf == null || !File.Exists(swf))
                throw new FileNotFoundException("No SWF in alt folder to export sounds from.", altFolder);

            var sounds = Path.Combine(altFolder, "sounds");
            if (Directory.Exists(sounds))
                Directory.Delete(sounds, recursive: true);
            Directory.CreateDirectory(sounds);

            var work = ManagerTemp.NewJob("altmigrate");
            Directory.CreateDirectory(work);
            try
            {
                var plain = SwfPackage.EnsurePlainSwf(swf, work);
                await new JpexsCliService().ExportAsync("", plain, sounds, "sound", ct).ConfigureAwait(false);
            }
            finally
            {
                try { Directory.Delete(work, recursive: true); } catch { /* ignore */ }
            }

            await AltSoundEditService.ConvertNonAirSoundsToWavAsync(sounds, ct).ConfigureAwait(false);
            AltSoundEditService.WriteLinkagesJson(sounds);
            var marked = AltSoundEditService.MarkAllExportedAsReplaced(altFolder);
            if (marked == 0)
                throw new InvalidOperationException("No sounds exported while migrating " + altFolder);

            MigrateToSoundsMode(shellRoot, altFolder);
            DebugLogger.Log($"[alts] migrate-voice character={characterId} sounds={marked} folder={RelativeToExpansions(shellRoot, altFolder)}");
        }

        /// <summary>
        /// Convert a copied-SWF local alt to sound-only: set <c>mode:sounds</c>, clear <c>files</c>, delete character .swf copies.
        /// Legacy <c>alts.json</c> only.
        /// </summary>
        public static void MigrateToSoundsMode(string shellRoot, string altFolder)
        {
            var rel = RelativeToExpansions(shellRoot, altFolder);
            var doc = LoadLegacy(shellRoot);
            if (doc["characters"] is not JObject characters)
                return;
            JObject? entry = null;
            foreach (var prop in characters.Properties())
            {
                foreach (var e in (prop.Value as JArray)?.OfType<JObject>() ?? Enumerable.Empty<JObject>())
                {
                    if (string.Equals((string?)e["folder"], rel, StringComparison.OrdinalIgnoreCase))
                    {
                        entry = e;
                        break;
                    }
                }
                if (entry != null) break;
            }
            if (entry == null) return;
            entry["mode"] = "sounds";
            entry.Remove("files");
            File.WriteAllText(IndexPath(shellRoot), doc.ToString(Formatting.Indented));
            foreach (var swf in Directory.Exists(altFolder)
                         ? Directory.GetFiles(altFolder, "*.swf")
                         : Array.Empty<string>())
            {
                try { File.Delete(swf); } catch { }
            }
            DebugLogger.Log($"[alts] migrate mode=sounds folder={rel}");
        }

        /// <summary>The alt's name, or null when the folder only repeats the character (the engine shows "X Alt N").</summary>
        public static string? NameFromFolder(string folderName, string? characterName)
        {
            var name = (folderName ?? "").Trim();
            if (name.Length == 0 || Regex.IsMatch(name, @"^DAT\d+$", RegexOptions.IgnoreCase) || IsGenericFolderName(name))
                return null;
            if (!string.IsNullOrWhiteSpace(characterName) && name.Equals(characterName.Trim(), StringComparison.OrdinalIgnoreCase))
                return null;
            return name;
        }

        /// <summary>True for folder names that say nothing about the alt ("SSF2 Beta", "Sandbox", "v1.2").</summary>
        public static bool IsGenericFolderName(string? folderName)
        {
            var name = (folderName ?? "").Trim();
            if (name.Length == 0)
                return true;
            return Regex.IsMatch(name, @"^(?:ssf2|super smash flash 2|sandbox|beta|v?\d+(?:\.\d+)*)$", RegexOptions.IgnoreCase)
                || Regex.IsMatch(name, @"\b(?:beta|sandbox|ver\.?|version|1\.4(?:\.0\.1)?)\b", RegexOptions.IgnoreCase)
                    && !name.Contains('(');
        }

        public sealed class AltEntry
        {
            public string CharacterId { get; init; } = "";
            public string? Name { get; init; }
            public string Folder { get; init; } = "";
            public int GameBananaId { get; init; }
            /// <summary><c>all</c> or <c>costume</c>.</summary>
            public string Scope { get; init; } = "all";
            /// <summary>When <see cref="Scope"/> is costume: <c>PlayerSetting.costume</c> (−1 = base).</summary>
            public int? Costume { get; init; }
            /// <summary><see cref="AltKindFull"/>, <see cref="AltKindVoice"/>, or legacy <c>sounds</c>.</summary>
            public string AltKind { get; init; } = AltKindVoice;
            /// <summary>True when backed by legacy <c>alts.json</c> / <c>expansions/alts/</c>.</summary>
            public bool Legacy { get; init; }
        }

        /// <summary>Every live alt: character-folder packs plus legacy alts.json rows.</summary>
        public static List<AltEntry> List(string shellRoot)
        {
            var list = new List<AltEntry>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var e in ListFromCharacterFolders(shellRoot))
            {
                if (!seen.Add(e.Folder))
                    continue;
                list.Add(e);
            }
            foreach (var e in ListFromLegacyIndex(shellRoot))
            {
                if (!seen.Add(e.Folder))
                    continue;
                list.Add(e);
            }
            return list;
        }

        public static List<AltEntry> ListFromCharacterFolders(string shellRoot)
        {
            var list = new List<AltEntry>();
            var root = ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot);
            if (!Directory.Exists(root))
                return list;
            foreach (var folder in Directory.GetDirectories(root))
            {
                var name = Path.GetFileName(folder);
                if (name.StartsWith('.') || name.StartsWith('_'))
                    continue;
                var info = ExpansionInfo.Load(folder);
                if (!IsAltPack(info))
                    continue;
                var parent = info["alts"]!.ToString()!.Trim();
                var scope = ((string?)info["scope"] ?? "all").Trim();
                if (scope.Length == 0) scope = "all";
                int? costume = info["costume"]?.Type == JTokenType.Integer ? (int)info["costume"]! : null;
                if (string.Equals(scope, "costume", StringComparison.OrdinalIgnoreCase) && costume == null)
                    costume = -1;
                var rawKind = ((string?)info["altKind"] ?? AltKindFull).Trim();
                var kind = string.Equals(rawKind, AltKindEcho, StringComparison.OrdinalIgnoreCase)
                    ? AltKindEcho
                    : AltKindFull;
                list.Add(new AltEntry
                {
                    CharacterId = parent,
                    Name = (string?)info["name"],
                    Folder = folder,
                    GameBananaId = (int?)info["gamebanana"] ?? 0,
                    Scope = string.Equals(scope, "costume", StringComparison.OrdinalIgnoreCase) ? "costume" : "all",
                    Costume = costume,
                    AltKind = kind,
                    Legacy = false
                });
            }
            return list;
        }

        private static List<AltEntry> ListFromLegacyIndex(string shellRoot)
        {
            var list = new List<AltEntry>();
            if (LoadLegacy(shellRoot)["characters"] is not JObject characters)
                return list;
            foreach (var prop in characters.Properties())
            {
                foreach (var e in (prop.Value as JArray)?.OfType<JObject>() ?? Enumerable.Empty<JObject>())
                {
                    var folder = Path.Combine(ShellWorkspaceService.ExpansionsRoot(shellRoot), ((string?)e["folder"] ?? "").Replace('/', Path.DirectorySeparatorChar));
                    if (!Directory.Exists(folder))
                        continue;
                    var scope = ((string?)e["scope"] ?? "all").Trim();
                    if (scope.Length == 0) scope = "all";
                    int? costume = e["costume"]?.Type == JTokenType.Integer ? (int)e["costume"]! : null;
                    if (string.Equals(scope, "costume", StringComparison.OrdinalIgnoreCase) && costume == null)
                        costume = -1;
                    var mode = ((string?)e["mode"] ?? "").Trim().ToLowerInvariant();
                    var kind = mode == "sounds" ? "sounds" : AltKindFull;
                    list.Add(new AltEntry
                    {
                        CharacterId = prop.Name,
                        Name = (string?)e["name"],
                        Folder = folder,
                        GameBananaId = (int?)e["gamebanana"] ?? 0,
                        Scope = string.Equals(scope, "costume", StringComparison.OrdinalIgnoreCase) ? "costume" : "all",
                        Costume = costume,
                        AltKind = kind,
                        Legacy = true
                    });
                }
            }
            return list;
        }

        /// <summary>Deletes the alt folder and any legacy alts.json entry.</summary>
        public static void Remove(string shellRoot, string folder)
        {
            var rel = RelativeToExpansions(shellRoot, folder);
            var doc = LoadLegacy(shellRoot);
            if (doc["characters"] is JObject characters)
            {
                var dirty = false;
                foreach (var prop in characters.Properties().ToList())
                {
                    if (prop.Value is not JArray list)
                        continue;
                    foreach (var old in list.OfType<JObject>().Where(e => string.Equals((string?)e["folder"], rel, StringComparison.OrdinalIgnoreCase)).ToList())
                    {
                        list.Remove(old);
                        dirty = true;
                    }
                    if (list.Count == 0)
                        prop.Remove();
                }
                if (dirty)
                    File.WriteAllText(IndexPath(shellRoot), doc.ToString(Formatting.Indented));
            }
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
            DebugLogger.Log($"[alts] remove folder={rel}");
        }

        public static int Count(string shellRoot, string characterId) =>
            List(shellRoot).Count(a => string.Equals(a.CharacterId, characterId, StringComparison.OrdinalIgnoreCase));

        /// <summary>Updates name / scope / costume on info.json or legacy alts.json.</summary>
        public static void Update(string shellRoot, string folder, string? name, string scope, int? costume)
        {
            if (IsAltPackFolder(folder))
            {
                var info = ExpansionInfo.Load(folder);
                var useCostume = string.Equals(scope, "costume", StringComparison.OrdinalIgnoreCase);
                info["scope"] = useCostume ? "costume" : "all";
                if (useCostume)
                    info["costume"] = costume ?? -1;
                else
                    info.Remove("costume");
                if (string.IsNullOrWhiteSpace(name))
                    info.Remove("name");
                else
                    info["name"] = name.Trim();
                ExpansionInfo.Save(folder, info);
                DebugLogger.Log($"[alts] update folder={RelativeToExpansions(shellRoot, folder)} scope={info["scope"]} costume={info["costume"]}");
                return;
            }

            var rel = RelativeToExpansions(shellRoot, folder);
            var doc = LoadLegacy(shellRoot);
            if (doc["characters"] is not JObject characters)
                throw new InvalidOperationException("No alts.json characters list.");
            JObject? entry = null;
            foreach (var prop in characters.Properties())
            {
                foreach (var e in (prop.Value as JArray)?.OfType<JObject>() ?? Enumerable.Empty<JObject>())
                {
                    if (string.Equals((string?)e["folder"], rel, StringComparison.OrdinalIgnoreCase))
                    {
                        entry = e;
                        break;
                    }
                }
                if (entry != null) break;
            }
            if (entry == null)
                throw new InvalidOperationException("Alt not found: " + rel);
            var useCostumeLegacy = string.Equals(scope, "costume", StringComparison.OrdinalIgnoreCase);
            entry["scope"] = useCostumeLegacy ? "costume" : "all";
            if (useCostumeLegacy)
                entry["costume"] = costume ?? -1;
            else
                entry.Remove("costume");
            if (string.IsNullOrWhiteSpace(name))
                entry.Remove("name");
            else
                entry["name"] = name.Trim();
            File.WriteAllText(IndexPath(shellRoot), doc.ToString(Formatting.Indented));
            DebugLogger.Log($"[alts] update folder={rel} scope={entry["scope"]} costume={entry["costume"]}");
        }

        /// <summary>Path of the primary SWF under an alt folder, relative to shell root (forward slashes).</summary>
        public static string? ResolveAltSwfUrl(string shellRoot, string folder)
        {
            var swf = ExpansionInfo.FindPrimarySwf(folder);
            if (swf == null)
                return null;
            return Path.GetRelativePath(shellRoot, swf).Replace('\\', '/');
        }

        private static string RelativeToExpansions(string shellRoot, string folder) =>
            Path.GetRelativePath(ShellWorkspaceService.ExpansionsRoot(shellRoot), folder).Replace('\\', '/');

        /// <summary>Folder name safe for filesystem paths.</summary>
        public static string SafeFolder(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var clean = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim().TrimEnd('.');
            return clean.Length == 0 ? "alt" : clean;
        }

        private static JObject LoadLegacy(string shellRoot)
        {
            var path = IndexPath(shellRoot);
            try
            {
                if (File.Exists(path))
                    return JObject.Parse(File.ReadAllText(path));
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[alts] read failed " + ex.Message);
            }
            return new JObject();
        }
    }
}
