using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Export a Fraytools stage folder. Next2Flash pulls classes from a stage SWF
    /// the user already has. A second Next2Flash call compiles the template
    /// ActionScript plus that pulled library into the expansion SWF.
    /// </summary>
    public static class FrayStageExportService
    {
        private static readonly Regex ClassName = new(
            @"\bclass\s+([A-Za-z_][A-Za-z0-9_]*)",
            RegexOptions.Compiled);

        public sealed class ExportResult
        {
            public bool Ok { get; init; }
            public string Swf { get; init; } = "";
            public string Log { get; init; } = "";
        }

        public sealed class ExportProgress
        {
            public string Status { get; init; } = "";
            public bool Done { get; init; }
        }

        public sealed class StageProject
        {
            public string ExpansionFolder { get; init; } = "";
            public string ProjectFolder { get; init; } = "";
            public string Library { get; init; } = "";
            public string Scripts { get; init; } = "";
            public string Main { get; init; } = "";
        }

        /// <summary>
        /// Finds the Fraytools project already on disk. Does not create folders or move scripts.
        /// A project under <c>src</c> wins when both that and the expansion folder have a library,
        /// so a worker filling <c>src</c> keeps that layout.
        /// </summary>
        public static StageProject? Locate(string stageFolder)
        {
            if (string.IsNullOrWhiteSpace(stageFolder))
                return null;
            stageFolder = Path.GetFullPath(stageFolder);
            var expansion = stageFolder;
            for (var i = 0; i < 4 && !File.Exists(Path.Combine(expansion, "info.json")); i++)
            {
                var parent = Path.GetDirectoryName(expansion);
                if (string.IsNullOrEmpty(parent) || parent == expansion)
                    break;
                expansion = parent;
            }

            var candidates = new[]
            {
                Path.Combine(expansion, "src"),
                stageFolder,
                expansion,
                Path.Combine(stageFolder, "src"),
            };
            StageProject? fallback = null;
            foreach (var root in candidates.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var library = Path.Combine(root, "library");
                if (!File.Exists(Path.Combine(library, "manifest.json")))
                    continue;
                var main = FindMain(root);
                if (main == null)
                    continue;
                var project = new StageProject
                {
                    ExpansionFolder = expansion,
                    ProjectFolder = root,
                    Library = library,
                    Scripts = Path.GetDirectoryName(main)!,
                    Main = main,
                };
                var inSrc = root.EndsWith($"{Path.DirectorySeparatorChar}src", StringComparison.OrdinalIgnoreCase);
                if (inSrc)
                    return project;
                fallback ??= project;
            }
            return fallback;
        }

        private static string? FindMain(string projectRoot)
        {
            if (!Directory.Exists(projectRoot))
                return null;
            string? libraryCopy = null;
            foreach (var file in Directory.EnumerateFiles(projectRoot, "Main.as", SearchOption.AllDirectories))
            {
                if (file.IndexOf($"{Path.DirectorySeparatorChar}library{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    libraryCopy ??= file;
                    continue;
                }
                return file;
            }
            return libraryCopy;
        }

        public static async Task<ExportResult> ExportAsync(string stageFolder, IProgress<ExportProgress>? progress = null)
        {
            void Report(string status) => progress?.Report(new ExportProgress { Status = status });

            Report("Looking at the stage…");
            var project = Locate(stageFolder);
            if (project == null)
            {
                return Fail("No Fraytools stage project there yet (library\\manifest.json and Main.as).");
            }
            var library = project.Library;
            var scripts = project.Scripts;
            var main = project.Main;
            stageFolder = project.ExpansionFolder;

            var n2fRoot = AppPaths.Next2FlashRoot;
            if (string.IsNullOrWhiteSpace(n2fRoot))
                return Fail("Next2Flash was not found. Set it in the mod manager, or keep the Next2Flash repo beside your documents.");

            var donor = FindDonorSwf(stageFolder);
            if (donor == null)
                return Fail("No stage SWF to pull library classes from. Put a stage SWF in this folder first.");

            var infoPath = Path.Combine(stageFolder, "info.json");
            var info = ReadInfo(infoPath);
            var id = info.Value<string>("id");
            if (string.IsNullOrWhiteSpace(id))
                id = Path.GetFileNameWithoutExtension(donor);
            var donorDir = Path.GetDirectoryName(Path.GetFullPath(donor));
            var rootDir = Path.GetFullPath(stageFolder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var swfPath = string.Equals(donorDir?.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), rootDir, StringComparison.OrdinalIgnoreCase)
                ? donor
                : Path.Combine(stageFolder, id + ".swf");

            var log = new StringBuilder();
            var work = Path.Combine(Path.GetTempPath(), "ssf2mm-fray-stage-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                Report("Packing the library…");
                var pack = EmbedPackPath(main);
                if (pack != null && Directory.Exists(Path.GetDirectoryName(pack)))
                {
                    ZipLibrary(library, pack);
                    log.AppendLine("Zipped Fraytools library to " + pack);
                }
                else
                {
                    log.AppendLine("No existing embed pack path; left the project folders as they are.");
                }

                Report("Pulling SSF2 classes from the stage SWF…");
                var donorCopy = Path.Combine(work, "donor.swf");
                File.Copy(donor, donorCopy, overwrite: true);
                var pulled = Path.Combine(work, "pulled");
                Directory.CreateDirectory(pulled);
                var pull = await RunN2fAsync(n2fRoot, "decompile", donorCopy, "--all", "-d", pulled);
                log.AppendLine(pull.Log);
                var asFiles = Directory.Exists(pulled)
                    ? Directory.EnumerateFiles(pulled, "*.as", SearchOption.AllDirectories).ToList()
                    : new List<string>();
                if (asFiles.Count == 0)
                    return Fail("Next2Flash did not pull any classes from " + donor + ".\n" + log);

                var templateNames = TemplateClassNames(scripts);
                DropTemplateAndEmbedClasses(pulled, templateNames);
                var kept = Directory.EnumerateFiles(pulled, "*.as", SearchOption.AllDirectories)
                    .Where(path => path.IndexOf($"{Path.DirectorySeparatorChar}externs{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) < 0)
                    .ToList();
                if (kept.Count == 0)
                    return Fail("The donor SWF had no library classes beyond the template scripts.\n" + log);

                var sourceRoot = SourceRoot(pulled, kept);
                log.AppendLine("Pulled " + kept.Count + " library classes from " + Path.GetFileName(donor));

                var air = AirConfig(n2fRoot);
                if (air == null)
                    return Fail("air-config.xml was not in Next2Flash toolchain\\aflex_lite.\n" + log);

                var compileArgs = new List<string>
                {
                    "mxmlc",
                    "--",
                    "+flexlib=" + Path.GetDirectoryName(air),
                    "-strict=false",
                    "-warnings=false",
                    "-swf-version=40",
                    "-load-config+=" + air,
                    "-source-path+=" + sourceRoot,
                    "-source-path+=" + scripts,
                };
                foreach (var symbol in LinkSymbols(scripts, Array.Empty<string>()))
                    compileArgs.Add("-includes=" + symbol);
                compileArgs.Add("-output");
                compileArgs.Add(swfPath);
                compileArgs.Add(main);
                Report("Compiling the SWF…");
                var compile = await RunN2fAsync(n2fRoot, compileArgs.ToArray());
                log.AppendLine(compile.Log);
                if (compile.Code != 0 || !File.Exists(swfPath))
                    return Fail("Next2Flash compile failed.\n" + log);

                WriteInfo(infoPath, info, id);
                log.AppendLine("Wrote " + swfPath);
                progress?.Report(new ExportProgress { Status = "Done", Done = true });
                return new ExportResult { Ok = true, Swf = swfPath, Log = log.ToString().Trim() };
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { /* temp pull */ }
            }
        }

        /// <summary>Simple class names defined by the template ActionScript. The pulled library must not replace these.</summary>
        public static HashSet<string> TemplateClassNames(string scriptsDir)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            if (!Directory.Exists(scriptsDir))
                return names;
            foreach (var file in Directory.EnumerateFiles(scriptsDir, "*.as", SearchOption.TopDirectoryOnly))
            {
                var name = FirstClassName(File.ReadAllText(file));
                if (!string.IsNullOrEmpty(name))
                    names.Add(name!);
            }
            return names;
        }

        private static readonly HashSet<string> Ssf2HelperClasses = new(StringComparer.Ordinal)
        {
            "CState", "EState", "IState", "PState", "TState",
            "ControlBits", "FrameTimer", "ItemSettings", "GameTimer",
            "AttackBox", "HitBox", "HurtBox", "CollisionBox", "MathUtils",
        };

        /// <summary>
        /// True for SSF2 API / state helper classes that should be pulled from a donor stage SWF.
        /// Excludes Flash timeline classes (<c>*_fla.*</c>) and donor-specific stage hazard clips.
        /// </summary>
        public static bool IsSsf2ApiClass(string? qualifiedName)
        {
            if (string.IsNullOrWhiteSpace(qualifiedName))
                return false;
            if (qualifiedName.IndexOf("_fla.", StringComparison.OrdinalIgnoreCase) >= 0)
                return false;
            if (qualifiedName.StartsWith("fl.", StringComparison.Ordinal))
                return true;
            var dot = qualifiedName.LastIndexOf('.');
            var simple = dot >= 0 ? qualifiedName[(dot + 1)..] : qualifiedName;
            return simple.StartsWith("SSF2", StringComparison.Ordinal)
                || Ssf2HelperClasses.Contains(simple);
        }

        /// <summary>Delete donor scripts that belong to the template, embed containers, or donor-specific stage clips.</summary>
        public static void DropTemplateAndEmbedClasses(string pulledRoot, ISet<string> templateClasses)
        {
            if (!Directory.Exists(pulledRoot))
                return;
            foreach (var file in Directory.EnumerateFiles(pulledRoot, "*.as", SearchOption.AllDirectories).ToList())
            {
                if (file.IndexOf($"{Path.DirectorySeparatorChar}externs{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    File.Delete(file);
                    continue;
                }
                var source = File.ReadAllText(file);
                var name = FirstClassName(source);
                if (string.IsNullOrEmpty(name)
                    || templateClasses.Contains(name!)
                    || name!.EndsWith("_pack", StringComparison.Ordinal)
                    || IsPlayerOrFramework(source)
                    || !IsSsf2ApiClass(QualifiedName(source)))
                {
                    File.Delete(file);
                }
            }
        }

        public static string? FirstClassName(string source)
        {
            var match = ClassName.Match(source ?? "");
            return match.Success ? match.Groups[1].Value : null;
        }

        /// <summary>Symbols mxmlc should link. This Flex build has no include-sources flag.</summary>
        public static List<string> LinkSymbols(string scriptsDir, IEnumerable<string> pulledFiles)
        {
            var symbols = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            void Add(string? symbol)
            {
                if (string.IsNullOrEmpty(symbol) || !seen.Add(symbol))
                    return;
                symbols.Add(symbol);
            }

            if (Directory.Exists(scriptsDir))
            {
                foreach (var file in Directory.EnumerateFiles(scriptsDir, "*.as", SearchOption.TopDirectoryOnly))
                    Add(QualifiedName(File.ReadAllText(file)));
            }
            foreach (var file in pulledFiles)
                Add(QualifiedName(File.ReadAllText(file)));
            return symbols;
        }

        public static string? QualifiedName(string source)
        {
            var name = FirstClassName(source);
            if (string.IsNullOrEmpty(name))
                return null;
            var package = Regex.Match(source ?? "", @"(?m)^\s*package\s+([A-Za-z_][\w.]*)");
            return package.Success ? package.Groups[1].Value + "." + name : name;
        }

        private static bool IsPlayerOrFramework(string source)
        {
            var package = Regex.Match(source ?? "", @"(?m)^\s*package\s+([A-Za-z_][\w.]*)");
            if (!package.Success)
                return false;
            var name = package.Groups[1].Value;
            return name == "mx" || name == "flash" || name == "adobe"
                || name.StartsWith("mx.", StringComparison.Ordinal)
                || name.StartsWith("flash.", StringComparison.Ordinal)
                || name.StartsWith("adobe.", StringComparison.Ordinal);
        }

        private static string SourceRoot(string pulledRoot, IReadOnlyList<string> kept)
        {
            foreach (var file in kept)
            {
                var dir = Path.GetDirectoryName(file);
                while (!string.IsNullOrEmpty(dir)
                       && dir.StartsWith(pulledRoot, StringComparison.OrdinalIgnoreCase))
                {
                    if (string.Equals(Path.GetFileName(dir), "scripts", StringComparison.OrdinalIgnoreCase))
                        return dir;
                    var parent = Path.GetDirectoryName(dir);
                    if (string.IsNullOrEmpty(parent) || parent == dir)
                        break;
                    dir = parent;
                }
            }
            return Path.GetDirectoryName(kept[0]) ?? pulledRoot;
        }

        public static string? FindDonorSwf(string stageFolder)
        {
            var info = ReadInfo(Path.Combine(stageFolder, "info.json"));
            var id = info.Value<string>("id");
            if (!string.IsNullOrWhiteSpace(id))
            {
                var named = Path.Combine(stageFolder, id + ".swf");
                if (File.Exists(named))
                    return named;
            }
            if (!Directory.Exists(stageFolder))
                return null;
            return Directory.EnumerateFiles(stageFolder, "*.swf").OrderBy(path => path, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
        }

        /// <summary>Existing <c>[Embed(source="...")]</c> path next to Main.as, or null. Does not invent a new folder.</summary>
        public static string? EmbedPackPath(string mainAs)
        {
            if (!File.Exists(mainAs))
                return null;
            var match = Regex.Match(File.ReadAllText(mainAs), @"\[Embed\(source\s*=\s*""([^""]+)""");
            if (!match.Success)
                return null;
            var relative = match.Groups[1].Value.Replace('/', Path.DirectorySeparatorChar);
            return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(mainAs)!, relative));
        }

        public static void ZipLibrary(string libraryDir, string destBin)
        {
            var temp = Path.Combine(Path.GetTempPath(), "ssf2mm-fray-lib-" + Guid.NewGuid().ToString("N") + ".zip");
            using (var zip = ZipFile.Open(temp, ZipArchiveMode.Create))
            {
                foreach (var file in Directory.EnumerateFiles(libraryDir, "*", SearchOption.AllDirectories))
                {
                    if (IsActionscript(file))
                        continue;
                    var rel = Path.GetRelativePath(Path.GetDirectoryName(libraryDir)!, file)
                        .Replace(Path.DirectorySeparatorChar, '/')
                        .Replace(Path.AltDirectorySeparatorChar, '/');
                    zip.CreateEntryFromFile(file, rel, CompressionLevel.Optimal);
                }
            }
            if (!Directory.Exists(Path.GetDirectoryName(destBin)))
                throw new DirectoryNotFoundException(destBin);
            File.Copy(temp, destBin, overwrite: true);
            File.Delete(temp);
        }

        private static bool IsActionscript(string file)
        {
            if (file.EndsWith(".as", StringComparison.OrdinalIgnoreCase))
                return true;
            return file.EndsWith(".as.meta", StringComparison.OrdinalIgnoreCase);
        }

        private static JObject ReadInfo(string path)
        {
            if (!File.Exists(path))
                return new JObject();
            try
            {
                return JObject.Parse(File.ReadAllText(path));
            }
            catch
            {
                return new JObject();
            }
        }

        private static void WriteInfo(string path, JObject info, string id)
        {
            info["id"] = id;
            if (info["name"] == null || string.IsNullOrWhiteSpace(info.Value<string>("name")))
                info["name"] = id;
            info["type"] = "Stage";
            if (info["enabled"] == null)
                info["enabled"] = true;
            File.WriteAllText(path, info.ToString(Newtonsoft.Json.Formatting.Indented) + Environment.NewLine);
        }

        private static string? AirConfig(string n2fRoot)
        {
            foreach (var rel in new[]
                     {
                         Path.Combine("toolchain", "aflex_lite", "frameworks", "air-config.xml"),
                         Path.Combine("runtime", "resources", "toolchain", "aflex_lite", "frameworks", "air-config.xml"),
                     })
            {
                var path = Path.Combine(n2fRoot, rel);
                if (File.Exists(path))
                    return path;
            }
            return null;
        }

        private static async Task<(int Code, string Log)> RunN2fAsync(string n2fRoot, params string[] args)
        {
            var script = File.Exists(Path.Combine(n2fRoot, "app", "n2f.py"))
                ? Path.Combine(n2fRoot, "app", "n2f.py")
                : Path.Combine(n2fRoot, "runtime", "resources", "app", "n2f.py");
            if (!File.Exists(script))
                return (1, "n2f.py was not found under " + n2fRoot);

            var python = ResolvePython();
            if (python == null)
                return (1, "Python with msgpack was not found. Next2Flash's n2f.py needs it.");

            var psi = new ProcessStartInfo
            {
                FileName = python,
                WorkingDirectory = n2fRoot,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            psi.ArgumentList.Add(script);
            foreach (var arg in args)
                psi.ArgumentList.Add(arg);

            using var process = Process.Start(psi) ?? throw new InvalidOperationException("Could not start n2f.");
            var stdoutTask = process.StandardOutput.ReadToEndAsync();
            var stderrTask = process.StandardError.ReadToEndAsync();
            await Task.WhenAll(stdoutTask, stderrTask, process.WaitForExitAsync());
            var log = ((await stdoutTask) + "\n" + (await stderrTask)).Trim();
            return (process.ExitCode, log);
        }

        /// <summary>Portable Next2Flash Python when the manager has it. A source checkout falls back to a Python that can import msgpack.</summary>
        private static string? ResolvePython()
        {
            var portable = PortableToolchain.ResolvePythonExe();
            if (!string.IsNullOrWhiteSpace(portable))
                return portable;
            foreach (var name in new[] { "python", "py" })
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = name,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true,
                    };
                    psi.ArgumentList.Add("-c");
                    psi.ArgumentList.Add("import msgpack");
                    using var process = Process.Start(psi);
                    if (process == null)
                        continue;
                    process.WaitForExit(15000);
                    if (process.ExitCode == 0)
                        return process.StartInfo.FileName == name ? name : name;
                }
                catch
                {
                    /* try the next name */
                }
            }
            return null;
        }

        private static ExportResult Fail(string log) => new() { Ok = false, Log = log };
    }
}
