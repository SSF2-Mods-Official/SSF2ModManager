using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Finds, downloads, updates, and invokes Peptide (<c>otsono/Peptide</c>) next to SSF2 Shell,
    /// plus helpers to import SSF2 mods into Peptide projects and bring Peptide exports back.
    /// </summary>
    public static class PeptideSetup
    {
        public const string Repo = "otsono/Peptide";
        public const string ReleaseTagFileName = "release-tag.txt";

        public sealed record RemoteRelease(string Tag, string ZipUrl);
        public sealed record UpdateStatus(
            bool Installed,
            bool UpdateAvailable,
            string InstalledTag,
            string LatestTag,
            string InstallDir);

        /// <summary>
        /// Preferred install folder: a <c>Peptide</c> sibling folder directly next to <c>SSF2 Shell</c>.
        /// Falls back to <c>{ExeDirectory}\Peptide</c> if <paramref name="shellRoot"/> is empty.
        /// </summary>
        public static string InstallDirectory(string? shellRoot)
        {
            if (!string.IsNullOrWhiteSpace(shellRoot))
            {
                var trimmed = Path.GetFullPath(shellRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                var parent = Path.GetDirectoryName(trimmed);
                if (!string.IsNullOrWhiteSpace(parent))
                    return Path.Combine(parent, "Peptide");
            }
            return Path.Combine(AppPaths.ExeDirectory, "Peptide");
        }

        /// <summary>
        /// Sibling folder next to <c>SSF2 Shell</c> and <c>Peptide</c> where Peptide projects live.
        /// Keeping projects outside <c>expansions\</c> prevents directory-junction cycles when
        /// linking each project's <c>export\</c> folder back to its mod root.
        /// </summary>
        public static string ProjectsDirectory(string? shellRoot)
        {
            if (!string.IsNullOrWhiteSpace(shellRoot))
            {
                var trimmed = Path.GetFullPath(shellRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                var parent = Path.GetDirectoryName(trimmed);
                if (!string.IsNullOrWhiteSpace(parent))
                    return Path.Combine(parent, "Peptide Projects");
            }
            return Path.Combine(AppPaths.ExeDirectory, "Peptide Projects");
        }

        public static string ProjectOutputDirectory(string? shellRoot, string kind, string folderLeaf) =>
            Path.Combine(ProjectsDirectory(shellRoot), kind, folderLeaf);

        public static string? FindExecutable(string? shellRoot)
        {
            var primary = Path.Combine(InstallDirectory(shellRoot), "peptide.exe");
            if (File.Exists(primary))
                return Path.GetFullPath(primary);

            var fallback = Path.Combine(AppPaths.ExeDirectory, "Peptide", "peptide.exe");
            if (File.Exists(fallback))
                return Path.GetFullPath(fallback);

            return null;
        }

        public static bool IsInstalled(string? shellRoot) => FindExecutable(shellRoot) != null;

        public static string? ReadReleaseTag(string dir)
        {
            var path = Path.Combine(dir, ReleaseTagFileName);
            if (!File.Exists(path))
                return null;
            var tag = File.ReadAllText(path).Trim();
            return tag.Length == 0 ? null : tag;
        }

        public static void WriteReleaseTag(string dir, string tag)
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, ReleaseTagFileName), tag.Trim());
        }

        /// <summary>
        /// Picks the Windows zip asset from a GitHub release JSON object.
        /// </summary>
        public static RemoteRelease? ParseRemoteRelease(JsonElement root)
        {
            var tag = root.TryGetProperty("tag_name", out var tagEl) ? tagEl.GetString() ?? "" : "";
            if (!root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
                return null;

            foreach (var asset in assets.EnumerateArray())
            {
                var name = asset.TryGetProperty("name", out var nameEl) ? nameEl.GetString() ?? "" : "";
                if (!name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (name.IndexOf("windows", StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                var url = asset.TryGetProperty("browser_download_url", out var urlEl) ? urlEl.GetString() : null;
                if (!string.IsNullOrWhiteSpace(url))
                    return new RemoteRelease(tag, url);
            }
            return null;
        }

        public static async Task<RemoteRelease?> FindLatestReleaseAsync(CancellationToken ct = default)
        {
            using (var doc = await GitHubReleaseChannel.FetchNewestDocumentAsync(
                SharedHttp.Client, Repo, includePrereleases: false, ct))
            {
                if (doc != null)
                {
                    var parsed = ParseRemoteRelease(doc.RootElement);
                    if (parsed != null)
                        return parsed;
                }
            }

            using (var docPre = await GitHubReleaseChannel.FetchNewestDocumentAsync(
                SharedHttp.Client, Repo, includePrereleases: true, ct))
            {
                if (docPre != null)
                    return ParseRemoteRelease(docPre.RootElement);
            }

            return null;
        }

        public static async Task<UpdateStatus> CheckUpdateStatusAsync(string? shellRoot, CancellationToken ct = default)
        {
            var exe = FindExecutable(shellRoot);
            var installed = exe != null;
            var dir = exe != null ? (Path.GetDirectoryName(exe) ?? InstallDirectory(shellRoot)) : InstallDirectory(shellRoot);
            var installedTag = installed ? (ReadReleaseTag(dir) ?? "") : "";

            RemoteRelease? remote = null;
            try
            {
                remote = await FindLatestReleaseAsync(ct);
            }
            catch
            {
                // Offline or GitHub rate limit: report current local state cleanly.
            }

            var latestTag = remote?.Tag ?? "";
            var updateAvailable = remote != null
                && (!installed || !string.Equals(installedTag, remote.Tag, StringComparison.OrdinalIgnoreCase));

            return new UpdateStatus(installed, updateAvailable, installedTag, latestTag, dir);
        }

        public static async Task<string> DownloadOrUpdateAsync(
            string? shellRoot,
            IProgress<string>? progress = null,
            CancellationToken ct = default)
        {
            var target = InstallDirectory(shellRoot);
            progress?.Report("Checking latest Peptide release…");
            var remote = await FindLatestReleaseAsync(ct);
            if (remote == null)
            {
                throw new InvalidOperationException(
                    "Could not find a Windows release zip for Peptide on GitHub. " +
                    "See https://github.com/otsono/Peptide/releases");
            }

            var zipPath = Path.Combine(Path.GetTempPath(), "Peptide-release-" + Guid.NewGuid().ToString("N") + ".zip");
            var unpack = Path.Combine(Path.GetTempPath(), "Peptide-unpack-" + Guid.NewGuid().ToString("N"));
            try
            {
                using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
                {
                    cts.CancelAfter(TimeSpan.FromMinutes(15));
                    using var response = await SharedHttp.Client.GetAsync(
                        remote.ZipUrl, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                    response.EnsureSuccessStatusCode();
                    var total = response.Content.Headers.ContentLength ?? 0;
                    await using var stream = await response.Content.ReadAsStreamAsync(cts.Token);
                    await using var file = File.Create(zipPath);
                    var buf = new byte[1024 * 128];
                    long read = 0;
                    int n;
                    while ((n = await stream.ReadAsync(buf, cts.Token)) > 0)
                    {
                        await file.WriteAsync(buf.AsMemory(0, n), cts.Token);
                        read += n;
                        var mb = read / (1024 * 1024);
                        if (total > 0)
                        {
                            var totalMb = total / (1024 * 1024);
                            progress?.Report($"Downloading Peptide {remote.Tag}… {mb} / {totalMb} MB");
                        }
                        else
                        {
                            progress?.Report($"Downloading Peptide {remote.Tag}… {mb} MB");
                        }
                    }
                }

                progress?.Report("Unpacking Peptide…");
                Directory.CreateDirectory(unpack);
                ZipFile.ExtractToDirectory(zipPath, unpack);

                var source = FindUnpackedRoot(unpack);
                Directory.CreateDirectory(target);
                CopyTree(source, target);
                WriteReleaseTag(target, remote.Tag);
                DebugLogger.Log($"[peptide] installed tag={remote.Tag} at {target}");
            }
            finally
            {
                try { if (Directory.Exists(unpack)) Directory.Delete(unpack, true); } catch { /* temp */ }
                try { if (File.Exists(zipPath)) File.Delete(zipPath); } catch { /* temp */ }
            }

            var exe = Path.Combine(target, "peptide.exe");
            if (!File.Exists(exe))
            {
                throw new InvalidOperationException(
                    "Downloaded Peptide, but peptide.exe was not found in the archive. " +
                    "See https://github.com/otsono/Peptide/releases");
            }
            return exe;
        }

        private static string FindUnpackedRoot(string unpack)
        {
            if (File.Exists(Path.Combine(unpack, "peptide.exe")))
                return unpack;
            foreach (var dir in Directory.GetDirectories(unpack))
            {
                if (File.Exists(Path.Combine(dir, "peptide.exe")))
                    return dir;
            }
            return unpack;
        }

        private static void CopyTree(string source, string dest)
        {
            foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(source, file);
                var target = Path.Combine(dest, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target, overwrite: true);
            }
        }

        /// <summary>
        /// Imports an SSF2 <c>.swf</c> or <c>.ssf</c> into a native SSF2 Peptide project (<c>*.fraytools</c>).
        /// Passes <c>--yes</c> because Peptide refuses non-interactive imports without it.
        /// </summary>
        public static async Task<string> ImportToPeptideProjectAsync(
            string? shellRoot,
            string swfOrSsfPath,
            string outputDir,
            string? internalName,
            string? displayName,
            IProgress<string>? progress = null,
            CancellationToken ct = default,
            string? linkExportToModFolder = null)
        {
            var exe = FindExecutable(shellRoot)
                ?? throw new InvalidOperationException("Peptide is not installed next to SSF2 Shell.");
            if (!File.Exists(swfOrSsfPath))
                throw new FileNotFoundException("Source SWF/SSF file was not found.", swfOrSsfPath);

            Directory.CreateDirectory(outputDir);
            var psi = new ProcessStartInfo
            {
                FileName = exe,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = Path.GetDirectoryName(exe)!,
            };
            psi.ArgumentList.Add("import");
            psi.ArgumentList.Add(swfOrSsfPath);
            psi.ArgumentList.Add("--output");
            psi.ArgumentList.Add(outputDir);
            psi.ArgumentList.Add("--yes");
            if (!string.IsNullOrWhiteSpace(shellRoot) && Directory.Exists(shellRoot))
            {
                psi.ArgumentList.Add("--game");
                psi.ArgumentList.Add(shellRoot);
            }
            if (!string.IsNullOrWhiteSpace(internalName))
            {
                psi.ArgumentList.Add("--id");
                psi.ArgumentList.Add(internalName.Trim());
            }
            if (!string.IsNullOrWhiteSpace(displayName))
            {
                psi.ArgumentList.Add("--display-name");
                psi.ArgumentList.Add(displayName.Trim());
            }

            var log = new StringBuilder();
            progress?.Report($"Importing {Path.GetFileName(swfOrSsfPath)} into Peptide…");
            using var proc = new Process { StartInfo = psi };
            proc.OutputDataReceived += (_, e) =>
            {
                if (e.Data == null) return;
                lock (log) log.AppendLine(e.Data);
                progress?.Report(e.Data);
            };
            proc.ErrorDataReceived += (_, e) =>
            {
                if (e.Data == null) return;
                lock (log) log.AppendLine(e.Data);
                progress?.Report(e.Data);
            };

            if (!proc.Start())
                throw new InvalidOperationException("Failed to start Peptide.");
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            await proc.WaitForExitAsync(ct);

            if (proc.ExitCode != 0)
            {
                var detail = log.ToString().Trim();
                throw new InvalidOperationException(
                    $"Peptide import failed (exit {proc.ExitCode})." +
                    (detail.Length > 0 ? "\n" + detail : ""));
            }

            var project = FindFraytoolsRecursive(outputDir);
            if (project != null && !string.IsNullOrWhiteSpace(linkExportToModFolder) && Directory.Exists(linkExportToModFolder))
            {
                try
                {
                    if (LinkExportFolderToModRoot(project, linkExportToModFolder))
                        progress?.Report($"Linked Peptide export folder directly to {linkExportToModFolder}");
                }
                catch (Exception ex)
                {
                    progress?.Report("Could not link Peptide export folder: " + ex.Message);
                }
            }
            return project ?? outputDir;
        }

        public static string SanitizeAs3Identifier(string? raw)
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(raw))
            {
                foreach (var ch in raw)
                {
                    if (char.IsLetterOrDigit(ch) || ch == '_')
                        sb.Append(ch);
                }
            }
            if (sb.Length == 0)
                return "CustomStage";
            if (char.IsDigit(sb[0]))
                sb.Insert(0, '_');
            return sb.ToString();
        }

        /// <summary>
        /// Writes a minimal, generic set of Fray stage AS3 runner scripts (<c>Main.as</c>,
        /// <c>stage_{id}.as</c>, <c>{id}Parallax0.as</c>, <c>{id}Stage.as</c>) plus <c>_pack\</c>
        /// so <see cref="FrayStageExportService"/> can zip <c>library\</c> and compile the stage SWF
        /// for SSF2 Shell's <c>FrayStage</c> runtime reader.
        /// </summary>
        public static void ScaffoldGenericFrayStageScripts(string scriptsDir, string stageId, string? musicId = null)
        {
            Directory.CreateDirectory(scriptsDir);
            Directory.CreateDirectory(Path.Combine(scriptsDir, "_pack"));

            var id = SanitizeAs3Identifier(stageId);
            var registeredId = string.IsNullOrWhiteSpace(stageId) ? id : stageId.Trim();
            var bgm = string.IsNullOrWhiteSpace(musicId) ? "bgm_battlefield" : musicId.Trim();
            var guid = Guid.NewGuid().ToString();
            var stageClip = "stage_" + id;
            var parallaxClip = id + "Parallax0";
            var stageClass = id + "Stage";

            var mainAs =
                "package\n" +
                "{\n" +
                "\tpublic dynamic class Main extends SSF2Asset\n" +
                "\t{\n" +
                "\t\t[Embed(source=\"_pack/Stage.bin\", mimeType=\"application/octet-stream\")]\n" +
                "\t\tpublic static const pack:Class;\n\n" +
                "\t\tpublic static const linkages:Array = [\n" +
                $"\t\t\t{stageClip},\n" +
                $"\t\t\t{parallaxClip}\n" +
                "\t\t];\n\n" +
                "\t\tpublic function Main()\n" +
                "\t\t{\n" +
                $"\t\t\tregister(\"id\", \"{registeredId}\");\n" +
                $"\t\t\tregister(\"guid\", \"{guid}\");\n" +
                "\t\t\tregister(\"resources\", {\n" +
                "\t\t\t\tmovieclips: [\n" +
                $"\t\t\t\t\t\"{stageClip}\",\n" +
                $"\t\t\t\t\t\"{parallaxClip}\"\n" +
                "\t\t\t\t],\n" +
                "\t\t\t\tsounds: []\n" +
                "\t\t\t});\n" +
                "\t\t\tregister(\"music\", [\n" +
                $"\t\t\t\t{{id: \"{bgm}\"}}\n" +
                "\t\t\t]);\n" +
                $"\t\t\tregister(\"stage\", {stageClass});\n" +
                "\t\t\tregister(\"camera\", {\n" +
                "\t\t\t\tx_start: 0,\n" +
                "\t\t\t\ty_start: 0,\n" +
                "\t\t\t\tx_zoom: 0,\n" +
                "\t\t\t\ty_zoom: 0,\n" +
                "\t\t\t\twidth: 640,\n" +
                "\t\t\t\theight: 360,\n" +
                "\t\t\t\tminZoomHeight: 360,\n" +
                "\t\t\t\tbackgrounds: [\n" +
                "\t\t\t\t\t{\n" +
                $"\t\t\t\t\t\tlinkage_id: \"{parallaxClip}\",\n" +
                "\t\t\t\t\t\tmode: \"boundsMode\",\n" +
                "\t\t\t\t\t\tautoPanMultiplier: false,\n" +
                "\t\t\t\t\t\twidth_override: 768,\n" +
                "\t\t\t\t\t\theight_override: 432,\n" +
                "\t\t\t\t\t\thorizontalScroll: false,\n" +
                "\t\t\t\t\t\tverticalScroll: false,\n" +
                "\t\t\t\t\t\txPanMultiplier: 0.06,\n" +
                "\t\t\t\t\t\tyPanMultiplier: 0.06,\n" +
                "\t\t\t\t\t\tforeground: false\n" +
                "\t\t\t\t\t}\n" +
                "\t\t\t\t]\n" +
                "\t\t\t});\n" +
                "\t\t}\n" +
                "\t}\n" +
                "}\n";

            var stageClipAs =
                "package\n" +
                "{\n" +
                "\timport flash.display.MovieClip;\n" +
                "\timport flash.utils.ByteArray;\n\n" +
                $"\tpublic dynamic class {stageClip} extends MovieClip\n" +
                "\t{\n" +
                "\t\tpublic var frayPack:ByteArray;\n\n" +
                $"\t\tpublic function {stageClip}()\n" +
                "\t\t{\n" +
                "\t\t\tsuper();\n" +
                "\t\t\tif (Main.pack)\n" +
                "\t\t\t{\n" +
                "\t\t\t\tthis.frayPack = new Main.pack();\n" +
                "\t\t\t}\n" +
                "\t\t}\n" +
                "\t}\n" +
                "}\n";

            var parallaxAs =
                "package\n" +
                "{\n" +
                "\timport flash.display.MovieClip;\n\n" +
                $"\tpublic dynamic class {parallaxClip} extends MovieClip\n" +
                "\t{\n" +
                $"\t\tpublic function {parallaxClip}()\n" +
                "\t\t{\n" +
                "\t\t\tsuper();\n" +
                "\t\t}\n" +
                "\t}\n" +
                "}\n";

            var stageBehaviorAs =
                "package\n" +
                "{\n" +
                $"\tpublic class {stageClass} extends SSF2Stage\n" +
                "\t{\n" +
                $"\t\tpublic function {stageClass}(api:*):void\n" +
                "\t\t{\n" +
                "\t\t\tsuper(api);\n" +
                "\t\t}\n\n" +
                "\t\toverride public function initialize():void\n" +
                "\t\t{\n" +
                "\t\t\tthis.pauseStage();\n" +
                "\t\t}\n\n" +
                "\t\tprivate function pauseStage():void\n" +
                "\t\t{\n" +
                "\t\t\tvar mid:* = this.getMidground();\n" +
                "\t\t\tif (!mid)\n" +
                "\t\t\t{\n" +
                "\t\t\t\treturn;\n" +
                "\t\t\t}\n" +
                "\t\t\tif (mid.parent && mid.parent.stop is Function)\n" +
                "\t\t\t{\n" +
                "\t\t\t\tmid.parent.stop();\n" +
                "\t\t\t}\n" +
                "\t\t\tif (mid.stop is Function)\n" +
                "\t\t\t{\n" +
                "\t\t\t\tmid.stop();\n" +
                "\t\t\t}\n" +
                "\t\t}\n" +
                "\t}\n" +
                "}\n";

            File.WriteAllText(Path.Combine(scriptsDir, "Main.as"), mainAs);
            File.WriteAllText(Path.Combine(scriptsDir, stageClip + ".as"), stageClipAs);
            File.WriteAllText(Path.Combine(scriptsDir, parallaxClip + ".as"), parallaxAs);
            File.WriteAllText(Path.Combine(scriptsDir, stageClass + ".as"), stageBehaviorAs);
        }

        /// <summary>
        /// Converts an SSF2 stage SWF with <c>peptide convert</c> into a Fraytools stage project
        /// under <c>&lt;stageModFolder&gt;\src\</c> and scaffolds generic Fray stage AS3 runner scripts
        /// so the stage can be edited visually in Peptide (Ctrl+S) and compiled back to SWF via
        /// <see cref="FrayStageExportService"/>.
        /// </summary>
        public static async Task<string> SetupFrayStageProjectAsync(
            string? shellRoot,
            string stageSwfPath,
            string stageModFolder,
            string stageId,
            string? displayName,
            IProgress<string>? progress = null,
            CancellationToken ct = default)
        {
            var exe = FindExecutable(shellRoot)
                ?? throw new InvalidOperationException("Peptide is not installed next to SSF2 Shell.");
            if (!File.Exists(stageSwfPath))
                throw new FileNotFoundException("Source stage SWF was not found.", stageSwfPath);

            var tempOut = Path.Combine(Path.GetTempPath(), "ssf2mm-pep-stage-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempOut);
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = exe,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    WorkingDirectory = Path.GetDirectoryName(exe)!,
                };
                psi.ArgumentList.Add("convert");
                psi.ArgumentList.Add(stageSwfPath);
                psi.ArgumentList.Add("--output");
                psi.ArgumentList.Add(tempOut);
                psi.ArgumentList.Add("--yes");
                if (!string.IsNullOrWhiteSpace(shellRoot) && Directory.Exists(shellRoot))
                {
                    psi.ArgumentList.Add("--game");
                    psi.ArgumentList.Add(shellRoot);
                }
                if (!string.IsNullOrWhiteSpace(stageId))
                {
                    psi.ArgumentList.Add("--id");
                    psi.ArgumentList.Add(stageId.Trim());
                }
                if (!string.IsNullOrWhiteSpace(displayName))
                {
                    psi.ArgumentList.Add("--display-name");
                    psi.ArgumentList.Add(displayName.Trim());
                }

                var log = new StringBuilder();
                progress?.Report($"Converting {Path.GetFileName(stageSwfPath)} to Fraytools stage project…");
                using var proc = new Process { StartInfo = psi };
                proc.OutputDataReceived += (_, e) =>
                {
                    if (e.Data == null) return;
                    lock (log) log.AppendLine(e.Data);
                    progress?.Report(e.Data);
                };
                proc.ErrorDataReceived += (_, e) =>
                {
                    if (e.Data == null) return;
                    lock (log) log.AppendLine(e.Data);
                    progress?.Report(e.Data);
                };

                if (!proc.Start())
                    throw new InvalidOperationException("Failed to start Peptide.");
                proc.BeginOutputReadLine();
                proc.BeginErrorReadLine();
                await proc.WaitForExitAsync(ct);

                if (proc.ExitCode != 0)
                {
                    var detail = log.ToString().Trim();
                    throw new InvalidOperationException(
                        $"Peptide stage convert failed (exit {proc.ExitCode})." +
                        (detail.Length > 0 ? "\n" + detail : ""));
                }

                var generatedProject = FindFraytoolsRecursive(tempOut)
                    ?? throw new InvalidOperationException("Peptide convert did not produce a .fraytools file.");
                var generatedDir = Path.GetDirectoryName(generatedProject)!;
                var generatedLib = Path.Combine(generatedDir, "library");
                if (!Directory.Exists(generatedLib))
                    throw new InvalidOperationException("Peptide convert did not produce a library/ folder.");

                var srcDir = Path.Combine(stageModFolder, "src");
                Directory.CreateDirectory(srcDir);
                var targetLib = Path.Combine(srcDir, "library");
                if (Directory.Exists(targetLib))
                    Directory.Delete(targetLib, recursive: true);
                CopyTree(generatedLib, targetLib);

                var projectName = Path.GetFileName(generatedProject);
                var targetProject = Path.Combine(srcDir, projectName);
                File.Copy(generatedProject, targetProject, overwrite: true);

                var scriptsDir = Path.Combine(srcDir, "scripts");
                ScaffoldGenericFrayStageScripts(scriptsDir, stageId);
                progress?.Report("Scaffolded Fray stage scripts in src/scripts.");
                return targetProject;
            }
            finally
            {
                try { if (Directory.Exists(tempOut)) Directory.Delete(tempOut, recursive: true); } catch { /* temp */ }
            }
        }

        /// <summary>
        /// Routes Peptide's hardcoded <c>&lt;project_dir&gt;\export\</c> folder directly to <paramref name="modFolder"/>
        /// using an NTFS directory junction so pressing Ctrl+E in Peptide writes straight to the mod's root SWF.
        /// Refuses to link if either folder contains the other (which would create an infinite directory cycle).
        /// </summary>
        public static bool LinkExportFolderToModRoot(string projectFilePath, string modFolder)
        {
            if (string.IsNullOrWhiteSpace(projectFilePath) || string.IsNullOrWhiteSpace(modFolder))
                return false;
            var projectDir = Path.GetDirectoryName(Path.GetFullPath(projectFilePath));
            var fullMod = Path.GetFullPath(modFolder);
            if (string.IsNullOrWhiteSpace(projectDir) || !Directory.Exists(projectDir) || !Directory.Exists(fullMod))
                return false;

            var projWithSep = projectDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var modWithSep = fullMod.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (string.Equals(projWithSep, modWithSep, StringComparison.OrdinalIgnoreCase)
                || projWithSep.StartsWith(modWithSep, StringComparison.OrdinalIgnoreCase)
                || modWithSep.StartsWith(projWithSep, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            // Peptide's export_ssf deletes other .ssf files in export\; never junction onto a folder holding .ssf files.
            if (Directory.EnumerateFiles(fullMod, "*.ssf", SearchOption.TopDirectoryOnly).Any())
                return false;

            var exportDir = Path.Combine(projectDir, "export");
            if (Directory.Exists(exportDir))
            {
                var attrs = File.GetAttributes(exportDir);
                if ((attrs & FileAttributes.ReparsePoint) != 0)
                    return true;

                // Refuse to replace a non-empty folder containing unexpected subdirectories or non-package files.
                if (Directory.EnumerateDirectories(exportDir).Any())
                    return false;
                var files = Directory.EnumerateFiles(exportDir).ToList();
                foreach (var f in files)
                {
                    var ext = Path.GetExtension(f);
                    if (!ext.Equals(".swf", StringComparison.OrdinalIgnoreCase) &&
                        !ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase))
                        return false;
                }
                foreach (var f in files)
                {
                    if (Path.GetExtension(f).Equals(".swf", StringComparison.OrdinalIgnoreCase))
                    {
                        var dest = Path.Combine(fullMod, Path.GetFileName(f));
                        if (!File.Exists(dest) || File.GetLastWriteTimeUtc(f) > File.GetLastWriteTimeUtc(dest))
                            File.Copy(f, dest, overwrite: true);
                    }
                }
                Directory.Delete(exportDir, recursive: true);
            }

            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c mklink /J \"{exportDir}\" \"{fullMod}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            using var proc = Process.Start(psi);
            if (proc == null)
                return false;
            proc.WaitForExit(10000);
            return proc.ExitCode == 0 && Directory.Exists(exportDir);
        }

        /// <summary>
        /// Removes any legacy cyclic <c>&lt;mod&gt;\Peptide\&lt;proj&gt;\export</c> junctions inside <c>expansions\</c>
        /// without touching real files or recursing through reparse points.
        /// </summary>
        public static int RemoveCyclicExportJunctions(string? shellRoot)
        {
            if (string.IsNullOrWhiteSpace(shellRoot))
                return 0;
            var removed = 0;
            foreach (var root in new[]
            {
                ShellWorkspaceService.ExpansionsDirectory(shellRoot),
                ShellWorkspaceService.StageExpansionsDirectory(shellRoot),
            })
            {
                if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
                    continue;
                foreach (var modDir in Directory.EnumerateDirectories(root))
                {
                    var pepDir = Path.Combine(modDir, "Peptide");
                    if (!Directory.Exists(pepDir))
                        continue;
                    foreach (var projDir in Directory.EnumerateDirectories(pepDir))
                    {
                        var exportDir = Path.Combine(projDir, "export");
                        if (!Directory.Exists(exportDir))
                            continue;
                        try
                        {
                            if ((File.GetAttributes(exportDir) & FileAttributes.ReparsePoint) != 0)
                            {
                                Directory.Delete(exportDir, recursive: false);
                                removed++;
                            }
                        }
                        catch
                        {
                            // Best-effort cleanup.
                        }
                    }
                }
            }
            return removed;
        }

        /// <summary>
        /// Removes any legacy cyclic junctions inside <c>expansions\</c>, then scans
        /// <c>Peptide Projects\character\*</c> and <c>Peptide Projects\stage\*</c> and links each
        /// project's <c>export\</c> folder to its matching expansion mod root.
        /// </summary>
        public static int LinkAllExistingExports(string? shellRoot)
        {
            if (string.IsNullOrWhiteSpace(shellRoot))
                return 0;
            RemoveCyclicExportJunctions(shellRoot);

            var linked = 0;
            var projectsRoot = ProjectsDirectory(shellRoot);
            var pairs = new[]
            {
                (Projects: Path.Combine(projectsRoot, "character"), Mods: ShellWorkspaceService.ExpansionsDirectory(shellRoot)),
                (Projects: Path.Combine(projectsRoot, "stage"), Mods: ShellWorkspaceService.StageExpansionsDirectory(shellRoot)),
            };
            foreach (var (projKindDir, modKindDir) in pairs)
            {
                if (!Directory.Exists(projKindDir) || !Directory.Exists(modKindDir))
                    continue;
                foreach (var leafDir in Directory.EnumerateDirectories(projKindDir))
                {
                    var leaf = Path.GetFileName(leafDir);
                    if (string.IsNullOrWhiteSpace(leaf))
                        continue;
                    var modDir = Path.Combine(modKindDir, leaf);
                    if (!Directory.Exists(modDir))
                        continue;
                    foreach (var proj in Directory.EnumerateFiles(leafDir, "*.fraytools", SearchOption.AllDirectories))
                    {
                        try
                        {
                            if (LinkExportFolderToModRoot(proj, modDir))
                                linked++;
                        }
                        catch
                        {
                            // Best-effort per project.
                        }
                    }
                }
            }
            return linked;
        }

        public static void LaunchPeptide(string? shellRoot, string? targetPath = null)
        {
            var exe = FindExecutable(shellRoot)
                ?? throw new InvalidOperationException("Peptide is not installed next to SSF2 Shell.");
            var psi = new ProcessStartInfo
            {
                FileName = exe,
                WorkingDirectory = Path.GetDirectoryName(exe)!,
                UseShellExecute = true,
            };
            if (!string.IsNullOrWhiteSpace(targetPath))
                psi.Arguments = $"\"{targetPath}\"";
            Process.Start(psi);
        }

        public static string? FindPeptideProjectInFolder(string modFolder)
        {
            if (string.IsNullOrWhiteSpace(modFolder) || !Directory.Exists(modFolder))
                return null;

            var peptideDir = Path.Combine(modFolder, "Peptide");
            if (Directory.Exists(peptideDir))
            {
                var inside = FindFraytoolsRecursive(peptideDir);
                if (inside != null)
                    return inside;
            }

            var top = Directory.EnumerateFiles(modFolder, "*.fraytools", SearchOption.TopDirectoryOnly).FirstOrDefault();
            if (top != null)
                return top;

            var srcDir = Path.Combine(modFolder, "src");
            if (Directory.Exists(srcDir))
            {
                var inSrc = Directory.EnumerateFiles(srcDir, "*.fraytools", SearchOption.TopDirectoryOnly).FirstOrDefault();
                if (inSrc != null)
                    return inSrc;
            }
            return null;
        }

        private static string? FindFraytoolsRecursive(string dir)
        {
            try
            {
                return Directory.EnumerateFiles(dir, "*.fraytools", SearchOption.AllDirectories)
                    .OrderBy(p => p.Length)
                    .FirstOrDefault();
            }
            catch
            {
                return null;
            }
        }

        public static string? FindNewestExportedPackage(string peptideDir)
        {
            if (string.IsNullOrWhiteSpace(peptideDir) || !Directory.Exists(peptideDir))
                return null;

            try
            {
                return Directory.EnumerateFiles(peptideDir, "*.*", SearchOption.AllDirectories)
                    .Where(p =>
                    {
                        var ext = Path.GetExtension(p);
                        if (!ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase) &&
                            !ext.Equals(".swf", StringComparison.OrdinalIgnoreCase))
                            return false;
                        if (p.IndexOf($"{Path.DirectorySeparatorChar}.git{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) >= 0)
                            return false;
                        var stem = Path.GetFileNameWithoutExtension(p);
                        return !stem.Equals("source", StringComparison.OrdinalIgnoreCase);
                    })
                    .OrderByDescending(File.GetLastWriteTimeUtc)
                    .FirstOrDefault();
            }
            catch
            {
                return null;
            }
        }

        public static string? FindMainModSwf(string modFolder)
        {
            if (string.IsNullOrWhiteSpace(modFolder) || !Directory.Exists(modFolder))
                return null;

            var infoPath = Path.Combine(modFolder, "info.json");
            if (File.Exists(infoPath))
            {
                try
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(infoPath));
                    if (doc.RootElement.TryGetProperty("id", out var idEl))
                    {
                        var id = idEl.GetString();
                        if (!string.IsNullOrWhiteSpace(id))
                        {
                            var byId = Path.Combine(modFolder, id.Trim() + ".swf");
                            if (File.Exists(byId))
                                return byId;
                        }
                    }
                }
                catch { /* fall through */ }
            }

            var leaf = Path.GetFileName(modFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            var byLeaf = Path.Combine(modFolder, leaf + ".swf");
            if (File.Exists(byLeaf))
                return byLeaf;

            var topSwfs = Directory.EnumerateFiles(modFolder, "*.swf", SearchOption.TopDirectoryOnly).ToList();
            return topSwfs.Count == 1 ? topSwfs[0] : topSwfs.FirstOrDefault();
        }

        public static Task<(bool Ok, string OutputSwf, string Message)> BringExportBackToModAsync(
            string modFolder,
            string exportedFilePath,
            IProgress<string>? progress = null,
            CancellationToken ct = default)
        {
            return Task.Run(() =>
            {
                ct.ThrowIfCancellationRequested();
                if (!File.Exists(exportedFilePath))
                    return (false, "", "Exported file was not found: " + exportedFilePath);

                var targetSwf = FindMainModSwf(modFolder);
                if (string.IsNullOrWhiteSpace(targetSwf))
                {
                    var leaf = Path.GetFileName(modFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                    targetSwf = Path.Combine(modFolder, leaf + ".swf");
                }

                var ext = Path.GetExtension(exportedFilePath);
                if (ext.Equals(".ssf", StringComparison.OrdinalIgnoreCase))
                {
                    progress?.Report($"Decompressing {Path.GetFileName(exportedFilePath)}…");
                    var ssfBytes = File.ReadAllBytes(exportedFilePath);
                    var swfBytes = new PressorService().Decompress(ssfBytes, out _);
                    File.WriteAllBytes(targetSwf, swfBytes);
                }
                else if (ext.Equals(".swf", StringComparison.OrdinalIgnoreCase))
                {
                    if (!string.Equals(Path.GetFullPath(exportedFilePath), Path.GetFullPath(targetSwf), StringComparison.OrdinalIgnoreCase))
                    {
                        progress?.Report($"Copying {Path.GetFileName(exportedFilePath)}…");
                        File.Copy(exportedFilePath, targetSwf, overwrite: true);
                    }
                }
                else
                {
                    return (false, "", "Select an exported .ssf or .swf file from Peptide.");
                }

                return (true, targetSwf, $"Updated {Path.GetFileName(targetSwf)} from Peptide export.");
            }, ct);
        }
    }
}
