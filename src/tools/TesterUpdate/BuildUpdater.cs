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
        private const string ChannelFileName = ".ssf2-build-channel";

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

        // Bundled first-party echo fighters that ship with the build (exempt from PreservedPrefixes).
        private static readonly string[] BundledExpansionPrefixes =
        {
            "SSF2 Shell/expansions/character/sandbag Command Bag/",
            "SSF2 Shell/expansions/character/sandbag Milk Bag/",
            "SSF2 Shell/expansions/character/sandbag Perhaps Sandbag/"
        };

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

                // If only repo-metadata files (.github/*, *.md, LICENSE) changed since localSha
                // and no bundled expansion fighters are missing, treat the build as up to date.
                // Only apply this shortcut when remote is strictly "ahead" of local — if switching
                // branches (behind/diverged, e.g. Experimental -> Stable), always allow the update.
                var missingBundled = BundledExpansionPrefixes.Any(prefix =>
                    !Directory.Exists(Path.Combine(root, prefix.TrimEnd('/').Replace('/', Path.DirectorySeparatorChar))));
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

                return new BuildCheckResult
                {
                    Ok = true,
                    Branch = branch,
                    UpdateAvailable = !upToDate,
                    LocalSha = localSha,
                    RemoteSha = remoteSha,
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

        public static async Task<(bool Ok, string Message)> InstallAsync(
            string root,
            BuildCheckResult check,
            IProgress<(string Status, string Sub, int Percent, string? LogLine)> progress,
            CancellationToken ct)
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

                // Always verify against the full repository tree (1 API call + local SHA-1 check)
                // so any missing, corrupted, or outdated build files are automatically healed.
                progress.Report(("Verifying build files…", "", 5, "Scanning repository file tree and verifying local file hashes…"));
                var treeUrl = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/git/trees/{check.RemoteSha}?recursive=1";
                using (var treeResp = await Http.GetAsync(treeUrl, ct))
                {
                    treeResp.EnsureSuccessStatusCode();
                    var treeRoot = ParseJson(await treeResp.Content.ReadAsStringAsync());
                    var treeEl = treeRoot.Element("tree");
                    if (treeEl != null)
                    {
                        foreach (var node in treeEl.Elements("item"))
                        {
                            if (!string.Equals(GetStr(node, "type"), "blob", StringComparison.OrdinalIgnoreCase))
                                continue;
                            var path = GetStr(node, "path");
                            var blobSha = GetStr(node, "sha");
                            if (string.IsNullOrWhiteSpace(path) || IsPreserved(path)) continue;
                            var localPath = Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar));
                            if ((!File.Exists(localPath) || !string.Equals(GitBlobSha1(localPath), blobSha, StringComparison.OrdinalIgnoreCase))
                                && !toDownload.Contains(path, StringComparer.OrdinalIgnoreCase))
                                toDownload.Add(path);
                        }
                    }
                }

                var total = toDownload.Count + toDelete.Count;
                if (total == 0)
                {
                    File.WriteAllText(Path.Combine(root, VersionFileName), check.RemoteSha);
                    var sUp = check.RemoteSha.Substring(0, Math.Min(7, check.RemoteSha.Length));
                    return (true, $"All build files verified (Build {sUp}).");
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
                var sRemote = check.RemoteSha.Substring(0, Math.Min(7, check.RemoteSha.Length));
                return (true, $"Updated {toDownload.Count} file(s) to {sRemote}.");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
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

        private static string GitBlobSha1(string filePath)
        {
            try
            {
                var bytes = File.ReadAllBytes(filePath);
                var header = Encoding.ASCII.GetBytes($"blob {bytes.Length}\0");
                using var sha1 = SHA1.Create();
                sha1.TransformBlock(header, 0, header.Length, null, 0);
                sha1.TransformFinalBlock(bytes, 0, bytes.Length);
                return BitConverter.ToString(sha1.Hash!).Replace("-", "").ToLowerInvariant();
            }
            catch
            {
                return "";
            }
        }
    }
}
