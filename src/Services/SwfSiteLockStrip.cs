using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Some GameBanana fighters ship <c>SSF2Asset.initAPI</c> that paints a full-screen black
    /// "Woah there! … unofficial website" overlay when <c>LocalConnection.domain</c> is not on
    /// McLeod's allow-list. Shell loads those SWFs via loadBytes; StageData still calls initAPI,
    /// so the match goes black. Strip the lock; keep <c>SSF2API.init</c> only.
    /// </summary>
    public static class SwfSiteLockStrip
    {
        public const string Marker = "Woah there";

        private static readonly string[] ClassNames =
        {
            "SSF2Asset",
            "Main",
        };

        private const string CleanInitApi =
            """
                  public function initAPI(param1:*) : Class
                  {
                     return SSF2API.init(param1);
                  }
            """;

        public static bool MayContain(string swfPath)
        {
            if (string.IsNullOrWhiteSpace(swfPath) || !File.Exists(swfPath))
                return false;
            return FileContainsAscii(swfPath, Marker)
                || FileContainsAscii(swfPath, "unofficial website");
        }

        public static (string Text, bool Changed) PatchSource(string source)
        {
            if (string.IsNullOrEmpty(source) || !source.Contains(Marker, StringComparison.Ordinal))
                return (source ?? "", false);

            var match = Regex.Match(
                source,
                @"public\s+function\s+initAPI\s*\([^)]*\)\s*:\s*Class\s*\{",
                RegexOptions.Multiline);
            if (!match.Success)
                return (source, false);

            var open = match.Index + match.Length - 1;
            var close = FindMatchingBrace(source, open);
            if (close < 0)
                return (source, false);

            var next = source.Substring(0, match.Index)
                + CleanInitApi.TrimEnd()
                + source.Substring(close + 1);
            return (next, !string.Equals(source, next, StringComparison.Ordinal));
        }

        public static async Task<bool> ApplyInFileAsync(
            JpexsCliService jpexs,
            string swfPath,
            CancellationToken cancellationToken = default,
            IProgress<string>? progress = null)
        {
            if (jpexs == null)
                throw new ArgumentNullException(nameof(jpexs));
            if (!MayContain(swfPath))
                return false;

            var work = Path.Combine(Path.GetTempPath(), "ssf2mm-sitelock-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            // Large beta fighters (e.g. Shadow ~21MB) need more than a flat 10s/20s JPEXS budget.
            var sizeBytes = new FileInfo(swfPath).Length;
            var stepSeconds = Math.Clamp(10 + (int)(sizeBytes / (1024 * 1024)), 10, 90);
            var budgetSeconds = Math.Clamp(stepSeconds * 3, 30, 240);
            using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            budget.CancelAfter(TimeSpan.FromSeconds(budgetSeconds));
            var ct = budget.Token;
            try
            {
                progress?.Report("Checking initAPI site lock…");
                foreach (var className in ClassNames)
                {
                    ct.ThrowIfCancellationRequested();
                    var exportDir = Path.Combine(work, className);
                    Directory.CreateDirectory(exportDir);
                    try
                    {
                        await jpexs.ExportScriptClassAsync(
                            "", swfPath, exportDir, className, ct,
                            timeout: TimeSpan.FromSeconds(stepSeconds));
                    }
                    catch
                    {
                        continue;
                    }

                    var script = Directory.GetFiles(exportDir, className + ".as", SearchOption.AllDirectories)
                        .FirstOrDefault();
                    if (script == null || !File.Exists(script))
                        continue;

                    var text = await File.ReadAllTextAsync(script, ct);
                    var (next, changed) = PatchSource(text);
                    if (!changed)
                        continue;

                    await File.WriteAllTextAsync(script, next, ct);
                    var outSwf = Path.Combine(work, "patched.swf");
                    progress?.Report("Removing site-lock overlay from initAPI…");
                    await jpexs.ReplaceAsync(
                        "", swfPath, outSwf, className, script, ct,
                        timeout: TimeSpan.FromSeconds(stepSeconds),
                        preferOneShot: true);
                    if (!File.Exists(outSwf))
                        throw new InvalidOperationException("Site-lock strip produced no SWF.");
                    File.Copy(outSwf, swfPath, overwrite: true);
                    return true;
                }
                return false;
            }
            catch (Exception ex) when (ex is OperationCanceledException or TimeoutException)
            {
                progress?.Report("Site-lock strip skipped: timed out");
                return false;
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { /* ignore */ }
            }
        }

        private static int FindMatchingBrace(string source, int openBraceIndex)
        {
            var depth = 0;
            for (var i = openBraceIndex; i < source.Length; i++)
            {
                var c = source[i];
                if (c == '{')
                    depth++;
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0)
                        return i;
                }
            }
            return -1;
        }

        private static bool FileContainsAscii(string path, string needle)
        {
            if (string.IsNullOrEmpty(needle))
                return false;
            var needleBytes = Encoding.ASCII.GetBytes(needle);
            var buffer = new byte[1024 * 256];
            using var stream = File.OpenRead(path);
            var carry = 0;
            while (true)
            {
                var read = stream.Read(buffer, carry, buffer.Length - carry);
                if (read <= 0)
                    break;
                var span = buffer.AsSpan(0, carry + read);
                if (span.IndexOf(needleBytes) >= 0)
                    return true;
                carry = Math.Min(needleBytes.Length - 1, span.Length);
                if (carry > 0)
                    span.Slice(span.Length - carry).CopyTo(buffer);
            }
            return false;
        }
    }
}
