using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// At 0.9b / FMC 9b stage import: extract hazard + platform AS from the user's
    /// 0.9b engine SWF into AppData, compile essential <c>data/ssf2mm/v09b_hazards</c>.
    /// </summary>
    public static class V09bHazardExtractService
    {
        public const string PackId = "v09b_hazards";

        /// <summary>Bump when SoftAdapt rules change so an existing pack rebuilds.</summary>
        public const string SoftAdaptVersion = "3-match-drive";

        public sealed class EnsureResult
        {
            public bool Ok { get; init; }
            public string Message { get; init; } = "";
            public string? PackFolder { get; init; }
            public string? EngineSha { get; init; }
        }

        /// <summary>
        /// Rewrite 0.9b StageData player APIs to Beta equivalents.
        /// Beta has no <c>PlayerList</c> / <c>getPlayer</c> — only <c>getPlayerArray</c> / <c>getPlayerByID</c>.
        /// </summary>
        public static string SoftAdaptAsContent(string content)
        {
            if (string.IsNullOrEmpty(content))
                return content;

            var adapted = content;
            if (adapted.Contains("STAGEDATA.getPlayer(", StringComparison.Ordinal))
                adapted = adapted.Replace("STAGEDATA.getPlayer(", "STAGEDATA.getPlayerByID(", StringComparison.Ordinal);
            if (adapted.Contains("STAGEDATA.PlayerList", StringComparison.Ordinal))
                adapted = adapted.Replace("STAGEDATA.PlayerList", "V09bStagePlayers.list(STAGEDATA)", StringComparison.Ordinal);

            if (!string.Equals(adapted, content, StringComparison.Ordinal)
                && adapted.Contains("V09bStagePlayers", StringComparison.Ordinal)
                && !adapted.Contains("import com.mcleodgaming.ssf2.v09b.V09bStagePlayers", StringComparison.Ordinal))
            {
                adapted = InsertNamedImport(adapted, "com.mcleodgaming.ssf2.v09b.V09bStagePlayers");
            }
            return adapted;
        }

        private static string InsertNamedImport(string content, string fullName)
        {
            var importLine = "   import " + fullName + ";\r\n";
            // FFDec writes "package name\n{\n" — brace may be on its own line.
            var packageOpen = Regex.Match(
                content,
                @"^package\b[^\r\n]*[\r\n]+\s*\{[\r\n]+",
                RegexOptions.Multiline);
            if (!packageOpen.Success)
                packageOpen = Regex.Match(content, @"^package\b[^\{\r\n]*\{[\r\n]+", RegexOptions.Multiline);
            if (!packageOpen.Success)
                return content; // leave unadapted file alone rather than break the package header
            var insertAt = packageOpen.Index + packageOpen.Length;
            var existingImport = Regex.Match(content[insertAt..], @"(\s*import\s+[^\r\n;]+;[\r\n]+)+");
            if (existingImport.Success)
                insertAt += existingImport.Index + existingImport.Length;
            return content.Insert(insertAt, importLine);
        }

        public static string CacheRoot =>
            Path.Combine(AppPaths.AppDataDir, "v09b-hazard-cache");

        public static string RememberedEnginePathFile =>
            Path.Combine(AppPaths.AppDataDir, "v09b-engine-swf.txt");

        /// <summary>Essential pack folder under the Shell Build (<c>data/ssf2mm/v09b_hazards</c>).</summary>
        public static string PackDirectory(string shell) =>
            Path.Combine(ShellWorkspaceService.Ssf2mmDirectory(shell), PackId);

        public static string? FindEngineSwf(string? importRoot)
        {
            foreach (var candidate in EnumerateEngineCandidates(importRoot))
            {
                if (File.Exists(candidate))
                    return candidate;
            }
            return null;
        }

        public static void RememberEngineSwf(string swfPath)
        {
            if (string.IsNullOrWhiteSpace(swfPath) || !File.Exists(swfPath))
                return;
            Directory.CreateDirectory(AppPaths.AppDataDir);
            File.WriteAllText(RememberedEnginePathFile, Path.GetFullPath(swfPath));
        }

        public static string? ReadRememberedEngineSwf()
        {
            try
            {
                if (!File.Exists(RememberedEnginePathFile))
                    return null;
                var path = File.ReadAllText(RememberedEnginePathFile).Trim().Trim('"');
                return File.Exists(path) ? path : null;
            }
            catch
            {
                return null;
            }
        }

        public static async Task<EnsureResult> EnsureHazardsPackAsync(
            string shell,
            string? importRoot,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default,
            Func<string?, string?>? pickEngineFolder = null)
        {
            if (string.IsNullOrWhiteSpace(shell) || !Directory.Exists(shell))
                return new EnsureResult { Message = "hazards skipped: no shell folder" };

            var engine = FindEngineSwf(importRoot) ?? ReadRememberedEngineSwf();
            if (engine == null && pickEngineFolder != null)
            {
                progress?.Report("Pick a 0.9b install that has SSF2.swf (hazards live in the engine)…");
                var picked = pickEngineFolder(importRoot);
                if (!string.IsNullOrWhiteSpace(picked))
                    engine = FindEngineSwf(picked) ?? (File.Exists(picked) ? picked : null);
            }
            if (engine == null || !File.Exists(engine))
                return new EnsureResult { Message = "hazards skipped: no 0.9b engine" };

            RememberEngineSwf(engine);
            var sha = Sha256File(engine);
            var packDir = PackDirectory(shell);
            var stampPath = Path.Combine(packDir, "engine-sha.txt");
            var adaptPath = Path.Combine(packDir, "soft-adapt.txt");
            var modSwf = Path.Combine(packDir, "mod.swf");
            if (File.Exists(modSwf) && File.Exists(stampPath) && File.Exists(adaptPath)
                && string.Equals(File.ReadAllText(stampPath).Trim(), sha, StringComparison.OrdinalIgnoreCase)
                && string.Equals(File.ReadAllText(adaptPath).Trim(), SoftAdaptVersion, StringComparison.Ordinal))
            {
                MirrorEssentialPack(shell, packDir);
                return new EnsureResult
                {
                    Ok = true,
                    Message = "hazards pack up to date",
                    PackFolder = packDir,
                    EngineSha = sha,
                };
            }

            progress?.Report("Extracting 0.9b hazards from engine…");
            var cacheDir = Path.Combine(CacheRoot, sha);
            Directory.CreateDirectory(cacheDir);
            var scriptsDir = Path.Combine(cacheDir, "scripts");
            if (!HazardScriptsPresent(scriptsDir))
            {
                await ExportScriptsAsync(engine, scriptsDir, progress, cancellationToken);
            }
            else
            {
                WriteEnemyAndHelperStubs(scriptsDir);
            }
            if (!HazardScriptsPresent(scriptsDir))
                return new EnsureResult { Message = "hazards skipped: FFDec export produced no hazard scripts" };

            progress?.Report("Compiling v09b_hazards pack…");
            WritePackProject(shell, packDir, scriptsDir, sha);
            var compileLog = new List<string>();
            try
            {
                var target = new FolderCompileService.CompileTarget
                {
                    Label = PackId,
                    Id = PackId,
                    Engine = false,
                    Folder = packDir,
                };
                var combined = new Progress<string>(line =>
                {
                    compileLog.Add(line);
                    progress?.Report(line);
                });
                await FolderCompileService.CompileAsync(shell, target, combined);
            }
            catch (Exception ex)
            {
                var snapshot = compileLog.ToArray();
                var errors = snapshot.Where(l =>
                    l.Contains("Error", StringComparison.OrdinalIgnoreCase)
                    || l.Contains("error:", StringComparison.OrdinalIgnoreCase)).ToArray();
                var tail = string.Join(" | ", errors.Length > 0 ? errors.TakeLast(8) : snapshot.TakeLast(6));
                DebugLogger.Log("[v09b_hazards] compile failed: " + ex.Message + " " + tail);
                return new EnsureResult
                {
                    Message = "hazards compile failed: " + ex.Message + (tail.Length > 0 ? " :: " + tail : ""),
                    PackFolder = packDir,
                    EngineSha = sha,
                };
            }

            if (!File.Exists(modSwf))
                return new EnsureResult { Message = "hazards compile produced no mod.swf", PackFolder = packDir };

            File.WriteAllText(stampPath, sha);
            File.WriteAllText(adaptPath, SoftAdaptVersion);
            WriteInfoJson(packDir);
            MirrorEssentialPack(shell, packDir);
            RemoveLegacyExpansionsPack(shell);
            return new EnsureResult
            {
                Ok = true,
                Message = "hazards pack ready",
                PackFolder = packDir,
                EngineSha = sha,
            };
        }

        /// <summary>
        /// Keep a copy under <c>shell/data/ssf2mm</c> so the next shellbase overlay
        /// still ships the essential pack (generated; not committed).
        /// </summary>
        private static void MirrorEssentialPack(string shell, string packDir)
        {
            var dest = ShellDataPackDirectory(shell);
            if (dest == null || string.Equals(dest, packDir, StringComparison.OrdinalIgnoreCase))
                return;
            try
            {
                Directory.CreateDirectory(dest);
                foreach (var name in new[] { "mod.swf", "mod.json", "info.json", "engine-sha.txt", "soft-adapt.txt" })
                {
                    var from = Path.Combine(packDir, name);
                    if (File.Exists(from))
                        File.Copy(from, Path.Combine(dest, name), overwrite: true);
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[v09b_hazards] mirror shell data: " + ex.Message);
            }
        }

        private static string? ShellDataPackDirectory(string shell)
        {
            var root = ShellWorkspaceService.FindDevWorkspace();
            if (string.IsNullOrWhiteSpace(root))
            {
                var parent = Path.GetDirectoryName(shell.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                if (parent != null && Directory.Exists(Path.Combine(parent, "shell", "data", "ssf2mm")))
                    root = parent;
            }
            if (string.IsNullOrWhiteSpace(root))
                return null;
            return Path.Combine(root, "shell", "data", "ssf2mm", PackId);
        }

        private static void RemoveLegacyExpansionsPack(string shell)
        {
            var legacy = Path.Combine(ShellWorkspaceService.ModsDirectory(shell), PackId);
            if (!Directory.Exists(legacy))
                return;
            try
            {
                Directory.Delete(legacy, recursive: true);
                DebugLogger.Log("[v09b_hazards] removed legacy expansions/mods/" + PackId);
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[v09b_hazards] legacy remove: " + ex.Message);
            }
        }

        private static IEnumerable<string> EnumerateEngineCandidates(string? importRoot)
        {
            if (!string.IsNullOrWhiteSpace(importRoot))
            {
                var root = Path.GetFullPath(importRoot);
                yield return Path.Combine(root, "SSF2.swf");
                yield return Path.Combine(root, "data", "SSF2.swf");
                var parent = Path.GetDirectoryName(root);
                if (!string.IsNullOrEmpty(parent))
                {
                    yield return Path.Combine(parent, "SSF2.swf");
                    yield return Path.Combine(parent, "data", "SSF2.swf");
                }
                // FMC points at a folder that contains data\stage — walk up a few levels.
                var walk = root;
                for (var i = 0; i < 4 && !string.IsNullOrEmpty(walk); i++)
                {
                    yield return Path.Combine(walk, "SSF2.swf");
                    walk = Path.GetDirectoryName(walk) ?? "";
                }
            }
            var remembered = ReadRememberedEngineSwf();
            if (remembered != null)
                yield return remembered;
        }

        private static bool HazardScriptsPresent(string scriptsDir)
        {
            if (!Directory.Exists(scriptsDir))
                return false;
            var stageHazard = Directory.EnumerateFiles(scriptsDir, "StageHazard.as", SearchOption.AllDirectories)
                .FirstOrDefault();
            return stageHazard != null;
        }

        private static async Task ExportScriptsAsync(
            string engineSwf,
            string scriptsDir,
            IProgress<string>? progress,
            CancellationToken cancellationToken)
        {
            if (Directory.Exists(scriptsDir))
            {
                try { Directory.Delete(scriptsDir, recursive: true); }
                catch { /* overwrite */ }
            }
            Directory.CreateDirectory(scriptsDir);

            // Prefer a full N2F decompile of the engine when the SWF is already inflated FWS/CWS.
            // Selectclass export is used as a fallback for individual packages.
            var jpexs = new JpexsCliService();
            var names = string.Join(",", V09bHazardMap.ExportClassFullNames());
            // Local study decompile (flat *.as) seeds the cache when present.
            var studyAs = Path.Combine(Path.GetTempPath(), "9b-engine-as");
            if (Directory.Exists(studyAs))
            {
                foreach (var file in Directory.EnumerateFiles(studyAs, "*.as", SearchOption.TopDirectoryOnly))
                {
                    var stem = Path.GetFileNameWithoutExtension(file);
                    if (!V09bHazardMap.AllHazardClassNames.Any(n =>
                            n.Equals(stem, StringComparison.OrdinalIgnoreCase))
                        && !V09bHazardMap.PlatformClassNames.Any(n =>
                            n.Equals(stem, StringComparison.OrdinalIgnoreCase)))
                        continue;
                    var isPlatform = V09bHazardMap.PlatformClassNames.Any(n =>
                        n.Equals(stem, StringComparison.OrdinalIgnoreCase));
                    var dest = Path.Combine(
                        scriptsDir,
                        "com", "mcleodgaming", "ssf2",
                        isPlatform ? "platforms" : "hazards",
                        Path.GetFileName(file));
                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    File.Copy(file, dest, overwrite: true);
                }
            }

            progress?.Report("FFDec export " + V09bHazardMap.AllHazardClassNames.Count + " hazard classes…");
            var work = Path.Combine(Path.GetTempPath(), "ssf2mm-v09b-haz-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                await jpexs.RunFfdecAsync(
                    "",
                    $"-selectclass {names} -export script \"{work}\" \"{engineSwf}\"",
                    cancellationToken,
                    TimeSpan.FromMinutes(5));
                CopyAsTree(work, scriptsDir);
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[v09b_hazards] selectclass export: " + ex.Message);
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { /* temp */ }
            }

            if (!HazardScriptsPresent(scriptsDir))
            {
                // Full script export is heavy but recovers when -selectclass misses packages.
                progress?.Report("FFDec full script export (fallback)…");
                var full = Path.Combine(Path.GetTempPath(), "ssf2mm-v09b-haz-full-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(full);
                try
                {
                    await jpexs.ExportAsync("", engineSwf, full, "script", cancellationToken);
                    CopyMatchingPackages(full, scriptsDir);
                }
                finally
                {
                    try { Directory.Delete(full, true); } catch { /* temp */ }
                }
            }

            WriteEnemyAndHelperStubs(scriptsDir);
        }

        /// <summary>
        /// 9b enemy AS fights Beta InteractiveSprite. Emit empty Class stubs so hazards compile;
        /// spawnEnemy still receives a Class reference at runtime.
        /// </summary>
        private static void WriteEnemyAndHelperStubs(string scriptsDir)
        {
            var stubs = new HashSet<string>(StringComparer.Ordinal);
            foreach (var file in Directory.EnumerateFiles(scriptsDir, "*.as", SearchOption.AllDirectories))
            {
                var text = File.ReadAllText(file);
                foreach (Match m in Regex.Matches(text, @"import\s+com\.mcleodgaming\.ssf2\.enemies\.(\w+)"))
                    stubs.Add(m.Groups[1].Value);
                foreach (Match m in Regex.Matches(text,
                             @"\b(WhispyWind|BombFactoryBlock|GHZChunk|NDSTetrisBlock|PeachsCastleSwitch|SmashvilleBalloon|WarioWareMoveArrow|QuestionMarkCloud|Batton|Birdo|Thwomp|Onion|PelletPosie|Yggdrasil|FlyGuy|Met|SniperJoe|BonzaiBill|BitTripBit|TingleBalloon)\b"))
                    stubs.Add(m.Groups[1].Value);
            }
            stubs.Remove("StageHazard");
            var enemiesDir = Path.Combine(scriptsDir, "com", "mcleodgaming", "ssf2", "enemies");
            Directory.CreateDirectory(enemiesDir);
            foreach (var simple in stubs)
            {
                var path = Path.Combine(enemiesDir, simple + ".as");
                if (File.Exists(path) && File.ReadAllText(path).Contains("extends StageHazard"))
                    continue;
                File.WriteAllText(path,
                    "package com.mcleodgaming.ssf2.enemies\n{\n\timport flash.display.MovieClip;\n\tpublic class "
                    + simple + " extends MovieClip\n\t{\n\t\tpublic function " + simple + "()\n\t\t{\n\t\t\tsuper();\n\t\t}\n\t}\n}\n");
            }

            var collision = Path.Combine(scriptsDir, "com", "mcleodgaming", "ssf2", "engine", "CollisionBoundary.as");
            if (!File.Exists(collision))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(collision)!);
                File.WriteAllText(collision,
                    "package com.mcleodgaming.ssf2.engine\n{\n\timport flash.display.MovieClip;\n\tpublic class CollisionBoundary extends MovieClip\n\t{\n\t\tpublic function CollisionBoundary()\n\t\t{\n\t\t\tsuper();\n\t\t}\n\t}\n}\n");
            }
        }

        private static void CopyAsTree(string from, string to)
        {
            if (!Directory.Exists(from))
                return;
            foreach (var file in Directory.EnumerateFiles(from, "*.as", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(from, file);
                var dest = Path.Combine(to, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(file, dest, overwrite: true);
            }
        }

        private static void CopyMatchingPackages(string from, string to)
        {
            if (!Directory.Exists(from))
                return;
            foreach (var file in Directory.EnumerateFiles(from, "*.as", SearchOption.AllDirectories))
            {
                var norm = file.Replace('\\', '/');
                if (norm.IndexOf("/hazards/", StringComparison.OrdinalIgnoreCase) < 0
                    && norm.IndexOf("/platforms/", StringComparison.OrdinalIgnoreCase) < 0
                    && !V09bHazardMap.AllHazardClassNames.Any(n =>
                        Path.GetFileNameWithoutExtension(file).Equals(n, StringComparison.OrdinalIgnoreCase))
                    && !V09bHazardMap.PlatformClassNames.Any(n =>
                        Path.GetFileNameWithoutExtension(file).Equals(n, StringComparison.OrdinalIgnoreCase)))
                    continue;
                var name = Path.GetFileName(file);
                var isPlatform = V09bHazardMap.PlatformClassNames.Any(n =>
                    Path.GetFileNameWithoutExtension(file).Equals(n, StringComparison.OrdinalIgnoreCase))
                    || norm.IndexOf("/platforms/", StringComparison.OrdinalIgnoreCase) >= 0;
                var packagePath = isPlatform
                    ? Path.Combine("com", "mcleodgaming", "ssf2", "platforms", name)
                    : Path.Combine("com", "mcleodgaming", "ssf2", "hazards", name);
                var dest = Path.Combine(to, packagePath);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(file, dest, overwrite: true);
            }
        }

        private static void WritePackProject(string shell, string packDir, string scriptsDir, string sha)
        {
            var src = Path.Combine(packDir, "src");
            if (Directory.Exists(src))
            {
                try { Directory.Delete(src, recursive: true); }
                catch { /* rewrite */ }
            }
            Directory.CreateDirectory(src);

            var betaClasses = LoadBetaExternClassNames(shell);
            // Place extracted packages under src/ — skip types Beta already links (Enemy, Projectile, …).
            foreach (var file in Directory.EnumerateFiles(scriptsDir, "*.as", SearchOption.AllDirectories))
            {
                var rel = RelocateScript(file, scriptsDir);
                var full = ClassFullNameFromRel(rel);
                if (full != null && betaClasses.Contains(full))
                    continue;
                // Never ship a second Enemy/Projectile tree; leaf enemies stay.
                var stem = Path.GetFileNameWithoutExtension(file);
                if (stem.Equals("Enemy", StringComparison.OrdinalIgnoreCase)
                    || stem.Equals("Projectile", StringComparison.OrdinalIgnoreCase)
                    || stem.Equals("MovingPlatform", StringComparison.OrdinalIgnoreCase)
                    || stem.Equals("Platform", StringComparison.OrdinalIgnoreCase)
                    || stem.Equals("StageData", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!AllowedExtractPackage(rel))
                    continue;
                var dest = Path.Combine(src, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                var text = SoftAdaptAsContent(File.ReadAllText(file));
                File.WriteAllText(dest, text);
            }

            var playersDir = Path.Combine(src, "com", "mcleodgaming", "ssf2", "v09b");
            Directory.CreateDirectory(playersDir);
            File.WriteAllText(Path.Combine(playersDir, "V09bStagePlayers.as"), StagePlayersAs);
            File.WriteAllText(Path.Combine(src, "V09bHazardTable.as"), GenerateHazardTableAs());
            File.WriteAllText(Path.Combine(src, "V09bHazardStageScript.as"), HazardStageScriptAs);
            File.WriteAllText(Path.Combine(src, "V09bHazardsMod.as"), HazardsModAs);

            var extractedClasses = Directory.EnumerateFiles(src, "*.as", SearchOption.AllDirectories)
                .Select(ClassFullNameFromSrc)
                .Where(n => !string.IsNullOrEmpty(n))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            // Force-link every extracted class (getDefinitionByName alone is tree-shaken away).
            var includes = new JArray();
            foreach (var full in extractedClasses)
                includes.Add(full!);
            includes.Add("com.mcleodgaming.ssf2.v09b.V09bStagePlayers");
            includes.Add("V09bHazardTable");
            includes.Add("V09bHazardStageScript");
            includes.Add("V09bHazardKeep");
            includes.Add("V09bHazardsMod");

            File.WriteAllText(Path.Combine(src, "V09bHazardKeep.as"), GenerateHazardKeepAs(extractedClasses!));

            var (loadExterns, libraryPath, _) = ResolveEngineLibs(shell);
            // Include engine/resources markers so FolderCompileService.ResolveModProject
            // treats this as an engine-linked mod and injects engine script externs.
            libraryPath.Add("engine/resources/SSF2.swc");
            libraryPath.Add("engine/resources/engine1-code.swc");
            loadExterns.Add("engine/resources/engine2-link-report.xml");
            loadExterns.Add("engine/resources/engine1-link-report.xml");

            var asconfig = new JObject
            {
                ["compilerOptions"] = new JObject
                {
                    ["source-path"] = new JArray("src"),
                    ["includes"] = includes,
                    ["load-externs"] = new JArray(loadExterns.Select(p => p.Replace('\\', '/'))),
                    ["external-library-path"] = new JArray(libraryPath.Select(p => p.Replace('\\', '/'))),
                    ["output"] = "mod.swf",
                    ["target-player"] = "32.0",
                    ["swf-version"] = 44,
                    ["optimize"] = true,
                    ["debug"] = false,
                    ["warnings"] = false,
                    ["strict"] = false,
                },
                ["mainClass"] = "V09bHazardsMod",
                ["config"] = "air",
            };
            File.WriteAllText(Path.Combine(packDir, "asconfig.json"), asconfig.ToString(Formatting.Indented));
            // Bust cache stamp until compile succeeds with the new includes / SoftAdapt.
            var stamp = Path.Combine(packDir, "engine-sha.txt");
            if (File.Exists(stamp))
                File.Delete(stamp);
            var adapt = Path.Combine(packDir, "soft-adapt.txt");
            if (File.Exists(adapt))
                File.Delete(adapt);
            WriteInfoJson(packDir);
        }

        private static (List<string> LoadExterns, List<string> Libraries, List<string> EngineScripts) ResolveEngineLibs(string shell)
        {
            var load = new List<string>();
            var libs = new List<string>();
            var scripts = new List<string>();
            var externs = FolderCompileService.FindExterns(shell)
                ?? FolderCompileService.FindExterns(PackDirectory(shell));
            var resources = Path.Combine(
                ShellWorkspaceService.FindDevWorkspace()
                ?? Path.GetDirectoryName(shell.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
                ?? shell,
                "shell", "src", "engine", "resources");
            if (!Directory.Exists(resources))
                resources = Path.Combine(shell, "..", "shell", "src", "engine", "resources");
            resources = Path.GetFullPath(resources);

            void AddLoad(string path)
            {
                if (File.Exists(path))
                    load.Add(path);
            }
            void AddLib(string path)
            {
                if (File.Exists(path))
                    libs.Add(path);
            }

            if (externs != null)
            {
                AddLoad(Path.Combine(externs, "engine2-link-report.xml"));
                AddLoad(Path.Combine(externs, "link-report.xml"));
                AddLib(Path.Combine(externs, "engine1.swc"));
                AddLib(Path.Combine(externs, "SSF2.swc"));
                var engine2 = Path.GetDirectoryName(externs)!;
                foreach (var sub in new[] { "scripts", Path.Combine("src", "scripts"), "" })
                {
                    var candidate = string.IsNullOrEmpty(sub) ? engine2 : Path.Combine(engine2, sub);
                    if (Directory.Exists(candidate)
                        && Directory.EnumerateFiles(candidate, "StageData.as", SearchOption.AllDirectories).Any())
                    {
                        scripts.Add(candidate);
                        break;
                    }
                }
            }
            AddLoad(Path.Combine(resources, "engine2-link-report.xml"));
            AddLoad(Path.Combine(resources, "engine1-link-report.xml"));
            AddLib(Path.Combine(resources, "engine1-code.swc"));
            AddLib(Path.Combine(resources, "SSF2.swc"));

            if (load.Count == 0 || libs.Count == 0)
                throw new InvalidOperationException(
                    "Engine link reports / SWCs were not found under Build expansions/decompiled or shell/src/engine/resources.");
            return (load.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
                libs.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
                scripts.Distinct(StringComparer.OrdinalIgnoreCase).ToList());
        }

        private static string GenerateHazardKeepAs(IReadOnlyList<string> fullNames)
        {
            var sb = new StringBuilder();
            sb.AppendLine("package");
            sb.AppendLine("{");
            foreach (var full in fullNames.OrderBy(n => n, StringComparer.Ordinal))
                sb.AppendLine("\timport " + full + ";");
            sb.AppendLine();
            sb.AppendLine("\t/** Keeps extracted classes in the SWF for getDefinitionByName. */");
            sb.AppendLine("\tpublic class V09bHazardKeep");
            sb.AppendLine("\t{");
            sb.AppendLine("\t\tpublic static const CLASSES:Array = [");
            for (var i = 0; i < fullNames.Count; i++)
            {
                var simple = fullNames[i][(fullNames[i].LastIndexOf('.') + 1)..];
                var comma = i + 1 < fullNames.Count ? "," : "";
                sb.AppendLine("\t\t\t" + simple + comma);
            }
            sb.AppendLine("\t\t];");
            sb.AppendLine("\t}");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static string RelocateScript(string file, string scriptsRoot)
        {
            var name = Path.GetFileName(file);
            var stem = Path.GetFileNameWithoutExtension(file);
            var norm = file.Replace('\\', '/');
            var rel = Path.GetRelativePath(scriptsRoot, file).Replace('\\', '/');
            if (rel.StartsWith("com/", StringComparison.OrdinalIgnoreCase))
                return rel.Replace('/', Path.DirectorySeparatorChar);
            if (norm.IndexOf("/enemies/", StringComparison.OrdinalIgnoreCase) >= 0)
                return Path.Combine("com", "mcleodgaming", "ssf2", "enemies", name);
            if (norm.IndexOf("/engine/", StringComparison.OrdinalIgnoreCase) >= 0)
                return Path.Combine("com", "mcleodgaming", "ssf2", "engine", name);
            if (V09bHazardMap.PlatformClassNames.Any(n => n.Equals(stem, StringComparison.OrdinalIgnoreCase))
                || norm.IndexOf("/platforms/", StringComparison.OrdinalIgnoreCase) >= 0)
                return Path.Combine("com", "mcleodgaming", "ssf2", "platforms", name);
            return Path.Combine("com", "mcleodgaming", "ssf2", "hazards", name);
        }

        private static string? ClassFullNameFromSrc(string file)
        {
            var norm = file.Replace('\\', '/');
            var idx = norm.IndexOf("/com/", StringComparison.OrdinalIgnoreCase);
            if (idx < 0)
                return null;
            var rel = norm[(idx + 1)..];
            if (rel.EndsWith(".as", StringComparison.OrdinalIgnoreCase))
                rel = rel[..^3];
            return rel.Replace('/', '.');
        }

        private static string? ClassFullNameFromRel(string rel)
        {
            var norm = rel.Replace('\\', '/');
            if (norm.EndsWith(".as", StringComparison.OrdinalIgnoreCase))
                norm = norm[..^3];
            if (!norm.StartsWith("com/", StringComparison.OrdinalIgnoreCase))
                return null;
            return norm.Replace('/', '.');
        }

        private static bool AllowedExtractPackage(string rel)
        {
            var norm = rel.Replace('\\', '/').ToLowerInvariant();
            return norm.Contains("/hazards/")
                || norm.Contains("/platforms/")
                || norm.Contains("/enemies/")
                || norm.EndsWith("/engine/collisionboundary.as");
        }

        private static HashSet<string> LoadBetaExternClassNames(string shell)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            var externs = FolderCompileService.FindExterns(shell);
            if (externs == null)
                return set;
            foreach (var report in new[]
                     {
                         Path.Combine(externs, "engine2-link-report.xml"),
                         Path.Combine(externs, "link-report.xml"),
                     })
            {
                if (!File.Exists(report))
                    continue;
                foreach (Match m in Regex.Matches(File.ReadAllText(report), @"id=""([^""]+)"""))
                {
                    var id = m.Groups[1].Value.Replace(':', '.');
                    if (id.StartsWith("com.mcleodgaming", StringComparison.Ordinal))
                        set.Add(id);
                }
            }
            return set;
        }

        private static void WriteInfoJson(string packDir)
        {
            var info = new JObject
            {
                ["name"] = "0.9b Stage Hazards",
                ["creator"] = "SSF2 Mod Manager",
                ["type"] = "Mod",
                ["description"] = "Extracted stock 0.9b StageHazard drivers and named platforms. Built at import; not shipped in git.",
                ["enabled"] = true,
                ["enabledByDefault"] = true,
            };
            File.WriteAllText(Path.Combine(packDir, "info.json"), info.ToString(Formatting.Indented));
            // ModHost discoverModsIn only lists folders that have mod.json (not info.json alone).
            var mod = new JObject
            {
                ["id"] = PackId,
                ["name"] = "0.9b Stage Hazards",
                ["description"] = "Extracted stock 0.9b StageHazard drivers and named platforms.",
                ["version"] = "1.0.0",
                ["lifetime"] = "boot",
                ["entryClass"] = "V09bHazardsMod",
                ["enabledByDefault"] = true,
            };
            File.WriteAllText(Path.Combine(packDir, "mod.json"), mod.ToString(Formatting.Indented));
        }

        private static string Sha256File(string path)
        {
            using var stream = File.OpenRead(path);
            var hash = SHA256.HashData(stream);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        private static string GenerateHazardTableAs()
        {
            var sb = new StringBuilder();
            sb.AppendLine("package");
            sb.AppendLine("{");
            sb.AppendLine("\t/** Generated by V09bHazardExtractService — stage base id → hazard ctors. */");
            sb.AppendLine("\tpublic class V09bHazardTable");
            sb.AppendLine("\t{");
            sb.AppendLine("\t\tpublic static function baseId(stageId:String):String");
            sb.AppendLine("\t\t{");
            sb.AppendLine("\t\t\tif (!stageId) return \"\";");
            sb.AppendLine("\t\t\treturn stageId.replace(/\\d+$/, \"\");");
            sb.AppendLine("\t\t}");
            sb.AppendLine();
            sb.AppendLine("\t\tpublic static function list(stageId:String):Array");
            sb.AppendLine("\t\t{");
            sb.AppendLine("\t\t\tvar id:String = baseId(stageId);");
            var ids = new[]
            {
                "dreamland", "mushroomkingdom2", "galaxytours", "castlewily", "towerofsalvation",
                "saturnvalley", "planetnamek", "chaosshrine", "shadowmosesisland", "crateria",
                "clocktown", "gangplankgalleon", "bowserscastle", "rainbowroute", "centralhighway",
                "warioware", "nintendo3ds", "emeraldcave", "phase8", "bombfactory",
                "yoshisisland", "yoshisstory", "fourside", "sectorz", "castlesiege",
                "distantplanet", "greenhillzone", "mushroomkingdom3", "smashville", "peachscastle",
                "lunarcore", "twilighttown",
            };
            foreach (var id in ids)
            {
                var list = V09bHazardMap.HazardsFor(id);
                if (list.Count == 0)
                    continue;
                sb.AppendLine("\t\t\tif (id == \"" + id + "\")");
                sb.AppendLine("\t\t\t{");
                sb.AppendLine("\t\t\t\treturn [");
                for (var i = 0; i < list.Count; i++)
                {
                    var h = list[i];
                    var run = h.RunCount.HasValue ? h.RunCount.Value.ToString() : "-2";
                    var comma = i + 1 < list.Count ? "," : "";
                    sb.AppendLine("\t\t\t\t\t{cls:\"" + h.ClassName + "\", interval:" + h.Interval + ", runCount:" + run + "}" + comma);
                }
                sb.AppendLine("\t\t\t\t];");
                sb.AppendLine("\t\t\t};");
            }
            sb.AppendLine("\t\t\treturn [];");
            sb.AppendLine("\t\t}");
            sb.AppendLine("\t}");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private const string StagePlayersAs = """
package com.mcleodgaming.ssf2.v09b
{
	import com.mcleodgaming.ssf2.engine.StageData;

	/**
	 * Beta stand-in for 0.9b StageData.PlayerList (vector of player ids).
	 * SoftAdapt rewrites PlayerList / getPlayer to this helper + getPlayerByID.
	 *
	 * FallPlatform ctors run inside StageData.findObjects — before characters
	 * exist — so getPlayerArray is empty then. 0.9b PlayerList still held slot
	 * ids (1..N); we fall back to slots 1..4 so move() can resolve later.
	 */
	public class V09bStagePlayers
	{
		public static function list(stage:StageData):Vector.<Number>
		{
			var out:Vector.<Number> = new Vector.<Number>();
			var arr:Array;
			var i:int;
			var ch:*;
			if (stage == null)
				return out;
			arr = stage.getPlayerArray();
			i = 0;
			while (i < arr.length)
			{
				ch = arr[i];
				if (ch != null)
					out.push(Number(ch.ID));
				i++;
			}
			if (out.length == 0)
			{
				// findObjects ctor: characters not spawned yet.
				i = 1;
				while (i <= 4)
				{
					out.push(i);
					i++;
				}
			}
			return out;
		}
	}
}
""";

        private const string HazardStageScriptAs = """
package
{
	import flash.utils.Dictionary;
	import flash.utils.getDefinitionByName;

	/**
	 * Stage Class stand-in that constructs extracted 0.9b StageHazard drivers
	 * and ticks PERFORMALL. Owner is the Beta SSF2Stage wrapper.
	 * Also constructed from V09bHazardsMod MATCH_START drive — s_driven
	 * prevents double-init when both paths fire.
	 */
	public class V09bHazardStageScript
	{
		private static var s_driven:Dictionary = new Dictionary(true);

		private var m_api:*;
		private var m_data:*;
		private var m_drivers:Array;
		private var m_id:String;
		private var m_logged:Boolean;
		private var m_ownsDrive:Boolean;

		public function V09bHazardStageScript(owner:* = null)
		{
			m_api = owner;
			m_data = null;
			m_drivers = [];
			m_id = "";
			m_logged = false;
			m_ownsDrive = false;
			if (owner && ("owner" in owner))
			{
				m_data = owner.owner;
			};
		}

		public function initialize():void
		{
			var list:Array;
			var i:int;
			var entry:Object;
			var cls:Class;
			var hazard:*;
			m_drivers = [];
			if (!m_data)
			{
				if (m_api && ("owner" in m_api))
				{
					m_data = m_api.owner;
				};
			};
			if (m_data && s_driven[m_data])
			{
				logLine("[v09b] hazard drive skip (already armed)");
				return;
			};
			m_id = stageId();
			list = V09bHazardTable.list(m_id);
			i = 0;
			while (i < list.length)
			{
				entry = list[i];
				cls = resolveHazard(String(entry.cls));
				if (cls)
				{
					try
					{
						if (int(entry.runCount) == -2)
						{
							hazard = new cls(uint(entry.interval), m_data);
						}
						else
						{
							hazard = new cls(uint(entry.interval), m_data, int(entry.runCount));
						};
						m_drivers.push(hazard);
					}
					catch (buildErr:*)
					{
						logLine("[v09b] hazard new failed cls=" + entry.cls + " err=" + buildErr);
					};
				}
				else
				{
					logLine("[v09b] hazard class missing cls=" + entry.cls);
				};
				i++;
			};
			if (m_data)
			{
				s_driven[m_data] = true;
				m_ownsDrive = true;
			};
			logLine("[v09b] hazard drive id=" + V09bHazardTable.baseId(m_id) + " n=" + m_drivers.length);
		}

		public function update():void
		{
			var on:Boolean;
			var i:int;
			var hazard:*;
			if (m_drivers.length == 0)
			{
				return;
			};
			on = hazardsOn();
			if (!on)
			{
				return;
			};
			i = 0;
			while (i < m_drivers.length)
			{
				hazard = m_drivers[i];
				try
				{
					if (hazard && ("PERFORMALL" in hazard))
					{
						hazard.PERFORMALL();
					};
				}
				catch (tickErr:*)
				{
					if (!m_logged)
					{
						m_logged = true;
						logLine("[v09b] hazard tick err=" + tickErr);
					};
				};
				i++;
			};
		}

		public function dispose():void
		{
			if (m_ownsDrive && m_data && s_driven)
			{
				try
				{
					delete s_driven[m_data];
				}
				catch (clrErr:*)
				{
				};
			};
			m_ownsDrive = false;
			m_drivers = [];
			m_data = null;
			m_api = null;
		}

		private function stageId():String
		{
			var gc:*;
			try
			{
				gc = getDefinitionByName("com.mcleodgaming.ssf2.controllers.GameController");
				if (gc && gc.currentGame && gc.currentGame.LevelData)
				{
					return String(gc.currentGame.LevelData.stage || "");
				};
			}
			catch (idErr:*)
			{
			};
			return "";
		}

		private function hazardsOn():Boolean
		{
			try
			{
				if (m_data && ("HazardsOn" in m_data))
				{
					return Boolean(m_data.HazardsOn);
				};
			}
			catch (hErr:*)
			{
			};
			try
			{
				var api:* = getDefinitionByName("com.mcleodgaming.ssf2.api.SSF2API");
				if (api && ("isHazardsOn" in api))
				{
					return Boolean(api.isHazardsOn());
				};
			}
			catch (apiErr:*)
			{
			};
			return true;
		}

		private function resolveHazard(simple:String):Class
		{
			var full:String;
			var cls:Class;
			full = "com.mcleodgaming.ssf2.hazards." + simple;
			try
			{
				cls = getDefinitionByName(full) as Class;
				if (cls)
				{
					return cls;
				};
			}
			catch (e1:*)
			{
			};
			try
			{
				cls = getDefinitionByName(simple) as Class;
				if (cls)
				{
					return cls;
				};
			}
			catch (e2:*)
			{
			};
			return null;
		}

		private static function logLine(text:String):void
		{
			try
			{
				var GameLog:* = getDefinitionByName("com.mcleodgaming.ssf2.util.GameLog");
				if (GameLog && ("write" in GameLog))
				{
					GameLog.write(text);
				};
			}
			catch (logErr:*)
			{
			};
		}
	}
}
""";

        private const string HazardsModAs = """
package
{
	import flash.display.Sprite;
	import flash.events.Event;
	import flash.net.registerClassAlias;
	import flash.utils.getDefinitionByName;

	/**
	 * Loads extracted 0.9b hazards. Registers named platforms for findObjects,
	 * patches v09b.stageScript, and also drives PERFORMALL from MATCH_START
	 * (stage-script door has been unreliable across mod domains).
	 */
	public class V09bHazardsMod extends Sprite
	{
		private var m_host:*;
		private var m_stageData:*;
		private var m_script:V09bHazardStageScript;
		private var m_armed:Boolean;
		private var m_listening:Boolean;

		public function onBoot(host:*):void
		{
			m_host = host;
			m_stageData = null;
			m_script = null;
			m_armed = false;
			m_listening = false;
			registerPlatforms();
			if (!host)
			{
				return;
			};
			host.patch("v09b.stageScript", stageScript);
			try
			{
				host.addHook("MATCH_START", onMatchStart);
				host.addHook("MATCH_END", onMatchEnd);
			}
			catch (hookErr:*)
			{
				hostLog("[v09b] hazards hook fail err=" + hookErr);
			};
			try
			{
				host.appendGameLog("[v09b] hazards pack boot");
			}
			catch (bootLogErr:*)
			{
				logLine("[v09b] hazards pack boot");
			};
		}

		public function onBootEnd():void
		{
			// Keep stageScript patch across live reload teardown of other mods.
			stopListen();
			m_script = null;
			m_stageData = null;
			m_armed = false;
		}

		private static function stageScript(... rest):Class
		{
			return V09bHazardStageScript;
		}

		private function onMatchStart(data:Object):void
		{
			stopListen();
			m_script = null;
			m_armed = false;
			m_stageData = data && data.stageData ? data.stageData : null;
			startListen();
		}

		private function onMatchEnd(data:Object):void
		{
			stopListen();
			if (m_script)
			{
				try
				{
					m_script.dispose();
				}
				catch (dispErr:*)
				{
				};
			};
			m_script = null;
			m_stageData = null;
			m_armed = false;
		}

		private function startListen():void
		{
			var root:*;
			if (m_listening)
			{
				return;
			};
			try
			{
				root = getDefinitionByName("com.mcleodgaming.ssf2.Main")["Root"];
				if (root)
				{
					root.addEventListener(Event.ENTER_FRAME, onFrame, false, 0, true);
					m_listening = true;
				};
			}
			catch (listenErr:*)
			{
				hostLog("[v09b] hazards listen fail err=" + listenErr);
			};
		}

		private function stopListen():void
		{
			var root:*;
			if (!m_listening)
			{
				return;
			};
			try
			{
				root = getDefinitionByName("com.mcleodgaming.ssf2.Main")["Root"];
				if (root)
				{
					root.removeEventListener(Event.ENTER_FRAME, onFrame);
				};
			}
			catch (stopErr:*)
			{
			};
			m_listening = false;
		}

		private function onFrame(e:Event):void
		{
			if (!m_armed)
			{
				if (!m_stageData)
				{
					return;
				};
				try
				{
					// MATCH_START fires mid-StageData ctor; wait until platforms exist.
					if (m_stageData.MovingPlatforms == null)
					{
						return;
					};
				}
				catch (readyErr:*)
				{
					return;
				};
				try
				{
					m_script = new V09bHazardStageScript({owner: m_stageData});
					m_script.initialize();
					m_armed = true;
					hostLog("[v09b] hazard match-drive armed");
				}
				catch (initErr:*)
				{
					hostLog("[v09b] hazard match-drive init err=" + initErr);
					m_armed = true;
				};
			};
			if (m_script)
			{
				try
				{
					m_script.update();
				}
				catch (tickErr:*)
				{
				};
			};
		}

		private function registerPlatforms():void
		{
			var names:Array;
			var i:int;
			var simple:String;
			var full:String;
			var cls:Class;
			names = ["GooniePlatform", "SkySanctuaryFallPlatform", "PuzzlePlankFallPlatform"];
			i = 0;
			while (i < names.length)
			{
				simple = String(names[i]);
				full = "com.mcleodgaming.ssf2.platforms." + simple;
				cls = null;
				try
				{
					cls = getDefinitionByName(full) as Class;
				}
				catch (e1:*)
				{
					cls = null;
				};
				if (cls)
				{
					try
					{
						registerClassAlias(simple, cls);
						hostLog("[v09b] platform register name=" + simple);
					}
					catch (regErr:*)
					{
						hostLog("[v09b] platform register fail name=" + simple + " err=" + regErr);
					};
				}
				else
				{
					hostLog("[v09b] platform missing name=" + simple);
				};
				i++;
			};
		}

		private function hostLog(text:String):void
		{
			try
			{
				if (m_host && ("appendGameLog" in m_host))
				{
					m_host.appendGameLog(text);
					return;
				};
			}
			catch (hErr:*)
			{
			};
			logLine(text);
		}

		private static function logLine(text:String):void
		{
			try
			{
				var GameLog:* = getDefinitionByName("com.mcleodgaming.ssf2.util.GameLog");
				if (GameLog && ("write" in GameLog))
				{
					GameLog.write(text);
				};
			}
			catch (logErr:*)
			{
			};
		}
	}
}
""";
    }
}
