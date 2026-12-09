using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Shared background monitor for SSF2 process presence, <c>alert.json</c>, and <c>now-playing.json</c>.
    /// Replaces multiple UI-thread <c>DispatcherTimer</c>s that previously called <c>Process.GetProcessesByName</c>
    /// and read files synchronously on every tick.
    /// </summary>
    public static class GamePresenceMonitor
    {
        private static readonly string[] GameProcessNames =
        {
            "Super Smash Flash 2 Beta",
            "Super Smash Flash 2",
            "SSF2",
            "adl"
        };

        private static readonly object Gate = new();
        private static CancellationTokenSource? _cts;
        private static Task? _loop;
        private static Func<string?>? _shellRootProvider;
        private static int _configureRefs;
        private static volatile bool _isGameRunning;
        private static DateTime _lastAlertWriteUtc = DateTime.MinValue;
        private static DateTime _lastNowPlayingWriteUtc = DateTime.MinValue;

        public static bool IsGameRunning => _isGameRunning;

        public static event Action<bool>? GameRunningChanged;
        public static event Action<string, string>? AlertDetected;
        public static event Action<string, string, DateTime>? NowPlayingChanged;
        public static event Action? ConfigureTick;

        public static void Start(Func<string?> shellRootProvider)
        {
            lock (Gate)
            {
                _shellRootProvider = shellRootProvider;
                if (_loop != null)
                    return;
                _cts = new CancellationTokenSource();
                var token = _cts.Token;
                _loop = Task.Run(() => LoopAsync(token), token);
            }
        }

        public static void Stop()
        {
            CancellationTokenSource? cts;
            lock (Gate)
            {
                cts = _cts;
                _cts = null;
                _loop = null;
                _shellRootProvider = null;
            }
            try { cts?.Cancel(); } catch { }
            try { cts?.Dispose(); } catch { }
        }

        public static void AddConfigureListener() => Interlocked.Increment(ref _configureRefs);

        public static void RemoveConfigureListener()
        {
            if (Interlocked.Decrement(ref _configureRefs) < 0)
                Interlocked.Exchange(ref _configureRefs, 0);
        }

        public static void ResetNowPlayingStamp() => _lastNowPlayingWriteUtc = DateTime.MinValue;

        private static bool NeedsProcessScan()
        {
            if (Volatile.Read(ref _configureRefs) > 0)
                return true;
            return SettingsService.ReadCached(s => s.OpenLogWithGame || s.SyncMusicWithGame);
        }

        private static bool ProbeGameRunning()
        {
            foreach (var name in GameProcessNames)
            {
                try
                {
                    var procs = Process.GetProcessesByName(name);
                    var any = procs.Length > 0;
                    foreach (var p in procs)
                    {
                        try { p.Dispose(); } catch { }
                    }
                    if (any)
                        return true;
                }
                catch { }
            }
            return false;
        }

        private static async Task LoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    var running = NeedsProcessScan() && ProbeGameRunning();
                    if (running != _isGameRunning)
                    {
                        _isGameRunning = running;
                        if (!running)
                            _lastNowPlayingWriteUtc = DateTime.MinValue;
                        try { GameRunningChanged?.Invoke(running); } catch { }
                    }
                    else if (!running && _isGameRunning)
                    {
                        _isGameRunning = false;
                        try { GameRunningChanged?.Invoke(false); } catch { }
                    }

                    string? shell = null;
                    try { shell = _shellRootProvider?.Invoke(); } catch { }

                    if (!string.IsNullOrWhiteSpace(shell))
                    {
                        var stateDir = ShellWorkspaceService.StateDirectory(shell);
                        CheckAlertFile(shell, stateDir);
                        if (running && SettingsService.ReadCached(s => s.SyncMusicWithGame))
                            CheckNowPlayingFile(shell, stateDir);
                    }

                    if (Volatile.Read(ref _configureRefs) > 0)
                    {
                        try { ConfigureTick?.Invoke(); } catch { }
                    }

                    var delayMs = running ? 500 : 1000;
                    await Task.Delay(delayMs, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch
                {
                    try { await Task.Delay(1000, ct).ConfigureAwait(false); } catch { break; }
                }
            }
        }

        private static void CheckAlertFile(string shell, string stateDir)
        {
            try
            {
                var path = Path.Combine(stateDir, "alert.json");
                if (!File.Exists(path))
                {
                    _lastAlertWriteUtc = DateTime.MinValue;
                    return;
                }
                var write = File.GetLastWriteTimeUtc(path);
                if (write == _lastAlertWriteUtc)
                    return;
                var raw = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(raw))
                    return;
                _lastAlertWriteUtc = write;
                AlertDetected?.Invoke(shell, raw);
            }
            catch { }
        }

        private static void CheckNowPlayingFile(string shell, string stateDir)
        {
            try
            {
                var path = Path.Combine(stateDir, "now-playing.json");
                if (!File.Exists(path))
                    return;
                var write = File.GetLastWriteTimeUtc(path);
                if (write <= _lastNowPlayingWriteUtc)
                    return;
                var raw = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(raw))
                    return;
                _lastNowPlayingWriteUtc = write;
                NowPlayingChanged?.Invoke(shell, raw, write);
            }
            catch { }
        }
    }
}
