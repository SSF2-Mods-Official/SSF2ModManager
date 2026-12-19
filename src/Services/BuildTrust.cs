using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Compares a shell folder to the file list carried in <c>SSF2.swf</c>, and scans
    /// expansion <c>mod.swf</c> files that are not already trusted.
    /// </summary>
    public static class BuildTrust
    {
        public const string MarkerVanilla = "SSF2MM-VANILLA";
        public const string MarkerShell = "SSF2MM-SHELL";
        public const string DevFileName = "dev-build";

        public sealed class Report
        {
            public bool Dev { get; init; }
            public bool BooterOk { get; init; }
            public List<string> HashCaution { get; } = new();
            public List<string> DoNotRun { get; } = new();
        }

        public static bool DevSkip() =>
            File.Exists(Path.Combine(AppPaths.AppDataDir, DevFileName));

        public static Report Check(string installRoot, IProgress<string>? progress = null)
        {
            var dev = DevSkip();
            if (string.IsNullOrWhiteSpace(installRoot) || !Directory.Exists(installRoot))
            {
                var missing = new Report { Dev = dev, BooterOk = false };
                missing.HashCaution.Add("missing");
                return missing;
            }

            var swfPath = Path.Combine(installRoot, "SSF2.swf");
            var booterExists = File.Exists(swfPath);
            // Dev machines and tester builds accept any booter (tester shells ship dev builds).
            // Expansion SWFs are still security-scanned below.
            var anyBooter = dev || AppPaths.IsTesterBuild;
            var booterHash = booterExists && !anyBooter ? HashFile(swfPath) : "";
            var report = new Report
            {
                Dev = dev,
                BooterOk = booterExists && (anyBooter || string.Equals(booterHash, ShellSwfGuard.BooterSha256, StringComparison.OrdinalIgnoreCase))
            };
            if (!report.BooterOk)
                report.HashCaution.Add("SSF2.swf");

            var lists = LoadLists(swfPath, dev);
            if (!dev)
                CompareList(installRoot, lists.Shell, report);
            ScanExpansions(installRoot, report, progress);
            DebugLogger.Log($"[shell] trust booter={(report.BooterOk ? 1 : 0)} caution={report.HashCaution.Count} block={report.DoNotRun.Count} dev={(dev ? 1 : 0)} tester={(AppPaths.IsTesterBuild ? 1 : 0)}");
            return report;
        }

        public static (Dictionary<string, string> Vanilla, Dictionary<string, string> Shell) Parse(string text)
        {
            var vanilla = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var shell = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var which = vanilla;
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0)
                    continue;
                if (line == MarkerVanilla)
                {
                    which = vanilla;
                    continue;
                }
                if (line == MarkerShell)
                {
                    which = shell;
                    continue;
                }
                var space = line.LastIndexOf(' ');
                if (space <= 0)
                    continue;
                which[line[..space].Replace('\\', '/')] = line[(space + 1)..].ToLowerInvariant();
            }
            return (vanilla, shell);
        }

        public static string? Kind(string relative)
        {
            var rel = relative.Replace('\\', '/');
            if (rel.Equals("SSF2.swf", StringComparison.OrdinalIgnoreCase)
                || rel.Equals("shell-base-build.json", StringComparison.OrdinalIgnoreCase))
                return null;
            if (rel.StartsWith("expansions/", StringComparison.OrdinalIgnoreCase))
                return null;
            if (rel.Equals("data/ssf2mm/game.log", StringComparison.OrdinalIgnoreCase)
                || rel.StartsWith("data/ssf2mm/state/", StringComparison.OrdinalIgnoreCase))
                return null;
            if (IsVanilla(rel))
                return "vanilla";
            return "shell";
        }

        public static bool IsVanillaFile(string rel) => IsVanilla(rel);

        public static List<string> VanillaCautionPaths(Report report)
        {
            var list = new List<string>();
            foreach (var path in report.HashCaution)
            {
                if (IsVanilla(path))
                    list.Add(path.Replace('\\', '/'));
            }
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        private static bool IsVanilla(string rel) =>
            rel.StartsWith("Adobe AIR/", StringComparison.OrdinalIgnoreCase)
            || rel.StartsWith("data/character/", StringComparison.OrdinalIgnoreCase)
            || rel.StartsWith("data/stage/", StringComparison.OrdinalIgnoreCase)
            || rel.StartsWith("data/menu/", StringComparison.OrdinalIgnoreCase)
            || rel.StartsWith("data/modes/", StringComparison.OrdinalIgnoreCase)
            || rel.StartsWith("data/sound/", StringComparison.OrdinalIgnoreCase)
            || (rel.StartsWith("data/misc/", StringComparison.OrdinalIgnoreCase) && !IsMappings(rel));

        private static bool IsMappings(string rel) =>
            rel.Contains("/mappings.", StringComparison.OrdinalIgnoreCase);

        private static (Dictionary<string, string> Vanilla, Dictionary<string, string> Shell) LoadLists(string swfPath, bool dev)
        {
            if (!dev && File.Exists(swfPath))
            {
                try
                {
                    var text = Encoding.UTF8.GetString(SwfApiScan.Decompress(File.ReadAllBytes(swfPath)));
                    var at = text.IndexOf(MarkerVanilla, StringComparison.Ordinal);
                    if (at >= 0)
                        return Parse(text[at..]);
                }
                catch
                {
                    /* fall through to the copy shipped with the manager */
                }
            }
            return Parse(ReadShippedLists());
        }

        private static string ReadShippedLists()
        {
            var asm = typeof(BuildTrust).Assembly;
            var name = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("build-file-lists.txt", StringComparison.OrdinalIgnoreCase));
            if (name == null)
                return "";
            using var stream = asm.GetManifestResourceStream(name);
            if (stream == null)
                return "";
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }

        private static void CompareList(string root, Dictionary<string, string> expected, Report report)
        {
            foreach (var pair in expected)
            {
                var path = Path.Combine(root, pair.Key.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(path))
                {
                    report.HashCaution.Add(pair.Key);
                    continue;
                }
                var length = new FileInfo(path).Length;
                var unix = BuildTrustStore.UnixSeconds(path);
                if (BuildTrustStore.TryGet(root, pair.Key, out var cached)
                    && cached.Length == length
                    && Math.Abs(cached.UnixSeconds - unix) <= 2
                    && string.Equals(cached.Sha256, pair.Value, StringComparison.OrdinalIgnoreCase))
                    continue;
                var hash = BuildTrustStore.Sha256(path);
                if (!string.Equals(hash, pair.Value, StringComparison.OrdinalIgnoreCase))
                {
                    report.HashCaution.Add(pair.Key);
                    continue;
                }
                BuildTrustStore.Remember(root, pair.Key, hash, length, unix);
            }
        }

        private static void ScanExpansions(string root, Report report, IProgress<string>? progress = null)
        {
            var expansions = Path.Combine(root, "expansions");
            if (!Directory.Exists(expansions))
                return;
            var files = EnumerateAuditedSwfs(expansions).ToList();
            var total = files.Count;
            var done = 0;
            var blocked = new System.Collections.Concurrent.ConcurrentBag<string>();
            var accepted = new System.Collections.Concurrent.ConcurrentBag<(string, string, string, long, long, string?)>();
            // Hash and scan in parallel. A file whose size and write time match its accepted entry is not re-hashed.
            System.Threading.Tasks.Parallel.ForEach(
                files,
                new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Math.Min(4, Environment.ProcessorCount)) },
                file =>
                {
                    var rel = Path.GetRelativePath(root, file).Replace('\\', '/');
                    if (rel.Contains("/ignore/", StringComparison.OrdinalIgnoreCase)
                        || rel.Contains("/_template/", StringComparison.OrdinalIgnoreCase)
                        // Legacy built-in tree; live packs are data/ssf2mm. A leftover mod.swf
                        // here uses FileStream and falsely blocks soft extract / Play.
                        || rel.StartsWith("expansions/ssf2mm/", StringComparison.OrdinalIgnoreCase))
                        return;
                    var n = System.Threading.Interlocked.Increment(ref done);
                    if (progress != null && (n == 1 || n % 5 == 0 || n == total))
                        progress.Report($"Checking expansion SWFs {n}/{total}: {Path.GetFileName(file)}");
                    var length = new FileInfo(file).Length;
                    var unix = BuildTrustStore.UnixSeconds(file);
                    // Already accepted and untouched since (same size and write time, same rules):
                    // skip the sha256. Re-hashing every expansion on each install / soft extract
                    // read gigabytes for big libraries. Same rule CompareList uses for shell files.
                    if (BuildTrustStore.TryGet(root, rel, out var cached)
                        && cached.Length == length
                        && Math.Abs(cached.UnixSeconds - unix) <= 2
                        && string.Equals(cached.Rules, SwfApiScan.RulesId, StringComparison.Ordinal))
                        return;
                    var hash = BuildTrustStore.Sha256(file);
                    if (cached.Sha256 is { Length: > 0 }
                        && cached.Length == length
                        && string.Equals(cached.Sha256, hash, StringComparison.OrdinalIgnoreCase)
                        && string.Equals(cached.Rules, SwfApiScan.RulesId, StringComparison.Ordinal))
                    {
                        // Same bytes, new write time (copied or restored): refresh the stamp.
                        accepted.Add((root, rel, hash, length, unix, SwfApiScan.RulesId));
                        return;
                    }
                    var hits = SwfApiScan.RefusedIn(file);
                    if (hits.Count > 0)
                    {
                        if (SwfApiScan.IsUserAllowedFile(file, hash))
                        {
                            accepted.Add((root, rel, hash, length, unix, SwfApiScan.RulesId));
                            return;
                        }
                        blocked.Add(rel + " " + string.Join(",", hits));
                        return;
                    }
                    accepted.Add((root, rel, hash, length, unix, SwfApiScan.RulesId));
                });
            foreach (var b in blocked.OrderBy(x => x, StringComparer.Ordinal))
                report.DoNotRun.Add(b);
            if (!accepted.IsEmpty)
                BuildTrustStore.RememberMany(accepted);
        }

        /// <summary>
        /// Expansion SWFs that get the security audit: character, stage, and alt
        /// packs, plus any <c>mod.swf</c>. Backup copies are skipped.
        /// </summary>
        public static IEnumerable<string> EnumerateAuditedSwfs(string expansionsRoot)
        {
            if (string.IsNullOrWhiteSpace(expansionsRoot) || !Directory.Exists(expansionsRoot))
                yield break;

            foreach (var file in Directory.EnumerateFiles(expansionsRoot, "mod.swf", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(expansionsRoot, file).Replace('\\', '/');
                if (rel.StartsWith("ssf2mm/", StringComparison.OrdinalIgnoreCase)
                    || rel.StartsWith("state/", StringComparison.OrdinalIgnoreCase))
                    continue;
                yield return file;
            }

            foreach (var folder in new[] { "character", "stages", "alts" })
            {
                var dir = Path.Combine(expansionsRoot, folder);
                if (!Directory.Exists(dir))
                    continue;
                foreach (var file in Directory.EnumerateFiles(dir, "*.swf", SearchOption.AllDirectories))
                {
                    var name = Path.GetFileName(file);
                    if (name.Contains(".bak", StringComparison.OrdinalIgnoreCase))
                        continue;
                    // mod.swf already yielded above when present under these trees
                    if (name.Equals("mod.swf", StringComparison.OrdinalIgnoreCase))
                        continue;
                    yield return file;
                }
            }
        }

        private static string HashFile(string path)
        {
            try
            {
                using var sha = SHA256.Create();
                using var file = File.OpenRead(path);
                return Convert.ToHexString(sha.ComputeHash(file)).ToLowerInvariant();
            }
            catch
            {
                return "";
            }
        }
    }
}
