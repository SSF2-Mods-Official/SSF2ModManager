using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

namespace TesterUpdate
{
    public sealed class BuildCheckResult
    {
        public bool Ok { get; set; }
        public bool UpdateAvailable { get; set; }
        public string Branch { get; set; } = "master";
        public string LocalSha { get; set; } = "";
        public string RemoteSha { get; set; } = "";
        public int LocalBuildNumber { get; set; }
        public int RemoteBuildNumber { get; set; }
        public string Headline { get; set; } = "";
        public string Details { get; set; } = "";
        public string ChangelogText { get; set; } = "";
    }

    public static class BuildUpdater
    {
        public const string RepoOwner = "SSF2-Mods-Official";
        public const string RepoName = "SSF2-Mod-Manager-Build";
        public const string DefaultBranch = "master";
        public const string ExperimentalBranch = "experimental";
        private const string VersionFileName = ".ssf2-build-version";
        private const string BuildNumberFileName = ".ssf2-build-number";
        private const string ChannelFileName = ".ssf2-build-channel";
        private const string BaseVersionTag = "v1.0";

        public static int ReadLocalBuildNumber(string root)
        {
            try
            {
                var nf = Path.Combine(root, BuildNumberFileName);
                if (File.Exists(nf) && int.TryParse(File.ReadAllText(nf).Trim(), out var n) && n > 0)
                    return n;
            }
            catch { }
            return 0;
        }

        private static void WriteLocalBuildNumber(string root, int buildNumber)
        {
            if (buildNumber <= 0) return;
            try { File.WriteAllText(Path.Combine(root, BuildNumberFileName), buildNumber.ToString()); } catch { }
        }

        private static async Task<int> FetchBuildNumberAsync(string sha, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(sha)) return 0;
            try
            {
                var url = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/compare/{BaseVersionTag}...{sha}";
                using var resp = await Http.GetAsync(url, ct);
                if (!resp.IsSuccessStatusCode) return 0;
                var root = ParseJson(await resp.Content.ReadAsStringAsync());
                var ahead = GetStr(root, "ahead_by");
                if (int.TryParse(ahead, out var n) && n >= 0) return n;
            }
            catch { }
            return 0;
        }

        public static string FormatBuild(int buildNumber, string sha)
        {
            if (buildNumber > 0) return $"Build {buildNumber}";
            var s = string.IsNullOrWhiteSpace(sha) ? "" : sha.Substring(0, Math.Min(7, sha.Length));
            return string.IsNullOrEmpty(s) ? "" : $"Build {s}";
        }

        public static string ReadBranch(string root)
        {
            try
            {
                var cf = Path.Combine(root, ChannelFileName);
                if (File.Exists(cf))
                {
                    var val = File.ReadAllText(cf).Trim();
                    if (val.Equals(ExperimentalBranch, StringComparison.OrdinalIgnoreCase))
                        return ExperimentalBranch;
                }
            }
            catch { }
            return DefaultBranch;
        }

        public static string BranchLabel(string branch) =>
            string.Equals(branch, ExperimentalBranch, StringComparison.OrdinalIgnoreCase)
                ? "Experimental"
                : "Stable";

        private static readonly string[] TargetProcesses =
        {
            "SSF2ModManager",
            "SSF2",
            "Super Smash Flash 2 Beta",
            "adl",
            "Ssf2DebugHost"
        };

        // Bundled first-party echo fighters that ship with Stable & Experimental (exempt from PreservedPrefixes).
        private static readonly string[] BundledExpansionPrefixes =
        {
            "SSF2 Shell/expansions/character/sandbag Command Bag/",
            "SSF2 Shell/expansions/character/sandbag Milk Bag/",
            "SSF2 Shell/expansions/character/sandbag Perhaps Sandbag/"
        };

