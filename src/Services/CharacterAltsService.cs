using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Alternate files for a character the build already has: <c>expansions/alts/alts.json</c>.
    /// The engine (<c>CharacterAlts.as</c>) loads them in place of the stock files when jump picks them on Character Select.
    /// </summary>
    public static class CharacterAltsService
    {
        public static string AltsRoot(string shellRoot) =>
            Path.Combine(ShellWorkspaceService.ExpansionsRoot(shellRoot), "alts");

        public static string IndexPath(string shellRoot) => Path.Combine(AltsRoot(shellRoot), "alts.json");

        /// <summary>
        /// Copies the alt's files to <c>expansions/alts/&lt;gb id&gt;/&lt;character&gt;/&lt;name&gt;/</c> and lists it in alts.json.
        /// Returns the folder relative to <c>expansions</c>.
        /// </summary>
        /// <param name="costume">
        /// When set, the alt applies only when that <c>PlayerSetting.costume</c> is selected (−1 = base).
        /// When null, scope is all costumes (jump cycles it).
        /// </param>
        public static string Install(string shellRoot, int gameBananaId, string characterId, string? name,
            IReadOnlyList<(string ResourceId, string Path)> files, string? sourceFolderName = null,
            int? costume = null)
        {
            if (string.IsNullOrWhiteSpace(characterId))
                throw new ArgumentException("An alt needs a character id.", nameof(characterId));
            if (files.Count == 0)
                throw new ArgumentException("An alt needs at least one file.", nameof(files));
            var group = gameBananaId > 0 ? gameBananaId.ToString(System.Globalization.CultureInfo.InvariantCulture) : "local";
            var folderName = SafeFolder(!string.IsNullOrWhiteSpace(sourceFolderName) ? sourceFolderName!
                : !string.IsNullOrWhiteSpace(name) ? name! : characterId + " alt");
            var dest = Path.Combine(AltsRoot(shellRoot), group, SafeFolder(characterId), folderName);
            Directory.CreateDirectory(dest);

            var map = new JObject();
            foreach (var (resourceId, source) in files)
            {
                var target = Path.Combine(dest, Path.GetFileName(source));
                if (!string.Equals(Path.GetFullPath(source), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
                    File.Copy(source, target, overwrite: true);
                map[resourceId] = Path.GetRelativePath(shellRoot, target).Replace('\\', '/');
            }

            return WriteIndexEntry(shellRoot, characterId, dest, gameBananaId, name, costume, map, mode: null);
        }

        /// <summary>
        /// Local voice alt: stock character SWF stays loaded; clips live under <c>sounds/</c> (<c>mode: sounds</c>).
        /// Does not copy a character SWF into the alt folder.
        /// </summary>
        public static string InstallSounds(string shellRoot, string characterId, string? name,
            string? sourceFolderName = null, int? costume = null)
        {
            if (string.IsNullOrWhiteSpace(characterId))
                throw new ArgumentException("An alt needs a character id.", nameof(characterId));
            var folderName = SafeFolder(!string.IsNullOrWhiteSpace(sourceFolderName) ? sourceFolderName!
                : !string.IsNullOrWhiteSpace(name) ? name! : characterId + " alt");
            var dest = Path.Combine(AltsRoot(shellRoot), "local", SafeFolder(characterId), folderName);
            Directory.CreateDirectory(dest);
            Directory.CreateDirectory(Path.Combine(dest, "sounds"));
            return WriteIndexEntry(shellRoot, characterId, dest, 0, name, costume, files: null, mode: "sounds");
        }

        /// <summary>
        /// One-click / GameBanana voice pack: export sounds from the alt SWF into <c>mode:sounds</c>
        /// (stock character stays loaded). Marks every exported clip replaced so they play in-game.
        /// </summary>
        public static async Task<string> InstallVoicePackAsync(
            string shellRoot,
            string characterId,
            string sourceSwf,
            string? name,
            string? sourceFolderName = null,
            int gameBananaId = 0,
            int? costume = null,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(characterId))
                throw new ArgumentException("An alt needs a character id.", nameof(characterId));
            if (string.IsNullOrWhiteSpace(sourceSwf) || !File.Exists(sourceSwf))
                throw new FileNotFoundException("Alt SWF not found.", sourceSwf);

            var folderName = SafeFolder(!string.IsNullOrWhiteSpace(sourceFolderName) ? sourceFolderName!
                : !string.IsNullOrWhiteSpace(name) ? name! : characterId + " alt");
            var group = gameBananaId > 0 ? gameBananaId.ToString(System.Globalization.CultureInfo.InvariantCulture) : "local";
            var dest = Path.Combine(AltsRoot(shellRoot), group, SafeFolder(characterId), folderName);
            Directory.CreateDirectory(dest);
            var sounds = Path.Combine(dest, "sounds");
            if (Directory.Exists(sounds))
                Directory.Delete(sounds, recursive: true);
            Directory.CreateDirectory(sounds);

            var work = ManagerTemp.NewJob("altvoice");
            Directory.CreateDirectory(work);
            try
            {
                var plain = SwfPackage.EnsurePlainSwf(sourceSwf, work);
                var jpexs = new JpexsCliService();
                await jpexs.ExportAsync("", plain, sounds, "sound", ct).ConfigureAwait(false);
            }
            finally
            {
                try { Directory.Delete(work, recursive: true); } catch { /* ignore */ }
            }

            await AltSoundEditService.ConvertNonAirSoundsToWavAsync(sounds, ct).ConfigureAwait(false);
            var links = AltSoundEditService.WriteLinkagesJson(sounds);
            var marked = AltSoundEditService.MarkAllExportedAsReplaced(dest);
            if (marked == 0)
                throw new InvalidOperationException("No sounds were exported from " + Path.GetFileName(sourceSwf) + ".");

            foreach (var leftover in Directory.GetFiles(dest, "*.swf"))
                try { File.Delete(leftover); } catch { /* ignore */ }

            var rel = WriteIndexEntry(shellRoot, characterId, dest, gameBananaId, name, costume, files: null, mode: "sounds");
            DebugLogger.Log($"[alts] voicepack character={characterId} sounds={marked} linkages={links} folder={rel}");
            return rel;
        }

        /// <summary>
        /// Convert a legacy <c>files</c> / UrlOverride voice alt into <c>mode:sounds</c> using the owner character SWF.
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
        /// </summary>
        public static void MigrateToSoundsMode(string shellRoot, string altFolder)
        {
            var rel = RelativeToExpansions(shellRoot, altFolder);
            var doc = Load(shellRoot);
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

        private static string WriteIndexEntry(string shellRoot, string characterId, string dest,
            int gameBananaId, string? name, int? costume, JObject? files, string? mode)
        {
            var doc = Load(shellRoot);
            if (doc["characters"] is not JObject characters)
            {
                characters = new JObject();
                doc["characters"] = characters;
            }
            if (characters[characterId] is not JArray list)
            {
                list = new JArray();
                characters[characterId] = list;
            }
            var rel = RelativeToExpansions(shellRoot, dest);
            foreach (var old in list.OfType<JObject>()
                         .Where(e => (string?)e["folder"] == rel)
                         .ToList())
                list.Remove(old);
            var scope = costume.HasValue ? "costume" : "all";
            var entry = new JObject
            {
                ["folder"] = rel,
                ["gamebanana"] = gameBananaId,
                ["scope"] = scope
            };
            if (files != null && files.Count > 0)
                entry["files"] = files;
            if (!string.IsNullOrWhiteSpace(mode))
                entry["mode"] = mode;
            if (costume.HasValue)
                entry["costume"] = costume.Value;
            if (!string.IsNullOrWhiteSpace(name))
                entry["name"] = name;
            list.Add(entry);
            Directory.CreateDirectory(AltsRoot(shellRoot));
            File.WriteAllText(IndexPath(shellRoot), doc.ToString(Formatting.Indented));
            DebugLogger.Log($"[alts] install character={characterId} alt={name} mode={mode ?? "swf"} scope={scope}");
            return rel;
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
        }

        /// <summary>Every alt in alts.json whose folder still exists.</summary>
        public static List<AltEntry> List(string shellRoot)
        {
            var list = new List<AltEntry>();
            if (Load(shellRoot)["characters"] is not JObject characters)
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
                    list.Add(new AltEntry
                    {
                        CharacterId = prop.Name,
                        Name = (string?)e["name"],
                        Folder = folder,
                        GameBananaId = (int?)e["gamebanana"] ?? 0,
                        Scope = string.Equals(scope, "costume", StringComparison.OrdinalIgnoreCase) ? "costume" : "all",
                        Costume = costume
                    });
                }
            }
            return list;
        }

        /// <summary>Deletes the alt folder and its alts.json entry.</summary>
        public static void Remove(string shellRoot, string folder)
        {
            var rel = RelativeToExpansions(shellRoot, folder);
            var doc = Load(shellRoot);
            if (doc["characters"] is JObject characters)
            {
                foreach (var prop in characters.Properties().ToList())
                {
                    if (prop.Value is not JArray list)
                        continue;
                    foreach (var old in list.OfType<JObject>().Where(e => string.Equals((string?)e["folder"], rel, StringComparison.OrdinalIgnoreCase)).ToList())
                        list.Remove(old);
                    if (list.Count == 0)
                        prop.Remove();
                }
                File.WriteAllText(IndexPath(shellRoot), doc.ToString(Formatting.Indented));
            }
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
            DebugLogger.Log($"[alts] remove folder={rel}");
        }

        public static int Count(string shellRoot, string characterId) =>
            (Load(shellRoot)["characters"]?[characterId] as JArray)?.Count ?? 0;

        /// <summary>Updates name / scope / costume on an existing alt.json entry (folder unchanged).</summary>
        public static void Update(string shellRoot, string folder, string? name, string scope, int? costume)
        {
            var rel = RelativeToExpansions(shellRoot, folder);
            var doc = Load(shellRoot);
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
                throw new InvalidOperationException("Alt not found in alts.json: " + rel);
            var useCostume = string.Equals(scope, "costume", StringComparison.OrdinalIgnoreCase);
            entry["scope"] = useCostume ? "costume" : "all";
            if (useCostume)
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

        private static string RelativeToExpansions(string shellRoot, string folder) =>
            Path.GetRelativePath(ShellWorkspaceService.ExpansionsRoot(shellRoot), folder).Replace('\\', '/');

        /// <summary>Folder name safe for <c>expansions/alts/…</c> paths.</summary>
        public static string SafeFolder(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var clean = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim().TrimEnd('.');
            return clean.Length == 0 ? "alt" : clean;
        }

        private static JObject Load(string shellRoot)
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
