using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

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
                foreach (var path in SourceFiles(match, characters))
                {
                    var row = Read(path, characters);
                    if (row != null)
                        rows.Add(row);
                }
                if (!characters)
                    return PreferStages(rows);
            }
            return rows
                .OrderBy(row => row.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToList();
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
        /// Copies portrait, stock, costumes, and announcer files into the expansion folder.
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

        private static BuilderFile? Read(string path, bool characters)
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
            return Row(path, stageId!, stageName, document);
        }

        private static BuilderFile Row(string path, string id, string? name, string? document)
        {
            var shown = string.IsNullOrWhiteSpace(name) ? id : name.Trim();
            return new BuilderFile
            {
                Path = path,
                Id = id,
                DisplayName = shown,
                SidecarDirectory = Path.GetDirectoryName(path) ?? "",
                Timeline = SwfPackage.IsTimelineDocument(document),
                PackedDat = IsPackedDat(path)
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
    }
}