        // Showcase 3D & MUGEN stages bundled on the Experimental branch (exempt from PreservedPrefixes).
        private static readonly string[] ExperimentalBundledExpansionPrefixes =
        {
            "SSF2 Shell/expansions/stages/Final_Destination_3D/",
            "SSF2 Shell/expansions/stages/Fountain_of_Dreams_3D/",
            "SSF2 Shell/expansions/stages/Squiggle_Battlefield/",
            "SSF2 Shell/expansions/stages/Legacy Balcony/",
            "SSF2 Shell/expansions/stages/TV Time/",
            "SSF2 Shell/expansions/stages/Prism_Sanctuary_3D/",
            "SSF2 Shell/expansions/stages/Orbit_Foundry_3D/",
            "SSF2 Shell/expansions/stages/Glacier_Spire_3D/",
            "SSF2 Shell/expansions/stages/Skyline_Drift_3D/",
            "SSF2 Shell/expansions/stages/Clockwork_Observatory_3D/",
            "SSF2 Shell/expansions/stages/Emerald_Canopy_3D/",
            "SSF2 Shell/expansions/stages/Small_Town_Square_3D/",
            "SSF2 Shell/expansions/stages/Big_City_Rooftops_3D/",
            "SSF2 Shell/expansions/stages/Metropolis_Arena_3D/",
            "SSF2 Shell/expansions/stages/Neon_Target_Gauntlet_3D/",
            "SSF2 Shell/expansions/songs/Uploaded Songs/bgm_final_destination_3d_1.mp3",
            "SSF2 Shell/expansions/songs/Uploaded Songs/bgm_fountain_of_dreams_1.mp3",
            "SSF2 Shell/expansions/songs/Uploaded Songs/bgm_legacy_balcony_1.mp3",
            "SSF2 Shell/expansions/songs/Uploaded Songs/bgm_tv_time_1.mp3"
        };

        private static bool HasMissingBundled(string root, bool isExperimental)
        {
            var prefixes = isExperimental
                ? BundledExpansionPrefixes.Concat(ExperimentalBundledExpansionPrefixes)
                : BundledExpansionPrefixes;
            foreach (var prefix in prefixes)
            {
                var rel = prefix.TrimEnd('/').Replace('/', Path.DirectorySeparatorChar);
                var full = Path.Combine(root, rel);
                var exists = prefix.EndsWith("/", StringComparison.Ordinal)
                    ? Directory.Exists(full)
                    : File.Exists(full);
                if (!exists) return true;
            }
            return false;
        }

        // Never overwrite or delete user-installed mods, saves, or local state
        private static readonly string[] PreservedPrefixes =
        {
            "SSF2 Shell/expansions/character/",
            "SSF2 Shell/expansions/stage/",
            "SSF2 Shell/expansions/stages/",
            "SSF2 Shell/expansions/music/",
            "SSF2 Shell/expansions/events/",
            "SSF2 Shell/expansions/user/",
            "SSF2 Shell/expansions/state/",
            "SSF2 Shell/expansions/stage_backgrounds/",
            "SSF2 Shell/expansions/announcer/",
            "SSF2 Shell/expansions/sfx/",
            "SSF2 Shell/expansions/buddy/",
            "SSF2 Shell/expansions/replays/",
            "SSF2 Shell/expansions/install/",
            "settings.json"
        };

