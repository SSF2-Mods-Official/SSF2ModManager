using System.IO;
using System.IO.Compression;
using System.Text;
using Newtonsoft.Json.Linq;
using SharpCompress.Archives;
using SharpCompress.Common;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Locates character/stage/music mappings for a copied Sandbox, FMC, or client build.
    /// Prefers plaintext JSON; falls back to mappings.ssf / SSF2.swf embeds.
    /// </summary>
    public static class PackMappingsFinder
    {
        public sealed class Result
        {
            public string SourcePath { get; init; } = "";
            public string Via { get; init; } = "";
            public JObject Document { get; init; } = new();
            public int Characters => Count("character");
            public int Stages => Count("stage");
            public int Music => Count("music");
            public bool HasContent => Characters + Stages + Music > 0;

            private int Count(string key) =>
                Document[key] is JObject o ? o.Properties().Count() : 0;
        }

        /// <summary>Folder or archive. Returns null when no usable roster map is found.</summary>
        public static Result? Find(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;
            if (Directory.Exists(path))
                return FindInFolder(path);
            if (File.Exists(path))
            {
                var ext = Path.GetExtension(path);
                if (ext.Equals(".zip", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".rar", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".7z", StringComparison.OrdinalIgnoreCase))
                    return FindInArchive(path);
            }
            return null;
        }

        public static Result? FindInFolder(string root)
        {
            foreach (var candidate in FolderCandidates(root))
            {
                EnsureAirMainSwfAlias(candidate);
                var hit = TryPlainJson(candidate)
                    ?? TryMappingsSwf(candidate)
                    ?? TryFromSsf2AndDat(candidate);
                if (hit != null && hit.HasContent)
                {
                    DebugLogger.Log(
                        $"[pack_map] via={hit.Via} chars={hit.Characters} stages={hit.Stages} music={hit.Music} root={candidate}");
                    return hit;
                }
            }
            DebugLogger.Log("[pack_map] miss root=" + root);
            return null;
        }

        /// <summary>
        /// Older Sandbox AIR packs hide the main SWF as <c>META-INF/AIR/version.xml</c>
        /// (<c>application.xml</c> <c>initialWindow/content</c>). Copy it to <c>SSF2.swf</c>
        /// so decrypt key lookup and manifest parsing see a normal layout.
        /// </summary>
        private static void EnsureAirMainSwfAlias(string root)
        {
            var dest = Path.Combine(root, "SSF2.swf");
            if (File.Exists(dest))
                return;
            foreach (var rel in new[]
                     {
                         Path.Combine("META-INF", "AIR", "version.xml"),
                         Path.Combine("META-INF", "AIR", "version.swf")
                     })
            {
                var src = Path.Combine(root, rel);
                if (!File.Exists(src))
                    continue;
                try
                {
                    var head = new byte[3];
                    using (var fs = File.OpenRead(src))
                    {
                        if (fs.Read(head, 0, 3) < 3)
                            continue;
                    }
                    var sig = Encoding.ASCII.GetString(head);
                    if (sig is not ("FWS" or "CWS" or "ZWS"))
                        continue;
                    File.Copy(src, dest, overwrite: false);
                    DebugLogger.Log("[pack_map] air main alias " + rel.Replace('\\', '/') + " -> SSF2.swf");
                    return;
                }
                catch (Exception ex)
                {
                    DebugLogger.Log("[pack_map] air alias fail " + ex.Message);
                }
            }
        }

        public static Result? FindInArchive(string archivePath)
        {
            var work = ManagerTemp.NewJob("pack-map");
            Directory.CreateDirectory(work);
            try
            {
                // Pull only mapping-related entries — not the whole 1GB client.
                ExtractMappingBits(archivePath, work);
                var hit = FindInFolder(work);
                if (hit != null)
                    return hit;
                // Some zips nest the game one level down.
                foreach (var sub in Directory.GetDirectories(work))
                {
                    hit = FindInFolder(sub);
                    if (hit != null)
                        return hit;
                }
                DebugLogger.Log("[pack_map] miss archive=" + Path.GetFileName(archivePath));
                return null;
            }
            finally
            {
                try { Directory.Delete(work, recursive: true); } catch { /* ignore */ }
            }
        }

        private static IEnumerable<string> FolderCandidates(string folder)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Yield(string? p, List<string> list)
            {
                if (string.IsNullOrWhiteSpace(p) || !Directory.Exists(p) || !seen.Add(p))
                    return;
                list.Add(p);
            }

            var list = new List<string>();
            var current = folder;
            for (var i = 0; i < 4; i++)
            {
                Yield(current, list);
                var parent = Directory.GetParent(current);
                if (parent == null) break;
                current = parent.FullName;
            }
            if (Directory.Exists(folder))
            {
                foreach (var child in Directory.EnumerateDirectories(folder))
                    Yield(child, list);
            }
            return list;
        }

        private static Result? TryPlainJson(string root)
        {
            foreach (var rel in new[]
                     {
                         Path.Combine("assets", "config", "mappings.json"),
                         Path.Combine("data", "misc", "mappings.json"),
                         Path.Combine("res", "Mappings.json"),
                         Path.Combine("res", "mappings.json"),
                         Path.Combine("misc", "mappings.json")
                     })
            {
                var path = Path.Combine(root, rel);
                if (!File.Exists(path))
                    continue;
                try
                {
                    var doc = JObject.Parse(File.ReadAllText(path));
                    var result = new Result { SourcePath = path, Via = "json:" + rel.Replace('\\', '/'), Document = doc };
                    if (result.HasContent)
                        return result;
                    // Empty Sandbox res/Mappings.json — keep looking.
                }
                catch (Exception ex)
                {
                    DebugLogger.Log("[pack_map] json fail " + path + " " + ex.Message);
                }
            }
            return null;
        }

        private static Result? TryMappingsSwf(string root)
        {
            foreach (var rel in new[]
                     {
                         Path.Combine("data", "misc", "mappings.ssf"),
                         Path.Combine("data", "misc", "mappings.swf"),
                         Path.Combine("misc", "mappings.ssf"),
                         Path.Combine("misc", "mappings.swf")
                     })
            {
                var path = Path.Combine(root, rel);
                if (!File.Exists(path))
                    continue;
                var doc = DocumentFromMappingsSwf(path, root);
                if (doc != null)
                {
                    var result = new Result { SourcePath = path, Via = "swf:" + rel.Replace('\\', '/'), Document = doc };
                    if (result.HasContent)
                        return result;
                }
            }
            return null;
        }

        private static Result? TryFromSsf2AndDat(string root)
        {
            var data = Path.Combine(root, "data");
            // Prefer SSF2.swf manifest → misc.mappings.file_pub → that DAT.
            foreach (var mainName in new[] { "SSF2.swf", "SSF2 Sandbox.swf", "Sandbox.swf" })
            {
                var mainPath = Path.Combine(root, mainName);
                if (!File.Exists(mainPath))
                    continue;
                try
                {
                    var mainBytes = SwfPackage.ToSwf(File.ReadAllBytes(mainPath));
                    var manifest = DatMappingService.TryReadManifest(mainBytes, root);
                    var mappingsDat = FindMappingsDatName(mainBytes, root, manifest);
                    if (!string.IsNullOrWhiteSpace(mappingsDat))
                    {
                        var datPath = Path.Combine(data, mappingsDat!);
                        if (!File.Exists(datPath))
                            datPath = Path.Combine(root, mappingsDat!);
                        if (File.Exists(datPath))
                        {
                            var doc = DocumentFromMappingsSwf(datPath, root);
                            if (doc != null)
                            {
                                var result = new Result
                                {
                                    SourcePath = datPath,
                                    Via = "manifest+" + mappingsDat,
                                    Document = doc
                                };
                                if (result.HasContent)
                                    return result;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    DebugLogger.Log("[pack_map] ssf2 fail " + mainName + " " + ex.Message);
                }
            }

            // Older Sandbox zips ship Sandbox.exe + DAT* only (no SSF2.swf). Scan small DATs
            // for an embedded mappingsJSON — FMC mappings.ssf is ~100KB; assists/menus are larger.
            var scanned = TryScanSmallDats(data.Length > 0 && Directory.Exists(data) ? data : root, root);
            if (scanned != null)
                return scanned;
            return null;
        }

        /// <summary>
        /// Try DAT*.ssf under 400KB (typical mappings size). Prefer sizes near 50–150KB.
        /// </summary>
        private static Result? TryScanSmallDats(string dataDir, string root)
        {
            if (!Directory.Exists(dataDir))
                return null;
            var candidates = Directory.EnumerateFiles(dataDir, "DAT*.ssf", SearchOption.TopDirectoryOnly)
                .Select(p => new FileInfo(p))
                .Where(f => f.Length > 8_000 && f.Length <= 400_000)
                .OrderBy(f => Math.Abs(f.Length - 100_000))
                .Take(40)
                .ToList();
            foreach (var fi in candidates)
            {
                var doc = DocumentFromMappingsSwf(fi.FullName, root);
                if (doc == null)
                    continue;
                var result = new Result
                {
                    SourcePath = fi.FullName,
                    Via = "scan:" + fi.Name,
                    Document = doc
                };
                // Real roster maps have dozens of characters; skip tiny false positives.
                if (result.Characters >= 8 || result.Stages >= 8)
                {
                    DebugLogger.Log(
                        $"[pack_map] scan hit {fi.Name} chars={result.Characters} stages={result.Stages}");
                    return result;
                }
            }
            return null;
        }

        private static string? FindMappingsDatName(byte[] mainSwf, string root, List<DatMappingEntry>? manifest)
        {
            if (manifest != null)
            {
                var hit = manifest.FirstOrDefault(e =>
                    (e.FriendlyRelativePath ?? "").IndexOf("mappings", StringComparison.OrdinalIgnoreCase) >= 0);
                if (hit != null && !string.IsNullOrWhiteSpace(hit.DatFileName))
                    return hit.DatFileName;
                hit = manifest.FirstOrDefault(e =>
                    string.Equals(e.Category, "misc", StringComparison.OrdinalIgnoreCase)
                    && (e.FriendlyRelativePath ?? "").IndexOf("mapping", StringComparison.OrdinalIgnoreCase) >= 0);
                if (hit != null && !string.IsNullOrWhiteSpace(hit.DatFileName))
                    return hit.DatFileName;
            }

            // Sandbox AIR main SWF has no DefineBinaryData for manifestJSON; the constant pool
            // still carries "mappings.ssf" + "DAT###.ssf" next to each other (matz → DAT326).
            try
            {
                var ascii = Encoding.ASCII.GetString(mainSwf);
                var m = System.Text.RegularExpressions.Regex.Match(
                    ascii,
                    @"mappings\.ssf[\x00-\x2F]*?(DAT\d+\.ssf)",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (m.Success)
                    return m.Groups[1].Value;
            }
            catch { /* fall through */ }

            _ = root;
            return null;
        }

        private static bool LooksLikeJson(string value)
        {
            var t = value.TrimStart();
            return t.StartsWith("{", StringComparison.Ordinal) || t.StartsWith("[", StringComparison.Ordinal);
        }

        private static string DecodeJsonBlobPublic(string encrypted, string key)
        {
            static string XorShift(string enc, string k)
            {
                var chars = new char[enc.Length];
                for (var i = 0; i < enc.Length; i++)
                {
                    var modulo = i % k.Length;
                    var keyIndex = modulo == 0 ? k.Length - 1 : modulo - 1;
                    chars[i] = (char)((enc[i] - k[keyIndex]) & 0xFFFF);
                }
                return new string(chars);
            }
            try
            {
                var once = Encoding.UTF8.GetString(Convert.FromBase64String(encrypted));
                var xored = XorShift(once, key);
                return Encoding.UTF8.GetString(Convert.FromBase64String(xored));
            }
            catch
            {
                var once = Encoding.UTF8.GetString(Convert.FromBase64String(encrypted));
                var twice = Encoding.UTF8.GetString(Convert.FromBase64String(once));
                var xored = XorShift(twice, key);
                return Encoding.UTF8.GetString(Convert.FromBase64String(xored));
            }
        }

        private static JObject? DocumentFromMappingsSwf(string path, string root)
        {
            try
            {
                var raw = File.ReadAllBytes(path);
                byte[] swf;
                try { swf = SwfPackage.ToSwf(raw); }
                catch
                {
                    try { swf = new PressorService().Decompress(raw, out _); }
                    catch { return null; }
                }
                var entries = DatMappingService.TryReadMappings(swf, root);
                if (entries == null || entries.Count == 0)
                    return null;
                return DocumentFromEntries(entries, path, root);
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[pack_map] mappings swf fail " + Path.GetFileName(path) + " " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Rebuild a mappings-like document: category → id → { file, file_pub, guid }.
        /// Id is the register id (category key in DAT map rows = friendly file stem for ParseMappingsJson).
        /// </summary>
        private static JObject DocumentFromEntries(List<DatMappingEntry> entries, string sourcePath, string root)
        {
            // TryReadMappings / ParseMappingsJson stores Category as the JSON category
            // (character/stage/music) and FriendlyRelativePath as the file path; the property
            // name in the original JSON is the resource id. ParseMappingsJson loses the id key
            // and only keeps file/file_pub — recover id from the friendly file name.
            var doc = new JObject();
            foreach (var group in entries.GroupBy(e => e.Category ?? "misc", StringComparer.OrdinalIgnoreCase))
            {
                var cat = new JObject();
                foreach (var e in group)
                {
                    var id = Path.GetFileNameWithoutExtension(
                        (e.FriendlyRelativePath ?? "").Replace('/', Path.DirectorySeparatorChar));
                    if (string.IsNullOrWhiteSpace(id))
                        continue;
                    var row = new JObject
                    {
                        ["file"] = Path.GetFileName(e.FriendlyRelativePath?.Replace('/', Path.DirectorySeparatorChar) ?? id + ".swf"),
                        ["file_pub"] = e.DatFileName
                    };
                    if (!string.IsNullOrWhiteSpace(e.Guid))
                        row["guid"] = e.Guid;
                    cat[id] = row;
                }
                if (cat.Count > 0)
                    doc[group.Key] = cat;
            }

            // Prefer full decrypted JSON when ExportedBinary yields plaintext after decode —
            // re-read to preserve names and exact ids.
            try
            {
                var raw = File.ReadAllBytes(sourcePath);
                var swf = SwfPackage.ToSwf(raw);
                var blob = SwfPackage.ExportedBinary(swf, "mappingsJSON");
                if (blob != null && blob.Length > 0)
                {
                    var text = Encoding.UTF8.GetString(blob).Trim('\0', '\uFEFF');
                    if (LooksLikeJson(text))
                        return JObject.Parse(text);
                    var keys = new List<string> { "b7d60849-fa99-4514-b41e-16693ce7acc0" };
                    var ascii = Encoding.ASCII.GetString(swf);
                    foreach (System.Text.RegularExpressions.Match m in
                             System.Text.RegularExpressions.Regex.Matches(
                                 ascii,
                                 @"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}"))
                        keys.Add(m.Value);
                    foreach (var key in keys.Distinct(StringComparer.OrdinalIgnoreCase))
                    {
                        try
                        {
                            var json = DecodeJsonBlobPublic(text, key);
                            if (LooksLikeJson(json))
                            {
                                var full = JObject.Parse(json);
                                if ((full["character"] as JObject)?.Count > 0
                                    || (full["stage"] as JObject)?.Count > 0
                                    || (full["music"] as JObject)?.Count > 0)
                                    return full;
                            }
                        }
                        catch { /* next */ }
                    }
                }
            }
            catch { /* keep rebuilt doc */ }

            return doc;
        }

        private static void ExtractMappingBits(string archivePath, string dest)
        {
            bool Wanted(string name, long length)
            {
                var file = Path.GetFileName(name);
                var norm = name.Replace('\\', '/');
                if (file.Equals("mappings.json", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("Mappings.json", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("mappings.ssf", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("mappings.swf", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("SSF2.swf", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("ResourceManager.json", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("application.xml", StringComparison.OrdinalIgnoreCase)
                    || file.Equals("version.xml", StringComparison.OrdinalIgnoreCase))
                    return true;
                if (norm.EndsWith("assets/config/mappings.json", StringComparison.OrdinalIgnoreCase)
                    || norm.EndsWith("data/misc/mappings.ssf", StringComparison.OrdinalIgnoreCase)
                    || norm.EndsWith("data/misc/mappings.swf", StringComparison.OrdinalIgnoreCase)
                    || norm.EndsWith("data/misc/mappings.json", StringComparison.OrdinalIgnoreCase)
                    || norm.EndsWith("res/Mappings.json", StringComparison.OrdinalIgnoreCase)
                    || norm.EndsWith("META-INF/AIR/version.xml", StringComparison.OrdinalIgnoreCase)
                    || norm.EndsWith("META-INF/AIR/application.xml", StringComparison.OrdinalIgnoreCase))
                    return true;
                // Sandbox without plaintext SSF2: pull compact DAT candidates (mappings ~30–400KB).
                if (System.Text.RegularExpressions.Regex.IsMatch(
                        file, @"^DAT\d+\.ssf$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
                    && length > 8_000 && length <= 400_000)
                    return true;
                return false;
            }

            var ext = Path.GetExtension(archivePath);
            if (ext.Equals(".zip", StringComparison.OrdinalIgnoreCase))
            {
                using var zip = ZipFile.OpenRead(archivePath);
                foreach (var e in zip.Entries)
                {
                    if (string.IsNullOrEmpty(e.Name) || !Wanted(e.FullName, e.Length))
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
                if (!Wanted(key, e.Size))
                    continue;
                var outPath = Path.Combine(dest, key.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
                e.WriteToFile(outPath, new ExtractionOptions { Overwrite = true });
            }
        }
    }
}
