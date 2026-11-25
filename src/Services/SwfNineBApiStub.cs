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
    /// Applies FMC's "SSF2API update for 9b" to a timeline character SWF's embedded stub.
    /// Owner-first listeners/timers null-split onto the owner (or beta arity on <c>m_api</c>).
    /// </summary>
    public static class SwfNineBApiStub
    {
        public const string ScriptRelativePath =
            "com" + "/" + "mcleodgaming" + "/" + "ssf2api" + "/" + "core" + "/" + "SSF2API.as";

        public const string ScriptClassName = "com.mcleodgaming.ssf2api.core.SSF2API";

        /// <summary>Beta / old packs sometimes embed default-package <c>SSF2API</c> only.</summary>
        public const string DefaultPackageClassName = "SSF2API";

        private static readonly string[] StubClassNames =
        {
            ScriptClassName,
            DefaultPackageClassName,
        };

        private static readonly Regex AddListenerFn = new(
            @"public\s+static\s+function\s+addEventListener\s*\([^)]*\)\s*:\s*void\s*\{(?:[^{}]|\{[^{}]*\})*\}",
            RegexOptions.Compiled | RegexOptions.Singleline);

        private static readonly Regex RemoveListenerFn = new(
            @"public\s+static\s+function\s+removeEventListener\s*\([^)]*\)\s*:\s*void\s*\{(?:[^{}]|\{[^{}]*\})*\}",
            RegexOptions.Compiled | RegexOptions.Singleline);

        private static readonly Regex CreateTimerFn = new(
            @"public\s+static\s+function\s+createTimer\s*\([^)]*\)\s*:\s*void\s*\{(?:[^{}]|\{[^{}]*\})*\}",
            RegexOptions.Compiled | RegexOptions.Singleline);

        private static readonly Regex DestroyTimerFn = new(
            @"public\s+static\s+function\s+destroyTimer\s*\([^)]*\)\s*:\s*void\s*\{(?:[^{}]|\{[^{}]*\})*\}",
            RegexOptions.Compiled | RegexOptions.Singleline);

        private const string AddListenerBody =
            """
                  public static function addEventListener(param1:*, param2:String, param3:Function, param4:Object = null) : void
                  {
                     if(!isReady())
                     {
                        return;
                     }
                     if(param1 == null)
                     {
                        m_api.addEventListener(param2,param3,param4);
                     }
                     else
                     {
                        param1.addEventListener(param2,param3,param4);
                     }
                  }
            """;

        private const string RemoveListenerBody =
            """
                  public static function removeEventListener(param1:*, param2:String, param3:Function) : void
                  {
                     if(!isReady())
                     {
                        return;
                     }
                     if(param1 == null)
                     {
                        m_api.removeEventListener(param2,param3);
                     }
                     else
                     {
                        param1.removeEventListener(param2,param3);
                     }
                  }
            """;

        private const string CreateTimerBody =
            """
                  public static function createTimer(param1:*, param2:int, param3:int, param4:Function, param5:Object = null) : void
                  {
                     if(!isReady())
                     {
                        return;
                     }
                     if(param1 == null)
                     {
                        m_api.createTimer(param2,param3,param4,param5);
                     }
                     else
                     {
                        param1.createTimer(param2,param3,param4,param5);
                     }
                  }
            """;

        private const string DestroyTimerBody =
            """
                  public static function destroyTimer(param1:*, param2:Function) : void
                  {
                     if(!isReady())
                     {
                        return;
                     }
                     if(param1 == null)
                     {
                        m_api.destroyTimer(param2);
                     }
                     else
                     {
                        param1.destroyTimer(param2);
                     }
                  }
            """;

        private const string GetPlayerBody =
            """
                  public static function getPlayer(param1:*) : *
                  {
                     if(param1 is MovieClip)
                     {
                        MovieClip(param1).stop();
                     }
                     if(!isReady())
                     {
                        return null;
                     }
                     return m_api.getPlayer(param1);
                  }
            """;

        private const string GetCameraBody =
            """
                  public static function getCamera() : *
                  {
                     if(!isReady())
                     {
                        return null;
                     }
                     return m_api.getCamera();
                  }
            """;

        /// <summary>
        /// True when the stub still forwards owner-first calls straight into <c>m_api</c>,
        /// or is missing FMC's null-split / <c>getPlayer</c> / <c>getCamera</c>
        /// (see FMC "SSF2API update for 9b"; Falcon frames call <c>getCamera().shake</c>).
        /// </summary>
        public static bool NeedsPatch(string source)
        {
            if (string.IsNullOrEmpty(source))
                return false;
            if (!source.Contains("function addEventListener", StringComparison.Ordinal)
                && !source.Contains("function createTimer", StringComparison.Ordinal))
                return false;
            if (IsPatched(source))
                return false;
            if (source.Contains("m_api.addEventListener(param1", StringComparison.Ordinal)
                || source.Contains("m_api.createTimer(param1", StringComparison.Ordinal)
                || source.Contains("m_api.destroyTimer(param1", StringComparison.Ordinal)
                || source.Contains("m_api.removeEventListener(param1", StringComparison.Ordinal))
                return true;
            if (!source.Contains("param1 == null", StringComparison.Ordinal)
                && source.Contains("m_api.addEventListener", StringComparison.Ordinal))
                return true;
            if (!source.Contains("function getPlayer", StringComparison.Ordinal))
                return true;
            if (!source.Contains("function getCamera", StringComparison.Ordinal))
                return true;
            if (source.Contains("function createTimer", StringComparison.Ordinal)
                && !source.Contains("param1.createTimer", StringComparison.Ordinal))
                return true;
            return false;
        }

        public static bool IsPatched(string source)
        {
            if (string.IsNullOrEmpty(source))
                return false;
            return source.Contains("param1 == null", StringComparison.Ordinal)
                && source.Contains("m_api.addEventListener(param2", StringComparison.Ordinal)
                && source.Contains("param1.createTimer", StringComparison.Ordinal)
                && source.Contains("param1.destroyTimer", StringComparison.Ordinal)
                && source.Contains("function getPlayer", StringComparison.Ordinal)
                && source.Contains("function getCamera", StringComparison.Ordinal);
        }

        /// <summary>
        /// Cheap SWF scan: no embedded 9b API package means skip FFDec entirely.
        /// </summary>
        public static bool MayContainStub(string swfPath)
        {
            if (string.IsNullOrWhiteSpace(swfPath) || !File.Exists(swfPath))
                return false;
            return FileContainsAscii(swfPath, "ssf2api") || FileContainsAscii(swfPath, "SSF2API");
        }

        /// <summary>
        /// Rewrites the four owner-first stubs and ensures <c>getPlayer</c> / <c>getCamera</c> exist.
        /// </summary>
        public static (string Text, bool Changed) PatchSource(string source)
        {
            if (string.IsNullOrEmpty(source) || !NeedsPatch(source))
                return (source ?? "", false);

            var next = source;
            next = ReplaceFn(next, AddListenerFn, AddListenerBody);
            next = ReplaceFn(next, RemoveListenerFn, RemoveListenerBody);
            next = ReplaceFn(next, CreateTimerFn, CreateTimerBody);
            next = ReplaceFn(next, DestroyTimerFn, DestroyTimerBody);
            if (!next.Contains("function getPlayer", StringComparison.Ordinal))
                next = InsertGetPlayer(next);
            if (!next.Contains("function getCamera", StringComparison.Ordinal))
                next = InsertGetCamera(next);

            return (next, !string.Equals(source, next, StringComparison.Ordinal));
        }

        /// <summary>
        /// Export / patch / replace only the embedded stub class (never reimports the whole
        /// script tree — duplicate packs like <c>bm_taunt22#1</c> break FFDec importScript).
        /// </summary>
        public static async Task<bool> ApplyInFileAsync(
            JpexsCliService jpexs,
            string swfPath,
            CancellationToken cancellationToken = default,
            IProgress<string>? progress = null)
        {
            if (jpexs == null)
                throw new ArgumentNullException(nameof(jpexs));
            if (string.IsNullOrWhiteSpace(swfPath) || !File.Exists(swfPath))
                return false;
            if (!MayContainStub(swfPath))
                return false;

            var work = Path.Combine(Path.GetTempPath(), "ssf2mm-9b-api-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            // Hard ceiling — never leave the UI on "Checking SSF2API stub" for minutes.
            using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            budget.CancelAfter(TimeSpan.FromSeconds(12));
            var ct = budget.Token;
            try
            {
                progress?.Report("Checking 0.9b SSF2API stub…");
                foreach (var className in StubClassNames)
                {
                    ct.ThrowIfCancellationRequested();
                    var exportDir = Path.Combine(work, className.Replace('.', '_'));
                    Directory.CreateDirectory(exportDir);
                    // One class only — full -export script on a large fighter (30MB+) hangs the UI.
                    try
                    {
                        await jpexs.ExportScriptClassAsync(
                            "", swfPath, exportDir, className, ct,
                            timeout: TimeSpan.FromSeconds(8));
                    }
                    catch
                    {
                        continue;
                    }

                    var stub = FindStub(exportDir, className);
                    if (stub == null)
                        continue;

                    var text = await File.ReadAllTextAsync(stub, ct);
                    var (next, changed) = PatchSource(text);
                    if (!changed)
                        return false;

                    await File.WriteAllTextAsync(stub, next, ct);
                    var outSwf = Path.Combine(work, "patched.swf");
                    progress?.Report("Writing FMC 9b SSF2API stub…");
                    // Replace only this class — importScript on the whole export hits broken #dup packs.
                    await jpexs.ReplaceAsync(
                        "", swfPath, outSwf, className, stub, ct,
                        timeout: TimeSpan.FromSeconds(8),
                        preferOneShot: true);
                    if (!File.Exists(outSwf))
                        throw new InvalidOperationException("SSF2API stub replace produced no SWF.");
                    File.Copy(outSwf, swfPath, overwrite: true);
                    return true;
                }
                return false;
            }
            catch (Exception ex) when (ex is OperationCanceledException or TimeoutException)
            {
                progress?.Report("SSF2API stub skipped: timed out");
                return false;
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { /* ignore */ }
            }
        }

        /// <summary>
        /// Applies the FMC 9b stub to every fighter SWF under <c>expansions/character/</c>
        /// that still needs it (already-imported packs that skipped the rewrite).
        /// </summary>
        public static async Task<int> EnsureUnderCharacterExpansionsAsync(
            JpexsCliService jpexs,
            string installRoot,
            CancellationToken cancellationToken = default,
            IProgress<string>? progress = null)
        {
            if (jpexs == null)
                throw new ArgumentNullException(nameof(jpexs));
            if (string.IsNullOrWhiteSpace(installRoot) || !Directory.Exists(installRoot))
                return 0;

            var root = ShellWorkspaceService.CharacterExpansionsDirectory(installRoot);
            if (!Directory.Exists(root))
                return 0;

            var patched = 0;
            foreach (var folder in Directory.EnumerateDirectories(root))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var id = Path.GetFileName(folder);
                if (string.IsNullOrEmpty(id)
                    || id.Equals("template", StringComparison.OrdinalIgnoreCase))
                    continue;
                var fighter = Path.Combine(folder, id + ".swf");
                if (!File.Exists(fighter))
                {
                    fighter = Directory.EnumerateFiles(folder, "*.swf")
                        .FirstOrDefault(p => !Path.GetFileName(p).Equals("assets.swf", StringComparison.OrdinalIgnoreCase))
                        ?? "";
                }
                if (string.IsNullOrEmpty(fighter) || !File.Exists(fighter))
                    continue;
                progress?.Report("Checking 0.9b SSF2API stub in " + id + "…");
                try
                {
                    if (await ApplyInFileAsync(jpexs, fighter, cancellationToken, progress))
                    {
                        patched++;
                        progress?.Report("Updated embedded SSF2API stub for 0.9b: " + id);
                    }
                }
                catch (Exception ex)
                {
                    progress?.Report("SSF2API stub skip " + id + ": " + ex.Message);
                }
            }
            return patched;
        }

        public static string? FindStub(string exportDir, string? className = null)
        {
            if (string.IsNullOrWhiteSpace(exportDir) || !Directory.Exists(exportDir))
                return null;
            var files = Directory.GetFiles(exportDir, "SSF2API.as", SearchOption.AllDirectories);
            if (files.Length == 0)
                return null;

            var wantDefault = string.Equals(className, DefaultPackageClassName, StringComparison.Ordinal);
            if (wantDefault)
            {
                return files.FirstOrDefault(p =>
                {
                    var norm = p.Replace('\\', '/');
                    return !norm.Contains("/ssf2api/", StringComparison.OrdinalIgnoreCase);
                }) ?? files[0];
            }

            var exact = files.FirstOrDefault(p => p.Replace('\\', '/')
                .EndsWith("ssf2api/core/SSF2API.as", StringComparison.OrdinalIgnoreCase));
            return exact ?? files[0];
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
                // Keep overlap so matches across chunk boundaries are found.
                carry = Math.Min(needleBytes.Length - 1, span.Length);
                if (carry > 0)
                    span.Slice(span.Length - carry).CopyTo(buffer);
            }
            return false;
        }

        private static string ReplaceFn(string source, Regex pattern, string body)
        {
            var match = pattern.Match(source);
            if (!match.Success)
                return source;
            return source.Substring(0, match.Index)
                + body.TrimEnd()
                + source.Substring(match.Index + match.Length);
        }

        private static string InsertGetPlayer(string source)
        {
            var enemy = Regex.Match(
                source,
                @"public\s+static\s+function\s+getEnemy\s*\([^)]*\)\s*:\s*\*\s*\{(?:[^{}]|\{[^{}]*\})*\}",
                RegexOptions.Singleline);
            if (enemy.Success)
            {
                var at = enemy.Index + enemy.Length;
                return source.Substring(0, at) + "\r\n\r\n" + GetPlayerBody.TrimEnd() + source.Substring(at);
            }

            var close = source.LastIndexOf('}');
            if (close < 0)
                return source;
            return source.Substring(0, close) + "\r\n" + GetPlayerBody.TrimEnd() + "\r\n" + source.Substring(close);
        }

        private static string InsertGetCamera(string source)
        {
            var camBounds = Regex.Match(
                source,
                @"public\s+static\s+function\s+getCamBounds\s*\([^)]*\)\s*:\s*\w+\s*\{(?:[^{}]|\{[^{}]*\})*\}",
                RegexOptions.Singleline);
            if (camBounds.Success)
            {
                var at = camBounds.Index + camBounds.Length;
                return source.Substring(0, at) + "\r\n\r\n" + GetCameraBody.TrimEnd() + source.Substring(at);
            }

            var shake = Regex.Match(
                source,
                @"public\s+static\s+function\s+shakeCamera\s*\([^)]*\)\s*:\s*void\s*\{(?:[^{}]|\{[^{}]*\})*\}",
                RegexOptions.Singleline);
            if (shake.Success)
            {
                return source.Substring(0, shake.Index)
                    + GetCameraBody.TrimEnd() + "\r\n\r\n"
                    + source.Substring(shake.Index);
            }

            var close = source.LastIndexOf('}');
            if (close < 0)
                return source;
            return source.Substring(0, close) + "\r\n" + GetCameraBody.TrimEnd() + "\r\n" + source.Substring(close);
        }
    }
}
