using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace SSF2ModManager.Services
{
    public static class DebugLogger
    {
        private readonly record struct LogOp(string? Line, bool Clear, TaskCompletionSource? FlushTcs);

        private const int MaxLinesPerSecond = 2000;
        private const int MaxInMemoryEntries = 10000;

        private static readonly List<string> _entries = new();
        private static readonly string _logPath;
        private static readonly object _lock = new();
        private static readonly Channel<LogOp> _channel = Channel.CreateUnbounded<LogOp>(
            new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });
        private static int _windowCount;
        private static long _windowSecond;

        static DebugLogger()
        {
            _logPath = Path.Combine(AppPaths.AppDataDir, "debug.log");
            _ = Task.Factory.StartNew(
                WriterLoopAsync,
                CancellationToken.None,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);
        }

        public static IReadOnlyList<string> Entries
        {
            get
            {
                lock (_lock)
                    return _entries.ToArray();
            }
        }

        public static void Log(string message)
        {
            var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
            lock (_lock)
            {
                var sec = DateTime.UtcNow.Ticks / TimeSpan.TicksPerSecond;
                if (sec != _windowSecond)
                {
                    _windowSecond = sec;
                    _windowCount = 0;
                }
                if (_windowCount >= MaxLinesPerSecond)
                    return;
                _windowCount++;
                AddEntryLocked(line);
            }
            _channel.Writer.TryWrite(new LogOp(line, Clear: false, FlushTcs: null));
        }

        public static void Error(string message, Exception? ex = null)
        {
            var detail = ex != null ? $" | {ex.GetType().Name}: {ex.Message}" : "";
            var line = $"[{DateTime.Now:HH:mm:ss}] ERROR: {message}{detail}";
            string? stackLine = null;
            if (ex?.StackTrace is { Length: > 0 } stack)
                stackLine = $"[{DateTime.Now:HH:mm:ss}] ERROR stack: {stack.Replace("\r\n", " | ").Replace('\n', '|')}";

            lock (_lock)
            {
                AddEntryLocked(line);
                if (stackLine != null)
                    AddEntryLocked(stackLine);
            }

            _channel.Writer.TryWrite(new LogOp(line, Clear: false, FlushTcs: null));
            if (stackLine != null)
                _channel.Writer.TryWrite(new LogOp(stackLine, Clear: false, FlushTcs: null));
        }

        public static void Clear()
        {
            lock (_lock)
                _entries.Clear();
            _channel.Writer.TryWrite(new LogOp(null, Clear: true, FlushTcs: null));
        }

        public static void Flush(int timeoutMs = 1000)
        {
            try
            {
                var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                if (_channel.Writer.TryWrite(new LogOp(null, Clear: false, FlushTcs: tcs)))
                    tcs.Task.Wait(timeoutMs);
            }
            catch { }
        }

        public static string GetFullLog()
        {
            lock (_lock)
                return string.Join(Environment.NewLine, _entries);
        }

        private static void AddEntryLocked(string line)
        {
            _entries.Add(line);
            if (_entries.Count > MaxInMemoryEntries + 500)
                _entries.RemoveRange(0, _entries.Count - MaxInMemoryEntries);
        }

        private static async Task WriterLoopAsync()
        {
            var reader = _channel.Reader;
            var batch = new List<string>(32);
            while (await reader.WaitToReadAsync().ConfigureAwait(false))
            {
                batch.Clear();
                var clear = false;
                List<TaskCompletionSource>? flushes = null;

                while (reader.TryRead(out var op))
                {
                    if (op.Clear)
                    {
                        batch.Clear();
                        clear = true;
                    }
                    else if (op.Line != null)
                    {
                        batch.Add(op.Line);
                    }
                    if (op.FlushTcs != null)
                    {
                        flushes ??= new List<TaskCompletionSource>();
                        flushes.Add(op.FlushTcs);
                    }
                    if (batch.Count >= 128)
                        break;
                }

                try
                {
                    if (clear)
                        File.WriteAllText(_logPath, "");
                    if (batch.Count > 0)
                        File.AppendAllLines(_logPath, batch);
                }
                catch { }

                if (flushes != null)
                {
                    foreach (var tcs in flushes)
                        tcs.TrySetResult();
                }
            }
        }
    }
}