        private static readonly HttpClient Http = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var c = new HttpClient { Timeout = TimeSpan.FromSeconds(45) };
            c.DefaultRequestHeaders.UserAgent.ParseAdd("SSF2ModManager-Updater/1.0");
            c.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return c;
        }

        private static XElement ParseJson(string json)
        {
            var bytes = Encoding.UTF8.GetBytes(json);
            using var reader = JsonReaderWriterFactory.CreateJsonReader(bytes, XmlDictionaryReaderQuotas.Max);
            return XElement.Load(reader);
        }

        private static string GetStr(XElement? el, string name) =>
            el?.Element(name)?.Value ?? "";

        private static XElement? GetObj(XElement? el, string name) =>
            el?.Element(name);

        public static string? ResolveRoot(string[] args)
        {
            var idx = Array.FindIndex(args, a => a.Equals("--from-temp", StringComparison.OrdinalIgnoreCase));
            if (idx >= 0 && idx + 1 < args.Length && Directory.Exists(args[idx + 1]))
                return Path.GetFullPath(args[idx + 1]);

            var dir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (File.Exists(Path.Combine(dir, "SSF2ModManager.exe")) || Directory.Exists(Path.Combine(dir, "SSF2 Shell")))
                return dir;
            return null;
        }

        public static List<string> FindRunningTargets()
        {
            var names = new List<string>();
            foreach (var name in TargetProcesses)
            {
                try
                {
                    foreach (var p in Process.GetProcessesByName(name))
                    {
                        names.Add(p.ProcessName);
                        p.Dispose();
                    }
                }
                catch { }
            }
            return names;
        }

        private static void KillRunningTargets()
        {
            foreach (var name in TargetProcesses)
            {
                try
                {
                    foreach (var p in Process.GetProcessesByName(name))
                    {
                        try
                        {
                            if (!p.HasExited)
                            {
                                p.CloseMainWindow();
                                if (!p.WaitForExit(1500))
                                    p.Kill();
                            }
                        }
                        catch { }
                        finally { p.Dispose(); }
                    }
                }
                catch { }
            }
            Thread.Sleep(350);
        }

        public static string ReadLocalSha(string root)
        {
            var vf = Path.Combine(root, VersionFileName);
            if (File.Exists(vf))
            {
                var sha = File.ReadAllText(vf).Trim();
                if (sha.Length >= 7) return sha;
            }
            try
            {
                var headPath = Path.Combine(root, ".git", "HEAD");
                if (File.Exists(headPath))
                {
                    var head = File.ReadAllText(headPath).Trim();
                    if (head.StartsWith("ref:", StringComparison.OrdinalIgnoreCase))
                    {
                        var refRel = head.Substring(4).Trim().Replace('/', Path.DirectorySeparatorChar);
                        var refFile = Path.Combine(root, ".git", refRel);
                        if (File.Exists(refFile))
                            return File.ReadAllText(refFile).Trim();
                    }
                    else if (head.Length >= 7)
                    {
                        return head;
                    }
                }
            }
            catch { }
            return "";
        }

        public static async Task<BuildCheckResult> CheckAsync(string root, CancellationToken ct)
        {
            var branch = ReadBranch(root);
            var label = BranchLabel(branch);
            var isExp = string.Equals(branch, ExperimentalBranch, StringComparison.OrdinalIgnoreCase);
            try
            {
                var url = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/commits?sha={branch}&per_page=15";
                using var resp = await Http.GetAsync(url, ct);
                if (!resp.IsSuccessStatusCode)
                {
                    var msg = (int)resp.StatusCode == 404
                        ? $"Could not find branch '{branch}' in {RepoOwner}/{RepoName}."
                        : $"GitHub returned HTTP {(int)resp.StatusCode} ({resp.ReasonPhrase}).";
                    return new BuildCheckResult { Ok = false, Branch = branch, Headline = "Could not check for updates.", Details = msg };
                }

                var json = await resp.Content.ReadAsStringAsync();
                var rootEl = ParseJson(json);
                var items = rootEl.Elements("item").ToList();
                if (items.Count == 0)
                    return new BuildCheckResult { Ok = false, Branch = branch, Headline = "No builds found.", Details = "The release repository has no commits yet." };

                var remoteSha = GetStr(items[0], "sha");
                var localSha = ReadLocalSha(root);
                var upToDate = !string.IsNullOrWhiteSpace(localSha)
                               && remoteSha.StartsWith(localSha, StringComparison.OrdinalIgnoreCase);

                // Always allow an update/backfill when bundled fighters or experimental showcase stages are missing,
                // even if localSha already matches remoteSha (e.g. right after Check for Updates.exe self-updated).
                var missingBundled = HasMissingBundled(root, isExp);
                if (missingBundled)
                    upToDate = false;
                var isChannelSwitchRollback = false;
                if (!upToDate && !missingBundled && !string.IsNullOrWhiteSpace(localSha))
                {
                    try
                    {
                        var cmpUrl = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/compare/{localSha}...{remoteSha}";
                        using var cmpResp = await Http.GetAsync(cmpUrl, ct);
                        if (cmpResp.IsSuccessStatusCode)
                        {
                            var cmpRoot = ParseJson(await cmpResp.Content.ReadAsStringAsync());
                            var cmpStatus = GetStr(cmpRoot, "status");
                            if (cmpStatus.Equals("behind", StringComparison.OrdinalIgnoreCase)
                                || cmpStatus.Equals("diverged", StringComparison.OrdinalIgnoreCase))
                            {
                                isChannelSwitchRollback = true;
                            }
                            else if (cmpStatus.Equals("ahead", StringComparison.OrdinalIgnoreCase))
                            {
                                var filesEl = cmpRoot.Element("files");
                                if (filesEl != null)
                                {
                                    var hasBuildChange = filesEl.Elements("item").Any(f =>
                                    {
                                        var fn = GetStr(f, "filename");
                                        return !string.IsNullOrWhiteSpace(fn) && !IsPreserved(fn);
                                    });
                                    if (!hasBuildChange)
                                        upToDate = true;
                                }
                            }
                        }
                    }
                    catch { /* fall back to commit SHA comparison */ }
                }

                var sb = new StringBuilder();
                var incomingCount = 0;
                foreach (var item in items)
                {
                    var sha = GetStr(item, "sha");
                    if (!string.IsNullOrWhiteSpace(localSha) && sha.StartsWith(localSha, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!upToDate) break;
                    }
                    incomingCount++;
                    var commit = GetObj(item, "commit");
                    var fullMsg = GetStr(commit, "message");
                    var lines = fullMsg.Replace("\r\n", "\n").Split('\n');
                    var title = lines[0].Trim();
                    var dateRaw = GetStr(GetObj(commit, "author"), "date");
                    var date = dateRaw.Length >= 10 ? dateRaw.Substring(0, 10) : dateRaw;
                    var shortSha = sha.Length >= 7 ? sha.Substring(0, 7) : sha;

                    sb.AppendLine($"• {title}  ({date} · {shortSha})");
                    for (var i = 1; i < lines.Length; i++)
                    {
                        var l = lines[i].Trim();
                        if (!string.IsNullOrWhiteSpace(l))
                            sb.AppendLine("    " + l);
                    }
                    sb.AppendLine();
                    if ((upToDate || isChannelSwitchRollback) && incomingCount >= 6) break;
                }

                var tag = isExp ? " (Experimental)" : "";
                var header = upToDate
                    ? $"Recent Changes{tag}\n\n"
                    : isChannelSwitchRollback
                        ? $"Switching to {label} ({branch})\n\n"
                        : $"What's New{tag} ({incomingCount} update(s) available)\n\n";

                var headline = upToDate
                    ? $"You're up to date!{tag}"
                    : isChannelSwitchRollback
                        ? $"Ready to switch to {label} build."
                        : $"Update available{tag} ({incomingCount} new change(s)).";

                var remoteBuild = await FetchBuildNumberAsync(remoteSha, ct);
                var localBuild = ReadLocalBuildNumber(root);
                if (localBuild <= 0 && !string.IsNullOrWhiteSpace(localSha))
                {
                    localBuild = upToDate ? remoteBuild : await FetchBuildNumberAsync(localSha, ct);
                }

                return new BuildCheckResult
                {
                    Ok = true,
                    Branch = branch,
                    UpdateAvailable = !upToDate,
                    LocalSha = localSha,
                    RemoteSha = remoteSha,
                    LocalBuildNumber = localBuild,
                    RemoteBuildNumber = remoteBuild,
                    Headline = headline,
                    ChangelogText = header + sb.ToString().TrimEnd()
                };
            }
            catch (Exception ex)
            {
                return new BuildCheckResult
                {
                    Ok = false,
                    Branch = branch,
                    Headline = "Could not reach GitHub.",
                    Details = ex.Message
                };
            }
        }

        public static Task<(bool Ok, string Message)> InstallAsync(
            string root,
            BuildCheckResult check,
            IProgress<(string Status, string Sub, int Percent, string? LogLine)> progress,
            CancellationToken ct,
            bool forceFullVerify = false)
        {
            return Task.Run(async () =>
            {
                try
                {
                    progress.Report(("Closing SSF2 Mod Manager and SSF2…", "", -1, "Closing running SSF2 / Mod Manager processes…"));
                    KillRunningTargets();

                var toDownload = new List<string>();
                var toDelete = new List<string>();

                if (!string.IsNullOrWhiteSpace(check.LocalSha))
                {
                    var shortLocal = check.LocalSha.Substring(0, Math.Min(7, check.LocalSha.Length));
                    var shortRemote = check.RemoteSha.Substring(0, Math.Min(7, check.RemoteSha.Length));
                    progress.Report(("Checking changed files…", "", 5, $"Comparing {shortLocal} → {shortRemote}…"));
                    var cmpUrl = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/compare/{check.LocalSha}...{check.RemoteSha}";
                    using var cmpResp = await Http.GetAsync(cmpUrl, ct);
                    if (cmpResp.IsSuccessStatusCode)
                    {
                        var cmpRoot = ParseJson(await cmpResp.Content.ReadAsStringAsync());
                        var cmpStatus = GetStr(cmpRoot, "status");
                        // Only trust three-dot compare file list when strictly ahead;
                        // when behind/diverged (e.g. switching Experimental -> Stable), fall through to
                        // the full tree SHA-1 diff so rolled-back files are accurately restored.
                        if (cmpStatus.Equals("ahead", StringComparison.OrdinalIgnoreCase))
                        {
                            var filesEl = cmpRoot.Element("files");
                            if (filesEl != null)
                            {
                                foreach (var f in filesEl.Elements("item"))
                                {
                                    var path = GetStr(f, "filename");
                                    var status = GetStr(f, "status");
                                    if (string.IsNullOrWhiteSpace(path) || IsPreserved(path)) continue;
                                    if (status.Equals("removed", StringComparison.OrdinalIgnoreCase))
                                        toDelete.Add(path);
                                    else
                                    {
                                        if (status.Equals("renamed", StringComparison.OrdinalIgnoreCase))
                                        {
                                            var prev = GetStr(f, "previous_filename");
                                            if (!string.IsNullOrWhiteSpace(prev) && !IsPreserved(prev))
                                                toDelete.Add(prev);
                                        }
                                        toDownload.Add(path);
                                    }
                                }
                            }
                        }
                    }
                }

                // Backfill bundled expansion fighters (and experimental showcase stages) if missing.
                var isExpInstall = string.Equals(check.Branch, ExperimentalBranch, StringComparison.OrdinalIgnoreCase);
                var missingBundled = HasMissingBundled(root, isExpInstall);

                // Run full repository tree SHA-1 verification when explicitly requested (Verify & Repair),
                // when incremental compare had no diff (first run / branch switch / rollback), or to backfill missing bundled files.
                if (forceFullVerify || (toDownload.Count == 0 && toDelete.Count == 0) || missingBundled)
                {
                    var onlyBundled = !forceFullVerify && (toDownload.Count > 0 || toDelete.Count > 0);
                    progress.Report(("Verifying build files…", "", 5, "Scanning repository file tree and verifying local file hashes…"));
                    var treeUrl = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/git/trees/{check.RemoteSha}?recursive=1";
                    using (var treeResp = await Http.GetAsync(treeUrl, ct))
                    {
                        treeResp.EnsureSuccessStatusCode();
                        var treeRoot = ParseJson(await treeResp.Content.ReadAsStringAsync());
                        var treeEl = treeRoot.Element("tree");
                        if (treeEl != null)
                        {
                            var items = treeEl.Elements("item").ToList();
                            var scanned = 0;
                            foreach (var node in items)
                            {
                                ct.ThrowIfCancellationRequested();
                                scanned++;
                                if (!string.Equals(GetStr(node, "type"), "blob", StringComparison.OrdinalIgnoreCase))
                                    continue;
                                var path = GetStr(node, "path");
                                var blobSha = GetStr(node, "sha");
                                if (string.IsNullOrWhiteSpace(path) || IsPreserved(path)) continue;
                                if (onlyBundled && !IsBundledExpansion(path)) continue;
                                if (scanned % 25 == 0)
                                {
                                    var scanPct = 5 + (int)(5.0 * scanned / Math.Max(1, items.Count));
                                    progress.Report(($"Verifying build files ({scanned}/{items.Count})…", path, scanPct, null));
                                }
                                var localPath = Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar));
                                if ((!File.Exists(localPath) || !MatchesGitBlobSha1(localPath, blobSha))
                                    && !toDownload.Contains(path, StringComparer.OrdinalIgnoreCase))
                                    toDownload.Add(path);
                            }
                        }
                    }
                }

                var total = toDownload.Count + toDelete.Count;
                if (total == 0)
                {
                    File.WriteAllText(Path.Combine(root, VersionFileName), check.RemoteSha);
                    WriteLocalBuildNumber(root, check.RemoteBuildNumber);
                    return (true, $"All build files verified ({FormatBuild(check.RemoteBuildNumber, check.RemoteSha)}).");
                }

                progress.Report(($"Updating {toDownload.Count} file(s)…", "", 10, $"Downloading {toDownload.Count} changed file(s), removing {toDelete.Count} obsolete file(s)…"));

                var done = 0;
                foreach (var rel in toDownload)
                {
                    ct.ThrowIfCancellationRequested();
                    var pct = 10 + (int)(85.0 * done / Math.Max(1, total));
                    progress.Report(($"Downloading {done + 1}/{toDownload.Count}…", rel, pct, $"  ↓ {rel}"));
                    await DownloadFileAsync(root, check.RemoteSha, rel, ct);
                    done++;
                }

                foreach (var rel in toDelete)
                {
                    ct.ThrowIfCancellationRequested();
                    var localPath = Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar));
                    if (File.Exists(localPath))
                    {
                        try
                        {
                            File.Delete(localPath);
                            progress.Report(("Cleaning up removed files…", rel, 96, $"  × {rel}"));
                        }
                        catch { }
                    }
                    done++;
                }

                File.WriteAllText(Path.Combine(root, VersionFileName), check.RemoteSha);
                WriteLocalBuildNumber(root, check.RemoteBuildNumber);
                return (true, $"Updated {toDownload.Count} file(s) to {FormatBuild(check.RemoteBuildNumber, check.RemoteSha)}.");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
            }, ct);
        }

        private static async Task DownloadFileAsync(string root, string sha, string repoRelPath, CancellationToken ct)
        {
            var encoded = string.Join("/", repoRelPath.Split('/').Select(Uri.EscapeDataString));
            var url = $"https://raw.githubusercontent.com/{RepoOwner}/{RepoName}/{sha}/{encoded}";
            var dest = Path.Combine(root, repoRelPath.Replace('/', Path.DirectorySeparatorChar));
            var dir = Path.GetDirectoryName(dest);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var tmp = dest + ".updating";

            using (var resp = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct))
            {
                resp.EnsureSuccessStatusCode();
                using var stream = await resp.Content.ReadAsStreamAsync();
                using var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
                await stream.CopyToAsync(fs, 81920, ct);
            }

            if (File.Exists(dest))
            {
                try
                {
                    File.Delete(dest);
                }
                catch
                {
                    // Running executable (e.g. Check for Updates.exe) cannot be deleted directly;
                    // Windows allows renaming a running image out of the way before moving the new file in.
                    var oldPath = dest + ".old";
                    try { if (File.Exists(oldPath)) File.Delete(oldPath); } catch { }
                    File.Move(dest, oldPath);
                }
            }
            File.Move(tmp, dest);
        }

        private static bool IsBundledExpansion(string repoRelPath)
        {
            var norm = repoRelPath.Replace('\\', '/').TrimStart('/');
            foreach (var prefix in BundledExpansionPrefixes)
            {
                if (norm.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            foreach (var prefix in ExperimentalBundledExpansionPrefixes)
            {
                if (prefix.EndsWith("/", StringComparison.Ordinal)
                    ? norm.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                    : norm.Equals(prefix, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static bool IsPreserved(string repoRelPath)
        {
            var norm = repoRelPath.Replace('\\', '/').TrimStart('/');
            if (norm.StartsWith(".git/", StringComparison.OrdinalIgnoreCase)
                || norm.StartsWith(".github/", StringComparison.OrdinalIgnoreCase)
                || norm.Equals(".gitignore", StringComparison.OrdinalIgnoreCase)
                || norm.Equals("LICENSE", StringComparison.OrdinalIgnoreCase)
                || norm.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
                return true;
            if (IsBundledExpansion(norm))
                return false;
            foreach (var prefix in PreservedPrefixes)
            {
                if (norm.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static string ComputeGitBlobSha1(byte[] bytes)
        {
            var header = Encoding.ASCII.GetBytes($"blob {bytes.Length}\0");
            using var sha1 = SHA1.Create();
            sha1.TransformBlock(header, 0, header.Length, null, 0);
            sha1.TransformFinalBlock(bytes, 0, bytes.Length);
            return BitConverter.ToString(sha1.Hash!).Replace("-", "").ToLowerInvariant();
        }

        private static bool MatchesGitBlobSha1(string filePath, string expectedSha)
        {
            try
            {
                var bytes = File.ReadAllBytes(filePath);
                if (string.Equals(ComputeGitBlobSha1(bytes), expectedSha, StringComparison.OrdinalIgnoreCase))
                    return true;
                // Handle Windows CRLF vs Git LF line endings for text files without false positives.
                if (bytes.Length > 0 && bytes.Length <= 8 * 1024 * 1024 && Array.IndexOf(bytes, (byte)'\r') >= 0)
                {
                    var normalized = new byte[bytes.Length];
                    var dst = 0;
                    for (var i = 0; i < bytes.Length; i++)
                    {
                        if (bytes[i] == (byte)'\r' && i + 1 < bytes.Length && bytes[i + 1] == (byte)'\n')
                            continue;
                        normalized[dst++] = bytes[i];
                    }
                    if (dst < bytes.Length)
                    {
                        Array.Resize(ref normalized, dst);
                        if (string.Equals(ComputeGitBlobSha1(normalized), expectedSha, StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
                return false;
            }
            catch
            {
                return false;
            }
        }
    }
}
