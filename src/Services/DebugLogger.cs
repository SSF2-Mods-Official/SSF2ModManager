using System;
using System.Collections.Generic;
using System.IO;

namespace SSF2ModManager.Services
{
    public static class DebugLogger
    {
        private static readonly List<string> _entries = new();
        private static readonly string _logPath;
        private static readonly object _lock = new();
        private static int _windowCount;
        private static long _windowSecond;
        private const int MaxLinesPerSecond = 40;

        static DebugLogger()
        {
            _logPath = Path.Combine(AppPaths.AppDataDir, "debug.log");
        }

        public static IReadOnlyList<string> Entries => _entries;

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
                _entries.Add(line);
                try { File.AppendAllText(_logPath, line + Environment.NewLine); } catch { }
            }
        }

        public static void Error(string message, Exception? ex = null)
        {
            var detail = ex != null ? $" | {ex.GetType().Name}: {ex.Message}" : "";
            var line = $"[{DateTime.Now:HH:mm:ss}] ERROR: {message}{detail}";
            lock (_lock)
            {
                _entries.Add(line);
                try { File.AppendAllText(_logPath, line + Environment.NewLine); } catch { }
                if (ex?.StackTrace is { Length: > 0 } stack)
                {
                    var stackLine = $"[{DateTime.Now:HH:mm:ss}] ERROR stack: {stack.Replace("\r\n", " | ").Replace('\n', '|')}";
                    _entries.Add(stackLine);
                    try { File.AppendAllText(_logPath, stackLine + Environment.NewLine); } catch { }
                }
            }
        }

        public static void Clear()
        {
            lock (_lock)
            {
                _entries.Clear();
                try { File.WriteAllText(_logPath, ""); } catch { }
            }
        }

        public static string GetFullLog()
        {
            lock (_lock)
            {
                return string.Join(Environment.NewLine, _entries);
            }
        }
    }
}
