using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Alternate Voices Plus is many copies of fighter SWFs plus optional Announcer/SFX banks.
    /// Character parent IDs are resolved dynamically from the SWF (<c>register("id")</c> / timeline root)
    /// or folder/file names so new characters and DAT updates work without a hardcoded table.
    /// </summary>
    public static class AlternateVoicesPlus
    {
        public const int GameBananaModId = 641874;
        public const string CompactFolderUrl = "https://drive.google.com/drive/folders/1-a4b8YOfnfAs9RjJjqXadKlWI7svHR_B?usp=sharing";
        public const string CompactVersionUrl = CompactFolderUrl;

        /// <summary>
        /// Returns DemoGamerX's Google Drive folder URL from GameBanana 641874's alternate file sources,
        /// falling back to the known public folder URL.
        /// </summary>
        public static string GetCompactDriveFolderUrl(SSF2ModManager.Models.GameBananaMod? mod)
        {
            if (mod?.AlternateFileSources != null)
            {
                foreach (var src in mod.AlternateFileSources)
                {
                    var raw = src?.Url?.Trim();
                    if (!string.IsNullOrWhiteSpace(raw)
                        && HostUrlResolver.HostName(raw) == "gdrive"
                        && HostUrlResolver.ExtractDriveFolderId(raw) != null)
                        return raw!;
                }
            }
            return CompactFolderUrl;
        }

        public readonly record struct AudioPackTarget(string Category, string PackName);

        private static readonly HashSet<string> GenericSubfolders = new(StringComparer.OrdinalIgnoreCase)
        {
            "character", "characters", "data", "sound", "sounds", "swf", "ssf"
        };

        private static readonly HashSet<string> NonFighterRegisterIds = new(StringComparer.OrdinalIgnoreCase)
        {
            "misc", "misc2", "audio", "classic_mode", "allstar_mode", "event_mode",
            "items", "enemies", "assist", "pokeball", "mappings", "results"
        };

        /// <summary>
        /// True when an expansion character folder belongs to Alternate Voices Plus
        /// (voice/alt pack sharing PA &amp; costumes) and should be hidden from main character lists.
        /// </summary>
        public static bool IsVoicesPlusFolder(string folderPath, JObject? info = null)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
                return false;
            try
            {
                info ??= ExpansionInfo.Load(folderPath);
                if ((int?)info["gamebanana"] == GameBananaModId)
                    return true;
                var alts = info["alts"]?.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(alts)
                    && (bool?)info["sharePa"] == true
                    && (bool?)info["shareCostumes"] == true)
                    return true;
            }
            catch { }
            return false;
        }

        /// <summary>
        /// Rows from a <c>voicesplus.json</c> in the zip. Null when the file is missing or not a list.
        /// Each row is the parent character, the zip path, and the parentheses display name.
        /// </summary>
        public static IReadOnlyList<(string Character, string Path, string Name)>? ReadCatalog(Stream json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind != JsonValueKind.Array)
                    return null;
                var rows = new List<(string, string, string)>();
                foreach (var el in doc.RootElement.EnumerateArray())
                {
                    var character = el.TryGetProperty("character", out var c) ? c.GetString() : null;
                    var path = el.TryGetProperty("path", out var p) ? p.GetString() : null;
                    var name = el.TryGetProperty("name", out var n) ? n.GetString() : null;
                    if (string.IsNullOrWhiteSpace(character) || string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(name))
                        continue;
                    rows.Add((character.Trim(), path.Replace('\\', '/').Trim(), name.Trim()));
                }
                return rows;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>Text inside the parentheses of a voice folder, e.g. Mario (Kevin Z. Afghani) → Kevin Z. Afghani.</summary>
        public static string? VoiceLabel(string? folderName)
        {
            if (string.IsNullOrWhiteSpace(folderName))
                return null;
            var m = Regex.Match(folderName, @"\(([^)]+)\)\s*$");
            return m.Success ? m.Groups[1].Value.Trim() : null;
        }

        private static readonly HashSet<string> CategoryFolders = new(StringComparer.OrdinalIgnoreCase)
        {
            "modded", "vanilla", "dlc"
        };

        /// <summary>
        /// Meaningful parent folder name for a voice file, walking up past generic subfolders
        /// such as <c>character/</c> or <c>data/</c>.
        /// </summary>
        public static string VoiceFolderName(string? relativePath)
        {
            var parts = (relativePath ?? "").Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
            for (var i = parts.Length - 2; i >= 0; i--)
            {
                if (!GenericSubfolders.Contains(parts[i]))
                    return parts[i];
            }
            return parts.Length >= 2 ? parts[^2] : "";
        }

        /// <summary>
        /// Announcer / SFX pack targets for an entry inside a Voices Plus archive, or empty when
        /// the entry is a fighter voice file.
        /// </summary>
        public static IReadOnlyList<AudioPackTarget> AudioPackTargets(string relativePath)
        {
            var parts = (relativePath ?? "").Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return Array.Empty<AudioPackTarget>();
            var file = parts[^1];
            if (!file.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase)
                && !file.EndsWith(".swf", StringComparison.OrdinalIgnoreCase))
                return Array.Empty<AudioPackTarget>();
            if (!parts.Any(p => p.Contains("Voices", StringComparison.OrdinalIgnoreCase)))
                return Array.Empty<AudioPackTarget>();

            // Find the most specific folder naming Announcer or SFX (skipping generic subfolders).
            string? packFolder = null;
            for (var i = parts.Length - 2; i >= 0; i--)
            {
                var seg = parts[i];
                if (seg.Contains("Announcer", StringComparison.OrdinalIgnoreCase)
                    || seg.StartsWith("SFX", StringComparison.OrdinalIgnoreCase))
                {
                    packFolder = seg;
                    break;
                }
            }

            if (packFolder == null)
            {
                if (file.Equals("DAT43.ssf", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("DAT141.ssf", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("DAT43.swf", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("DAT141.swf", StringComparison.OrdinalIgnoreCase))
                {
                    packFolder = VoiceFolderName(relativePath);
                }
                else
                {
                    return Array.Empty<AudioPackTarget>();
                }
            }

            var hasAnnouncer = packFolder.Contains("Announcer", StringComparison.OrdinalIgnoreCase);
            var hasSfx = Regex.IsMatch(packFolder, @"\bSFX\b", RegexOptions.IgnoreCase);
            if (!hasAnnouncer && !hasSfx)
                return Array.Empty<AudioPackTarget>();

            var packName = VoiceLabel(packFolder);
            if (string.IsNullOrWhiteSpace(packName))
                packName = packFolder;

            var list = new List<AudioPackTarget>(2);
            if (hasAnnouncer)
                list.Add(new AudioPackTarget("announcer", packName));
            if (hasSfx)
                list.Add(new AudioPackTarget("sfx", packName));
            return list;
        }

        /// <summary>
        /// Resolves the parent character ID from the SWF itself (<c>register("id")</c> / timeline root),
        /// falling back to <see cref="ParentId(string)"/> when the bytes are a stub or lack metadata.
        /// </summary>
        public static string? ResolveParentId(byte[]? rawOrSwf, string relativePath)
        {
            if (AudioPackTargets(relativePath).Count > 0)
                return null;
            var parts = (relativePath ?? "").Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (!parts.Any(p => p.Contains("Voices", StringComparison.OrdinalIgnoreCase)))
                return null;
            var file = parts.Length == 0 ? "" : parts[^1];
            if (file.Equals("DAT43.ssf", StringComparison.OrdinalIgnoreCase)
                || file.Equals("DAT141.ssf", StringComparison.OrdinalIgnoreCase)
                || file.Equals("DAT43.swf", StringComparison.OrdinalIgnoreCase)
                || file.Equals("DAT141.swf", StringComparison.OrdinalIgnoreCase))
                return null;

            if (rawOrSwf != null && rawOrSwf.Length >= 8)
            {
                try
                {
                    var swf = SwfPackage.ToSwf(rawOrSwf);
                    var regId = SwfPackage.RegisterCalls(swf)
                        .FirstOrDefault(r => r.Key == "id").Value?.Trim();
                    if (!string.IsNullOrWhiteSpace(regId) && !NonFighterRegisterIds.Contains(regId))
                        return regId.ToLowerInvariant();
                    var fla = SwfPackage.TimelineFlaRoot(SwfPackage.DocumentClass(swf))?.Trim();
                    if (!string.IsNullOrWhiteSpace(fla) && !NonFighterRegisterIds.Contains(fla))
                        return fla.ToLowerInvariant();
                }
                catch
                {
                    // Fall back to path-based inference (e.g. non-SWF test stubs).
                }
            }

            return ParentId(relativePath);
        }

        /// <summary>Parent character id inferred from one voice file path, or null when it is not a fighter alt.</summary>
        public static string? ParentId(string? relativePath)
        {
            var norm = (relativePath ?? "").Replace('\\', '/');
            var parts = norm.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return null;
            var file = parts[^1];
            if (AudioPackTargets(norm).Count > 0)
                return null;
            if (file.Equals("DAT43.ssf", StringComparison.OrdinalIgnoreCase)
                || file.Equals("DAT141.ssf", StringComparison.OrdinalIgnoreCase)
                || file.Equals("DAT43.swf", StringComparison.OrdinalIgnoreCase)
                || file.Equals("DAT141.swf", StringComparison.OrdinalIgnoreCase))
                return null;
            if (!parts.Any(p => p.Contains("Voices", StringComparison.OrdinalIgnoreCase)))
                return null;

            // Named SWFs (e.g. silverth.ssf, knuckles.ssf, shadow.ssf, DAT269-megaman.swf).
            var datPrefixed = Regex.Match(file, @"^DAT\d+[-_]([A-Za-z0-9_]+)\.(?:ssf|swf)$", RegexOptions.IgnoreCase);
            if (datPrefixed.Success)
                return datPrefixed.Groups[1].Value.ToLowerInvariant();

            var isPlainDat = Regex.IsMatch(file, @"^DAT\d+\.(?:ssf|swf)$", RegexOptions.IgnoreCase);
            if (!isPlainDat)
            {
                var stem = Path.GetFileNameWithoutExtension(file).Trim();
                return string.IsNullOrWhiteSpace(stem) ? null : stem.ToLowerInvariant();
            }

            // Bare DATnnn.ssf/.swf: derive fighter id from the character folder right under "*Voices*"
            // (skipping intermediate category folders like Modded / Vanilla / DLC).
            var voicesIdx = -1;
            for (var i = 0; i < parts.Length - 1; i++)
            {
                if (parts[i].Contains("Voices", StringComparison.OrdinalIgnoreCase))
                    voicesIdx = i;
            }
            if (voicesIdx < 0)
                return null;
            var charIdx = voicesIdx + 1;
            while (charIdx < parts.Length - 1 && CategoryFolders.Contains(parts[charIdx]))
                charIdx++;
            if (charIdx >= parts.Length - 1)
                return null;

            var charSeg = parts[charIdx];
            var baseName = Regex.Replace(charSeg, @"\s*\([^)]*\)\s*", " ").Trim();
            var andIdx = baseName.IndexOf(" and ", StringComparison.OrdinalIgnoreCase);
            if (andIdx > 0)
                baseName = baseName[..andIdx].Trim();
            var normalized = Regex.Replace(baseName, @"[^A-Za-z0-9]", "").ToLowerInvariant();
            return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
        }
    }
}
