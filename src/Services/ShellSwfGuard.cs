using System;
using System.IO;
using System.Security.Cryptography;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// The shell booter is <c>SSF2.swf</c>. A different file does not start.
    /// </summary>
    public static class ShellSwfGuard
    {
        /// <summary>sha256 of the shell booter that checks <c>engine2.swf</c> and <c>mod.swf</c>.</summary>
        public const string BooterSha256 = "08105db73699196c4e484cfdb33280fe21230c371209c03cd7d1e75da6dbee88";

        /// <summary>Null when the hash is the known booter. Otherwise a short reason.</summary>
        public static string? Compare(string? actualHex)
        {
            if (string.IsNullOrWhiteSpace(actualHex))
                return "missing";
            if (!string.Equals(actualHex.Trim(), BooterSha256, StringComparison.OrdinalIgnoreCase))
                return "modified";
            return null;
        }

        public static void Ensure(string installRoot, IProgress<string>? progress = null)
        {
            var report = BuildTrust.Check(installRoot, progress);
            if (report.BooterOk && report.DoNotRun.Count > 0 && SwfApiScan.ConfirmProceedOverride != null)
            {
                if (SwfApiScan.ConfirmProceedOverride("Expansion security audit", report.DoNotRun))
                {
                    var expansionsRoot = Path.Combine(installRoot, "expansions");
                    if (Directory.Exists(expansionsRoot))
                    {
                        var audited = BuildTrust.EnumerateAuditedSwfs(expansionsRoot).ToList();
                        foreach (var entry in report.DoNotRun)
                        {
                            foreach (var file in audited)
                            {
                                var rel = Path.GetRelativePath(installRoot, file).Replace('\\', '/');
                                if (entry.StartsWith(rel + " ", StringComparison.OrdinalIgnoreCase)
                                    || string.Equals(entry, rel, StringComparison.OrdinalIgnoreCase))
                                {
                                    SwfApiScan.AllowFile(file, rel);
                                    DebugLogger.Log($"[security] user allowed at launch: {rel}");
                                    break;
                                }
                            }
                        }
                    }
                    report = BuildTrust.Check(installRoot, progress);
                }
            }
            EnsureReport(report);
        }

        public static void EnsureReport(BuildTrust.Report report)
        {
            if (!report.BooterOk)
                throw new InvalidOperationException("This shell's SSF2.swf was modified. The manager will not start it.");
            if (report.DoNotRun.Count > 0)
                throw new InvalidOperationException(
                    "This build should not be run. An expansion mod failed the security check: "
                    + string.Join("; ", report.DoNotRun));
        }
    }
}
