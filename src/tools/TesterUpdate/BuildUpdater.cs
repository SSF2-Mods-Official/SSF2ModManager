using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace TesterUpdate
{
    public sealed class BuildCheckResult
    {
        public bool Ok { get; init; }
        public bool UpdateAvailable { get; init; }
        public string LocalSha { get; init; } = "";
        public string RemoteSha { get; init; } = "";
        public string Headline { get; init; } = "";
        public string Details { get; init; } = "";
        public string ChangelogText { get; init; } = "";
    }

    public static class BuildUpdater
    {
        public const string RepoOwner = "SSF2-Mods-Official";
        public const string RepoName = "SSF2-Mod-Manager-Build";
        public const string Branch = "main";
        private const string VersionFileName = ".ssf2-build-version";

        private static readonly string[] TargetProcesses =
        {
            "SSF2ModManager",
            "SSF2",
            "Super Smash Flash 2 Beta",
            "adl",
            "Ssf2DebugHost"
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
            var c = new HttpClient { Timeout = TimeSpan.FromSeconds(45) };
            c.DefaultRequestHeaders.UserAgent.ParseAdd("SSF2ModManager-Updater/1.0");
            c.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return c;
        }

        public static string? ResolveRoot(string[] args)
        {
            var idx = Array.FindIndex(args, a => a.Equals("--from-temp", StringComparison.OrdinalIgnoreCase));
            if (idx >= 0 && idx + 1 < args.Length && Directory.Exists(args[idx + 1]))
                return Path.GetFullPath(args[idx + 1]);

            var dir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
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
                                    p.Kill(entireProcessTree: true);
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
            // Fallback: if folder is a git clone, read .git/HEAD ref
            try
            {
                var headPath = Path.Combine(root, ".git", "HEAD");
                if (File.Exists(headPath))
                {
                    var head = File.ReadAllText(headPath).Trim();
                    if (head.StartsWith("ref:", StringComparison.OrdinalIgnoreCase))
                    {
                        var refRel = head[4..].Trim().Replace('/', Path.DirectorySeparatorChar);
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
            try
            {
                var url = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/commits?sha={Branch}&per_page=15";
                using var resp = await Http.GetAsync(url, ct);
                if (!resp.IsSuccessStatusCode)
                {
                    var msg = (int)resp.StatusCode == 404
                        ? $"Could not find public repository {RepoOwner}/{RepoName}.\nMake sure the repository is renamed to {RepoName} and set to Public on GitHub."
                        : $"GitHub returned HTTP {(int)resp.StatusCode} ({resp.ReasonPhrase}).";
                    return new BuildCheckResult { Ok = false, Headline = "Could not check for updates.", Details = msg };
                }

                var json = await resp.Content.ReadAsStringAsync(ct);
                using var doc = JsonDocument.Parse(json);
                var arr = doc.RootElement;
                if (arr.ValueKind != JsonValueKind.Array || arr.GetArrayLength() == 0)
                    return new BuildCheckResult { Ok = false, Headline = "No builds found.", Details = "The release repository has no commits yet." };

                var remoteSha = arr[0].GetProperty("sha").GetString() ?? "";
                var localSha = ReadLocalSha(root);
                var upToDate = !string.IsNullOrWhiteSpace(localSha)
                               && remoteSha.StartsWith(localSha, StringComparison.OrdinalIgnoreCase);

                var sb = new StringBuilder();
                var incomingCount = 0;
                foreach (var item in arr.EnumerateArray())
                {
                    var sha = item.GetProperty("sha").GetString() ?? "";
                    if (!string.IsNullOrWhiteSpace(localSha) && sha.StartsWith(localSha, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!upToDate) break;
                    }
                    incomingCount++;
                    var commit = item.GetProperty("commit");
                    var fullMsg = commit.GetProperty("message").GetString() ?? "";
                    var lines = fullMsg.Replace("\r\n", "\n").Split('\n');
                    var title = lines[0].Trim();
                    var dateRaw = commit.TryGetProperty("author", out var a) && a.TryGetProperty("date", out var d)
                        ? (d.GetString() ?? "")
                        : "";
                    var date = dateRaw.Length >= 10 ? dateRaw[..10] : dateRaw;
                    var shortSha = sha.Length >= 7 ? sha[..7] : sha;

                    sb.AppendLine($"• {title}  ({date} · {shortSha})");
                    for (var i = 1; i < lines.Length; i++)
                    {
                        var l = lines[i].Trim();
                        if (!string.IsNullOrWhiteSpace(l))
                            sb.AppendLine("    " + l);
                    }
                    sb.AppendLine();
                    if (upToDate && incomingCount >= 6) break;
                }

                var header = upToDate
                    ? "Recent Changes\n\n"
                    : $"What's New ({incomingCount} update(s) available)\n\n";

                return new BuildCheckResult
                {
                    Ok = true,
                    UpdateAvailable = !upToDate,
                    LocalSha = localSha,
                    RemoteSha = remoteSha,
                    Headline = upToDate ? "You're up to date!" : $"Update available ({incomingCount} new change(s)).",
                    ChangelogText = header + sb.ToString().TrimEnd()
                };
            }
            catch (Exception ex)
            {
                return new BuildCheckResult
                {
                    Ok = false,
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
                    progress.Report(("Checking changed files…", "", 5, $"Comparing {check.LocalSha[..Math.Min(7, check.LocalSha.Length)]} → {check.RemoteSha[..Math.Min(7, check.RemoteSha.Length)]}…"));
                    var cmpUrl = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/compare/{check.LocalSha}...{check.RemoteSha}";
                    using var cmpResp = await Http.GetAsync(cmpUrl, ct);
                    if (cmpResp.IsSuccessStatusCode)
                    {
                        using var doc = JsonDocument.Parse(await cmpResp.Content.ReadAsStringAsync(ct));
                        if (doc.RootElement.TryGetProperty("files", out var filesEl) && filesEl.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var f in filesEl.EnumerateArray())
                            {
                                var path = f.GetProperty("filename").GetString() ?? "";
                                var status = f.GetProperty("status").GetString() ?? "";
                                if (string.IsNullOrWhiteSpace(path) || IsPreserved(path)) continue;
                                if (status.Equals("removed", StringComparison.OrdinalIgnoreCase))
                                    toDelete.Add(path);
                                else
                                {
                                    if (status.Equals("renamed", StringComparison.OrdinalIgnoreCase)
                                        && f.TryGetProperty("previous_filename", out var prevEl))
                                    {
                                        var prev = prevEl.GetString() ?? "";
                                        if (!string.IsNullOrWhiteSpace(prev) && !IsPreserved(prev))
                                            toDelete.Add(prev);
                                    }
                                    toDownload.Add(path);
                                }
                            }
                        }
                    }
                }

                // First-time sync (no local SHA) or compare fallback: diff against GitHub tree blob hashes
                if (toDownload.Count == 0 && toDelete.Count == 0)
                {
                    progress.Report(("Scanning build files…", "", 5, "Scanning repository file tree for changed files…"));
                    var treeUrl = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/git/trees/{check.RemoteSha}?recursive=1";
                    using var treeResp = await Http.GetAsync(treeUrl, ct);
                    treeResp.EnsureSuccessStatusCode();
                    using var doc = JsonDocument.Parse(await treeResp.Content.ReadAsStringAsync(ct));
                    if (doc.RootElement.TryGetProperty("tree", out var treeEl) && treeEl.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var node in treeEl.EnumerateArray())
                        {
                            if (!string.Equals(node.GetProperty("type").GetString(), "blob", StringComparison.OrdinalIgnoreCase))
                                continue;
                            var path = node.GetProperty("path").GetString() ?? "";
                            var blobSha = node.GetProperty("sha").GetString() ?? "";
                            if (string.IsNullOrWhiteSpace(path) || IsPreserved(path)) continue;
                            var localPath = Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar));
                            if (!File.Exists(localPath) || !string.Equals(GitBlobSha1(localPath), blobSha, StringComparison.OrdinalIgnoreCase))
                                toDownload.Add(path);
                        }
                    }
                }

                var total = toDownload.Count + toDelete.Count;
                if (total == 0)
                {
                    File.WriteAllText(Path.Combine(root, VersionFileName), check.RemoteSha);
                    return (true, "Already up to date.");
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
                return (true, $"Updated {toDownload.Count} file(s) to {check.RemoteSha[..Math.Min(7, check.RemoteSha.Length)]}.");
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
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            var tmp = dest + ".updating";

            using (var resp = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct))
            {
                resp.EnsureSuccessStatusCode();
                await using var stream = await resp.Content.ReadAsStreamAsync(ct);
                await using var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
                await stream.CopyToAsync(fs, ct);
            }

            File.Move(tmp, dest, overwrite: true);
        }

        private static bool IsPreserved(string repoRelPath)
        {
            var norm = repoRelPath.Replace('\\', '/').TrimStart('/');
            if (norm.StartsWith(".git/", StringComparison.OrdinalIgnoreCase) || norm.Equals(".gitignore", StringComparison.OrdinalIgnoreCase))
                return true;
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
                return Convert.ToHexString(sha1.Hash!).ToLowerInvariant();
            }
            catch
            {
                return "";
            }
        }
    }
}
