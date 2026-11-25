using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    public enum BuilderKind
    {
        NineB,
        FmcNineB,
        FmcBeta,
        Sandbox
    }

    public sealed class BuilderMatch
    {
        public BuilderKind Kind { get; init; }
        public string Root { get; init; } = "";
    }

    public sealed class BuilderFile
    {
        public string Path { get; init; } = "";
        public string Id { get; init; } = "";
        public string DisplayName { get; init; } = "";
        public string SidecarDirectory { get; init; } = "";
        public bool Timeline { get; init; }
        public bool PackedDat { get; init; }
        /// <summary>Symbol in <see cref="MenuPath"/> whose picture is the stage portrait.</summary>
        public string PortraitSymbol { get; init; } = "";
        public string MenuPath { get; init; } = "";
        public string PreviewPath { get; init; } = "";
    }

    /// <summary>
    /// Lists characters or stages in a 0.9b, FMC, or Sandbox folder.
    /// </summary>
    public static class BuilderImportService
    {
        public static BuilderMatch? Match(string folder, BuilderKind expected)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                return null;
            foreach (var candidate in Candidates(folder))
            {
                if (KindOf(candidate) == expected)
                    return new BuilderMatch { Kind = expected, Root = candidate };
            }
            return null;
        }

        public static BuilderKind? Detect(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                return null;
            foreach (var candidate in Candidates(folder))
            {
                var kind = KindOf(candidate);
                if (kind != null)
                    return kind;
            }
            return null;
        }

        public static string RejectMessage(string folder, BuilderKind expected)
        {
            var found = Detect(folder);
            if (found != null && found != expected)
                return $"That folder is {Label(found.Value)}. This button imports {Label(expected)}.";
            return $"That folder is not {Label(expected)}. {Hint(expected)}";
        }

        public static string Label(BuilderKind kind) => kind switch
        {
            BuilderKind.NineB => "a 0.9b game",
            BuilderKind.FmcNineB => "FMC 9B",
            BuilderKind.FmcBeta => "FMC Beta",
            _ => "Sandbox"
        };

        public static List<BuilderFile> List(BuilderMatch match, bool characters)
        {
            var rows = new List<BuilderFile>();
            if (match.Kind == BuilderKind.Sandbox && characters)
            {
                var root = Path.Combine(match.Root, "workshop", "character");
                if (Directory.Exists(root))
                {
                    foreach (var dir in Directory.EnumerateDirectories(root))
                    {
                        var row = SandboxCharacter(dir);
                        if (row != null)
                            rows.Add(row);
                    }
                }
            }
            else
            {
                var catalog = characters ? null : StageCatalog.Load(match.Root);
                foreach (var path in SourceFiles(match, characters))
                {
                    var row = Read(path, characters, catalog);
                    if (row != null)
                        rows.Add(row);
                }
                if (!characters)
                    return PreferStages(rows);
            }
            if (characters)
                return PreferCharacters(rows);
            return rows
                .OrderBy(row => row.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>
        /// One row per id. A beta file wins over a timeline file. A named file wins over a DAT file.
        /// </summary>
        public static List<BuilderFile> PreferCharacters(IReadOnlyList<BuilderFile> rows)
        {
            return PreferStages(rows);
        }

        /// <summary>
        /// One row per id. A beta file wins over a timeline file. A named file wins over a DAT file.
        /// </summary>
        public static List<BuilderFile> PreferStages(IReadOnlyList<BuilderFile> rows)
        {
            var kept = new List<BuilderFile>();
            foreach (var group in rows.GroupBy(row => row.Id, StringComparer.OrdinalIgnoreCase))
            {
                var list = group.ToList();
                if (list.Any(row => !row.Timeline))
                    list = list.Where(row => !row.Timeline).ToList();
                if (list.Any(row => !row.PackedDat))
                    list = list.Where(row => !row.PackedDat).ToList();
                kept.Add(list[0]);
            }
            return kept
                .OrderBy(row => row.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>
        /// Copies Shell-usable sidecars: <c>PA.png</c>, <c>stock.png</c>, costumes, announcer.
        /// Does not copy Sandbox <c>render.png</c> (Shell never loads it) or a lone <c>metal.as</c>
        /// (metal belongs inside <c>costumes.json</c> — see <see cref="InstallUsableCharacterSidecars"/>).
        /// </summary>
        public static int CopyCharacterSidecars(string sourceDir, string destDir)
        {
            if (!Directory.Exists(sourceDir) || !Directory.Exists(destDir))
                return 0;
            var copied = 0;
            copied += CopyFirst(sourceDir, destDir, new[] { "PA.png", "pa.png", "portrait.png" }, "PA.png");
            copied += CopyFirst(sourceDir, destDir, new[] { "stock.png" }, "stock.png");
            copied += CopyFirst(sourceDir, destDir, new[] { "costumes.json", "costumes.as" }, null);
            copied += CopyFirst(sourceDir, destDir, new[] { "announcer.mp3", "annuncer.mp3" }, "announcer.mp3");
            return copied;
        }

        /// <summary>
        /// Workshop / Sandbox folder → expansion files Shell actually reads.
        /// Portrait → <c>PA.png</c> + <c>assets/select_src.png</c>; costumes.as + metal.as → one <c>costumes.json</c>
        /// with a <c>metal</c> object; announcer.mp3. Skips dead <c>render.png</c>.
        /// </summary>
        public static int InstallUsableCharacterSidecars(string sourceDir, string destDir)
        {
            if (!Directory.Exists(sourceDir) || !Directory.Exists(destDir))
                return 0;
            var n = 0;
            n += CopyFirst(sourceDir, destDir, new[] { "PA.png", "pa.png", "portrait.png" }, "PA.png");
            var assets = Path.Combine(destDir, "assets");
            Directory.CreateDirectory(assets);
            // Natural PA for select-from-head / stock temp (same pixels as PA.png).
            if (File.Exists(Path.Combine(destDir, "PA.png")))
            {
                var selectSrc = Path.Combine(assets, "select_src.png");
                File.Copy(Path.Combine(destDir, "PA.png"), selectSrc, overwrite: true);
                n++;
            }
            n += CopyFirst(sourceDir, destDir, new[] { "stock.png" }, "stock.png");
            n += CopyFirst(sourceDir, destDir, new[] { "announcer.mp3", "annuncer.mp3" }, "announcer.mp3");
            if (WriteUsableCostumesJson(sourceDir, destDir))
                n++;
            return n;
        }

        /// <summary>
        /// Prefer writing <c>costumes.json</c> Shell loads: array or <c>{ costumes, metal }</c>.
        /// Merges Sandbox <c>metal.as</c> (JSON palette blob) into the <c>metal</c> key.
        /// </summary>
        public static bool WriteUsableCostumesJson(string sourceDir, string destDir)
        {
            var jsonPath = Path.Combine(sourceDir, "costumes.json");
            var asPath = Path.Combine(sourceDir, "costumes.as");
            var metalPath = Directory.EnumerateFiles(sourceDir)
                .FirstOrDefault(f =>
                {
                    var name = Path.GetFileName(f);
                    return name.Equals("metal.as", StringComparison.OrdinalIgnoreCase)
                           || name.Equals("metal.json", StringComparison.OrdinalIgnoreCase);
                });

            JArray? list = null;
            JObject? metal = null;

            if (File.Exists(jsonPath))
            {
                try
                {
                    var tok = JToken.Parse(File.ReadAllText(jsonPath));
                    if (tok is JArray arr)
                        list = arr;
                    else if (tok is JObject jo)
                    {
                        list = jo["costumes"] as JArray
                               ?? jo["costume_data"] as JArray;
                        metal = jo["metal"] as JObject
                                ?? jo["metal_costume"] as JObject
                                ?? jo["metal_costume_data"] as JObject;
                    }
                }
                catch { /* fall through to .as */ }
            }

            if ((list == null || list.Count == 0) && File.Exists(asPath))
            {
                var text = File.ReadAllText(asPath);
                var converted = LivePackRuntimeService.CostumeBlockToJsonArray(text);
                try { list = JArray.Parse(converted); }
                catch { list = null; }
            }

            if (metal == null && !string.IsNullOrWhiteSpace(metalPath) && File.Exists(metalPath))
            {
                try
                {
                    var raw = File.ReadAllText(metalPath!).Trim();
                    // Sandbox metal.as is often raw JSON (paletteSwap), not ActionScript.
                    if (raw.StartsWith("{", StringComparison.Ordinal))
                        metal = JObject.Parse(raw);
                }
                catch { /* ignore */ }
            }

            if ((list == null || list.Count == 0) && metal == null)
                return false;

            var dest = Path.Combine(destDir, "costumes.json");
            if (metal != null)
            {
                var doc = new JObject
                {
                    ["costumes"] = list ?? new JArray(),
                    ["metal"] = metal
                };
                File.WriteAllText(dest, LivePackRuntimeService.CompactJsonNumberArrays(
                    doc.ToString(Formatting.Indented)));
            }
            else
            {
                File.WriteAllText(dest, LivePackRuntimeService.CompactJsonNumberArrays(
                    (list ?? new JArray()).ToString(Formatting.Indented)));
            }
            // Drop a stale costumes.as so Shell prefers the merged json.
            try
            {
                var staleAs = Path.Combine(destDir, "costumes.as");
                if (File.Exists(staleAs))
                    File.Delete(staleAs);
            }
            catch { /* ignore */ }
            return true;
        }

        /// <summary>
        /// Writes the stage portrait to <paramref name="destPng"/>. A config preview file wins.
        /// Otherwise the picture is the menu symbol named on the row.
        /// </summary>
        public static bool WriteStagePortrait(BuilderFile file, string destPng)
        {
            if (file == null || string.IsNullOrWhiteSpace(destPng))
                return false;
            if (!string.IsNullOrWhiteSpace(file.PreviewPath) && File.Exists(file.PreviewPath))
            {
                File.Copy(file.PreviewPath, destPng, overwrite: true);
                return true;
            }
            if (string.IsNullOrWhiteSpace(file.MenuPath) || string.IsNullOrWhiteSpace(file.PortraitSymbol)
                || !File.Exists(file.MenuPath))
                return false;
            var bmp = StageBackdrop.ComposeSymbol(File.ReadAllBytes(file.MenuPath), file.PortraitSymbol);
            if (bmp == null)
                return false;
            SavePortraitPng(bmp.Value, destPng);
            return true;
        }

        private static void SavePortraitPng(StageBitmap bitmap, string destPng)
        {
            using var bmp = new System.Drawing.Bitmap(bitmap.Width, bitmap.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            var data = bmp.LockBits(
                new System.Drawing.Rectangle(0, 0, bitmap.Width, bitmap.Height),
                System.Drawing.Imaging.ImageLockMode.WriteOnly,
                System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try
            {
                var stride = data.Stride;
                if (stride == bitmap.Width * 4)
                    System.Runtime.InteropServices.Marshal.Copy(bitmap.Bgra, 0, data.Scan0, bitmap.Bgra.Length);
                else
                {
                    for (var y = 0; y < bitmap.Height; y++)
                        System.Runtime.InteropServices.Marshal.Copy(
                            bitmap.Bgra, y * bitmap.Width * 4, System.IntPtr.Add(data.Scan0, y * stride), bitmap.Width * 4);
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }
            bmp.Save(destPng, System.Drawing.Imaging.ImageFormat.Png);
        }

        private static string Hint(BuilderKind kind) => kind switch
        {
            BuilderKind.NineB => "Point at the folder that contains SSF2.exe and data.",
            BuilderKind.FmcNineB => "Point at the folder that contains data\\character and data\\stage.",
            BuilderKind.FmcBeta => "Point at the folder that contains data\\modes.",
            _ => "Point at the folder that contains SSF2 Sandbox.exe or workshop."
        };

        private static IEnumerable<string> Candidates(string folder)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Yield(string path, List<string> list)
            {
                if (string.IsNullOrWhiteSpace(path) || !seen.Add(path))
                    return;
                if (Directory.Exists(path))
                    list.Add(path);
            }

            var list = new List<string>();
            var current = folder;
            for (var i = 0; i < 4; i++)
            {
                Yield(current, list);
                var parent = Directory.GetParent(current);
                if (parent == null)
                    break;
                current = parent.FullName;
            }
            if (Directory.Exists(folder))
            {
                foreach (var child in Directory.EnumerateDirectories(folder))
                    Yield(child, list);
            }
            return list;
        }

        private static BuilderKind? KindOf(string root)
        {
            var data = Path.Combine(root, "data");
            var modes = Directory.Exists(Path.Combine(data, "modes"));
            var chars = Directory.Exists(Path.Combine(data, "character"));
            var stages = Directory.Exists(Path.Combine(data, "stage"));
            if (modes && chars)
                return BuilderKind.FmcBeta;
            if (chars && stages)
                return BuilderKind.FmcNineB;
            var sandboxExe = File.Exists(Path.Combine(root, "SSF2 Sandbox.exe"));
            var workshop = Directory.Exists(Path.Combine(root, "workshop", "character"))
                || Directory.Exists(Path.Combine(root, "workshop", "stage"));
            if (sandboxExe || workshop)
                return BuilderKind.Sandbox;
            var nine = File.Exists(Path.Combine(root, "SSF2.exe"));
            var dats = Directory.Exists(data) && Directory.EnumerateFiles(data, "DAT*.ssf").Any();
            if (nine && dats)
                return BuilderKind.NineB;
            return null;
        }

        private static IEnumerable<string> SourceFiles(BuilderMatch match, bool characters)
        {
            string dir;
            if (match.Kind == BuilderKind.NineB)
                dir = Path.Combine(match.Root, "data");
            else if (match.Kind == BuilderKind.Sandbox)
                dir = Path.Combine(match.Root, "workshop", "stage");
            else
                dir = Path.Combine(match.Root, "data", characters ? "character" : "stage");
            if (!Directory.Exists(dir))
                yield break;
            var recursive = match.Kind == BuilderKind.Sandbox;
            var option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            foreach (var path in Directory.EnumerateFiles(dir, "*.*", option))
            {
                if (Skipped(path))
                    continue;
                var ext = Path.GetExtension(path);
                if (ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".swf", StringComparison.OrdinalIgnoreCase))
                    yield return path;
            }
        }

        private static bool Skipped(string path)
        {
            foreach (var part in path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
            {
                if (part.Equals("!icons", StringComparison.OrdinalIgnoreCase)
                    || part.Equals("modes", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            var name = Path.GetFileName(path);
            if (name.StartsWith("bgm_", StringComparison.OrdinalIgnoreCase))
                return true;
            if (name.EndsWith("_mode.ssf", StringComparison.OrdinalIgnoreCase)
                || name.EndsWith("_mode.swf", StringComparison.OrdinalIgnoreCase))
                return true;
            return false;
        }

        private static BuilderFile? SandboxCharacter(string dir)
        {
            var dataSwf = Path.Combine(dir, "data.swf");
            if (File.Exists(dataSwf))
            {
                var packed = Read(dataSwf, true);
                if (packed != null)
                    return packed;
            }
            BuilderFile? timeline = null;
            foreach (var path in Directory.EnumerateFiles(dir))
            {
                if (Skipped(path))
                    continue;
                var ext = Path.GetExtension(path);
                if (!ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase)
                    && !ext.Equals(".swf", StringComparison.OrdinalIgnoreCase))
                    continue;
                var row = Read(path, true);
                if (row == null)
                    continue;
                if (!row.Timeline)
                    return row;
                timeline ??= row;
            }
            return timeline;
        }

        private static BuilderFile? Read(string path, bool characters, StageCatalog? catalog = null)
        {
            byte[] raw;
            try
            {
                raw = File.ReadAllBytes(path);
            }
            catch
            {
                return null;
            }
            byte[] swf;
            try
            {
                swf = SwfPackage.ToSwf(raw);
            }
            catch
            {
                return null;
            }
            var getChar = Contains(swf, "getChar1");
            var document = SwfPackage.DocumentClass(raw);
            if (characters)
            {
                if (!getChar && !SwfPackage.IsCharacter(swf))
                    return null;
                if (!getChar && document != null
                    && !SwfPackage.IsBetaDocument(document)
                    && !SwfPackage.IsTimelineDocument(document))
                    return null;
                var (id, name) = CharacterCloneService.ReadImportIdentity(swf);
                if (!CharacterCloneService.IsPlainLinkage(id))
                    return null;
                return Row(path, id!, name, document);
            }
            if (getChar)
                return null;
            if (!SwfPackage.IsStage(swf) && !Contains(swf, "stage_"))
                return null;
            var (stageId, stageName) = ShellStageCloneService.ReadStageImportIdentity(swf);
            if (!CharacterCloneService.IsPlainLinkage(stageId))
                return null;
            var face = catalog?.FaceFor(stageId!);
            return Row(path, stageId!, face?.Name ?? stageName, document, face?.Symbol ?? "", catalog?.MenuPath ?? "", face?.Preview ?? "");
        }

        private static BuilderFile Row(
            string path, string id, string? name, string? document,
            string portrait = "", string menu = "", string preview = "")
        {
            var shown = string.IsNullOrWhiteSpace(name) ? id : name.Trim();
            return new BuilderFile
            {
                Path = path,
                Id = id,
                DisplayName = shown,
                SidecarDirectory = Path.GetDirectoryName(path) ?? "",
                Timeline = SwfPackage.IsTimelineDocument(document),
                PackedDat = IsPackedDat(path),
                PortraitSymbol = portrait,
                MenuPath = menu,
                PreviewPath = preview
            };
        }

        private static bool IsPackedDat(string path)
        {
            var name = Path.GetFileNameWithoutExtension(path);
            if (!name.StartsWith("DAT", StringComparison.OrdinalIgnoreCase) || name.Length <= 3)
                return false;
            foreach (var ch in name[3..])
            {
                if (!char.IsDigit(ch))
                    return false;
            }
            return true;
        }

        private static bool Contains(byte[] data, string text)
        {
            var needle = Encoding.ASCII.GetBytes(text);
            return data.AsSpan().IndexOf(needle) >= 0;
        }

        private static int CopyFirst(string sourceDir, string destDir, string[] names, string? destName)
        {
            foreach (var name in names)
            {
                var source = Path.Combine(sourceDir, name);
                if (!File.Exists(source))
                    continue;
                var target = Path.Combine(destDir, destName ?? name);
                File.Copy(source, target, overwrite: true);
                return 1;
            }
            return 0;
        }

        private sealed class StageFace
        {
            public string Name = "";
            public string Symbol = "";
            public string Preview = "";
        }

        /// <summary>Stage names from stages.xml or mappings.json, and menu portrait symbols.</summary>
        private sealed class StageCatalog
        {
            public string MenuPath = "";
            private readonly Dictionary<string, string> _names = new(StringComparer.OrdinalIgnoreCase);
            private readonly Dictionary<string, string> _previews = new(StringComparer.OrdinalIgnoreCase);
            private readonly List<MenuSymbol> _symbols = new();

            public static StageCatalog Load(string root)
            {
                var catalog = new StageCatalog();
                catalog.ReadXml(root);
                catalog.ReadMappings(root);
                catalog.MenuPath = FindMenu(root) ?? "";
                if (!string.IsNullOrEmpty(catalog.MenuPath))
                    catalog.ReadSymbols(catalog.MenuPath);
                return catalog;
            }

            public StageFace? FaceFor(string stageId)
            {
                _names.TryGetValue(stageId, out var configured);
                _previews.TryGetValue(stageId, out var preview);
                var key = Compact(stageId);
                var hit = Pick(_symbols.Where(s => s.Compact == key).ToList());
                if (hit == null && key.Length >= 5)
                {
                    var pref = key[..5];
                    var slots = _symbols.Where(s => s.Rank == 1 && s.Compact.StartsWith(pref, StringComparison.Ordinal)).ToList();
                    if (slots.Count == 1)
                        hit = slots[0];
                }
                if (hit == null && string.IsNullOrWhiteSpace(configured) && string.IsNullOrWhiteSpace(preview))
                    return null;
                return new StageFace
                {
                    Name = string.IsNullOrWhiteSpace(configured) ? (hit?.Name ?? "") : configured,
                    Symbol = hit?.Symbol ?? "",
                    Preview = preview ?? ""
                };
            }

            private void ReadXml(string root)
            {
                var path = Path.Combine(root, "assets", "config", "stages.xml");
                if (!File.Exists(path))
                    return;
                XDocument doc;
                try { doc = XDocument.Load(path); }
                catch { return; }
                foreach (var el in doc.Descendants("stages"))
                {
                    var id = el.Attribute("id")?.Value?.Trim();
                    var name = el.Attribute("name")?.Value?.Trim();
                    if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name))
                        continue;
                    _names[id] = name;
                    var url = el.Element("preview")?.Attribute("url")?.Value?.Trim();
                    if (string.IsNullOrWhiteSpace(url))
                        continue;
                    var rel = url.Replace('/', Path.DirectorySeparatorChar);
                    _previews[id] = Path.Combine(root, rel);
                }
            }

            private void ReadMappings(string root)
            {
                var path = Path.Combine(root, "assets", "config", "mappings.json");
                if (!File.Exists(path))
                    return;
                JObject doc;
                try { doc = JObject.Parse(File.ReadAllText(path)); }
                catch { return; }
                if (doc["stage"] is not JObject stage)
                    return;
                foreach (var prop in stage.Properties())
                {
                    if (_names.ContainsKey(prop.Name))
                        continue;
                    var name = prop.Value?["name"]?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(name))
                        _names[prop.Name] = name;
                }
            }

            private void ReadSymbols(string path)
            {
                IReadOnlyList<string> names;
                try { names = SwfPackage.SymbolClassNames(File.ReadAllBytes(path)); }
                catch { return; }
                foreach (var full in names)
                {
                    var leaf = full;
                    var dot = leaf.LastIndexOf('.');
                    if (dot >= 0)
                        leaf = leaf[(dot + 1)..];
                    string prefix;
                    var rank = 2;
                    if (leaf.EndsWith("_stage_select", StringComparison.OrdinalIgnoreCase))
                    {
                        prefix = leaf[..^"_stage_select".Length];
                        rank = 0;
                    }
                    else
                    {
                        var slot = leaf.IndexOf("Slot_", StringComparison.Ordinal);
                        var button = leaf.IndexOf("RandomStage_btn", StringComparison.Ordinal);
                        if (slot > 0)
                        {
                            prefix = leaf[..slot];
                            rank = 1;
                        }
                        else if (button > 0)
                            prefix = leaf[..button];
                        else
                            continue;
                    }
                    if (prefix.Length < 2)
                        continue;
                    _symbols.Add(new MenuSymbol
                    {
                        Compact = Compact(prefix),
                        Name = SplitWords(prefix),
                        Symbol = leaf,
                        Rank = rank
                    });
                }
            }

            private static MenuSymbol? Pick(List<MenuSymbol> hits)
            {
                if (hits.Count == 0)
                    return null;
                return hits.OrderBy(s => s.Rank).First();
            }

            private static string? FindMenu(string root)
            {
                var menu = Path.Combine(root, "data", "menu");
                if (Directory.Exists(menu))
                {
                    foreach (var file in Directory.EnumerateFiles(menu))
                    {
                        if (IsMenu(file))
                            return file;
                    }
                }
                var data = Path.Combine(root, "data");
                if (!Directory.Exists(data))
                    return null;
                foreach (var file in Directory.EnumerateFiles(data, "DAT*.ssf"))
                {
                    if (new FileInfo(file).Length > 12_000_000)
                        continue;
                    if (IsMenu(file))
                        return file;
                }
                return null;
            }

            private static bool IsMenu(string path)
            {
                try
                {
                    var names = SwfPackage.SymbolClassNames(File.ReadAllBytes(path));
                    foreach (var name in names)
                    {
                        if (name.Contains("_stage_select", StringComparison.OrdinalIgnoreCase)
                            || name.Contains("Slot_", StringComparison.Ordinal))
                            return true;
                    }
                }
                catch
                {
                }
                return false;
            }

            private static string Compact(string text)
            {
                var chars = new List<char>(text.Length);
                foreach (var ch in text)
                {
                    if (char.IsLetterOrDigit(ch))
                        chars.Add(char.ToLowerInvariant(ch));
                }
                var value = new string(chars.ToArray());
                if (value.EndsWith("iii", StringComparison.Ordinal))
                    value = value[..^3] + "3";
                return value;
            }

            private static string SplitWords(string prefix)
            {
                var text = new StringBuilder(prefix.Length + 8);
                for (var i = 0; i < prefix.Length; i++)
                {
                    var ch = prefix[i];
                    if (i > 0)
                    {
                        var prev = prefix[i - 1];
                        if (char.IsUpper(ch) && char.IsLower(prev))
                            text.Append(' ');
                        else if (char.IsDigit(ch) && char.IsLetter(prev))
                            text.Append(' ');
                    }
                    text.Append(ch);
                }
                return text.ToString();
            }

            private sealed class MenuSymbol
            {
                public string Compact = "";
                public string Name = "";
                public string Symbol = "";
                public int Rank;
            }
        }
    }
}
