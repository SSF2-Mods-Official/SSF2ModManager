using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SSF2ModManager.Services
{
    public partial class JpexsCliService
    {
        private static readonly TimeSpan DefaultTimeout = TimeSpan.FromMinutes(10);
        private const int WorkerCount = 4;
        private static readonly object WorkerPoolLock = new();
        private static readonly WorkerSlot[] Workers = CreateWorkerSlots();
        private static string? _poolFfdecDir;

        private sealed class WorkerSlot
        {
            // Async-safe exclusive use (never hold Monitor across await).
            public readonly SemaphoreSlim Busy = new(1, 1);
            public Process? Process;
            public StreamWriter? In;
            public StreamReader? Out;
            public int Id;
        }

        private static WorkerSlot[] CreateWorkerSlots()
        {
            var slots = new WorkerSlot[WorkerCount];
            for (var i = 0; i < WorkerCount; i++)
                slots[i] = new WorkerSlot { Id = i };
            return slots;
        }

        public async Task RunFfdecAsync(
            string ffdecPath,
            string arguments,
            CancellationToken cancellationToken = default,
            TimeSpan? timeout = null,
            bool preferOneShot = false)
        {
            await Next2FlashSetup.EnsureAsync(cancellationToken);
            var exe = ResolveExecutableOrBundled(ffdecPath)
                ?? throw new InvalidOperationException(
                    "JPEXS FFDec was not found. Install Next2Flash so toolchain/ffdec/ffdec.jar exists, " +
                    "or set a JPEXS path in settings.");

            var ffdecDir = Path.GetDirectoryName(exe) ?? Environment.CurrentDirectory;
            var workerJar = Path.Combine(ffdecDir, "ffdec-worker.jar");
            var ffdecJar = Path.Combine(ffdecDir, "ffdec.jar");
            if (!File.Exists(ffdecJar) && exe.EndsWith(".jar", StringComparison.OrdinalIgnoreCase))
                ffdecJar = exe;

            if (!preferOneShot
                && !IsWorkerIncompatibleCommand(arguments)
                && File.Exists(workerJar)
                && File.Exists(ffdecJar))
            {
                try
                {
                    await RunViaWorkerAsync(ffdecDir, ffdecJar, workerJar, arguments, cancellationToken, timeout);
                    return;
                }
                catch (Exception ex) when (ex is not OperationCanceledException and not TimeoutException)
                {
                    DebugLogger.Log($"[JPEXS worker] fallback to one-shot: {ex.Message}");
                    // Transport failure was already handled by killing only the failing slot.
                }
            }

            await RunOneShotAsync(exe, arguments, cancellationToken, timeout);
        }

        /// <summary>
        /// FFDec v26.2.1 standard CLI verbs (<c>-export</c>, <c>-replace</c>, <c>-importScript</c>)
        /// call <c>System.exit</c> inside the worker JVM, closing stdout and causing a full second
        /// one-shot run. Route those directly to one-shot while keeping custom worker verbs
        /// (<c>-identdump</c>, <c>-identrewrite</c>, <c>-untypestance</c>) on the warm pool.
        /// </summary>
        public static bool IsWorkerIncompatibleCommand(string arguments)
        {
            if (string.IsNullOrWhiteSpace(arguments))
                return false;
            return HasCliSwitch(arguments, "-export")
                || HasCliSwitch(arguments, "-replace")
                || HasCliSwitch(arguments, "-importScript");
        }

        private static bool HasCliSwitch(string arguments, string sw)
        {
            var idx = 0;
            while (idx < arguments.Length)
            {
                var hit = arguments.IndexOf(sw, idx, StringComparison.OrdinalIgnoreCase);
                if (hit < 0)
                    return false;
                var leftOk = hit == 0 || char.IsWhiteSpace(arguments[hit - 1]);
                var end = hit + sw.Length;
                var rightOk = end == arguments.Length || char.IsWhiteSpace(arguments[end]);
                if (leftOk && rightOk)
                    return true;
                idx = end;
            }
            return false;
        }

        private async Task RunViaWorkerAsync(
            string ffdecDir,
            string ffdecJar,
            string workerJar,
            string arguments,
            CancellationToken cancellationToken,
            TimeSpan? timeout)
        {
            var slot = await AcquireWorkerSlotAsync(cancellationToken);
            try
            {
                await EnsureSlotReadyAsync(slot, ffdecDir, ffdecJar, workerJar, cancellationToken);
                var shortArgs = arguments.Length > 160 ? arguments[..160] + "�" : arguments;
                DebugLogger.Log($"[JPEXS worker#{slot.Id}] {arguments}");
                var sw = Stopwatch.StartNew();

                var deadline = DateTime.UtcNow + (timeout ?? DefaultTimeout);
                var workerIn = slot.In ?? throw new InvalidOperationException("FFDec worker stdin missing.");
                var workerOut = slot.Out ?? throw new InvalidOperationException("FFDec worker stdout missing.");
                var workerProc = slot.Process ?? throw new InvalidOperationException("FFDec worker missing.");

                await workerIn.WriteLineAsync(arguments);
                await workerIn.FlushAsync();

                // Only one ReadLineAsync may be outstanding on a StreamReader � never start
                // a second read while polling for timeout (that caused "stream in use" ? fallback).
                var readTask = workerOut.ReadLineAsync();
                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (DateTime.UtcNow > deadline)
                    {
                        KillSlot(slot);
                        throw new TimeoutException("FFDec worker timed out.");
                    }
                    if (workerProc.HasExited)
                        throw new InvalidOperationException("FFDec worker exited unexpectedly.");

                    var delayMs = Math.Max(50, (int)Math.Min(500, (deadline - DateTime.UtcNow).TotalMilliseconds));
                    var completed = await Task.WhenAny(readTask, Task.Delay(delayMs, cancellationToken));
                    if (completed != readTask)
                        continue;

                    var line = await readTask;
                    if (line == null)
                        throw new InvalidOperationException("FFDec worker closed stdout.");
                    if (line.Equals("OK", StringComparison.Ordinal))
                    {
                        sw.Stop();
                        var okMsg = $"[JPEXS worker#{slot.Id} OK {sw.Elapsed.TotalSeconds:F1}s] {shortArgs}";
                        DebugLogger.Log(okMsg);
                        Console.WriteLine("  " + okMsg);
                        return;
                    }
                    if (line.StartsWith("ERR ", StringComparison.Ordinal))
                        throw new FfdecWorkerCommandException("FFDec worker: " + line[4..]);
                    // Ignore unexpected chatter (READY already consumed at start).
                    DebugLogger.Log($"[JPEXS worker#{slot.Id}] {line}");
                    readTask = workerOut.ReadLineAsync();
                }
            }
            catch (OperationCanceledException)
            {
                KillSlot(slot);
                throw;
            }
            catch (FfdecWorkerCommandException)
            {
                // The worker answered with ERR; it is healthy, keep the process.
                throw;
            }
            catch
            {
                KillSlot(slot);
                throw;
            }
            finally
            {
                slot.Busy.Release();
                PoolGate.Release();
            }
        }

        private sealed class FfdecWorkerCommandException : InvalidOperationException
        {
            public FfdecWorkerCommandException(string message) : base(message) { }
        }

        private static readonly SemaphoreSlim PoolGate = new(WorkerCount, WorkerCount);

        private static async Task<WorkerSlot> AcquireWorkerSlotAsync(CancellationToken cancellationToken)
        {
            // PoolGate counts free slots, so a free slot always exists once it is acquired.
            await PoolGate.WaitAsync(cancellationToken);
            foreach (var slot in Workers)
            {
                if (slot.Busy.Wait(0))
                    return slot;
            }
            PoolGate.Release();
            throw new InvalidOperationException("FFDec worker pool bookkeeping error.");
        }

        private static async Task EnsureSlotReadyAsync(
            WorkerSlot slot,
            string ffdecDir,
            string ffdecJar,
            string workerJar,
            CancellationToken cancellationToken)
        {
            lock (WorkerPoolLock)
            {
                if (!string.Equals(_poolFfdecDir, ffdecDir, StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var s in Workers)
                        KillSlot(s);
                    _poolFfdecDir = ffdecDir;
                }
            }

            if (slot.Process != null && !slot.Process.HasExited && slot.In != null && slot.Out != null)
                return;

            await StartSlotAsync(slot, ffdecDir, ffdecJar, workerJar, cancellationToken);
        }

        private static async Task StartSlotAsync(
            WorkerSlot slot,
            string ffdecDir,
            string ffdecJar,
            string workerJar,
            CancellationToken cancellationToken)
        {
            KillSlot(slot);

            var psi = Next2FlashSetup.CreateRaw("ffdec -- --worker", redirectInput: true);

            var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
            if (!process.Start())
                throw new InvalidOperationException("Failed to start FFDec worker.");

            slot.Process = process;
            slot.In = new StreamWriter(process.StandardInput.BaseStream, new UTF8Encoding(false))
            {
                AutoFlush = true
            };
            slot.Out = new StreamReader(process.StandardOutput.BaseStream, Encoding.UTF8);

            var slotId = slot.Id;
            _ = Task.Run(async () =>
            {
                try
                {
                    while (!process.HasExited)
                    {
                        var err = await process.StandardError.ReadLineAsync();
                        if (err == null) break;
                        if (!string.IsNullOrWhiteSpace(err))
                            DebugLogger.Log($"[JPEXS worker#{slotId} stderr] {err}");
                    }
                }
                catch { /* ignore */ }
            }, CancellationToken.None);

            string? ready;
            using (var readyCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                readyCts.CancelAfter(TimeSpan.FromSeconds(30));
                var readyTask = slot.Out.ReadLineAsync();
                var winner = await Task.WhenAny(readyTask, Task.Delay(Timeout.Infinite, readyCts.Token));
                if (winner != readyTask)
                {
                    KillSlot(slot);
                    cancellationToken.ThrowIfCancellationRequested();
                    throw new TimeoutException("FFDec worker did not become ready in 30s.");
                }
                ready = await readyTask;
            }
            cancellationToken.ThrowIfCancellationRequested();
            if (!string.Equals(ready, "READY", StringComparison.Ordinal))
            {
                KillSlot(slot);
                throw new InvalidOperationException(
                    "FFDec worker did not send READY (got: " + (ready ?? "<null>") + ").");
            }
            DebugLogger.Log($"[JPEXS worker#{slot.Id}] READY");
        }

        private static void KillSlot(WorkerSlot slot)
        {
            try { slot.In?.Dispose(); } catch { /* ignore */ }
            try { slot.Out?.Dispose(); } catch { /* ignore */ }
            slot.In = null;
            slot.Out = null;
            if (slot.Process != null)
            {
                try
                {
                    if (!slot.Process.HasExited)
                        slot.Process.Kill(entireProcessTree: true);
                }
                catch { /* ignore */ }
                try { slot.Process.Dispose(); } catch { /* ignore */ }
                slot.Process = null;
            }
        }

        public static void ShutdownWorkers() => KillWorker();

        private static void KillWorker()
        {
            lock (WorkerPoolLock)
            {
                foreach (var slot in Workers)
                    KillSlot(slot);
                _poolFfdecDir = null;
            }
        }

        private async Task RunOneShotAsync(
            string exe,
            string arguments,
            CancellationToken cancellationToken,
            TimeSpan? timeout)
        {
            _ = exe;
            SplitSsf2mmJvmProps(arguments, out _, out var ffdecArgs);
            var psi = Next2FlashSetup.CreateRaw("ffdec -- " + ffdecArgs, redirectInput: false);
            DebugLogger.Log($"[JPEXS] n2f {psi.Arguments}");

            using var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
            var stdout = new StringBuilder();
            var stderr = new StringBuilder();

            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data != null) stdout.AppendLine(e.Data);
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data != null) stderr.AppendLine(e.Data);
            };

            if (!process.Start())
                throw new InvalidOperationException("Failed to start FFDec process.");

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            using var timeoutCts = new CancellationTokenSource(timeout ?? DefaultTimeout);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

            try
            {
                await process.WaitForExitAsync(linked.Token);
            }
            catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested)
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                throw new TimeoutException("FFDec timed out.");
            }
            catch (OperationCanceledException)
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                throw;
            }

            var output = stdout.ToString();
            var errors = stderr.ToString();
            if (!string.IsNullOrWhiteSpace(output))
                DebugLogger.Log($"[JPEXS stdout] {output.Trim()}");
            if (!string.IsNullOrWhiteSpace(errors))
                DebugLogger.Log($"[JPEXS stderr] {errors.Trim()}");

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"FFDec exited with code {process.ExitCode}.{(string.IsNullOrWhiteSpace(errors) ? "" : "\n" + errors.Trim())}");
            }
        }

        private static void SplitSsf2mmJvmProps(string arguments, out string jvmProps, out string ffdecArgs)
        {
            jvmProps = "";
            ffdecArgs = arguments ?? "";
            if (string.IsNullOrWhiteSpace(arguments))
                return;
            var props = new List<string>();
            var rest = new List<string>();
            foreach (var token in SplitUnquotedArgs(arguments))
            {
                if (token.StartsWith("-Dssf2mm.", StringComparison.Ordinal))
                    props.Add(token);
                else
                    rest.Add(token);
            }
            jvmProps = string.Join(" ", props);
            ffdecArgs = string.Join(" ", rest.Select(QuoteIfNeeded));
        }

        private static IEnumerable<string> SplitUnquotedArgs(string arguments)
        {
            var cur = new StringBuilder();
            var inQuote = false;
            foreach (var c in arguments)
            {
                if (c == '"')
                {
                    inQuote = !inQuote;
                    continue;
                }
                if (!inQuote && char.IsWhiteSpace(c))
                {
                    if (cur.Length > 0)
                    {
                        yield return cur.ToString();
                        cur.Clear();
                    }
                    continue;
                }
                cur.Append(c);
            }
            if (cur.Length > 0)
                yield return cur.ToString();
        }

        private static string QuoteIfNeeded(string token) =>
            token.IndexOfAny(new[] { ' ', '\t' }) >= 0 ? "\"" + token + "\"" : token;
    }
}
