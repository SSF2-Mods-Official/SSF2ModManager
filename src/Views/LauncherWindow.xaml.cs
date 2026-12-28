using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Models;
using SSF2ModManager.Services;
using MessageBox = System.Windows.MessageBox;
using Button = System.Windows.Controls.Button;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Cursors = System.Windows.Input.Cursors;
using WpfRectangle = System.Windows.Shapes.Rectangle;

namespace SSF2ModManager.Views
{
    public partial class LauncherWindow : Window
    {
        private readonly SettingsService _settings = new();
        private static ThemeManager? _themes;
        public static ThemeManager Themes => _themes ??= new ThemeManager();

        internal static void DisposeThemes()
        {
            try { _themes?.Dispose(); } catch { }
            _themes = null;
        }
        private bool _busy;
        private bool _workLock;
        private static LauncherLogWindow? _logWindow;
        private string? _lastAlertStamp;
        private bool _sawGame;
        private bool _logOpenedByFollow;
        private bool _debugSessionActive;
        private bool _debugSawGame;
        private readonly List<Window> _hostedWindows = new();
        private readonly List<Crumb> _crumbs = new();
        private MakeModsWindow? _makeMods;
        private UIElement? _makeModsPage;
        private string? _makeModsShell;
        private ManageModsWindow? _manageMods;
        private DownloadModsPage? _downloadMods;
        private string? _downloadModsShell;
        private string? _installFolderPath;
        private readonly AppMusicPlayerService _miniPlayer = new();
        private readonly MusicLibraryCacheService _musicCacheSvc = new();
        private MusicLibraryCache? _musicCache;
        private bool _launcherSeekDragging;
        private DateTime _suppressLauncherProgressUntilUtc = DateTime.MinValue;
        private DateTime _lastLauncherSeekUtc = DateTime.MinValue;
        private DateTime _lastLauncherProgressUiUtc = DateTime.MinValue;
        private DateTime _lastLauncherVisualizerUiUtc = DateTime.MinValue;
        private bool _launcherSongComboQuiet;
        private bool _musicSyncMuted;
        private bool _musicSyncWasPlaying;
        private bool _musicSyncPushed;
        private int _musicSyncHoldTicks;
        private string? _musicSyncSentId;
        private DateTime _musicSyncCommandUtc = DateTime.MinValue;
        private DateTime _musicSyncLaunchUtc = DateTime.MinValue;
        private DispatcherTimer? _marqueeTimer;
        private double _marqueeOffset;
        private string _marqueeText = "";
        private int _marqueeHoldFrames;
        private bool _marqueeNeedsScroll;
        private int _prefetchGen;
        private Brush? _vizMiniBrush;
        private Brush? _vizRailBrush;
        private object? _lastHoverSource;
        private string _bannerKey = "";
        private int _bannerGen;
        private bool _hasVideoBackground;
        private bool _bannerDriftActive;

        public LauncherWindow()
        {
            InitializeComponent();
            WineEnvironment.ApplyWineIconFallbacks(this);
            ShellDirectLaunchService.GameStarting += PauseMusicForLaunch;
            EventManager.RegisterClassHandler(typeof(FrameworkElement), FrameworkElement.ToolTipOpeningEvent,
                new ToolTipEventHandler((_, e) => e.Handled = true));
            RefreshBuildChannelUi();
            DebugLogger.Log($"[build] channel={BuildChannelService.GetBranch()}");
            var theme = _settings.GetTheme();
            if (!string.IsNullOrWhiteSpace(theme))
                Themes.ApplyTheme(theme);
            Themes.ThemeApplied += OnThemeApplied;
            FitSsf2ClientSize();
            LoadInstallFolder();
            SettingsService.SettingChanged += OnSettingsChanged;
            StartSidebarClock();
            RefreshPlayLabel();
            Activated += (_, _) => RefreshPlayLabel();
            StateChanged += (_, _) => UpdateAnimationActivity();
            SetStatus("");
            _lastActivityUtc = DateTime.UtcNow;
            _idleTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _idleTimer.Tick += (_, _) =>
            {
                if (_logoBounce || HomeTiles.Visibility != Visibility.Visible)
                    return;
                if (DateTime.UtcNow - _lastActivityUtc >= TimeSpan.FromMinutes(5))
                    StartLogoBounce();
            };
            _idleTimer.Start();
            ContentRendered += OnFirstRender;
            _miniPlayer.TrackChanged += (_, _) =>
            {
                void Apply()
                {
                    UpdateLauncherMiniPlayer();
                    if (_miniQueueReady)
                        RememberMiniSong();
                    _ = PrefetchNeighborPreviewsAsync();
                }
                if (Dispatcher.CheckAccess()) Apply();
                else Dispatcher.BeginInvoke(Apply);
            };
            _miniPlayer.PlaybackStateChanged += (_, _) =>
            {
                if (Dispatcher.CheckAccess()) UpdateLauncherMiniPlayer();
                else Dispatcher.BeginInvoke(UpdateLauncherMiniPlayer);
            };
            _miniPlayer.PositionChanged += (_, _) =>
            {
                var now = DateTime.UtcNow;
                if ((now - _lastLauncherProgressUiUtc).TotalMilliseconds < 100)
                    return;
                _lastLauncherProgressUiUtc = now;
                if (Dispatcher.CheckAccess()) UpdateLauncherMiniProgress();
                else Dispatcher.BeginInvoke(UpdateLauncherMiniProgress);
            };
            _miniPlayer.VisualizerUpdated += (_, _) =>
            {
                var now = DateTime.UtcNow;
                if ((now - _lastLauncherVisualizerUiUtc).TotalMilliseconds < 33)
                    return;
                _lastLauncherVisualizerUiUtc = now;
                if (Dispatcher.CheckAccess()) UpdateLauncherMiniVisualizer();
                else Dispatcher.BeginInvoke(UpdateLauncherMiniVisualizer);
            };
            _miniPlayer.EnsurePlayableAsync = EnsureMiniPreviewAsync;
            var savedVolume = _settings.GetMiniPlayerVolume();
            if (SldLauncherMiniVolume != null)
                SldLauncherMiniVolume.Value = savedVolume;
            _miniPlayer.Volume = savedVolume;
            _previewBase = LauncherMusicUi.PreviewIdleText(AppInfo.ProductName, AppInfo.DisplayVersion);
            if (TxtStatus != null)
                TxtStatus.Text = _previewBase;
            MouseLeave += (_, _) =>
            {
                _lastHoverSource = null;
                if (!_logoBounce)
                    ShowPreviewIdle();
            };
            UpdateLauncherMiniPlayer();
            Closing += (_, e) =>
            {
                if (_busy || _workLock)
                    e.Cancel = true;
            };
            Closed += (_, _) =>
            {
                SettingsService.SettingChanged -= OnSettingsChanged;
                Themes.ThemeApplied -= OnThemeApplied;
                StopPresenceMonitor();
                _bannerTimer?.Stop(); _bannerTimer = null;
                _gifTimer?.Stop(); _gifTimer = null;
                _clockTimer?.Stop(); _clockTimer = null;
                _idleTimer?.Stop(); _idleTimer = null;
                _marqueeTimer?.Stop(); _marqueeTimer = null;
                StopLogoBounce(false);
                try { _logWindow?.Close(); } catch { }
                try { _makeMods?.OnLeaveHosted(); _makeMods?.Close(); _makeMods = null; _makeModsPage = null; } catch { }
                try { ReleaseHosted(); } catch { }
                try { RememberMiniSong(); } catch { }
                try { _miniPlayer.Dispose(); } catch { }
                App.RequestFullExit();
            };
        }

        private void OnThemeApplied()
        {
            _vizMiniBrush = null;
            _vizRailBrush = null;
        }

        private void OnFirstRender(object? sender, EventArgs e)
        {
            ContentRendered -= OnFirstRender;
            _ = Task.Run(() => { try { ManagerTemp.Sweep(); } catch { } });
            StartPresenceMonitor();
            _ = WarmMiniPlayerAsync();
            _ = WarmPaletteCacheAsync();
            _ = Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, WarmMakeModsOnIdle);
            _ = OfferProductUpdatesAsync(reportCurrent: false);
            _ = OfferInstalledModUpdatesAsync(reportCurrent: false);
            StartBackgroundBuildUpdatePoll();
        }

        /// <summary>Seed the song combo as soon as the Shell path is known — don't wait for Play.</summary>
        private async Task WarmMiniPlayerAsync()
        {
            try
            {
                await EnsureMiniQueueAsync();
                UpdateLauncherMiniPlayer();
            }
            catch
            {
                /* Shell may not be ready yet */
            }
        }

        private async Task WarmPaletteCacheAsync()
        {
            var shell = ShellWorkspaceService.FindShellFolder();
            if (shell == null || PaletteCacheWarmService.IsDone(shell) || ShellConfigureLaunchService.IsGameRunning())
                return;
            LockForWork(true, "Caching costumes…");
            try
            {
                await PaletteCacheWarmService.WarmAsync(shell, null, new Progress<string>(s =>
                {
                    if (TxtBusy != null)
                        TxtBusy.Text = s;
                }), default);
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[palette-cache] " + ex.Message);
            }
            finally
            {
                LockForWork(false, "");
            }
        }

        private Task OfferProductUpdatesAsync(bool reportCurrent)
        {
            if (_busy)
                return Task.CompletedTask;
            // Unified updater: hand off to Check for Updates.exe (individual-file public HTTPS updater)
            var updaterExe = Path.Combine(AppContext.BaseDirectory, "Check for Updates.exe");
            if (!File.Exists(updaterExe))
                updaterExe = Path.Combine(InstallRoot, "Check for Updates.exe");
            if (File.Exists(updaterExe))
            {
                try
                {
                    var psi = new ProcessStartInfo(updaterExe)
                    {
                        WorkingDirectory = Path.GetDirectoryName(updaterExe) ?? InstallRoot,
                        UseShellExecute = true
                    };
                    if (!reportCurrent)
                        psi.Arguments = "--if-available";
                    Process.Start(psi);
                }
                catch (Exception ex)
                {
                    if (reportCurrent)
                        MessageBox.Show(this, "Could not launch Check for Updates.exe:\n" + ex.Message,
                            "Updates", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                return Task.CompletedTask;
            }
            if (reportCurrent)
                MessageBox.Show(this,
                    "Check for Updates.exe was not found in the Mod Manager folder.",
                    "Updates", MessageBoxButton.OK, MessageBoxImage.Information);
            return Task.CompletedTask;
        }

        public async Task CheckUpdatesAsync()
        {
            await OfferProductUpdatesAsync(reportCurrent: true);
            await OfferInstalledModUpdatesAsync(reportCurrent: true);
        }

        private System.Windows.Threading.DispatcherTimer? _buildUpdateTimer;
        private string? _buildUpdateEtag;
        private string? _buildUpdateBranch;
        private string? _notifiedBuildSha;
        private bool _buildUpdatePollRunning;

        public void RefreshBuildChannelUi()
        {
            var isExp = BuildChannelService.IsExperimental();
            TxtVersion.Text = isExp ? $"{AppInfo.DisplayVersion} (Exp)" : AppInfo.DisplayVersion;
            var branch = BuildChannelService.GetBranch();
            var buildNum = ReadLocalBuildNumber(AppContext.BaseDirectory);
            if (buildNum > 0)
            {
                TxtBuildNumber.Text = $"Build {buildNum}";
                TxtBuildNumber.ToolTip = $"Build {buildNum} ({(isExp ? "Experimental" : "Stable")})";
                TxtBuildNumber.Visibility = Visibility.Visible;
            }
            else
            {
                TxtBuildNumber.Text = "";
                TxtBuildNumber.Visibility = Visibility.Collapsed;
            }
            if (!string.Equals(_buildUpdateBranch, branch, StringComparison.OrdinalIgnoreCase))
            {
                _buildUpdateBranch = branch;
                _buildUpdateEtag = null;
                _notifiedBuildSha = null;
            }
        }

        private static int ReadLocalBuildNumber(string root)
        {
            try
            {
                var nf = Path.Combine(root, ".ssf2-build-number");
                if (File.Exists(nf) && int.TryParse(File.ReadAllText(nf).Trim(), out var n) && n > 0)
                    return n;
            }
            catch { }
            return AppInfo.BuildNumber;
        }

        private void StartBackgroundBuildUpdatePoll()
        {
            if (_buildUpdateTimer != null)
                return;
            _buildUpdateTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMinutes(30)
            };
            _buildUpdateTimer.Tick += async (_, _) => await PollForLiveBuildUpdateAsync();
            _buildUpdateTimer.Start();
        }

        private static string ReadLocalBuildSha(string root)
        {
            try
            {
                var vf = Path.Combine(root, ".ssf2-build-version");
                if (File.Exists(vf))
                {
                    var sha = File.ReadAllText(vf).Trim();
                    if (sha.Length >= 7) return sha;
                }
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

        private static bool IsRepoMetaOnlyPath(string rel)
        {
            var norm = rel.Replace('\\', '/').TrimStart('/');
            return norm.StartsWith(".git/", StringComparison.OrdinalIgnoreCase)
                || norm.StartsWith(".github/", StringComparison.OrdinalIgnoreCase)
                || norm.Equals(".gitignore", StringComparison.OrdinalIgnoreCase)
                || norm.Equals("LICENSE", StringComparison.OrdinalIgnoreCase)
                || norm.EndsWith(".md", StringComparison.OrdinalIgnoreCase);
        }

        private async Task PollForLiveBuildUpdateAsync()
        {
            if (_buildUpdatePollRunning || _busy)
                return;
            try
            {
                // Don't interrupt while the user is actively playing SSF2.
                if (Process.GetProcessesByName("SSF2").Length > 0)
                    return;

                var root = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                var localSha = ReadLocalBuildSha(root);
                if (string.IsNullOrWhiteSpace(localSha))
                {
                    localSha = ReadLocalBuildSha(InstallRoot);
                    if (!string.IsNullOrWhiteSpace(localSha))
                        root = InstallRoot;
                }
                if (string.IsNullOrWhiteSpace(localSha))
                    return;

                var branch = BuildChannelService.GetBranch(root);
                if (!string.Equals(_buildUpdateBranch, branch, StringComparison.OrdinalIgnoreCase))
                {
                    _buildUpdateBranch = branch;
                    _buildUpdateEtag = null;
                    _notifiedBuildSha = null;
                }

                _buildUpdatePollRunning = true;
                using var req = new System.Net.Http.HttpRequestMessage(
                    System.Net.Http.HttpMethod.Get,
                    $"https://api.github.com/repos/SSF2-Mods-Official/SSF2-Mod-Manager-Build/commits/{branch}");
                req.Headers.UserAgent.ParseAdd(AppInfo.UserAgent);
                req.Headers.Accept.ParseAdd("application/vnd.github+json");
                if (!string.IsNullOrWhiteSpace(_buildUpdateEtag)
                    && System.Net.Http.Headers.EntityTagHeaderValue.TryParse(_buildUpdateEtag, out var etagVal))
                {
                    req.Headers.IfNoneMatch.Add(etagVal);
                }

                using var resp = await SharedHttp.Client.SendAsync(req).ConfigureAwait(false);
                if (resp.StatusCode == System.Net.HttpStatusCode.NotModified || !resp.IsSuccessStatusCode)
                    return;
                if (resp.Headers.ETag != null)
                    _buildUpdateEtag = resp.Headers.ETag.ToString();

                var doc = JObject.Parse(await resp.Content.ReadAsStringAsync().ConfigureAwait(false));
                var remoteSha = doc["sha"]?.ToString()?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(remoteSha)
                    || remoteSha.StartsWith(localSha, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(remoteSha, _notifiedBuildSha, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                // Ignore repo/docs-only pushes (.github/, *.md, LICENSE).
                using var cmpReq = new System.Net.Http.HttpRequestMessage(
                    System.Net.Http.HttpMethod.Get,
                    $"https://api.github.com/repos/SSF2-Mods-Official/SSF2-Mod-Manager-Build/compare/{localSha}...{remoteSha}");
                cmpReq.Headers.UserAgent.ParseAdd(AppInfo.UserAgent);
                cmpReq.Headers.Accept.ParseAdd("application/vnd.github+json");
                using var cmpResp = await SharedHttp.Client.SendAsync(cmpReq).ConfigureAwait(false);
                if (cmpResp.IsSuccessStatusCode)
                {
                    var cmpDoc = JObject.Parse(await cmpResp.Content.ReadAsStringAsync().ConfigureAwait(false));
                    if (cmpDoc["files"] is JArray files && files.Count > 0)
                    {
                        var hasBuildFile = files.Any(f =>
                        {
                            var fn = f["filename"]?.ToString() ?? "";
                            return !string.IsNullOrWhiteSpace(fn) && !IsRepoMetaOnlyPath(fn);
                        });
                        if (!hasBuildFile)
                        {
                            _notifiedBuildSha = remoteSha;
                            return;
                        }
                    }
                }

                _notifiedBuildSha = remoteSha;
                var headline = (doc["commit"]?["message"]?.ToString() ?? "")
                    .Replace("\r\n", "\n").Split('\n')[0].Trim();
                var shortSha = remoteSha.Length >= 7 ? remoteSha.Substring(0, 7) : remoteSha;

                var channelTag = string.Equals(branch, BuildChannelService.ExperimentalBranch, StringComparison.OrdinalIgnoreCase)
                    ? " (Experimental)"
                    : "";
                await Dispatcher.InvokeAsync(async () =>
                {
                    if (_busy || Process.GetProcessesByName("SSF2").Length > 0)
                        return;
                    var msg = string.IsNullOrWhiteSpace(headline)
                        ? $"A new SSF2 Beta Mod Manager{channelTag} update ({shortSha}) is available!\n\nLaunch Check for Updates now?"
                        : $"A new SSF2 Beta Mod Manager{channelTag} update ({shortSha}) is available:\n\n{headline}\n\nLaunch Check for Updates now?";
                    var ask = MessageBox.Show(this, msg, "Update Available", MessageBoxButton.YesNo, MessageBoxImage.Information);
                    if (ask == MessageBoxResult.Yes)
                        await OfferProductUpdatesAsync(reportCurrent: true);
                });
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[build-poll] " + ex.Message);
            }
            finally
            {
                _buildUpdatePollRunning = false;
            }
        }

        /// <summary>
        /// Notify (and optionally apply) when installed GameBanana mods have a newer file.
        /// In-place SWF overwrite for kept ids — not a full soft-install.
        /// Log: <c>[gbinstalls] update offer n= auto=</c>
        /// </summary>
        private async Task OfferInstalledModUpdatesAsync(bool reportCurrent)
        {
            try
            {
                var shell = ShellWorkspaceService.FindShellFolder();
                if (string.IsNullOrWhiteSpace(shell))
                    return;
                using var api = new GameBananaApiClient();
                var hits = await GameBananaInstallUpdates.FindAsync(shell, api);
                if (hits.Count == 0)
                {
                    if (reportCurrent)
                        SetStatus("Mods up to date", "No newer GameBanana files for installed mods.");
                    return;
                }

                var auto = _settings.GetAutoUpdateInstalledMods();
                DebugLogger.Log($"[gbinstalls] update offer n={hits.Count} auto={(auto ? 1 : 0)}");
                var lines = hits.Select(h =>
                    "• " + h.Name + (string.IsNullOrWhiteSpace(h.LatestFileName) ? "" : " — " + h.LatestFileName));
                var body = string.Join("\n", lines);
                if (!auto)
                {
                    var ask = MessageBox.Show(
                        "These installed mods have a newer file on GameBanana:\n\n" + body
                        + "\n\nUpdate the SWFs you kept (assets and names stay as they are)?\n"
                        + "(Settings → Auto-update installed GameBanana mods skips this prompt.)",
                        "Mod updates",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Information);
                    if (ask != MessageBoxResult.Yes)
                        return;
                }

                await ApplyInPlaceModUpdatesAsync(shell, hits);
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[gbinstalls] update offer failed " + ex.Message);
                if (reportCurrent)
                    MessageBox.Show("Could not check mod updates: " + ex.Message, "Mod updates",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async Task ApplyInPlaceModUpdatesAsync(string shell, List<GameBananaInstallUpdate> hits)
        {
            LockForWork(true, "Updating mods…");
            _downloadCancel = new System.Threading.CancellationTokenSource();
            BtnBusyCancel.IsEnabled = true;
            BtnBusyCancel.Visibility = Visibility.Visible;
            var updated = 0;
            var failed = new List<string>();
            try
            {
                for (var i = 0; i < hits.Count; i++)
                {
                    var hit = hits[i];
                    LockForWork(true, $"Updating {i + 1}/{hits.Count}: {hit.Name}…");
                    try
                    {
                        var prepared = await PrepareOneClickPackageAsync(
                            hit.OneClickUrl, hit.Name, null, shell, _downloadCancel.Token,
                            progressLabel: $" ({i + 1}/{hits.Count})");
                        if (prepared == null)
                        {
                            failed.Add(hit.Name + ": skipped");
                            continue;
                        }
                        if (hit.ModId == AlternateVoicesPlus.GameBananaModId)
                        {
                            var receipt = prepared.Value.Job.Receipt;
                            foreach (var item in receipt.Items)
                                item.Selected = true;
                            var installed = await OneClickReceive.InstallAsync(
                                shell, receipt, receipt.Items,
                                new Progress<string>(s => TxtBusy.Text = s),
                                _downloadCancel.Token,
                                modName: hit.Name,
                                gameBananaModId: hit.ModId);
                            var keptItems = installed
                                .Select(x => (x.Kind, (x.Id ?? "").Trim()))
                                .Where(x => x.Item2.Length > 0)
                                .ToList();
                            GameBananaInstalls.RecordKept(
                                shell, hit.ModId, hit.Name,
                                new[] { (hit.LatestFileId, (IReadOnlyList<(OneClickKind Kind, string Id)>)keptItems) });
                            updated += installed.Count;
                        }
                        else
                        {
                            var kept = hit.KeptItems.Count > 0
                                ? hit.KeptItems
                                : GameBananaInstalls.KeptItems(shell, hit.ModId);
                            var result = await OneClickReceive.ApplyInPlaceUpdateAsync(
                                shell, prepared.Value.Job.Receipt, hit.ModId, hit.LatestFileId, hit.Name,
                                kept, new Progress<string>(s => TxtBusy.Text = s), _downloadCancel.Token);
                            updated += result.Updated.Count;
                        }
                        prepared.Value.Job.Receipt.Cleanup();
                        if (!string.IsNullOrWhiteSpace(prepared.Value.DownloadPath))
                        {
                            try { Directory.Delete(Path.GetDirectoryName(prepared.Value.DownloadPath)!, true); }
                            catch { /* temp */ }
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        DebugLogger.Error("In-place update failed for " + hit.Name, ex);
                        failed.Add(hit.Name + ": " + ex.Message);
                    }
                }
            }
            finally
            {
                BtnBusyCancel.Visibility = Visibility.Collapsed;
                LockForWork(false, "");
            }

            (PageContent.Content as DownloadModsPage)?.RefreshInstalled();
            SetStatus("Mod updates", updated > 0 ? $"Updated {updated} item(s)" : "No SWFs updated");
            var msg = updated > 0
                ? $"Updated {updated} kept character/stage/song SWF(s). CSS and stage previews were left as they are."
                : "Nothing was updated in place.";
            if (failed.Count > 0)
                msg += "\n\nSome failed:\n" + string.Join("\n", failed.Take(6));
            MessageBox.Show(msg, "Mod updates", MessageBoxButton.OK,
                failed.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
        }

        /// <summary>Rewrite gamebanana-installs.json to only what Keep left on disk.</summary>
        private static void CommitKeptGameBananaRecords(
            string shell, IReadOnlyList<OneClickReceiveWindow.PackageChoice> choices)
        {
            foreach (var group in choices.GroupBy(c => c.Job.GameBananaModId).Where(g => g.Key > 0))
            {
                var name = group.Select(c => c.Job.ModName).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n));
                var files = group.Select(c =>
                {
                    var items = c.Chosen
                        .Where(i => i.Selected)
                        .Select(i => (i.Kind, (i.InstalledId ?? i.Id ?? "").Trim()))
                        .Where(t => t.Item2.Length > 0)
                        .ToList();
                    return (c.Job.GameBananaFileId, (IReadOnlyList<(OneClickKind Kind, string Id)>)items);
                }).ToList();
                GameBananaInstalls.RecordKept(shell, group.Key, name, files);
            }
        }

        private bool AskVanilla(string question) =>
            MessageBox.Show(question, "SSF2 Beta 1.4.0.1", MessageBoxButton.YesNo, MessageBoxImage.Warning)
            == MessageBoxResult.Yes;

        private void BtnJpexs_Click(object sender, RoutedEventArgs e)
        {
            var dir = AppPaths.FfdecDirectory;
            var jar = dir == null ? null : Path.Combine(dir, "ffdec.jar");
            var java = AppPaths.JreJavaExe;
            if (string.IsNullOrWhiteSpace(jar) || !File.Exists(jar) || string.IsNullOrWhiteSpace(java))
            {
                MessageBox.Show("JPEXS was not found. Download Next2Flash from Setup.", "JPEXS",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var javaw = Path.Combine(Path.GetDirectoryName(java)!, "javaw.exe");
            if (File.Exists(javaw))
                java = javaw;
            var psi = new ProcessStartInfo
            {
                FileName = java,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
            };
            psi.ArgumentList.Add("-jar");
            psi.ArgumentList.Add(jar);
            Process.Start(psi);
        }

        private void StartPresenceMonitor()
        {
            GamePresenceMonitor.AlertDetected -= OnPresenceAlert;
            GamePresenceMonitor.AlertDetected += OnPresenceAlert;
            GamePresenceMonitor.NowPlayingChanged -= OnPresenceNowPlaying;
            GamePresenceMonitor.NowPlayingChanged += OnPresenceNowPlaying;
            GamePresenceMonitor.GameRunningChanged -= OnPresenceGameRunning;
            GamePresenceMonitor.GameRunningChanged += OnPresenceGameRunning;
            GamePresenceMonitor.Start(() => ResolveShellRoot());
        }

        private void StopPresenceMonitor()
        {
            GamePresenceMonitor.AlertDetected -= OnPresenceAlert;
            GamePresenceMonitor.NowPlayingChanged -= OnPresenceNowPlaying;
            GamePresenceMonitor.GameRunningChanged -= OnPresenceGameRunning;
            GamePresenceMonitor.Stop();
        }

        private void OnPresenceAlert(string shell, string raw) =>
            Dispatcher.BeginInvoke(() => HandleGameAlert(shell, raw));

        private void OnPresenceNowPlaying(string shell, string raw, DateTime writeUtc) =>
            Dispatcher.BeginInvoke(() => HandleNowPlayingUpdate(shell, raw, writeUtc));

        private void OnPresenceGameRunning(bool running) =>
            Dispatcher.BeginInvoke(() =>
            {
                HandleGameRunningChanged(running);
                if (!running)
                    EndMusicSync();
                else if (_settings.GetSyncMusicWithGame())
                    BeginMusicSyncMuted();
            });

        private void HandleGameAlert(string shell, string raw)
        {
            try
            {
                JObject? obj;
                try
                {
                    obj = JObject.Parse(raw);
                }
                catch
                {
                    return;
                }
                var type = (string?)obj["type"];
                if (!string.Equals(type, "uncaught", StringComparison.OrdinalIgnoreCase))
                    return;
                var stamp = (string?)obj["stamp"] ?? raw;
                if (stamp == _lastAlertStamp)
                    return;
                _lastAlertStamp = stamp;
                var path = Path.Combine(ShellWorkspaceService.StateDirectory(shell), "alert.json");
                try { File.Delete(path); } catch { }
                BringToFront();
                var msg = (string?)obj["message"] ?? "";
                var meaning = (string?)obj["meaning"] ?? "";
                var errorId = (string?)obj["errorId"] ?? "";
                var logPath = (string?)obj["logPath"] ?? "";
                if (string.IsNullOrWhiteSpace(logPath) && !string.IsNullOrWhiteSpace(shell))
                    logPath = ShellWorkspaceService.GameLogPath(shell);
                OpenLogWindow(ssf2ErrorsOnly: true);
                ShowUncaughtErrorNotify(msg, meaning, errorId, logPath);
                if (!string.IsNullOrWhiteSpace(msg))
                    SetStatus("Game uncaught error", msg.Length > 120 ? msg[..120] + "…" : msg);
            }
            catch
            {
            }
        }

        private void ShowUncaughtErrorNotify(string message, string meaning, string errorId, string logPath)
        {
            try
            {
                var sb = new System.Text.StringBuilder();
                if (!string.IsNullOrWhiteSpace(errorId) && errorId != "0")
                    sb.Append("Error #").Append(errorId);
                else
                    sb.Append("Uncaught error");
                sb.AppendLine();
                sb.AppendLine();
                if (!string.IsNullOrWhiteSpace(meaning))
                    sb.AppendLine(meaning.Trim());
                else if (!string.IsNullOrWhiteSpace(message))
                    sb.AppendLine(message.Split('\n')[0].Trim());
                sb.AppendLine();
                sb.AppendLine("Check the log for more details:");
                sb.Append(string.IsNullOrWhiteSpace(logPath)
                    ? "expansions/state/game.log"
                    : logPath);
                MessageBox.Show(
                    sb.ToString().TrimEnd(),
                    "SSF2 Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch
            {
            }
        }

        private void BringToFront()
        {
            try
            {
                if (WindowState == WindowState.Minimized)
                    WindowState = WindowState.Normal;
                Activate();
                Topmost = true;
                Topmost = false;
                var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero)
                    SetForegroundWindow(hwnd);
            }
            catch
            {
            }
        }

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        private void LoadInstallFolder()
        {
            var saved = _settings.GetLauncherInstallFolder();
            if (!string.IsNullOrWhiteSpace(saved) && Directory.Exists(saved))
            {
                SetInstallFolder(saved, save: false);
                return;
            }

            var exeDir = AppPaths.ExeDirectory;
            var siblingBuild = ShellWorkspaceService.SelectShell(exeDir, savedPath: null);
            if (!string.IsNullOrWhiteSpace(siblingBuild))
            {
                SetInstallFolder(siblingBuild);
                return;
            }

            var nestedShell = Path.Combine(exeDir, "SSF2 Shell");
            if (Directory.Exists(nestedShell) || File.Exists(Path.Combine(exeDir, "SSF2ModManager.exe")))
            {
                SetInstallFolder(exeDir);
                return;
            }

            var shell = ShellWorkspaceService.FindShellFolder();
            if (!string.IsNullOrWhiteSpace(shell))
            {
                var parent = Directory.GetParent(shell)?.FullName;
                var root = parent != null && File.Exists(Path.Combine(parent, "SSF2ModManager.exe"))
                    ? parent
                    : shell;
                SetInstallFolder(root);
                return;
            }

            SetInstallFolder(exeDir);
        }

        private void FitSsf2ClientSize()
        {
            var frame = SystemParameters.WindowNonClientFrameThickness;
            if (frame.Top < 8)
                frame = new Thickness(8, 31, 8, 8);
            // Default to the SSF2 client size; MinWidth/MinHeight stay lower so the user can resize.
            Width = StageBackdrop.ClientWidth + frame.Left + frame.Right;
            Height = StageBackdrop.ClientHeight + frame.Top + frame.Bottom;
        }

        private void SetInstallFolder(string path, bool save = true)
        {
            _installFolderPath = AppPaths.FullPath(path);
            if (save)
                _settings.SetLauncherInstallFolder(path);
            ApplyLauncherBanner();
            if (!_debugSessionActive)
            {
                var shell = ResolveShellRoot();
                if (!string.IsNullOrWhiteSpace(shell))
                    ShellConfigureLaunchService.SyncAirDebugFile(shell, false);
            }
        }

        private void OnSettingsChanged(string? key)
        {
            Dispatcher.BeginInvoke(() =>
            {
                var saved = _settings.GetLauncherInstallFolder();
                if (!string.IsNullOrWhiteSpace(saved) && Directory.Exists(saved))
                    _installFolderPath = saved;
                if (key == null || key == "ManagerBackground" || key == nameof(SettingsModel.LauncherInstallFolder))
                {
                    if (key == null)
                        _bannerKey = "";
                    ApplyLauncherBanner();
                }
                if (key == null || key == nameof(SettingsModel.ClockUseAmPm))
                    UpdateSidebarClock();
            });
        }

        private DispatcherTimer? _bannerTimer;
        private double _bannerPhase;

        private List<GifFrame>? _gifFrames;
        private int _gifIndex;
        private DispatcherTimer? _gifTimer;

        private void ApplyLauncherBanner()
        {
            if (ImgLauncherStage == null) return;
            var matchesMenu = _settings.GetManagerBackgroundMatchesMenu();
            var custom = _settings.GetManagerBackgroundCustomPath();
            var stagePref = _settings.GetManagerBackgroundStageId();
            var shell = ResolveShellRoot();
            var activeStage = (matchesMenu && !string.IsNullOrWhiteSpace(shell))
                ? MenuBackgroundStore.ReadStageId(shell)
                : stagePref;
            var key = $"{matchesMenu}|{custom}|{activeStage}|{shell}";
            if (string.Equals(key, _bannerKey, StringComparison.Ordinal))
                return;
            _bannerKey = key;

            var gen = ++_bannerGen;
            StopCustomBackground();

            if (!matchesMenu && !string.IsNullOrWhiteSpace(custom) && File.Exists(custom))
            {
                _ = ShowCustomBackgroundAsync(custom, gen);
                return;
            }

            _ = LoadStageBackdropAsync(shell, matchesMenu, stagePref, gen);
        }

        private async Task LoadStageBackdropAsync(string? shell, bool matchesMenu, string stagePref, int gen)
        {
            BitmapSource? shot = null;
            if (!string.IsNullOrWhiteSpace(shell))
            {
                shot = await Task.Run(() =>
                {
                    var stageId = matchesMenu ? MenuBackgroundStore.ReadStageId(shell) : stagePref;
                    var file = string.IsNullOrWhiteSpace(stageId) ? null : MenuBackgroundStore.FindStageFile(shell, stageId);
                    return StageBackdrop.LoadStagePreview(shell, stageId, file);
                });
            }
            if (gen != _bannerGen)
                return;
            if (shot == null)
            {
                ImgLauncherStage.Source = null;
                ImgLauncherStage.Visibility = Visibility.Collapsed;
                if (BackdropScrim != null) BackdropScrim.Visibility = Visibility.Collapsed;
                StopBannerDrift();
                return;
            }
            if (BannerBlur != null) BannerBlur.Radius = 4;
            ImgLauncherStage.Source = shot;
            ImgLauncherStage.Visibility = Visibility.Visible;
            if (BackdropScrim != null) BackdropScrim.Visibility = Visibility.Visible;
            if (BannerScale != null)
            {
                BannerScale.ScaleX = 1.08;
                BannerScale.ScaleY = 1.08;
            }
            StartBannerDrift();
        }

        private static Task<List<GifFrame>> DecodeGifOnStaAsync(string path)
        {
            var tcs = new TaskCompletionSource<List<GifFrame>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var thread = new System.Threading.Thread(() =>
            {
                try { tcs.SetResult(ManagerBackgroundMedia.DecodeGif(path)); }
                catch { tcs.SetResult(new List<GifFrame>()); }
            })
            {
                IsBackground = true
            };
            thread.SetApartmentState(System.Threading.ApartmentState.STA);
            thread.Start();
            return tcs.Task;
        }

        private async Task ShowCustomBackgroundAsync(string path, int gen)
        {
            StopBannerDrift();
            if (BannerScale != null)
            {
                BannerScale.ScaleX = 1;
                BannerScale.ScaleY = 1;
            }
            var kind = ManagerBackgroundMedia.KindFor(path);
            if (kind == ManagerBackgroundKind.Video)
            {
                if (gen != _bannerGen) return;
                if (BannerBlur != null) BannerBlur.Radius = 0;
                _hasVideoBackground = true;
                ImgLauncherStage.Visibility = Visibility.Collapsed;
                VidLauncherStage.Visibility = Visibility.Visible;
                if (BackdropScrim != null) BackdropScrim.Visibility = Visibility.Visible;
                VidLauncherStage.Source = new Uri(path);
                if (IsLauncherHomeActive())
                    VidLauncherStage.Play();
                _ = Dispatcher.BeginInvoke(DeleteOldBackgrounds, DispatcherPriority.Background);
                return;
            }
            if (kind == ManagerBackgroundKind.Gif)
            {
                var frames = await DecodeGifOnStaAsync(path);
                if (gen != _bannerGen) return;
                if (frames.Count > 0)
                {
                    if (BannerBlur != null) BannerBlur.Radius = 0;
                    _gifFrames = frames;
                    _gifIndex = 0;
                    ImgLauncherStage.Source = frames[0].Image;
                    ImgLauncherStage.Visibility = Visibility.Visible;
                    if (BackdropScrim != null) BackdropScrim.Visibility = Visibility.Visible;
                    _gifTimer ??= new DispatcherTimer();
                    _gifTimer.Interval = TimeSpan.FromMilliseconds(frames[0].DelayMs);
                    _gifTimer.Tick -= AdvanceGif;
                    _gifTimer.Tick += AdvanceGif;
                    if (IsLauncherHomeActive())
                        _gifTimer.Start();
                    _ = Dispatcher.BeginInvoke(DeleteOldBackgrounds, DispatcherPriority.Background);
                    return;
                }
            }

            var bmp = await Task.Run(() =>
            {
                try
                {
                    var img = new BitmapImage();
                    img.BeginInit();
                    img.CacheOption = BitmapCacheOption.OnLoad;
                    img.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                    img.DecodePixelWidth = 1280;
                    using (var fs = File.OpenRead(path))
                    {
                        img.StreamSource = fs;
                        img.EndInit();
                    }
                    img.Freeze();
                    return img;
                }
                catch { return null; }
            });
            if (gen != _bannerGen || bmp == null)
                return;
            if (BannerBlur != null) BannerBlur.Radius = 0;
            ImgLauncherStage.Source = bmp;
            ImgLauncherStage.Visibility = Visibility.Visible;
            if (BackdropScrim != null) BackdropScrim.Visibility = Visibility.Visible;
            if (BannerScale != null)
            {
                BannerScale.ScaleX = 1.08;
                BannerScale.ScaleY = 1.08;
            }
            StartBannerDrift();
            _ = Dispatcher.BeginInvoke(DeleteOldBackgrounds, DispatcherPriority.Background);
        }

        private void AdvanceGif(object? sender, EventArgs e)
        {
            if (_gifFrames == null || _gifFrames.Count == 0)
                return;
            _gifIndex = (_gifIndex + 1) % _gifFrames.Count;
            var frame = _gifFrames[_gifIndex];
            ImgLauncherStage.Source = frame.Image;
            if (_gifTimer != null)
                _gifTimer.Interval = TimeSpan.FromMilliseconds(frame.DelayMs);
        }

        private void StopCustomBackground()
        {
            _hasVideoBackground = false;
            _gifTimer?.Stop();
            _gifFrames = null;
            if (VidLauncherStage == null)
                return;
            VidLauncherStage.Stop();
            VidLauncherStage.Source = null;
            VidLauncherStage.Visibility = Visibility.Collapsed;
            if (BackdropScrim != null)
                BackdropScrim.Visibility = Visibility.Collapsed;
            _ = Dispatcher.BeginInvoke(DeleteOldBackgrounds, DispatcherPriority.Background);
        }

        private bool IsLauncherHomeActive() =>
            WindowState != WindowState.Minimized && PageHost != null && PageHost.Visibility != Visibility.Visible;

        private void UpdateAnimationActivity()
        {
            var active = IsLauncherHomeActive();
            if (active)
            {
                if (_bannerDriftActive && _bannerTimer != null && !_bannerTimer.IsEnabled)
                    _bannerTimer.Start();
                if (_gifFrames is { Count: > 0 } && _gifTimer != null && !_gifTimer.IsEnabled)
                    _gifTimer.Start();
                if (_hasVideoBackground && VidLauncherStage != null)
                    VidLauncherStage.Play();
                if (_marqueeNeedsScroll && _marqueeTimer != null && !_marqueeTimer.IsEnabled)
                    _marqueeTimer.Start();
            }
            else
            {
                _bannerTimer?.Stop();
                _gifTimer?.Stop();
                if (_hasVideoBackground && VidLauncherStage != null)
                    VidLauncherStage.Pause();
                _marqueeTimer?.Stop();
            }
        }

        private void DeleteOldBackgrounds()
        {
            var keep = _settings.GetManagerBackgroundCustomPath();
            if (string.IsNullOrWhiteSpace(keep))
                return;
            ManagerBackgroundMedia.DeleteOthers(AppPaths.AppDataDir, keep);
        }

        private void VidLauncherStage_Ended(object sender, RoutedEventArgs e)
        {
            if (VidLauncherStage.Source == null)
                return;
            VidLauncherStage.Position = TimeSpan.Zero;
            VidLauncherStage.Play();
        }

        private void VidLauncherStage_Failed(object sender, ExceptionRoutedEventArgs e)
        {
            VidLauncherStage.Visibility = Visibility.Collapsed;
        }

        private bool _railExpanded;

        private void BtnRailExpand_Click(object sender, RoutedEventArgs e)
        {
            _railExpanded = !_railExpanded;
            if (SidebarColumn != null)
                SidebarColumn.Width = new GridLength(_railExpanded ? 112 : 52);
            var labels = new TextBlock?[]
            {
                LblRailMusic, LblRailNews, LblRailSettings, LblRailCredits, LblRailDiscord,
                LblRailSupport, LblRailJpexs, LblRailLog, LblRailExpand
            };
            var show = _railExpanded ? Visibility.Visible : Visibility.Collapsed;
            foreach (var label in labels)
            {
                if (label != null)
                    label.Visibility = show;
            }
            if (IcoRailExpand != null)
                IcoRailExpand.Text = WineEnvironment.Icon(_railExpanded ? "\uE76B" : "\uE76C");
            if (LblRailExpand != null)
                LblRailExpand.Text = _railExpanded ? "Collapse" : "Expand";
            if (BtnRailExpand != null)
                BtnRailExpand.Tag = _railExpanded ? "Collapse the sidebar." : "Show names on the sidebar.";
        }

        private DispatcherTimer? _clockTimer;

        private void StartSidebarClock()
        {
            UpdateSidebarClock();
            _clockTimer ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
            _clockTimer.Tick -= OnSidebarClock;
            _clockTimer.Tick += OnSidebarClock;
            _clockTimer.Start();
        }

        private void OnSidebarClock(object? sender, EventArgs e) => UpdateSidebarClock();

        private void UpdateSidebarClock()
        {
            if (TxtSidebarClock != null)
                TxtSidebarClock.Text = DateTime.Now.ToString(_settings.GetClockUseAmPm() ? "h:mm tt" : "HH:mm");
        }

        private void RoundClip_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (sender is not FrameworkElement fe || fe.ActualWidth <= 0 || fe.ActualHeight <= 0)
                return;
            var radius = sender is Border border ? border.CornerRadius.TopLeft : 8;
            fe.Clip = new RectangleGeometry(new Rect(0, 0, fe.ActualWidth, fe.ActualHeight), radius, radius);
        }

        private void StartBannerDrift()
        {
            _bannerDriftActive = true;
            _bannerTimer ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
            _bannerTimer.Tick -= OnBannerDrift;
            _bannerTimer.Tick += OnBannerDrift;
            if (IsLauncherHomeActive())
                _bannerTimer.Start();
        }

        private void StopBannerDrift()
        {
            _bannerDriftActive = false;
            _bannerTimer?.Stop();
            if (BannerShift != null)
            {
                BannerShift.X = 0;
                BannerShift.Y = 0;
            }
        }

        private void OnBannerDrift(object? sender, EventArgs e)
        {
            _bannerPhase += 0.012;
            if (BannerShift == null) return;
            BannerShift.X = Math.Sin(_bannerPhase) * 14;
            BannerShift.Y = Math.Cos(_bannerPhase * 0.65) * 8;
        }

        private string InstallRoot =>
            string.IsNullOrWhiteSpace(_installFolderPath)
                ? AppDomain.CurrentDomain.BaseDirectory
                : AppPaths.FullPath(_installFolderPath);

        private string? ResolveShellRoot()
        {
            var root = InstallRoot;
            if (ShellWorkspaceService.IsShellFolder(root))
                return root;
            var nested = Path.Combine(root, "SSF2 Shell");
            if (ShellWorkspaceService.IsShellFolder(nested))
                return nested;
            var build = Path.Combine(root, ShellWorkspaceService.PlugAndPlayBuildName);
            if (ShellWorkspaceService.IsShellFolder(build))
                return build;
            return ShellWorkspaceService.FindShellFolder();
        }

        public void ReceiveOneClick(string url, string? modName = null, string? archiveId = null) =>
            _ = ReceiveOneClickAsync(url, modName, archiveId);

        /// <summary>
        /// When imported items include character alts, asks the user whether they want to review and add
        /// any alts (starting unchecked). Returns true if full checkbox keep mode should be forced so the
        /// user can check whichever alts they want; if the user answers No, removes all alts right away.
        /// </summary>
        private const int VoicesPlusGameBananaModId = 641874;

        private static bool IsVoicesPlusMod(int gameBananaModId) =>
            gameBananaModId == VoicesPlusGameBananaModId;

        private bool PromptAndPrepareAlts(string shell, List<OneClickItem> allItems, IEnumerable<OneClickReceipt> receipts, string title)
        {
            var alts = allItems.Where(i => i.Kind == OneClickKind.Alt && !string.IsNullOrWhiteSpace(i.InstalledId)).ToList();
            if (alts.Count == 0)
                return false;

            var answer = MessageBox.Show(
                this,
                $"This import includes {alts.Count} character alt(s).\n\n" +
                "Do you want to go through the list and add any alts? (Alts start unchecked so you can pick only the ones you want.)",
                title,
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer == MessageBoxResult.Yes)
            {
                foreach (var alt in alts)
                    alt.Selected = false;
                return true;
            }

            OneClickReceive.RemoveInstalled(shell, alts);
            var altSet = new HashSet<OneClickItem>(alts);
            allItems.RemoveAll(altSet.Contains);
            foreach (var r in receipts)
                r.Items.RemoveAll(altSet.Contains);
            return false;
        }

        /// <summary>
        /// Soft-install → soft extract → Keep. Same path as a GameBanana download (no download step).
        /// Returns kept items, empty list when nothing kept, or null when canceled / failed / nothing selected.
        /// </summary>
        public async System.Threading.Tasks.Task<IReadOnlyList<OneClickItem>?> SoftInstallAndKeepAsync(
            OneClickReceipt receipt, string title, string? modName = null)
        {
            var shell = ResolveShellRoot();
            if (string.IsNullOrWhiteSpace(shell) || !Directory.Exists(shell))
            {
                MessageBox.Show("SSF2 Shell build folder was not found.", title,
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return null;
            }

            try
            {
                OneClickReceive.FillDefaultDisplayNames(receipt, modName);
                var softItems = receipt.Items.Where(i => i.Selected).ToList();
                if (softItems.Count == 0)
                {
                    MessageBox.Show("Nothing was selected to import.", title,
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return null;
                }

                LockForWork(true, "Importing…");
                var progress = new Progress<string>(message => SetBusyProgress(message));
                var extractProgress = SoftExtractBusyProgress(shell);
                DebugLogger.Log($"[oneclick] soft-keep title={title} items={softItems.Count}");
                var placed = await OneClickReceive.InstallAsync(
                    shell, receipt, softItems, progress, modName: modName);
                await SoftExtractService.RunAsync(shell, placed, extractProgress);
                var keepItems = OneClickReceive.ExpandKeepItemsFromPlaced(shell, receipt, placed);
                OneClickReceive.RefreshKeepPresentation(shell, keepItems);
                LockForWork(false, "");

                var reviewAlts = PromptAndPrepareAlts(shell, keepItems, new[] { receipt }, title);
                var chooseKeep = true;
                if (keepItems.Count == 0)
                {
                    DebugLogger.Log("[oneclick] keep skip-dialog n=0");
                    SetStatus(title, "Import finished");
                    return keepItems;
                }

                var dlg = new OneClickReceiveWindow(
                    receipt, shell, title, keepMode: true, namingMode: false)
                { Owner = this };
                if (dlg.ShowDialog() != true)
                {
                    if (chooseKeep)
                    {
                        LockForWork(true, "Undoing import…");
                        OneClickReceive.RemoveInstalled(shell, keepItems);
                        LockForWork(false, "");
                        SetStatus(title, "Canceled — import undone.");
                        return null;
                    }
                    // Naming cancel: leave imports (named + placeholder).
                    SetStatus(title, "Import finished — names left as-is.");
                    return keepItems;
                }

                LockForWork(true, "Applying choices…");
                var choices = dlg.Chosen;
                var drop = chooseKeep ? choices.Where(c => !c.Selected).ToList() : new List<OneClickItem>();
                var keep = choices.Where(c => c.Selected).ToList();
                OneClickReceive.RemoveInstalled(shell, drop);
                await OneClickReceive.ApplyKeepEditsAsync(shell, keep, progress);
                LockForWork(false, "");
                SetStatus(title, "Import finished");
                return chooseKeep ? keep : keepItems;
            }
            catch (Exception ex)
            {
                LockForWork(false, "");
                DebugLogger.Error("Soft install + Keep failed (" + title + ")", ex);
                MessageBox.Show(ex.Message, title, MessageBoxButton.OK, MessageBoxImage.Error);
                return null;
            }
            finally
            {
                receipt.Cleanup();
            }
        }

        public sealed class OneClickQueueItem
        {
            public string Url { get; init; } = "";
            public string? ModName { get; init; }
            public string? ArchiveId { get; init; }
            /// <summary>Browse card key: <c>gb:&lt;modId&gt;</c> or <c>a:&lt;archiveId&gt;</c>.</summary>
            public string? BrowseKey { get; init; }
            public string? ThumbUrl { get; init; }
            public string? AuthorName { get; init; }
            public string? CategoryLabel { get; init; }
            public string DisplayName => string.IsNullOrWhiteSpace(ModName) ? "Mod" : ModName!;
            public string MetaLine
            {
                get
                {
                    var parts = new List<string>();
                    if (!string.IsNullOrWhiteSpace(AuthorName)) parts.Add(AuthorName!);
                    if (!string.IsNullOrWhiteSpace(CategoryLabel)) parts.Add(CategoryLabel!);
                    parts.Add(SourceLabel);
                    return string.Join(" · ", parts);
                }
            }
            public System.Windows.Media.Imaging.BitmapImage? PreviewImage
            {
                get
                {
                    if (string.IsNullOrWhiteSpace(ThumbUrl))
                        return null;
                    try { return BitmapImageCache.GetUri(ThumbUrl, 96); }
                    catch { return null; }
                }
            }
            public string SourceLabel =>
                !string.IsNullOrWhiteSpace(ArchiveId) ? "YouTube Archive" : "GameBanana";
        }

        private readonly System.Collections.ObjectModel.ObservableCollection<OneClickQueueItem> _oneClickQueue = new();
        private bool _oneClickQueueRunning;

        public System.Collections.ObjectModel.ObservableCollection<OneClickQueueItem> OneClickQueueItems => _oneClickQueue;
        public bool OneClickQueueRunning => _oneClickQueueRunning;
        public int OneClickQueuePending => _oneClickQueue.Count;
        public event Action? OneClickQueueChanged;

        /// <summary>Add only — does not start download. Returns false if already queued.</summary>
        public bool EnqueueOneClick(
            string url,
            string? modName = null,
            string? archiveId = null,
            string? browseKey = null,
            string? thumbUrl = null,
            string? authorName = null,
            string? categoryLabel = null)
        {
            var key = QueueKey(url, archiveId);
            if (_oneClickQueue.Any(i => QueueKey(i.Url, i.ArchiveId) == key))
            {
                DebugLogger.Log($"[oneclick] queue skip dup name={modName ?? "?"}");
                SetStatus("Queue", "Already queued: " + (modName ?? "mod"));
                return false;
            }
            _oneClickQueue.Add(new OneClickQueueItem
            {
                Url = url,
                ModName = modName,
                ArchiveId = archiveId,
                BrowseKey = browseKey,
                ThumbUrl = thumbUrl,
                AuthorName = authorName,
                CategoryLabel = categoryLabel
            });
            DebugLogger.Log($"[oneclick] queue add name={modName ?? "?"} pending={_oneClickQueue.Count}");
            SetStatus("Queue", $"{_oneClickQueue.Count} waiting — open View queue to start");
            OneClickQueueChanged?.Invoke();
            return true;
        }

        private static string QueueKey(string? url, string? archiveId)
        {
            if (!string.IsNullOrWhiteSpace(archiveId))
                return "a:" + archiveId.Trim();
            return "u:" + (url ?? "").Trim();
        }

        public HashSet<string> SnapshotOneClickBrowseKeys()
        {
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var i in _oneClickQueue)
            {
                if (!string.IsNullOrWhiteSpace(i.BrowseKey))
                    keys.Add(i.BrowseKey);
                var qk = QueueKey(i.Url, i.ArchiveId);
                if (!string.IsNullOrWhiteSpace(qk))
                    keys.Add(qk);
            }
            return keys;
        }

        public bool IsOneClickQueued(string? browseKey)
        {
            if (string.IsNullOrWhiteSpace(browseKey))
                return false;
            return _oneClickQueue.Any(i =>
                string.Equals(i.BrowseKey, browseKey, StringComparison.OrdinalIgnoreCase)
                || string.Equals(QueueKey(i.Url, i.ArchiveId), browseKey, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Removes every queued job for a browse card. Log: <c>[oneclick] queue remove key=</c></summary>
        public int RemoveOneClickByBrowseKey(string? browseKey)
        {
            if (_oneClickQueueRunning || string.IsNullOrWhiteSpace(browseKey))
                return 0;
            var drop = _oneClickQueue.Where(i =>
                string.Equals(i.BrowseKey, browseKey, StringComparison.OrdinalIgnoreCase)
                || string.Equals(QueueKey(i.Url, i.ArchiveId), browseKey, StringComparison.OrdinalIgnoreCase)).ToList();
            foreach (var item in drop)
                _oneClickQueue.Remove(item);
            if (drop.Count > 0)
            {
                DebugLogger.Log($"[oneclick] queue remove key={browseKey} n={drop.Count}");
                OneClickQueueChanged?.Invoke();
                SetStatus("Queue", _oneClickQueue.Count == 0 ? "Empty" : $"{_oneClickQueue.Count} waiting");
            }
            return drop.Count;
        }

        public void RemoveOneClickQueueItem(OneClickQueueItem item)
        {
            if (_oneClickQueueRunning)
                return;
            _oneClickQueue.Remove(item);
            OneClickQueueChanged?.Invoke();
            SetStatus("Queue", _oneClickQueue.Count == 0 ? "Empty" : $"{_oneClickQueue.Count} waiting");
        }

        public void ClearOneClickQueue()
        {
            if (_oneClickQueueRunning)
                return;
            _oneClickQueue.Clear();
            OneClickQueueChanged?.Invoke();
            SetStatus("Queue", "Empty");
            DebugLogger.Log("[oneclick] queue clear");
        }

        /// <summary>Download every queued mod, then one install dialog for all of them.</summary>
        public void StartOneClickQueue()
        {
            if (_oneClickQueueRunning || _oneClickQueue.Count == 0)
                return;
            _ = DrainOneClickQueueAsync();
        }

        private async System.Threading.Tasks.Task DrainOneClickQueueAsync()
        {
            if (_oneClickQueueRunning)
                return;
            _oneClickQueueRunning = true;
            OneClickQueueChanged?.Invoke();
            var queued = _oneClickQueue.ToList();
            _oneClickQueue.Clear();
            OneClickQueueChanged?.Invoke();

            var shell = ResolveShellRoot();
            if (string.IsNullOrWhiteSpace(shell))
            {
                MessageBox.Show("SSF2 Shell folder was not found.", "Download queue",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                _oneClickQueueRunning = false;
                OneClickQueueChanged?.Invoke();
                return;
            }

            var packages = new List<OneClickReceiveWindow.PackageJob>();
            var downloads = new List<string>();
            var errors = new List<string>();
            try
            {
                Activate();
                _downloadCancel = new System.Threading.CancellationTokenSource();
                BtnBusyCancel.IsEnabled = true;
                BtnBusyCancel.Visibility = Visibility.Visible;
                for (var i = 0; i < queued.Count; i++)
                {
                    var item = queued[i];
                    LockForWork(true, $"Downloading {i + 1}/{queued.Count}: {item.DisplayName}…");
                    try
                    {
                        var prepared = await PrepareOneClickPackageAsync(
                            item.Url, item.ModName, item.ArchiveId, shell, _downloadCancel.Token,
                            progressLabel: $" ({i + 1}/{queued.Count})");
                        if (prepared == null)
                        {
                            errors.Add(item.DisplayName + ": skipped");
                            continue;
                        }
                        packages.Add(prepared.Value.Job);
                        if (!string.IsNullOrWhiteSpace(prepared.Value.DownloadPath))
                            downloads.Add(prepared.Value.DownloadPath!);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        DebugLogger.Error("Queue download failed for " + item.DisplayName, ex);
                        errors.Add(item.DisplayName + ": " + ex.Message);
                    }
                }
                BtnBusyCancel.Visibility = Visibility.Collapsed;
                LockForWork(false, "");

                if (packages.Count == 0)
                {
                    var msg = errors.Count > 0
                        ? "Nothing downloaded.\n\n" + string.Join("\n", errors.Take(8))
                        : "Nothing downloaded.";
                    MessageBox.Show(msg, "Download queue", MessageBoxButton.OK, MessageBoxImage.Warning);
                    SetStatus("Queue", "Empty");
                    return;
                }

                LockForWork(true, "Importing…");
                var progress = new Progress<string>(message => SetBusyProgress(message));
                var extractProgress = SoftExtractBusyProgress(shell);
                var softAll = new List<OneClickItem>();
                var installed = new List<(OneClickKind Kind, string Id)>();
                foreach (var job in packages)
                {
                    OneClickReceive.FillDefaultDisplayNames(job.Receipt, job.ModName);
                    var softItems = job.Receipt.Items.Where(i => i.Selected).ToList();
                    if (softItems.Count == 0)
                        continue;
                    DebugLogger.Log($"[oneclick] soft-install queue name={job.ModName} items={softItems.Count}");
                    var placed = await OneClickReceive.InstallAsync(
                        shell, job.Receipt, softItems, progress,
                        gameBananaModId: job.GameBananaModId,
                        gameBananaFileId: job.GameBananaFileId,
                        modName: job.ModName,
                        archiveId: job.ArchiveId,
                        creator: job.Creator,
                        description: job.Description,
                        downloadUrl: job.DownloadUrl,
                        youtubeId: job.YoutubeId);
                    installed.AddRange(placed);
                    softAll.AddRange(OneClickReceive.ExpandKeepItemsFromPlaced(shell, job.Receipt, placed));
                }
                await SoftExtractService.RunAsync(shell, installed, extractProgress);
                foreach (var job in packages)
                    OneClickReceive.RefreshKeepPresentation(shell, job.Receipt.Items);
                LockForWork(false, "");

                if (softAll.Count == 0)
                {
                    SetStatus("Queue", "Nothing to keep");
                    foreach (var p in packages)
                        p.Receipt.Cleanup();
                    return;
                }

                var autoKeepPackages = packages.Where(p => IsVoicesPlusMod(p.GameBananaModId)).ToList();
                var promptPackages = packages.Where(p => !IsVoicesPlusMod(p.GameBananaModId)).ToList();

                OneClickReceiveWindow.PackageChoice KeptChoice(
                    OneClickReceiveWindow.PackageJob job, IReadOnlyList<OneClickItem> items) =>
                    new()
                    {
                        Job = job,
                        Chosen = items.Select(i =>
                        {
                            i.Selected = true;
                            return i;
                        }).ToList()
                    };

                if (autoKeepPackages.Count > 0)
                {
                    DebugLogger.Log($"[oneclick] keep auto-voices-plus packages={autoKeepPackages.Count}");
                    CommitKeptGameBananaRecords(
                        shell, autoKeepPackages.Select(p => KeptChoice(p, p.Receipt.Items.ToList())).ToList());
                    foreach (var p in autoKeepPackages)
                        p.Receipt.Cleanup();
                }

                if (promptPackages.Count == 0)
                {
                    SetStatus("Queue", "Import finished");
                    (PageContent.Content as DownloadModsPage)?.RefreshInstalled();
                    return;
                }

                var promptSoftAll = promptPackages
                    .SelectMany(p => p.Receipt.Items.Where(i => i.Selected))
                    .ToList();
                var reviewAlts = PromptAndPrepareAlts(shell, promptSoftAll, promptPackages.Select(p => p.Receipt), "Download queue");
                var chooseKeep = _settings.GetChooseWhatModsToKeep() || reviewAlts;
                var keptSnapshot = promptPackages
                    .Select(p => (Job: p, Kept: p.Receipt.Items.ToList()))
                    .ToList();
                List<OneClickReceiveWindow.PackageJob> dialogPackages;
                if (chooseKeep)
                    dialogPackages = promptPackages;
                else
                {
                    foreach (var job in promptPackages)
                        OneClickReceive.FilterKeepNeedsNaming(shell, job.Receipt, job.Receipt.Items.ToList());
                    dialogPackages = promptPackages.Where(p => p.Receipt.Items.Count > 0).ToList();
                }

                if (dialogPackages.Count == 0)
                {
                    DebugLogger.Log("[oneclick] keep skip-dialog n=0");
                    CommitKeptGameBananaRecords(
                        shell, keptSnapshot.Select(s => KeptChoice(s.Job, s.Kept)).ToList());
                    SetStatus("Queue", "Import finished");
                    foreach (var p in promptPackages)
                        p.Receipt.Cleanup();
                    (PageContent.Content as DownloadModsPage)?.RefreshInstalled();
                    return;
                }

                var dlg = new OneClickReceiveWindow(
                    dialogPackages, shell, keepMode: true, namingMode: !chooseKeep)
                { Owner = this };
                if (dlg.ShowDialog() != true)
                {
                    if (chooseKeep)
                    {
                        LockForWork(true, "Undoing import…");
                        OneClickReceive.RemoveInstalled(shell, promptSoftAll);
                        foreach (var p in promptPackages)
                        {
                            if (p.GameBananaModId > 0)
                                GameBananaInstalls.Clear(shell, p.GameBananaModId);
                        }
                        LockForWork(false, "");
                        foreach (var p in promptPackages)
                            p.Receipt.Cleanup();
                        SetStatus("Queue", "Canceled — import undone.");
                        (PageContent.Content as DownloadModsPage)?.RefreshInstalled();
                        return;
                    }
                    CommitKeptGameBananaRecords(
                        shell, keptSnapshot.Select(s => KeptChoice(s.Job, s.Kept)).ToList());
                    foreach (var p in promptPackages)
                        p.Receipt.Cleanup();
                    SetStatus("Queue", "Import finished — names left as-is.");
                    (PageContent.Content as DownloadModsPage)?.RefreshInstalled();
                    return;
                }

                LockForWork(true, "Applying choices…");
                var packageChoices = dlg.CollectChoices();
                var drop = chooseKeep
                    ? packageChoices.SelectMany(c => c.Chosen).Where(c => !c.Selected).ToList()
                    : new List<OneClickItem>();
                var edited = packageChoices.SelectMany(c => c.Chosen).Where(c => c.Selected).ToList();
                DebugLogger.Log($"[oneclick] keep queue keep={edited.Count} drop={drop.Count}");
                OneClickReceive.RemoveInstalled(shell, drop);
                await OneClickReceive.ApplyKeepEditsAsync(shell, edited, progress);
                if (chooseKeep)
                    CommitKeptGameBananaRecords(shell, packageChoices);
                else
                    CommitKeptGameBananaRecords(
                        shell, keptSnapshot.Select(s => KeptChoice(s.Job, s.Kept)).ToList());
                LockForWork(false, "");
                (PageContent.Content as DownloadModsPage)?.RefreshInstalled();
                SetStatus("Queue", "Import finished" + (errors.Count > 0 ? $" ({errors.Count} failed)" : ""));
                var keptN = chooseKeep ? edited.Count : softAll.Count - drop.Count;
                var done = $"Kept {keptN} item(s) from {packages.Count} mod(s).";
                if (errors.Count > 0)
                    done += "\n\nSome downloads failed:\n" + string.Join("\n", errors.Take(6));
                MessageBox.Show(done, "Download queue", MessageBoxButton.OK,
                    errors.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
                foreach (var p in packages)
                    p.Receipt.Cleanup();
            }
            catch (OperationCanceledException)
            {
                LockForWork(false, "");
                foreach (var p in packages)
                    p.Receipt.Cleanup();
                SetStatus("Queue", "Canceled");
            }
            catch (Exception ex)
            {
                LockForWork(false, "");
                foreach (var p in packages)
                    p.Receipt.Cleanup();
                DebugLogger.Error("Queue batch failed", ex);
                MessageBox.Show(ex.Message, "Download queue", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnBusyCancel.Visibility = Visibility.Collapsed;
                foreach (var path in downloads)
                {
                    try { Directory.Delete(Path.GetDirectoryName(path)!, true); } catch { }
                }
                _oneClickQueueRunning = false;
                OneClickQueueChanged?.Invoke();
            }
        }

        private static async System.Threading.Tasks.Task<string> DownloadWithAlternateMirrorAsync(
            SSF2ModManager.Models.GameBananaMod? details,
            string primaryUrl,
            IProgress<OneClickReceive.DownloadProgress> progress,
            System.Threading.CancellationToken ct)
        {
            var altUrl = HostUrlResolver.PickFastAlternateSource(details, primaryUrl);
            if (!string.IsNullOrWhiteSpace(altUrl))
            {
                DebugLogger.Log($"[oneclick] using alternate source host={HostUrlResolver.HostName(altUrl)} url={altUrl}");
                try
                {
                    return await OneClickReceive.DownloadAsync(altUrl, progress, ct);
                }
                catch (Exception altEx) when (!ct.IsCancellationRequested)
                {
                    DebugLogger.Log("[oneclick] alternate source failed, falling back to GameBanana: " + altEx.Message);
                }
            }
            return await OneClickReceive.DownloadAsync(primaryUrl, progress, ct);
        }

        private async System.Threading.Tasks.Task<(OneClickReceiveWindow.PackageJob Job, string? DownloadPath)?> PrepareOneClickPackageAsync(
            string url,
            string? modName,
            string? archiveId,
            string shell,
            System.Threading.CancellationToken ct,
            string progressLabel = "")
        {
            if (!ProtocolService.TryParse(url, out var req))
                throw new InvalidOperationException("Could not read 1-click link for " + (modName ?? "mod"));

            GameBananaUrlHelper.TryExtractFileId(req.ArchiveUrl, out var fileId);
            GameBananaMod? details = null;
            using (var api = new GameBananaApiClient())
            {
                if (fileId > 0)
                {
                    try
                    {
                        var list = await api.GetRawFileListAsync(fileId);
                        if (!OneClickReceive.RawListHasGameFiles(list))
                            throw new InvalidOperationException(OneClickReceive.NothingInFileListMessage(list, modName));
                    }
                    catch (Exception ex) when (!ct.IsCancellationRequested && ex is not InvalidOperationException)
                    {
                        DebugLogger.Log("[oneclick] rawlist skip " + ex.Message);
                    }
                }
                if (req.ModId is int mid && mid > 0)
                {
                    try { details = await api.GetModDetailsAsync(mid); }
                    catch (Exception ex) { DebugLogger.Log("[oneclick] details skip " + ex.Message); }
                }
            }
            if (string.IsNullOrWhiteSpace(modName))
                modName = details?.Name;

            var downloadProgress = new Progress<OneClickReceive.DownloadProgress>(p =>
            {
                TxtBusy.Text = OneClickReceive.FormatDownload(p.Received, p.Total) + progressLabel
                    + "\n" + (modName ?? "mod");
                if (p.Total > 0)
                {
                    BusyProgress.IsIndeterminate = false;
                    BusyProgress.Maximum = 1;
                    BusyProgress.Value = (double)p.Received / p.Total;
                }
                else
                    BusyProgress.IsIndeterminate = true;
            });
            var download = await DownloadWithAlternateMirrorAsync(details, req.ArchiveUrl, downloadProgress, ct);
            if (download.EndsWith(".ssfe", StringComparison.OrdinalIgnoreCase) && !SsfeSeal.Accept(download))
                throw new InvalidOperationException("The .ssfe package did not check out.");

            var receipt = OneClickReceive.ClassifyArchive(download);
            if (!receipt.IsPack)
            {
                var taken = await OneClickReceive.TakenCharacterIdsAsync(shell);
                await System.Threading.Tasks.Task.Run(() => OneClickReceive.ClassifyAlts(receipt, taken), ct);
            }
            var nothing = OneClickReceive.NothingToInstallMessage(receipt, modName);
            if (nothing != null)
            {
                receipt.Cleanup();
                throw new InvalidOperationException(nothing);
            }
            if (receipt.Items.Any(i => i.Kind == OneClickKind.Stage) && receipt.DeleteExtractOnCleanup)
            {
                if (!string.IsNullOrWhiteSpace(archiveId))
                    await OneClickReceive.SaveYoutubeThumbAsync(archiveId, receipt, ct);
                else
                    await SaveGameBananaShotsAsync(details, receipt);
            }

            if (fileId == 0 && req.ModId == AlternateVoicesPlus.GameBananaModId && details?.Files != null)
            {
                fileId = details.Files
                    .OrderByDescending(f => f.DateAdded)
                    .FirstOrDefault(f => f.Id > 0)?.Id ?? 0;
            }
            var meta = ResolveInstallMeta(details, archiveId, req.ModId ?? 0, req.ArchiveUrl);
            return (new OneClickReceiveWindow.PackageJob
            {
                Receipt = receipt,
                ModName = modName,
                ArchiveId = archiveId,
                GameBananaModId = req.ModId ?? 0,
                GameBananaFileId = fileId,
                Creator = meta.Creator,
                Description = meta.Description,
                DownloadUrl = meta.DownloadUrl,
                YoutubeId = meta.YoutubeId
            }, download);
        }

        private static (string? Creator, string? Description, string? DownloadUrl, string? YoutubeId) ResolveInstallMeta(
            GameBananaMod? details, string? archiveId, int gameBananaModId, string? archiveUrl)
        {
            if (!string.IsNullOrWhiteSpace(archiveId))
            {
                var entry = ArchiveModsCatalog.Installable()
                    .FirstOrDefault(e => string.Equals(e.Id, archiveId, StringComparison.OrdinalIgnoreCase));
                return (
                    string.IsNullOrWhiteSpace(entry?.Creator) ? null : entry!.Creator.Trim(),
                    string.IsNullOrWhiteSpace(entry?.Summary) ? null : entry!.Summary.Trim(),
                    string.IsNullOrWhiteSpace(entry?.DownloadUrl) ? archiveUrl : entry!.DownloadUrl.Trim(),
                    string.IsNullOrWhiteSpace(entry?.YoutubeId) ? archiveId.Trim() : entry!.YoutubeId.Trim());
            }
            var creator = details?.FormatCreditsLine() ?? details?.Submitter?.Name;
            var description = BrowseModFilter.PlainText(details?.FullText);
            if (string.IsNullOrWhiteSpace(description))
                description = details?.Description;
            var download = details?.ProfileUrl;
            if (string.IsNullOrWhiteSpace(download) && gameBananaModId > 0)
                download = "https://gamebanana.com/mods/" + gameBananaModId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (string.IsNullOrWhiteSpace(download))
                download = archiveUrl;
            return (
                string.IsNullOrWhiteSpace(creator) ? null : creator.Trim(),
                string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                string.IsNullOrWhiteSpace(download) ? null : download.Trim(),
                null);
        }

        private System.Threading.CancellationTokenSource? _downloadCancel;
        private Action? _busyCancelAction;

        private void BtnBusyCancel_Click(object sender, RoutedEventArgs e)
        {
            BtnBusyCancel.IsEnabled = false;
            TxtBusy.Text = "Canceling…";
            _downloadCancel?.Cancel();
            try { _busyCancelAction?.Invoke(); }
            catch { /* ignore cancel handler errors */ }
        }

        private static async System.Threading.Tasks.Task SaveGameBananaShotsAsync(GameBananaMod? details, OneClickReceipt receipt)
        {
            var images = details?.PreviewMedia?.Images;
            if (images == null || images.Count == 0)
                return;
            var folder = Path.Combine(receipt.ExtractedRoot, OneClickReceive.GameBananaShotsFolder);
            Directory.CreateDirectory(folder);
            using var api = new GameBananaApiClient();
            var n = 0;
            foreach (var image in images.Take(8))
            {
                try
                {
                    var bytes = await api.GetBytesAsync(image.FullUrl);
                    var ext = Path.GetExtension(image.File);
                    if (string.IsNullOrWhiteSpace(ext)) ext = ".jpg";
                    await File.WriteAllBytesAsync(Path.Combine(folder, $"screenshot {++n}{ext}"), bytes);
                }
                catch (Exception ex)
                {
                    DebugLogger.Log("[oneclick] screenshot skip " + ex.Message);
                }
            }
        }

        private async System.Threading.Tasks.Task ReceiveOneClickAsync(
            string url, string? modName, string? archiveId = null, bool quietFinish = false)
        {
            if (!ProtocolService.TryParse(url, out var req))
            {
                MessageBox.Show("That 1-click link could not be read.", "1-Click Install",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            GameBananaUrlHelper.TryExtractFileId(req.ArchiveUrl, out var fileId);
            var isArchive = !string.IsNullOrWhiteSpace(archiveId) || fileId <= 0;
            DebugLogger.Log(isArchive
                ? $"[oneclick] receive archive={archiveId ?? "url"}"
                : $"[oneclick] receive file={fileId}");
            var shell = ResolveShellRoot();
            if (string.IsNullOrWhiteSpace(shell))
            {
                MessageBox.Show("SSF2 Shell folder was not found.", "1-Click Install",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            OneClickReceipt? receipt = null;
            string? download = null;
            GameBananaMod? details = null;
            try
            {
                Activate();
                _downloadCancel?.Dispose();
                _downloadCancel = new System.Threading.CancellationTokenSource();
                var cancelCt = _downloadCancel.Token;
                LockForWork(true, isArchive ? "Preparing download…" : "Checking the download on GameBanana…",
                    onCancel: () => _downloadCancel?.Cancel());
                if (req.ModId is int cachedId && cachedId > 0
                    && BrowseModsCache.TryGetDetailsById(cachedId, out var cachedDetails))
                    details = cachedDetails;
                if (OneClickReceive.ShouldScanFileList)
                {
                    using var api = new GameBananaApiClient();
                    if (fileId > 0)
                    {
                        try
                        {
                            cancelCt.ThrowIfCancellationRequested();
                            var list = await api.GetRawFileListAsync(fileId);
                            cancelCt.ThrowIfCancellationRequested();
                            var game = list.Count(p => OneClickReceive.RawListHasGameFiles(new[] { p }));
                            DebugLogger.Log($"[oneclick] rawlist file={fileId} files={list.Count} game={game}");
                            if (!OneClickReceive.RawListHasGameFiles(list))
                            {
                                LockForWork(false, "");
                                SetStatus("Not installed", "No SSF2 game files in the download.");
                                MessageBox.Show(OneClickReceive.NothingInFileListMessage(list, modName),
                                    "Can't install this mod", MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }
                        }
                        catch (OperationCanceledException) { throw; }
                        catch (Exception ex)
                        {
                            DebugLogger.Log("[oneclick] rawlist skip " + ex.Message);
                        }
                    }
                }
                if ((details == null || details.AlternateFileSources == null) && req.ModId is int modId && modId > 0)
                {
                    try
                    {
                        cancelCt.ThrowIfCancellationRequested();
                        using var api = new GameBananaApiClient();
                        var fresh = await api.GetModDetailsAsync(modId);
                        if (fresh != null)
                            details = fresh;
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex) { DebugLogger.Log("[oneclick] details skip " + ex.Message); }
                }
                cancelCt.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(modName))
                    modName = details?.Name;

                LockForWork(true, "Downloading…", onCancel: () => _downloadCancel?.Cancel(), initialFraction: 0);
                BusyProgress.IsIndeterminate = false;
                BusyProgress.Value = 0;
                var downloadProgress = new Progress<OneClickReceive.DownloadProgress>(p =>
                {
                    TxtBusy.Text = OneClickReceive.FormatDownload(p.Received, p.Total)
                        + "\nSaving to a temporary folder: " + OneClickReceive.TempFolderPattern;
                    if (p.Total > 0)
                    {
                        BusyProgress.IsIndeterminate = false;
                        BusyProgress.Maximum = 1;
                        BusyProgress.Value = (double)p.Received / p.Total;
                    }
                    else
                    {
                        BusyProgress.IsIndeterminate = true;
                    }
                });
                try
                {
                    download = await DownloadWithAlternateMirrorAsync(details, req.ArchiveUrl, downloadProgress, cancelCt);
                }
                finally
                {
                    BtnBusyCancel.Visibility = Visibility.Collapsed;
                }
                LockForWork(true, "Reading the download…");
                if (download.EndsWith(".ssfe", StringComparison.OrdinalIgnoreCase))
                {
                    if (!SsfeSeal.Accept(download))
                    {
                        LockForWork(false, "");
                        SetStatus("Not installed", "The .ssfe package did not check out.");
                        MessageBox.Show("That .ssfe package did not check out.", "Can't install this mod",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }
                receipt = OneClickReceive.ClassifyArchive(download);
                if (!receipt.IsPack)
                {
                    LockForWork(true, "Looking for alts of characters you already have…");
                    var taken = await OneClickReceive.TakenCharacterIdsAsync(shell);
                    var classified = receipt;
                    await System.Threading.Tasks.Task.Run(() => OneClickReceive.ClassifyAlts(classified, taken));
                }
                LockForWork(false, "");
                var nothing = OneClickReceive.NothingToInstallMessage(receipt, modName);
                if (nothing != null)
                {
                    SetStatus("Not installed", "No supported files in the download.");
                    MessageBox.Show(nothing, "Can't install this mod", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Soft-install first → soft extract → Keep dialog with real thumbs.
                OneClickReceive.FillDefaultDisplayNames(receipt, modName);
                var softItems = receipt.Items.Where(i => i.Selected).ToList();
                if (softItems.Count == 0)
                {
                    SetStatus("Not installed", "Nothing was selected to import.");
                    return;
                }
                LockForWork(true, "Importing…");
                var progress = new Progress<string>(message => SetBusyProgress(message));
                var extractProgress = SoftExtractBusyProgress(shell);
                if (fileId == 0 && req.ModId == AlternateVoicesPlus.GameBananaModId && details?.Files != null)
            {
                fileId = details.Files
                    .OrderByDescending(f => f.DateAdded)
                    .FirstOrDefault(f => f.Id > 0)?.Id ?? 0;
            }
            var meta = ResolveInstallMeta(details, archiveId, req.ModId ?? 0, req.ArchiveUrl);
                DebugLogger.Log($"[oneclick] soft-install items={softItems.Count}");
                var placed = await OneClickReceive.InstallAsync(shell, receipt, softItems, progress,
                    gameBananaModId: req.ModId ?? 0, gameBananaFileId: fileId, modName: modName,
                    archiveId: archiveId,
                    creator: meta.Creator,
                    description: meta.Description,
                    downloadUrl: meta.DownloadUrl,
                    youtubeId: meta.YoutubeId);
                await SoftExtractService.RunAsync(shell, placed, extractProgress);
                var keepItems = OneClickReceive.ExpandKeepItemsFromPlaced(shell, receipt, placed);
                OneClickReceive.RefreshKeepPresentation(shell, keepItems);
                LockForWork(false, "");

                var keepJob = new OneClickReceiveWindow.PackageJob
                {
                    Receipt = receipt,
                    ModName = modName,
                    ArchiveId = archiveId,
                    GameBananaModId = req.ModId ?? 0,
                    GameBananaFileId = fileId,
                    Creator = meta.Creator,
                    Description = meta.Description,
                    DownloadUrl = meta.DownloadUrl,
                    YoutubeId = meta.YoutubeId
                };
                var skipReview = IsVoicesPlusMod(keepJob.GameBananaModId) || keepItems.Count == 0;
                var reviewAlts = !skipReview && PromptAndPrepareAlts(shell, keepItems, new[] { receipt }, modName ?? "1-Click Install");
                var chooseKeep = true;
                if (skipReview)
                {
                    DebugLogger.Log(IsVoicesPlusMod(keepJob.GameBananaModId)
                        ? $"[oneclick] keep skip-dialog voices-plus n={keepItems.Count}"
                        : "[oneclick] keep skip-dialog n=0");
                    foreach (var i in keepItems) i.Selected = true;
                    CommitKeptGameBananaRecords(shell, new[]
                    {
                        new OneClickReceiveWindow.PackageChoice { Job = keepJob, Chosen = keepItems }
                    });
                    (PageContent.Content as DownloadModsPage)?.RefreshInstalled();
                    SetStatus("1-Click", "Import finished.");
                    if (!quietFinish)
                    {
                        MessageBox.Show($"Kept {keepItems.Count} item(s).", "Review Imported Mods",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    return;
                }

                var dlg = new OneClickReceiveWindow(
                    new[] { keepJob }, shell, keepMode: true, namingMode: false)
                { Owner = this };
                if (dlg.ShowDialog() != true)
                {
                    if (chooseKeep)
                    {
                        LockForWork(true, "Undoing import…");
                        OneClickReceive.RemoveInstalled(shell, keepItems);
                        if ((req.ModId ?? 0) > 0)
                            GameBananaInstalls.Clear(shell, req.ModId!.Value);
                        LockForWork(false, "");
                        SetStatus("1-Click", "Canceled — import undone.");
                        return;
                    }
                    foreach (var i in keepItems) i.Selected = true;
                    CommitKeptGameBananaRecords(shell, new[]
                    {
                        new OneClickReceiveWindow.PackageChoice { Job = keepJob, Chosen = keepItems }
                    });
                    (PageContent.Content as DownloadModsPage)?.RefreshInstalled();
                    SetStatus("1-Click", "Import finished — names left as-is.");
                    return;
                }

                LockForWork(true, "Applying choices…");
                var packageChoices = dlg.CollectChoices();
                var drop = chooseKeep
                    ? packageChoices.SelectMany(c => c.Chosen).Where(c => !c.Selected).ToList()
                    : new List<OneClickItem>();
                var keep = packageChoices.SelectMany(c => c.Chosen).Where(c => c.Selected).ToList();
                DebugLogger.Log($"[oneclick] keep keep={keep.Count} drop={drop.Count}");
                OneClickReceive.RemoveInstalled(shell, drop);
                await OneClickReceive.ApplyKeepEditsAsync(shell, keep, progress);
                if (chooseKeep)
                    CommitKeptGameBananaRecords(shell, packageChoices);
                else
                {
                    foreach (var i in keepItems) i.Selected = true;
                    CommitKeptGameBananaRecords(shell, new[]
                    {
                        new OneClickReceiveWindow.PackageChoice { Job = keepJob, Chosen = keepItems }
                    });
                }
                LockForWork(false, "");
                (PageContent.Content as DownloadModsPage)?.RefreshInstalled();
                SetStatus("1-Click", "Import finished.");
                if (!quietFinish)
                {
                    var n = chooseKeep ? keep.Count : keepItems.Count - drop.Count;
                    MessageBox.Show(
                        n == 0 ? "Nothing kept — imports were removed." : $"Kept {n} item(s).",
                        chooseKeep ? "Keep imported mods" : "Name imported mods",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (OperationCanceledException) when (_downloadCancel?.IsCancellationRequested == true)
            {
                LockForWork(false, "");
                DebugLogger.Log($"[oneclick] canceled file={fileId}");
                SetStatus("Download canceled", OneClickReceive.TempNote(true));
            }
            catch (Exception ex)
            {
                LockForWork(false, "");
                DebugLogger.Error("1-click receive failed", ex);
                MessageBox.Show(ex.Message, "1-Click Install",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                receipt?.Cleanup();
                if (!string.IsNullOrWhiteSpace(download))
                {
                    try { Directory.Delete(Path.GetDirectoryName(download)!, true); } catch { }
                }
            }
        }

        private string _previewBase = "";
        private bool _miniQueueReady;
        private DateTime _lastActivityUtc;
        private DispatcherTimer? _idleTimer;
        private bool _logoBounce;
        private double _bx, _by, _bvx, _bvy;
        private int _hueFrame;
        private TimeSpan _lastRender;
        private System.Windows.Point _lastPointer;
        private bool _hasPointer;
        private ImageSource[]? _hueFrames;
        private readonly List<Button> _bounceHiddenTiles = new();
        private bool _aimCorner;
        private bool _cornerLine;
        private bool _rainbow;
        private double _rainbowT;
        private int _rainbowStart;
        private int _rainbowShown;
        private const int HueStep = 32;
        private const double LogoSize = 84;
        private const double RainbowSeconds = 10;
        private bool _cornerLatched;

        private void NotePointer(System.Windows.Point p)
        {
            if (_hasPointer && Math.Abs(p.X - _lastPointer.X) < 2 && Math.Abs(p.Y - _lastPointer.Y) < 2)
                return;
            _lastPointer = p;
            _hasPointer = true;
            _lastActivityUtc = DateTime.UtcNow;
        }

        private void Shell_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!_logoBounce)
                return;
            StopLogoBounce(true);
            _lastActivityUtc = DateTime.UtcNow;
            /* Do not set Handled — a rail/tile under the pointer must still get the click. */
        }

        private void Shell_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            var shift = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
            if (key == Key.F2 && shift)
            {
                if (!_logoBounce && HomeTiles.Visibility == Visibility.Visible)
                    StartLogoBounce();
                if (_logoBounce)
                    _aimCorner = true;
                _lastActivityUtc = DateTime.UtcNow;
                e.Handled = true;
                return;
            }
            if (_logoBounce)
            {
                StopLogoBounce(true);
                _lastActivityUtc = DateTime.UtcNow;
                e.Handled = true;
                return;
            }
            _lastActivityUtc = DateTime.UtcNow;
            if (key == Key.F1 && HomeTiles.Visibility == Visibility.Visible)
            {
                StartLogoBounce();
                e.Handled = true;
            }
        }

        private void StartLogoBounce()
        {
            if (_logoBounce || HomeTiles.Visibility != Visibility.Visible)
                return;
            EnsureHueFrames();
            if (_hueFrames == null)
                return;
            _logoBounce = true;
            _hueFrame = 0;
            _lastRender = TimeSpan.Zero;
            ImgBounceLogo.Source = _hueFrames[0];
            _aimCorner = false;
            _cornerLine = false;
            _rainbow = false;
            _cornerLatched = false;
            HideHomeForBounce();
            ShowBouncePreview();
            LogoBounce.Visibility = Visibility.Visible;
            var rng = new Random();
            _bvx = rng.Next(2) == 0 ? 92 : -92;
            _bvy = rng.Next(2) == 0 ? 64 : -64;
            _bx = 0;
            _by = 0;
            LogoShift.X = 0;
            LogoShift.Y = 0;
            CompositionTarget.Rendering += BounceFrame;
        }

        private void StopLogoBounce(bool restoreHome)
        {
            if (!_logoBounce && LogoBounce.Visibility != Visibility.Visible)
                return;
            _logoBounce = false;
            _aimCorner = false;
            _cornerLine = false;
            _rainbow = false;
            _cornerLatched = false;
            CompositionTarget.Rendering -= BounceFrame;
            LogoBounce.Visibility = Visibility.Collapsed;
            foreach (var button in _bounceHiddenTiles)
                button.Visibility = Visibility.Visible;
            _bounceHiddenTiles.Clear();
            if (restoreHome && PageHost.Visibility != Visibility.Visible)
                HomeTiles.Visibility = Visibility.Visible;
            ShowPreviewIdle();
        }

        private void HideHomeForBounce()
        {
            _bounceHiddenTiles.Clear();
            if (_miniPlayer.IsPlaying && PlayerCard != null)
            {
                foreach (var button in ButtonsUnder(HomeTiles))
                {
                    if (IsUnder(button, PlayerCard) || button.Visibility != Visibility.Visible)
                        continue;
                    button.Visibility = Visibility.Collapsed;
                    _bounceHiddenTiles.Add(button);
                }
                return;
            }
            HomeTiles.Visibility = Visibility.Collapsed;
        }

        private void ShowBouncePreview()
        {
            if (TxtStatus == null)
                return;
            var text = _cornerLine ? LogoBounceMath.CornerPreview : LogoBounceMath.ExitPreview;
            if (!string.Equals(TxtStatus.Text, text, StringComparison.Ordinal))
                TxtStatus.Text = text;
        }

        private static IEnumerable<Button> ButtonsUnder(DependencyObject root)
        {
            var count = VisualTreeHelper.GetChildrenCount(root);
            for (var i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is Button button)
                    yield return button;
                foreach (var nested in ButtonsUnder(child))
                    yield return nested;
            }
        }

        private static bool IsUnder(DependencyObject child, DependencyObject parent)
        {
            while (child != null)
            {
                if (ReferenceEquals(child, parent))
                    return true;
                child = VisualTreeHelper.GetParent(child);
            }
            return false;
        }

        private void BounceFrame(object? sender, EventArgs e)
        {
            if (!_logoBounce || e is not RenderingEventArgs args)
                return;
            if (args.RenderingTime == _lastRender)
                return;
            var dt = _lastRender == TimeSpan.Zero ? 0.016 : (args.RenderingTime - _lastRender).TotalSeconds;
            _lastRender = args.RenderingTime;
            if (dt <= 0 || dt > 0.05)
                dt = 0.016;
            var maxX = LogoBounce.ActualWidth - LogoSize;
            var maxY = LogoBounce.ActualHeight - LogoSize;
            if (maxX < 1 || maxY < 1)
                return;
            var step = LogoBounceMath.Step(_bx, _by, _bvx, _bvy, maxX, maxY, dt);
            _bx = step.X;
            _by = step.Y;
            _bvx = step.Vx;
            _bvy = step.Vy;
            LogoShift.X = _bx;
            LogoShift.Y = _by;
            var corner = LogoBounceMath.IsCornerHit(_bx, _by, maxX, maxY, step.Hits);
            if (corner && !_cornerLatched)
            {
                _cornerLatched = true;
                BeginCornerRainbow();
            }
            else if (!corner)
                _cornerLatched = false;
            if (step.Hits == 1 && !corner)
            {
                if (_aimCorner)
                {
                    _aimCorner = false;
                    var aimed = LogoBounceMath.AimAtCorner(_bx, _by, _bvx, _bvy, maxX, maxY);
                    _bvx = aimed.Vx;
                    _bvy = aimed.Vy;
                }
                if (!_rainbow && _hueFrames != null)
                {
                    _hueFrame = (_hueFrame + 1) % _hueFrames.Length;
                    ImgBounceLogo.Source = _hueFrames[_hueFrame];
                }
            }
            if (_rainbow && _hueFrames != null)
            {
                _rainbowT += dt;
                var n = _hueFrames.Length;
                if (_rainbowT >= RainbowSeconds)
                {
                    _rainbow = false;
                    _cornerLine = false;
                    _hueFrame = _rainbowStart % n;
                    ImgBounceLogo.Source = _hueFrames[_hueFrame];
                    ShowBouncePreview();
                }
                else
                {
                    var i = (_rainbowStart + (int)(_rainbowT / RainbowSeconds * n)) % n;
                    _rainbowShown = i;
                    ImgBounceLogo.Source = _hueFrames[i];
                }
            }
        }

        private void BeginCornerRainbow()
        {
            _rainbowStart = _rainbow ? _rainbowShown : _hueFrame;
            _rainbow = true;
            _rainbowT = 0;
            _cornerLine = true;
            ShowBouncePreview();
        }

        private void EnsureHueFrames()
        {
            if (_hueFrames != null)
                return;
            var src = new BitmapImage(new Uri("pack://application:,,,/SSF2M.png", UriKind.Absolute));
            var formatted = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0);
            var w = formatted.PixelWidth;
            var h = formatted.PixelHeight;
            var original = new byte[w * h * 4];
            formatted.CopyPixels(original, w * 4, 0);
            var count = 360 / HueStep;
            var frames = new ImageSource[count];
            var pixels = new byte[original.Length];
            for (var frame = 0; frame < count; frame++)
            {
                var hue = frame * HueStep;
                for (var i = 0; i < pixels.Length; i += 4)
                {
                    var shifted = LogoBounceMath.ShiftHue(original[i + 2], original[i + 1], original[i], hue);
                    pixels[i] = shifted.B;
                    pixels[i + 1] = shifted.G;
                    pixels[i + 2] = shifted.R;
                    pixels[i + 3] = original[i + 3];
                }
                var bmp = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgra32, null);
                bmp.WritePixels(new Int32Rect(0, 0, w, h), pixels, w * 4, 0);
                bmp.Freeze();
                frames[frame] = bmp;
            }
            _hueFrames = frames;
        }

        private void Shell_PreviewMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            // e.GetPosition throws when OriginalSource is a Documents.Run (ContentElement).
            NotePointer(Mouse.GetPosition(this));
            if (_logoBounce)
            {
                ShowBouncePreview();
                return;
            }
            if (ReferenceEquals(e.OriginalSource, _lastHoverSource))
                return;
            _lastHoverSource = e.OriginalSource;
            var src = e.OriginalSource as DependencyObject;
            while (src != null)
            {
                if (src is FrameworkElement fe)
                {
                    var tip = fe.Tag as string;
                    if (string.IsNullOrWhiteSpace(tip) && fe.ToolTip is string fromTip)
                        tip = fromTip;
                    if (!string.IsNullOrWhiteSpace(tip))
                    {
                        if (!string.Equals(TxtStatus.Text, tip, StringComparison.Ordinal))
                            TxtStatus.Text = tip;
                        return;
                    }
                }
                // Text Runs are ContentElements — VisualTreeHelper.GetParent throws on them.
                // Run is ContentElement, not FrameworkContentElement, so use LogicalTreeHelper.
                if (src is System.Windows.Media.Visual || src is System.Windows.Media.Media3D.Visual3D)
                    src = VisualTreeHelper.GetParent(src);
                else if (src is FrameworkContentElement fce)
                    src = fce.Parent;
                else if (src is ContentElement)
                    src = LogicalTreeHelper.GetParent(src);
                else
                    break;
            }
            ShowPreviewIdle();
        }

        private void ShowPreviewIdle()
        {
            if (TxtStatus == null) return;
            if (!string.Equals(TxtStatus.Text, _previewBase, StringComparison.Ordinal))
                TxtStatus.Text = _previewBase;
        }

        private void LauncherMiniMarquee_Click(object sender, MouseButtonEventArgs e)
        {
            var shell = ResolveShellRoot();
            if (string.IsNullOrWhiteSpace(shell))
                return;
            try
            {
                ShellDirectLaunchService.Launch(shell, ShellDirectLaunchService.ScreenJukebox);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "My Jukebox", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ApplySectionAccent(string title)
        {
            var hex = title switch
            {
                "Configure" => "#FFE23D4A",
                "Download Mods" => "#FF1F8A4C",
                "Make Mods" => "#FFE85D04",
                "Manage Mods" => "#FF6B2D8B",
                "Docs" => "#FFC4920E",
                "Debug" => "#FF3D4A5C",
                "Settings" => "#FF3D4A5C",
                "News" => "#FF1F4E8A",
                "Credits" => "#FFC4920E",
                _ => "#FF1A1A1A"
            };
            try
            {
                SectionBar.Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex));
            }
            catch
            {
                SectionBar.Background = Brushes.Black;
            }
        }

        public void SetStatus(string status, string? detail = null, double? progress = null)
        {
            var line = string.IsNullOrWhiteSpace(detail) ? status : status + " — " + detail;
            TxtStatusDetail.Text = string.IsNullOrWhiteSpace(detail) ? line : detail;
            if (TxtStatus != null)
                TxtStatus.ToolTip = string.IsNullOrWhiteSpace(detail) ? null : detail;
            if (progress.HasValue && Progress != null)
            {
                Progress.IsIndeterminate = false;
                Progress.Value = Math.Clamp(progress.Value, 0, 1);
                Progress.Visibility = Visibility.Visible;
            }
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            if (Progress == null) return;
            if (busy)
            {
                Progress.IsIndeterminate = true;
                Progress.Visibility = Visibility.Visible;
            }
            else
            {
                Progress.IsIndeterminate = false;
                Progress.Visibility = Visibility.Collapsed;
            }
        }

        public void LockForWork(bool on, string message) =>
            LockForWork(on, message, onCancel: null, initialFraction: null);

        public void LockForWork(bool on, string message, Action? onCancel, double? initialFraction = null)
        {
            _workLock = on;
            _busyCancelAction = on ? onCancel : null;
            BusyOverlay.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            TxtBusy.Text = string.IsNullOrWhiteSpace(message) ? "Working…" : message;
            HomeView.IsEnabled = !on;
            PageHost.IsEnabled = !on;
            if (BtnBusyCancel != null)
            {
                if (on && onCancel != null)
                {
                    BtnBusyCancel.IsEnabled = true;
                    BtnBusyCancel.Visibility = Visibility.Visible;
                }
                else
                {
                    BtnBusyCancel.Visibility = Visibility.Collapsed;
                    BtnBusyCancel.IsEnabled = false;
                }
            }
            if (BusyProgress != null)
            {
                if (on && initialFraction is double initF)
                {
                    var clamped = Math.Clamp(initF, 0, 1);
                    BusyProgress.IsIndeterminate = false;
                    BusyProgress.Maximum = 1;
                    BusyProgress.Value = clamped;
                    if (TxtBusyPercent != null)
                    {
                        TxtBusyPercent.Text = $"{(int)Math.Round(clamped * 100)}%";
                        TxtBusyPercent.Visibility = Visibility.Visible;
                    }
                }
                else if (on)
                {
                    BusyProgress.IsIndeterminate = true;
                    BusyProgress.Maximum = 1;
                    BusyProgress.Value = 0;
                    if (TxtBusyPercent != null)
                    {
                        TxtBusyPercent.Text = "";
                        TxtBusyPercent.Visibility = Visibility.Collapsed;
                    }
                }
                else
                {
                    BusyProgress.IsIndeterminate = false;
                    BusyProgress.Value = 0;
                    if (TxtBusyPercent != null)
                    {
                        TxtBusyPercent.Text = "";
                        TxtBusyPercent.Visibility = Visibility.Collapsed;
                    }
                }
            }
            if (on)
            {
                var anim = new System.Windows.Media.Animation.DoubleAnimation(0, 360, TimeSpan.FromMilliseconds(900))
                {
                    RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever
                };
                BusySpin.BeginAnimation(RotateTransform.AngleProperty, anim);
            }
            else
            {
                BusySpin.BeginAnimation(RotateTransform.AngleProperty, null);
                BusySpin.Angle = 0;
            }
        }

        public void UpdateBusyMessage(string message)
        {
            if (_workLock && BusyOverlay.Visibility == Visibility.Visible && !string.IsNullOrWhiteSpace(message))
                TxtBusy.Text = message;
        }

        /// <summary>Thread-safe progress update for child pages running inside <see cref="LockForWork(bool,string,Action?,double?)"/>.</summary>
        public void UpdateBusyProgress(string message, double? fraction)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(() => UpdateBusyProgress(message, fraction));
                return;
            }
            if (!_workLock || BusyOverlay.Visibility != Visibility.Visible)
                return;
            SetBusyProgress(message, fraction);
        }

        /// <summary>Busy overlay label + optional 0..1 bar (null keeps the bar indeterminate).</summary>
        private void SetBusyProgress(string message, double? fraction = null)
        {
            if (!string.IsNullOrWhiteSpace(message))
                TxtBusy.Text = message;
            if (BusyProgress == null)
                return;
            if (fraction is double f)
            {
                var clamped = Math.Clamp(f, 0, 1);
                BusyProgress.IsIndeterminate = false;
                BusyProgress.Maximum = 1;
                BusyProgress.Value = clamped;
                if (TxtBusyPercent != null)
                {
                    TxtBusyPercent.Text = $"{(int)Math.Round(clamped * 100)}%";
                    TxtBusyPercent.Visibility = Visibility.Visible;
                }
            }
            else
            {
                BusyProgress.IsIndeterminate = true;
                if (TxtBusyPercent != null)
                {
                    TxtBusyPercent.Text = "";
                    TxtBusyPercent.Visibility = Visibility.Collapsed;
                }
            }
        }

        private IProgress<string> SoftExtractBusyProgress(string shell) =>
            new Progress<string>(message =>
            {
                var (_, frac, _, _, _) = SoftExtractService.TryReadProgress(shell);
                SetBusyProgress(message, frac);
            });

        private async void BtnCheckUpdates_Click(object sender, RoutedEventArgs e) =>
            await OfferProductUpdatesAsync(reportCurrent: true);

        private void PauseMusicForLaunch()
        {
            if (_settings.GetSyncMusicWithGame())
            {
                _musicSyncLaunchUtc = DateTime.UtcNow;
                GamePresenceMonitor.ResetNowPlayingStamp();
                _miniPlayer.HoldPaused = true;
                _miniPlayer.ClearCurrent();
                UpdateLauncherMiniPlayer();
                return;
            }
            if (!_settings.GetPauseMusicOnLaunch() || !_miniPlayer.IsPlaying)
                return;
            _miniPlayer.Pause();
        }

        private void BtnPlay_Click(object sender, RoutedEventArgs e)
        {
            if (!_debugSessionActive)
            {
                var shell = ResolveShellRoot();
                if (!string.IsNullOrWhiteSpace(shell))
                    ShellConfigureLaunchService.SyncAirDebugFile(shell, false);
            }
            try
            {
                var shell = ResolveShellRoot();
                if (shell == null)
                {
                    MessageBox.Show("Could not find SSF2 Shell. Open Settings and set the SSF2 Shell folder.",
                        "Play", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                var mismatched = PortedContentService.DisableMismatchedPorts(shell);
                var manifestRefs = PortedContentService.ReadPortedManifest(shell)
                    .Where(m => m.IsMismatched)
                    .ToList();
                var combined = mismatched.Count > 0 ? mismatched : manifestRefs;
                if (combined.Count > 0)
                {
                    var dlg = new SSF2ModManager.Dialogs.PortedContentPromptDialog(
                        shell,
                        combined,
                        fromManifestOrPack: mismatched.Count == 0)
                    {
                        Owner = this
                    };
                    dlg.ShowDialog();
                }
                ShellDirectLaunchService.StartGame(shell);
                SetStatus("Playing", "Launched SSF2.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Play", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>CLI and protocol args that used to open the old manager window.</summary>
        internal void ApplyCli(CliOptions cli)
        {
            if (cli.OpenNews)
                BtnNews_Click(this, new RoutedEventArgs());
            if (!string.IsNullOrWhiteSpace(cli.OpenPage))
                OpenCliPage(cli.OpenPage);
            if (cli.Uninstall.Count > 0 || cli.Enable.Count > 0 || cli.Disable.Count > 0)
                BtnManageMods_Click(this, new RoutedEventArgs());
            foreach (var t in cli.Install)
                OpenCliInstall(t);
            foreach (var t in cli.Update)
                OpenCliInstall(t);
        }

        private void OpenCliPage(string page)
        {
            var name = page.Trim().ToLowerInvariant();
            DebugLogger.Log("[cli] page=" + name);
            switch (name)
            {
                case "home":
                    return;
                case "news":
                    BtnNews_Click(this, new RoutedEventArgs());
                    return;
                case "browse":
                case "download":
                case "downloadmods":
                    BtnDownloadMods_Click(this, new RoutedEventArgs());
                    return;
                case "installed":
                case "manage":
                case "managemods":
                    BtnManageMods_Click(this, new RoutedEventArgs());
                    return;
                case "settings":
                case "builds":
                case "log":
                    BtnSettings_Click(this, new RoutedEventArgs());
                    return;
                case "configure":
                    BtnConfigure_Click(this, new RoutedEventArgs());
                    return;
                default:
                    BtnMakeMods_Click(this, new RoutedEventArgs());
                    return;
            }
        }

        public void OpenDeepRoute(string route)
        {
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;
            Activate();
            var norm = (route ?? "").Trim('/').ToLowerInvariant();
            switch (norm)
            {
                case "manage-mods":
                    BtnManageMods_Click(this, new RoutedEventArgs());
                    return;
                case "download-mods":
                    BtnDownloadMods_Click(this, new RoutedEventArgs());
                    return;
                case "configure":
                    BtnConfigure_Click(this, new RoutedEventArgs());
                    return;
                case "settings":
                    BtnSettings_Click(this, new RoutedEventArgs());
                    return;
                case "settings/developer-setup":
                case "developer-setup":
                    BtnSettings_Click(this, new RoutedEventArgs());
                    {
                        var devWin = new DeveloperWorkspaceWindow(ResolveShellRoot()) { Owner = this };
                        devWin.ShowDialog();
                    }
                    return;
                case "news":
                    BtnNews_Click(this, new RoutedEventArgs());
                    return;
                case "credits":
                    BtnCredits_Click(this, new RoutedEventArgs());
                    return;
                case "make-mods":
                    BtnMakeMods_Click(this, new RoutedEventArgs());
                    return;
                case "make-mods/create-character":
                    BtnMakeMods_Click(this, new RoutedEventArgs());
                    _ = _makeMods?.OpenCreateCharacterAsync();
                    return;
                case "make-mods/create-stage":
                    BtnMakeMods_Click(this, new RoutedEventArgs());
                    _ = _makeMods?.OpenCreateStageAsync();
                    return;
                case "make-mods/new-event":
                    BtnMakeMods_Click(this, new RoutedEventArgs());
                    _ = _makeMods?.OpenNewEventAsync();
                    return;
            }

            if (norm.StartsWith("make-mods/", StringComparison.Ordinal))
            {
                var panel = norm["make-mods/".Length..] switch
                {
                    "edit-css-icon" => "editCssIcon",
                    "stage-background" => "stageBg",
                    "costume-recolor" => "costumeRecolor",
                    "compile-event" => "compile",
                    "music" or "jukebox" => "jukebox",
                    "intros" => "intros",
                    "menu-background" => "menuBg",
                    "import-character" => "importCharacter",
                    "import-stage" => "importStage",
                    "import-mod-pack" => "importPack",
                    "edit-info" or "edit-mod-info" => "packageEdit",
                    "package" or "package-mod" => "packageZip",
                    "convert-fla" or "convert-to-fla" => "decompile",
                    "compile-folder" or "compile-mod-folder" => "compileFolder",
                    "pressor" => "pressor",
                    _ => "home"
                };
                BtnMakeMods_Click(this, new RoutedEventArgs());
                if (panel != "home")
                    _makeMods?.OpenPanel(panel);
            }
        }

        private void OpenCliInstall(string target)
        {
            if (string.IsNullOrWhiteSpace(target))
                return;
            if (ProtocolService.IsOneClickLaunch(target))
                return;
            if (ProtocolService.TryParse(target, out _))
            {
                ReceiveOneClick(target);
                return;
            }
            BtnDownloadMods_Click(this, new RoutedEventArgs());
        }

        private void BtnConfigure_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var shell = ResolveShellRoot();
                if (shell == null)
                {
                    MessageBox.Show("Could not find SSF2 Shell. Open Settings and set the SSF2 Shell folder.",
                        "Configure", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                var dlg = new ConfigureLaunchWindow(_settings, shell)
                {
                    IsHosted = true
                };
                dlg.HostedClose += (_, _) =>
                {
                    RefreshPlayLabel();
                    LeavePage();
                };
                dlg.OpenIntrosRequested += (_, _) =>
                {
                    LeavePage();
                    OpenDeepRoute("make-mods/intros");
                };
                ShowHosted("Configure", dlg);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Configure", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnDebug_Click(object sender, RoutedEventArgs e)
        {
            var shell = ResolveShellRoot();
            _debugSessionActive = true;
            _debugSawGame = false;
            _logOpenedByFollow = true;
            if (!string.IsNullOrWhiteSpace(shell))
                ShellConfigureLaunchService.SyncAirDebugFile(shell, true);
            OpenLogWindow(ssf2ErrorsOnly: false, activate: true, debugSession: true);
            BtnPlay_Click(sender, e);
        }

        private async Task RunStreamCommandAsync(string command, string label)
        {
            if (_busy) return;
            SetBusy(true);
            SetStatus(label, "Opening editor + SSF2 Stream…");
            try
            {
                var status = ModdingToolchainService.GetStatus();
                if (!status.StreamInstalled || !status.As3mxmlInstalled || ModdingToolchainService.BundledStreamNeedsInstall())
                {
                    var setup = await ModdingToolchainService.SetupModdingToolsAsync(
                        new Progress<string>(s => SetStatus(label, s)));
                    if (!setup.Ok)
                    {
                        MessageBox.Show(setup.Message, label, MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }

                var (ok, msg) = await ModdingToolchainService.OpenShellAndRunStreamCommandAsync(command);
                SetStatus(label, msg, 1);
                if (!ok)
                    MessageBox.Show(msg, label, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, label, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetBusy(false);
                Progress.IsIndeterminate = false;
            }
        }

        private void WarmMakeModsOnIdle()
        {
            try
            {
                if (_makeMods != null)
                    return;
                var shell = ResolveShellRoot();
                if (!string.IsNullOrWhiteSpace(shell))
                    EnsureMakeMods(shell);
            }
            catch { }
        }

        private void EnsureMakeMods(string shell)
        {
            if (_makeMods != null && _makeModsPage != null
                && string.Equals(_makeModsShell, shell, StringComparison.OrdinalIgnoreCase))
                return;

            if (_makeMods != null)
            {
                try { _makeMods.OnLeaveHosted(); } catch { }
                try { _makeMods.Close(); } catch { }
                _makeMods = null;
                _makeModsPage = null;
            }

            _makeModsShell = shell;
            _makeMods = new MakeModsWindow(shell);
            _makeMods.SectionChanged += SyncMakeTrail;
            _makeMods.PlayInManager = (songs, index) =>
            {
                var (queue, at) = LauncherMusicUi.PreviewQueue(_miniPlayer.Queue, _musicCache?.Songs, songs, index);
                if (queue.Count == 0) return;
                _miniPlayer.PlayTrack(queue[at], queue);
            };
            _makeModsPage = _makeMods.Content as UIElement ?? new TextBlock { Text = "Make Mods" };
            _makeMods.Content = null;
            if (_makeModsPage is System.Windows.Controls.Panel panel)
                panel.Background = Brushes.Transparent;
            _makeMods.WarmRosterInBackground();
        }

        private void BtnMakeMods_Click(object sender, RoutedEventArgs e)
        {
            var shell = ResolveShellRoot();
            if (shell == null)
            {
                MessageBox.Show("Could not find SSF2 Shell. Open Settings and set the SSF2 Shell folder.",
                    "Make Mods", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            EnsureMakeMods(shell);
            _makeMods!.OpenPanel("home");
            ShowPage("Make Mods", _makeModsPage!);
            SyncMakeTrail();
        }

        private void BtnManageMods_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var shell = ResolveShellRoot();
                if (shell == null)
                {
                    MessageBox.Show("Could not find SSF2 Shell. Open Settings and set the SSF2 Shell folder.",
                        "Manage Mods", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                _manageMods = new ManageModsWindow(shell) { IsHosted = true };
                _manageMods.HostedClose += (_, _) => LeavePage();
                _manageMods.SectionChanged += SyncManageTrail;
                ShowHosted("Manage Mods", _manageMods);
                SyncManageTrail();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Manage Mods", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnDownloadMods_Click(object sender, RoutedEventArgs e)
        {
            var shell = ResolveShellRoot();
            if (shell == null)
            {
                MessageBox.Show("Could not find SSF2 Shell. Open Settings and set the SSF2 Shell folder.",
                    "Download Mods", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (_downloadMods == null || !string.Equals(_downloadModsShell, shell, StringComparison.OrdinalIgnoreCase))
            {
                _downloadModsShell = shell;
                _downloadMods = new DownloadModsPage(shell);
            }
            ShowPage("Download Mods", _downloadMods);
        }

        private void BtnSettings_Click(object sender, RoutedEventArgs e)
        {
            ShowHosted("Settings", new SettingsWindow());
        }

        private void BtnCredits_Click(object sender, RoutedEventArgs e)
        {
            ShowPage("Credits", new CreditsPage(ResolveShellRoot()));
        }

        private void BtnNews_Click(object sender, RoutedEventArgs e)
        {
            ShowPage("News", new NewsPage());
        }

        private void UpdateLauncherMiniPlayer()
        {
            var cur = _miniPlayer.Current;
            SetLauncherMarqueeText(LauncherMusicUi.TrackLabel(cur));
            // Segoe MDL2: Play E768, Pause E769, Repeat E8EE, Repeat one E8ED, Shuffle E8B1, Forward E72A
            if (BtnLauncherMiniPlay != null)
                BtnLauncherMiniPlay.Content = WineEnvironment.Icon(_miniPlayer.IsPlaying ? "\uE769" : "\uE768");
            if (BtnLauncherMiniLoop != null)
            {
                BtnLauncherMiniLoop.Content = WineEnvironment.Icon(_miniPlayer.RepeatMode switch
                {
                    MusicRepeatMode.One => "\uE8ED",
                    MusicRepeatMode.All => "\uE8EE",
                    MusicRepeatMode.Shuffle => "\uE8B1",
                    _ => "\uE72A"
                });
                BtnLauncherMiniLoop.ToolTip = _miniPlayer.RepeatMode switch
                {
                    MusicRepeatMode.One => "Loop: one track",
                    MusicRepeatMode.All => "Loop: playlist",
                    MusicRepeatMode.Shuffle => "Shuffle",
                    _ => "Loop: off"
                };
            }
            BindLauncherSongCombo();
            UpdateLauncherMiniProgress();
            if (LauncherMiniVisualizer != null)
                LauncherMiniVisualizer.Visibility =
                    (_miniPlayer.IsPlaying || cur != null) ? Visibility.Visible : Visibility.Collapsed;
            UpdateRailMusicVisualizer();
        }

        private void BindLauncherSongCombo(bool forceList = false)
        {
            if (CmbLauncherMiniSongs == null) return;
            _launcherSongComboQuiet = true;
            try
            {
                var songs = LauncherMusicUi.PickerSongs(_miniPlayer.Queue);
                if (forceList || CmbLauncherMiniSongs.ItemsSource == null
                    || CmbLauncherMiniSongs.Items.Count != songs.Count)
                {
                    CmbLauncherMiniSongs.ItemsSource = songs;
                }
                var cur = _miniPlayer.Current;
                if (cur != null && CmbLauncherMiniSongs.ItemsSource is System.Collections.IEnumerable items)
                {
                    CachedSongInfo? match = null;
                    foreach (var obj in items)
                    {
                        if (obj is CachedSongInfo s
                            && s.Id.Equals(cur.Id, StringComparison.OrdinalIgnoreCase))
                        {
                            match = s;
                            break;
                        }
                    }
                    if (match != null)
                        CmbLauncherMiniSongs.SelectedItem = match;
                }
            }
            finally
            {
                _launcherSongComboQuiet = false;
            }
        }

        private void UpdateLauncherMiniProgress()
        {
            var pos = _miniPlayer.Position;
            var dur = _miniPlayer.DisplayDuration;
            if (TxtLauncherMiniDuration != null)
                TxtLauncherMiniDuration.Text = dur > TimeSpan.Zero
                    ? LauncherMusicUi.FormatTrackTime(dur) : "0:00";

            if (_launcherSeekDragging || DateTime.UtcNow < _suppressLauncherProgressUntilUtc)
            {
                if (TxtLauncherMiniTime != null && SldLauncherMiniSeek != null && dur.TotalMilliseconds > 0)
                {
                    var hold = LauncherMusicUi.SeekFromRatio(SldLauncherMiniSeek.Value / 1000.0, dur);
                    TxtLauncherMiniTime.Text = LauncherMusicUi.FormatTrackTime(hold);
                }
                return;
            }

            if (TxtLauncherMiniTime != null)
                TxtLauncherMiniTime.Text = LauncherMusicUi.FormatTrackTime(pos);
            if (SldLauncherMiniSeek != null)
                SldLauncherMiniSeek.Value = LauncherMusicUi.SeekRatio(pos, dur) * 1000.0;
        }

        private void UpdateLauncherMiniVisualizer()
        {
            DrawMiniBars();
            UpdateRailMusicVisualizer();
        }

        private Brush GetMiniVizBrush()
        {
            if (_vizMiniBrush != null) return _vizMiniBrush;
            try
            {
                var accent = (Brush)FindResource("AccentBrush");
                var fill = accent.Clone();
                fill.Opacity = 0.55;
                if (fill.CanFreeze) fill.Freeze();
                _vizMiniBrush = fill;
            }
            catch
            {
                var fallback = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0x8C, 0x1E, 0x90, 0xFF));
                fallback.Freeze();
                _vizMiniBrush = fallback;
            }
            return _vizMiniBrush;
        }

        private Brush GetRailVizBrush()
        {
            if (_vizRailBrush != null) return _vizRailBrush;
            try
            {
                var accent = (Brush)FindResource("AccentBrush");
                var fill = accent.Clone();
                fill.Opacity = 0.9;
                if (fill.CanFreeze) fill.Freeze();
                _vizRailBrush = fill;
            }
            catch
            {
                var fallback = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0xE6, 0x1E, 0x90, 0xFF));
                fallback.Freeze();
                _vizRailBrush = fallback;
            }
            return _vizRailBrush;
        }

        private void DrawMiniBars()
        {
            if (LauncherMiniVisualizer == null || (!IsLauncherHomeActive() && !MiniPlayerPopup.IsOpen)) return;
            var w = LauncherMiniVisualizer.ActualWidth;
            var h = LauncherMiniVisualizer.ActualHeight;
            if (w <= 1 || h <= 1) return;
            var bars = _miniPlayer.VisualizerBars;
            var n = bars.Length;
            var gap = 2.0;
            var barW = Math.Max(2.5, (w - gap * (n - 1)) / n);
            var maxBarH = h * 0.92;
            var fill = GetMiniVizBrush();
            while (LauncherMiniVisualizer.Children.Count < n)
            {
                var idx = LauncherMiniVisualizer.Children.Count;
                var rect = new WpfRectangle
                {
                    RadiusX = 1.5,
                    RadiusY = 1.5,
                    Width = barW,
                    Height = maxBarH,
                    Fill = fill,
                    RenderTransformOrigin = new System.Windows.Point(0.5, 1),
                    RenderTransform = new ScaleTransform(1, 0.05)
                };
                Canvas.SetLeft(rect, idx * (barW + gap));
                Canvas.SetTop(rect, h - maxBarH);
                LauncherMiniVisualizer.Children.Add(rect);
            }
            for (var i = 0; i < n; i++)
            {
                if (LauncherMiniVisualizer.Children[i] is not WpfRectangle rect) continue;
                if (!ReferenceEquals(rect.Fill, fill)) rect.Fill = fill;
                if (Math.Abs(rect.Width - barW) > 0.2 || Math.Abs(rect.Height - maxBarH) > 0.2)
                {
                    rect.Width = barW;
                    rect.Height = maxBarH;
                    Canvas.SetLeft(rect, i * (barW + gap));
                    Canvas.SetTop(rect, h - maxBarH);
                }
                if (rect.RenderTransform is ScaleTransform scale)
                    scale.ScaleY = Math.Max(0.05, bars[i]);
            }
        }

        private void UpdateRailMusicVisualizer()
        {
            if (RailMusicViz == null || TxtRailMusicIcon == null)
                return;
            var playing = _miniPlayer.IsPlaying;
            TxtRailMusicIcon.Visibility = playing ? Visibility.Collapsed : Visibility.Visible;
            RailMusicViz.Visibility = playing ? Visibility.Visible : Visibility.Collapsed;
            if (!playing)
                return;
            const double w = 18;
            const double h = 16;
            const int n = 4;
            var bars = _miniPlayer.VisualizerBars;
            var gap = 1.0;
            var barW = (w - gap * (n - 1)) / n;
            var maxBarH = h * 0.92;
            var fill = GetRailVizBrush();
            while (RailMusicViz.Children.Count < n)
            {
                var idx = RailMusicViz.Children.Count;
                var rect = new WpfRectangle
                {
                    RadiusX = 1,
                    RadiusY = 1,
                    Width = barW,
                    Height = maxBarH,
                    Fill = fill,
                    RenderTransformOrigin = new System.Windows.Point(0.5, 1),
                    RenderTransform = new ScaleTransform(1, 0.08)
                };
                Canvas.SetLeft(rect, idx * (barW + gap));
                Canvas.SetTop(rect, h - maxBarH);
                RailMusicViz.Children.Add(rect);
            }
            for (var i = 0; i < n; i++)
            {
                if (RailMusicViz.Children[i] is not WpfRectangle rect) continue;
                if (!ReferenceEquals(rect.Fill, fill)) rect.Fill = fill;
                var sample = bars.Length == 0 ? 0 : bars[Math.Min(bars.Length - 1, i * bars.Length / n)];
                if (rect.RenderTransform is ScaleTransform scale)
                    scale.ScaleY = Math.Max(0.08, sample);
            }
        }

        private void SetLauncherMarqueeText(string text)
        {
            if (TxtLauncherMiniTrack == null || LauncherMiniMarqueeClip == null) return;
            if (!string.Equals(_marqueeText, text, StringComparison.Ordinal))
            {
                _marqueeText = text;
                TxtLauncherMiniTrack.Text = text;
                // Always start at the beginning of the title (fixes mid-string clipping).
                _marqueeOffset = 0;
                _marqueeHoldFrames = 45; // ~1.5s pause so the full start is readable
                if (LauncherMiniMarqueeShift != null)
                    LauncherMiniMarqueeShift.X = 0;
            }

            TxtLauncherMiniTrack.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
            var textW = TxtLauncherMiniTrack.DesiredSize.Width;
            var clipW = LauncherMiniMarqueeClip.ActualWidth;
            if (clipW <= 1) clipW = 160;
            if (textW <= clipW + 4)
            {
                _marqueeNeedsScroll = false;
                if (_marqueeTimer != null)
                {
                    _marqueeTimer.Stop();
                    _marqueeTimer = null;
                }
                if (LauncherMiniMarqueeShift != null)
                    LauncherMiniMarqueeShift.X = 0;
                return;
            }

            _marqueeNeedsScroll = true;
            if (_marqueeTimer == null)
            {
                _marqueeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
                _marqueeTimer.Tick += (_, _) => TickLauncherMarquee();
            }
            if ((IsLauncherHomeActive() || MiniPlayerPopup.IsOpen) && !_marqueeTimer.IsEnabled)
                _marqueeTimer.Start();
        }

        private void TickLauncherMarquee()
        {
            if (TxtLauncherMiniTrack == null || LauncherMiniMarqueeClip == null || LauncherMiniMarqueeShift == null) return;
            var textW = TxtLauncherMiniTrack.DesiredSize.Width;
            var clipW = Math.Max(1, LauncherMiniMarqueeClip.ActualWidth);
            if (textW <= clipW + 4)
            {
                LauncherMiniMarqueeShift.X = 0;
                return;
            }
            if (_marqueeHoldFrames > 0)
            {
                _marqueeHoldFrames--;
                LauncherMiniMarqueeShift.X = 0;
                return;
            }
            _marqueeOffset -= 0.85;
            if (_marqueeOffset < -(textW + 24))
            {
                _marqueeOffset = 0;
                _marqueeHoldFrames = 40;
            }
            LauncherMiniMarqueeShift.X = _marqueeOffset;
        }

        private async Task<bool> EnsureMiniPreviewAsync(CachedSongInfo song)
        {
            var path = await _musicCacheSvc.EnsurePreviewMp3Async(song, null);
            if (path == null || !File.Exists(path))
                return false;
            song.PreviewMp3Path = path;
            if (_musicCache != null)
                _musicCacheSvc.Save(_musicCache);
            return true;
        }

        /// <summary>Extract next/prev MP3s in the background so Next is not stuck on FFDec.</summary>
        private async Task PrefetchNeighborPreviewsAsync()
        {
            var gen = ++_prefetchGen;
            var queue = _miniPlayer.Queue;
            if (queue.Count == 0) return;
            var idx = _miniPlayer.Index;
            var order = new[] { idx + 1, idx + 2, idx - 1 }
                .Select(i => ((i % queue.Count) + queue.Count) % queue.Count)
                .Distinct()
                .Where(i => i != idx)
                .Take(3)
                .ToList();
            foreach (var i in order)
            {
                if (gen != _prefetchGen) return;
                var song = queue[i];
                if (!string.IsNullOrWhiteSpace(song.PreviewMp3Path) && File.Exists(song.PreviewMp3Path))
                    continue;
                try { await EnsureMiniPreviewAsync(song); }
                catch { /* prefetch best-effort */ }
            }
        }

        private void RememberMiniSong()
        {
            if (!_miniQueueReady || _musicCache == null)
                return;
            var before = _musicCache.LastPlayedSongId;
            LauncherMusicUi.RememberLastSong(_musicCache, _miniPlayer.Current, _miniPlayer.Queue);
            if (!string.Equals(before, _musicCache.LastPlayedSongId, StringComparison.OrdinalIgnoreCase))
                _musicCacheSvc.Save(_musicCache);
        }

        /// <summary>Show the saved song list, then refresh names and new tracks off the window thread.</summary>
        private async Task<bool> EnsureMiniQueueAsync()
        {
            if (_miniPlayer.Queue.Count > 0)
                return true;
            var shell = ResolveShellRoot();
            if (string.IsNullOrWhiteSpace(shell) || !Directory.Exists(shell))
            {
                SetStatus("Music", "Set the SSF2 Shell folder first.");
                return false;
            }

            MusicLibraryCache? cached;
            try
            {
                cached = await Task.Run(() => _musicCacheSvc.Load(shell));
            }
            catch (Exception ex)
            {
                SetStatus("Music", "Could not read Shell music: " + ex.Message);
                return false;
            }

            if (cached?.Songs is { Count: > 0 })
            {
                ShowMiniQueue(cached);
                _ = RefreshMiniLibraryAsync(shell);
                return true;
            }

            try
            {
                var built = await Task.Run(() => _musicCacheSvc.EnsureFastLibrary(shell));
                return ShowMiniQueue(built);
            }
            catch (Exception ex)
            {
                SetStatus("Music", "Could not read Shell music: " + ex.Message);
                return false;
            }
        }

        private bool ShowMiniQueue(MusicLibraryCache cache)
        {
            _musicCache = cache;
            var songs = cache.Songs;
            if (songs == null || songs.Count == 0)
            {
                SetStatus("Music", "No songs in this Shell yet. Add music in Make Mods → Music.");
                return false;
            }

            var ordered = LauncherMusicUi.PickerSongs(songs);
            var start = 0;
            if (!string.IsNullOrWhiteSpace(cache.LastPlayedSongId))
            {
                for (var i = 0; i < ordered.Count; i++)
                {
                    if (ordered[i].Id.Equals(cache.LastPlayedSongId, StringComparison.OrdinalIgnoreCase))
                    {
                        start = i;
                        break;
                    }
                }
            }
            _miniPlayer.SetQueue(ordered, start);
            _miniQueueReady = true;
            BindLauncherSongCombo(forceList: true);
            return true;
        }

        private async Task RefreshMiniLibraryAsync(string shell)
        {
            try
            {
                var refreshed = await Task.Run(() => _musicCacheSvc.EnsureFastLibrary(shell));
                await Dispatcher.InvokeAsync(() =>
                {
                    if (_miniPlayer.IsPlaying)
                    {
                        _musicCache = refreshed;
                        return;
                    }
                    var before = string.Join("|", _miniPlayer.Queue.Select(s => s.Id + "\t" + s.DisplayLabel));
                    var after = string.Join("|", LauncherMusicUi.PickerSongs(refreshed.Songs).Select(s => s.Id + "\t" + s.DisplayLabel));
                    if (before == after)
                    {
                        _musicCache = refreshed;
                        return;
                    }
                    ShowMiniQueue(refreshed);
                });
            }
            catch
            {
                /* keep the list already on screen */
            }
        }

        /// <summary>
        /// Preview scrub on the glass bar. Only commits to MediaPlayer when <paramref name="commit"/>
        /// is true — mid-drag seeks Pause/Play every move and stutter hard.
        /// </summary>
        private void ApplyLauncherSeekFromHit(double x, double width, bool commit)
        {
            if (SldLauncherMiniSeek == null) return;
            var dur = _miniPlayer.DisplayDuration;
            if (dur.TotalMilliseconds <= 0) return;
            var ratio = Math.Clamp(x / Math.Max(1.0, width), 0, 1);
            SldLauncherMiniSeek.Value = ratio * 1000.0;
            var at = LauncherMusicUi.SeekFromRatio(ratio, dur);
            if (TxtLauncherMiniTime != null)
                TxtLauncherMiniTime.Text = LauncherMusicUi.FormatTrackTime(at);
            if (!commit) return;
            _lastLauncherSeekUtc = DateTime.UtcNow;
            _suppressLauncherProgressUntilUtc = DateTime.UtcNow.AddMilliseconds(1500);
            _miniPlayer.SeekDisplay(at);
            if (_musicSyncMuted)
                PushSyncedSeek(at.TotalMilliseconds);
        }

        private void EndLauncherSeekDrag(UIElement? hit, bool seek)
        {
            if (seek && SldLauncherMiniSeek != null && LauncherMiniSeekHit != null)
            {
                var ratio = SldLauncherMiniSeek.Value / 1000.0;
                ApplyLauncherSeekFromHit(ratio * Math.Max(1, LauncherMiniSeekHit.ActualWidth),
                    Math.Max(1, LauncherMiniSeekHit.ActualWidth), commit: true);
            }
            if (hit != null && hit.IsMouseCaptured)
                hit.ReleaseMouseCapture();
            _launcherSeekDragging = false;
            _suppressLauncherProgressUntilUtc = DateTime.UtcNow.AddMilliseconds(1500);
        }

        private void LauncherMiniSeek_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is not UIElement hit) return;
            _launcherSeekDragging = true;
            var pos = e.GetPosition(hit);
            var width = hit is FrameworkElement fe ? fe.ActualWidth : 0;
            // UI-only while the thumb moves; commit on mouse-up.
            ApplyLauncherSeekFromHit(pos.X, width, commit: false);
            hit.CaptureMouse();
            e.Handled = true;
        }

        private void LauncherMiniSeek_PreviewMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (!_launcherSeekDragging || sender is not UIElement hit) return;
            if (e.LeftButton != MouseButtonState.Pressed) return;
            var pos = e.GetPosition(hit);
            var width = hit is FrameworkElement fe ? fe.ActualWidth : 0;
            ApplyLauncherSeekFromHit(pos.X, width, commit: false);
        }

        private void LauncherMiniSeek_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            EndLauncherSeekDrag(sender as UIElement, seek: true);
            e.Handled = true;
        }

        private void LauncherMiniSeek_LostMouseCapture(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (_launcherSeekDragging)
                EndLauncherSeekDrag(sender as UIElement, seek: true);
        }

        private void BtnLauncherMiniVolume_Click(object sender, RoutedEventArgs e)
        {
            if (PopLauncherVolume == null) return;
            PopLauncherVolume.IsOpen = !PopLauncherVolume.IsOpen;
        }

        private void SldLauncherMiniVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!IsLoaded) return;
            _settings.SetMiniPlayerVolume(e.NewValue);
            if (_musicSyncMuted)
                return;
            _miniPlayer.Volume = e.NewValue;
        }

        private async void CmbLauncherMiniSongs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_launcherSongComboQuiet) return;
            if (CmbLauncherMiniSongs?.SelectedItem is not CachedSongInfo song) return;
            try
            {
                if (!await EnsureMiniQueueAsync()) return;
                if (_miniPlayer.Current?.Id.Equals(song.Id, StringComparison.OrdinalIgnoreCase) == true
                    && _miniPlayer.IsPlaying)
                    return;
                SetLauncherMarqueeText("Loading…");
                _miniPlayer.PlayTrack(song, _miniPlayer.Queue.Count > 0 ? _miniPlayer.Queue : null);
                if (_musicSyncMuted)
                    PushSyncedSong(song.Id);
                UpdateLauncherMiniPlayer();
                _ = PrefetchNeighborPreviewsAsync();
            }
            catch (Exception ex)
            {
                SetStatus("Music", ex.Message);
            }
        }

        private async void BtnLauncherMiniPlay_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!await EnsureMiniQueueAsync())
                    return;
                if (_miniPlayer.Current == null)
                    return;
                SetLauncherMarqueeText("Loading…");
                _miniPlayer.TogglePlayPause();
                if (_musicSyncMuted)
                {
                    if (_miniPlayer.IsPlaying)
                        PushSyncedResume();
                    else
                        PushSyncedPause();
                }
                UpdateLauncherMiniPlayer();
                _ = PrefetchNeighborPreviewsAsync();
            }
            catch (Exception ex)
            {
                SetStatus("Music", ex.Message);
                UpdateLauncherMiniPlayer();
            }
        }

        private async void BtnLauncherMiniPrev_Click(object sender, RoutedEventArgs e)
        {
            if (!await EnsureMiniQueueAsync()) return;
            _miniPlayer.Previous();
            if (_musicSyncMuted && _miniPlayer.Current != null)
                PushSyncedSong(_miniPlayer.Current.Id);
            UpdateLauncherMiniPlayer();
        }

        private async void BtnLauncherMiniNext_Click(object sender, RoutedEventArgs e)
        {
            if (!await EnsureMiniQueueAsync()) return;
            _miniPlayer.Next();
            if (_musicSyncMuted && _miniPlayer.Current != null)
                PushSyncedSong(_miniPlayer.Current.Id);
            UpdateLauncherMiniPlayer();
        }

        private void BtnLauncherMiniLoop_Click(object sender, RoutedEventArgs e)
        {
            _miniPlayer.ToggleRepeat();
            UpdateLauncherMiniPlayer();
        }

        private void BeginMusicSyncMuted()
        {
            if (!_settings.GetSyncMusicWithGame() || _musicSyncMuted)
                return;
            _musicSyncWasPlaying = _miniPlayer.IsPlaying;
            _musicSyncPushed = false;
            _musicSyncHoldTicks = 0;
            _musicSyncSentId = null;
            _miniPlayer.Volume = 0;
            if (_miniPlayer.IsPlaying)
                _miniPlayer.Pause();
            _musicSyncMuted = true;
        }

        private void HandleNowPlayingUpdate(string shell, string raw, DateTime writeUtc)
        {
            if (!_settings.GetSyncMusicWithGame() || !GamePresenceMonitor.IsGameRunning)
            {
                EndMusicSync();
                return;
            }
            BeginMusicSyncMuted();
            if (_musicSyncLaunchUtc != DateTime.MinValue && writeUtc <= _musicSyncLaunchUtc)
                return;
            string? id;
            string? name;
            JObject now;
            try
            {
                now = JObject.Parse(raw);
                id = now["id"]?.ToString();
                name = now["name"]?.ToString();
            }
            catch
            {
                return;
            }
            var songs = _musicCache?.Songs;
            if (songs == null || songs.Count == 0)
                songs = _miniPlayer.Queue.ToList();
            var reported = MusicSync.Find(songs, id, name);
            var gamePaused = now["paused"]?.Value<bool>() ?? false;
            if (reported == null)
                return;
            if (_musicSyncPushed)
            {
                _musicSyncHoldTicks++;
                if (MusicSync.IdMatch(reported.Id, _musicSyncSentId) || _musicSyncHoldTicks > 6)
                {
                    _musicSyncPushed = false;
                    _musicSyncHoldTicks = 0;
                }
                else
                {
                    return;
                }
            }
            if (MusicSync.Same(_miniPlayer.Current, reported))
            {
                MirrorJukeboxPause(gamePaused);
                return;
            }
            var queue = _miniPlayer.Queue.Count > 0 ? _miniPlayer.Queue : songs;
            _miniPlayer.PlayTrack(reported, queue);
            _miniPlayer.Volume = 0;
            if (gamePaused)
                _miniPlayer.Pause();
        }

        private void MirrorJukeboxPause(bool paused)
        {
            if ((DateTime.UtcNow - _musicSyncCommandUtc).TotalMilliseconds < 1500)
                return;
            var play = MusicSync.ShouldPlay(paused, _miniPlayer.IsPlaying);
            if (play == null || (play == true && _miniPlayer.Current == null))
                return;
            if (play == true)
                _miniPlayer.Play();
            else
                _miniPlayer.Pause();
        }

        private void NoteMusicSyncCommand()
        {
            _musicSyncCommandUtc = DateTime.UtcNow;
        }

        private void PushSyncedSong(string id)
        {
            var shell = ResolveShellRoot();
            if (shell == null || string.IsNullOrWhiteSpace(id))
                return;
            NoteMusicSyncCommand();
            try
            {
                ShellConfigureLaunchService.SendLiveOp(shell, "previewMusic", new JObject
                {
                    ["musicId"] = id,
                    ["id"] = id,
                    ["force"] = true,
                    ["positionMs"] = Math.Max(0, _miniPlayer.Position.TotalMilliseconds)
                });
                _musicSyncSentId = id;
            }
            catch
            {
            }
        }

        private void PushSyncedPause()
        {
            var shell = ResolveShellRoot();
            if (shell == null)
                return;
            NoteMusicSyncCommand();
            try
            {
                ShellConfigureLaunchService.SendLiveOp(shell, "pauseMusic", new JObject());
            }
            catch
            {
            }
        }

        private void PushSyncedResume()
        {
            var shell = ResolveShellRoot();
            if (shell == null || _miniPlayer.Current == null)
                return;
            NoteMusicSyncCommand();
            try
            {
                ShellConfigureLaunchService.SendLiveOp(shell, "resumeMusic", new JObject
                {
                    ["positionMs"] = Math.Max(0, _miniPlayer.Position.TotalMilliseconds)
                });
            }
            catch
            {
            }
        }

        private void PushSyncedSeek(double positionMs)
        {
            var shell = ResolveShellRoot();
            if (shell == null || positionMs < 0)
                return;
            NoteMusicSyncCommand();
            try
            {
                ShellConfigureLaunchService.SendLiveOp(shell, "seekMusic", new JObject
                {
                    ["positionMs"] = positionMs
                });
            }
            catch
            {
            }
        }

        private void EndMusicSync()
        {
            if (!_musicSyncMuted)
                return;
            _musicSyncMuted = false;
            _musicSyncPushed = false;
            _musicSyncHoldTicks = 0;
            _musicSyncSentId = null;
            _miniPlayer.Volume = _settings.GetMiniPlayerVolume();
            _miniPlayer.Pause();
            _musicSyncWasPlaying = false;
        }

        private void BtnDiscord_Click(object sender, RoutedEventArgs e)
        {
            Process.Start(new ProcessStartInfo("https://discord.gg/yVPkqKQsx2") { UseShellExecute = true });
        }

        private void BtnFeedback_Click(object sender, RoutedEventArgs e)
        {
            Process.Start(new ProcessStartInfo("https://forms.gle/hhJgq2jsRFkGoysU9") { UseShellExecute = true });
        }

        private void BtnSupport_Click(object sender, RoutedEventArgs e)
        {
            Process.Start(new ProcessStartInfo("https://ko-fi.com/justwex") { UseShellExecute = true });
        }

        private void BtnOpenDocs_Click(object sender, RoutedEventArgs e)
        {
            Process.Start(new ProcessStartInfo("https://ssf2-mods-official.github.io/SSF2ModManager/")
            {
                UseShellExecute = true
            });
        }

        private static string FormatLogError(Exception ex)
        {
            var inner = ex;
            while (inner.InnerException != null)
                inner = inner.InnerException;
            return inner == ex ? ex.Message : ex.Message + "\n\n" + inner.Message;
        }

        private void RefreshPlayLabel()
        {
            if (BtnPlay == null)
                return;
            if (TxtPlayLabel != null)
            {
                var shell = ResolveShellRoot();
                var remember = shell != null
                    && ShellConfigureLaunchService.TryReadRemember(shell, out var on)
                    && on;
                TxtPlayLabel.Text = remember ? "Play*" : "Play";
            }
        }

        private void LinkOpenLog_Click(object sender, RoutedEventArgs e) => OpenLogWindow();

        /// <summary>
        /// Opens the log first when "open with SSF2" is on, without taking focus,
        /// so the game window that starts next stays on top.
        /// </summary>
        public static void ShowLogBeforeGame()
        {
            foreach (Window w in System.Windows.Application.Current.Windows)
            {
                if (w is LauncherWindow launcher)
                {
                    launcher.ShowLogBeforeGameInstance();
                    return;
                }
            }
        }

        private void ShowLogBeforeGameInstance()
        {
            if (!_settings.GetOpenLogWithGame())
                return;
            if (_logWindow == null)
            {
                OpenLogWindow(activate: false);
                _logOpenedByFollow = true;
            }
            _sawGame = true;
        }

        private void OpenLogWindow(bool ssf2ErrorsOnly = false, bool activate = true, bool debugSession = false)
        {
            try
            {
                DevFileLog.SetEnabled(true);
                var shell = ResolveShellRoot();
                if (_logWindow != null)
                {
                    if (_logWindow.WindowState == WindowState.Minimized)
                        _logWindow.WindowState = WindowState.Normal;
                    if (ssf2ErrorsOnly)
                        _logWindow.ShowSsf2ErrorsOnly();
                    else if (debugSession)
                        _logWindow.ApplyDebugSessionFilters();
                    if (activate)
                        _logWindow.Activate();
                    return;
                }
                _logWindow = new LauncherLogWindow(shell, ssf2ErrorsOnly);
                _logWindow.ShowActivated = activate;
                if (debugSession && !ssf2ErrorsOnly)
                    _logWindow.ApplyDebugSessionFilters();
                _logWindow.Closed += (_, _) =>
                {
                    _logWindow = null;
                };
                _logWindow.Show();
                if (activate)
                    _logWindow.Activate();
            }
            catch (Exception ex)
            {
                MessageBox.Show(FormatLogError(ex), "Open log", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void HandleGameRunningChanged(bool running)
        {
            if (_debugSessionActive)
            {
                if (running)
                {
                    _debugSawGame = true;
                }
                else if (_debugSawGame)
                {
                    _debugSessionActive = false;
                    _debugSawGame = false;
                    var shell = ResolveShellRoot();
                    if (!string.IsNullOrWhiteSpace(shell))
                        ShellConfigureLaunchService.SyncAirDebugFile(shell, false);
                    if (_logOpenedByFollow)
                    {
                        _logOpenedByFollow = false;
                        try { _logWindow?.Close(); } catch { }
                    }
                }
            }
            _sawGame = running;
        }

        private static void RaiseGameWindow()
        {
            try
            {
                foreach (var name in new[] { "Super Smash Flash 2 Beta", "Super Smash Flash 2", "SSF2" })
                {
                    Process[] procs;
                    try { procs = Process.GetProcessesByName(name); }
                    catch { continue; }
                    try
                    {
                        foreach (var proc in procs)
                        {
                            var hwnd = proc.MainWindowHandle;
                            if (hwnd == IntPtr.Zero)
                                continue;
                            SetForegroundWindow(hwnd);
                            return;
                        }
                    }
                    finally
                    {
                        foreach (var p in procs)
                        {
                            try { p.Dispose(); } catch { }
                        }
                    }
                }
            }
            catch
            {
            }
        }

        private void ShowPage(string title, UIElement page)
        {
            ReleaseHosted();
            _crumbs.Clear();
            _crumbs.Add(new Crumb("Home", LeavePage));
            _crumbs.Add(new Crumb(title, () => { }));
            PageContent.Content = page;
            ApplySectionAccent(title);
            ShowPageChrome();
        }

        private void ShowHosted(string title, Window window)
        {
            ReleaseHosted();
            var page = window.Content as UIElement ?? new TextBlock { Text = title };
            window.Content = null;
            if (page is System.Windows.Controls.Panel panel)
                panel.Background = Brushes.Transparent;
            _hostedWindows.Add(window);
            _crumbs.Clear();
            _crumbs.Add(new Crumb("Home", LeavePage));
            _crumbs.Add(new Crumb(title, () => { }));
            PageContent.Content = page;
            ApplySectionAccent(title);
            ShowPageChrome();
        }

        private void SyncMakeTrail()
        {
            if (_makeMods == null || PageContent.Content != _makeModsPage)
                return;
            _crumbs.Clear();
            _crumbs.Add(new Crumb("Home", LeavePage));
            SectionBar.Visibility = _makeMods.HideTrail ? Visibility.Collapsed : Visibility.Visible;
            if (_makeMods.HideTrail)
            {
                Breadcrumb.Children.Clear();
                return;
            }
            foreach (var step in _makeMods.GetTrail())
            {
                var id = step.Id;
                _crumbs.Add(new Crumb(step.Label, () => _makeMods.OpenPanel(id)));
            }
            RenderCrumbs();
        }

        private void SyncManageTrail()
        {
            if (_manageMods == null || !_hostedWindows.Contains(_manageMods))
                return;
            _crumbs.Clear();
            _crumbs.Add(new Crumb("Home", LeavePage));
            foreach (var step in _manageMods.GetTrail())
            {
                var id = step.Id;
                _crumbs.Add(new Crumb(step.Label, () => _manageMods.OpenSection(id)));
            }
            RenderCrumbs();
        }

        private void ShowPageChrome()
        {
            StopLogoBounce(false);
            _lastActivityUtc = DateTime.UtcNow;
            HomeTiles.Visibility = Visibility.Collapsed;
            PageHost.Visibility = Visibility.Visible;
            if (BtnRailMusic != null)
                BtnRailMusic.Visibility = Visibility.Visible;
            SectionBar.Visibility = Visibility.Visible;
            RenderCrumbs();
            UpdateAnimationActivity();
        }

        private Grid? _playerHome;

        private void BtnRailMusic_Click(object sender, RoutedEventArgs e)
        {
            if (MiniPlayerPopup.IsOpen)
            {
                MiniPlayerPopup.IsOpen = false;
                return;
            }
            if (PlayerCard.Parent is Grid home)
                _playerHome = home;
            if (PlayerCard.Parent is System.Windows.Controls.Panel panel)
                panel.Children.Remove(PlayerCard);
            MiniPlayerPopupHost.Child = PlayerCard;
            MiniPlayerPopup.IsOpen = true;
        }

        private void MiniPlayerPopup_Closed(object? sender, EventArgs e) => ParkPlayerCard();

        private void CloseMiniPlayerPopup()
        {
            if (MiniPlayerPopup != null && MiniPlayerPopup.IsOpen)
                MiniPlayerPopup.IsOpen = false;
            else
                ParkPlayerCard();
        }

        private void ParkPlayerCard()
        {
            if (PlayerCard == null || _playerHome == null || PlayerCard.Parent == _playerHome)
                return;
            if (MiniPlayerPopupHost != null && MiniPlayerPopupHost.Child == PlayerCard)
                MiniPlayerPopupHost.Child = null;
            if (PlayerCard.Parent is System.Windows.Controls.Panel panel)
                panel.Children.Remove(PlayerCard);
            PlayerCard.SetValue(Grid.RowProperty, 0);
            PlayerCard.Margin = new Thickness(3, 3, 3, 0);
            _playerHome.Children.Add(PlayerCard);
        }

        private void LeavePage()
        {
            StopLogoBounce(false);
            _lastActivityUtc = DateTime.UtcNow;
            PageContent.Content = null;
            ReleaseHosted();
            _crumbs.Clear();
            CloseMiniPlayerPopup();
            PageHost.Visibility = Visibility.Collapsed;
            HomeTiles.Visibility = Visibility.Visible;
            if (BtnRailMusic != null)
                BtnRailMusic.Visibility = Visibility.Collapsed;
            RefreshPlayLabel();
            UpdateAnimationActivity();
        }

        private void ReleaseHosted()
        {
            if (_makeMods != null && PageContent.Content == _makeModsPage)
            {
                try { _makeMods.OnLeaveHosted(); } catch { }
            }
            PageContent.Content = null;
            var windows = _hostedWindows.ToList();
            _hostedWindows.Clear();
            if (_manageMods != null && windows.Contains(_manageMods))
                _manageMods = null;
            foreach (var w in windows)
            {
                try { w.Close(); } catch { }
            }
        }

        private void RenderCrumbs()
        {
            Breadcrumb.Children.Clear();
            for (var i = 0; i < _crumbs.Count; i++)
            {
                if (i > 0)
                {
                    Breadcrumb.Children.Add(new TextBlock
                    {
                        Text = "  /  ",
                        VerticalAlignment = VerticalAlignment.Center,
                        Foreground = Brushes.White
                    });
                }
                var crumb = _crumbs[i];
                var last = i == _crumbs.Count - 1;
                if (last)
                {
                    Breadcrumb.Children.Add(new TextBlock
                    {
                        Text = crumb.Label,
                        FontWeight = FontWeights.Normal,
                        VerticalAlignment = VerticalAlignment.Center,
                        Foreground = Brushes.White
                    });
                    continue;
                }
                var btn = new Button
                {
                    Content = crumb.Label,
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand,
                    Foreground = Brushes.White,
                    Padding = new Thickness(0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                var action = crumb.Activate;
                btn.Click += (_, _) => action();
                Breadcrumb.Children.Add(btn);
            }
        }

        private static readonly HashSet<string> SupportedDropExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".zip", ".rar", ".7z", ".ssfe", ".swf", ".ssf"
        };

        private static bool IsSupportedDropPath(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;
            if (Directory.Exists(path))
                return true;
            if (!File.Exists(path))
                return false;
            var ext = Path.GetExtension(path);
            return SupportedDropExtensions.Contains(ext);
        }

        private void Shell_PreviewDragOver(object sender, System.Windows.DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
                return;
            if (e.Data.GetData(System.Windows.DataFormats.FileDrop) is string[] paths && paths.Any(IsSupportedDropPath))
            {
                e.Effects = System.Windows.DragDropEffects.Copy;
                e.Handled = true;
            }
        }

        private async void Shell_Drop(object sender, System.Windows.DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
                return;
            if (e.Data.GetData(System.Windows.DataFormats.FileDrop) is not string[] rawPaths)
                return;
            var paths = rawPaths.Where(IsSupportedDropPath).ToList();
            if (paths.Count == 0)
                return;
            e.Handled = true;

            foreach (var path in paths)
            {
                await ImportDroppedModAsync(path);
            }
        }

        private async System.Threading.Tasks.Task ImportDroppedModAsync(string sourcePath)
        {
            var shell = ResolveShellRoot();
            if (string.IsNullOrWhiteSpace(shell) || !Directory.Exists(shell))
            {
                MessageBox.Show("SSF2 Shell build folder was not found.", "Import mod",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var isFolder = Directory.Exists(sourcePath);
            var label = isFolder ? Path.GetFileName(sourcePath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
                : Path.GetFileNameWithoutExtension(sourcePath);

            LockForWork(true, $"Scanning {label}…");
            try
            {
                if (!isFolder
                    && sourcePath.EndsWith(".ssfe", StringComparison.OrdinalIgnoreCase)
                    && !SsfeSeal.Accept(sourcePath))
                {
                    LockForWork(false, "");
                    MessageBox.Show("That .ssfe package did not pass verification.", "Import mod",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var placed = await System.Threading.Tasks.Task.Run(() => isFolder
                    ? ModPackageService.DeployExtracted(shell, sourcePath, includeSingleGenericMod: true)
                    : ModPackageService.InstallArchive(shell, sourcePath));
                if (placed.Count > 0)
                {
                    LockForWork(false, "");
                    var lines = placed.Select(p => $"{p.Kind} — {p.Name}");
                    MessageBox.Show(
                        $"Installed {placed.Count} mod{(placed.Count == 1 ? "" : "s")}:\n\n" + string.Join("\n", lines),
                        "Import mod", MessageBoxButton.OK, MessageBoxImage.Information);
                    SetStatus("Import mod", $"Installed {placed.Count} mod(s)");
                    return;
                }

                var receipt = await System.Threading.Tasks.Task.Run(() => isFolder
                    ? OneClickReceive.ClassifyDirectory(sourcePath)
                    : OneClickReceive.ClassifyArchive(sourcePath));
                if (!receipt.IsPack)
                {
                    var taken = await OneClickReceive.TakenCharacterIdsAsync(shell);
                    await System.Threading.Tasks.Task.Run(() => OneClickReceive.ClassifyAlts(receipt, taken));
                }
                LockForWork(false, "");

                if (receipt.Items.Count == 0)
                {
                    receipt.Cleanup();
                    var note = "No installable mod packs, characters, stages, or songs were found in " + Path.GetFileName(sourcePath) + ".";
                    if (receipt.LeftOutNineB > 0)
                        note += $"\n\n• {receipt.LeftOutNineB} file(s) were made for SSF2 0.9b and skipped.";
                    MessageBox.Show(note, "Import mod", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                await SoftInstallAndKeepAsync(receipt, "Import mod", modName: label);
            }
            catch (Exception ex)
            {
                LockForWork(false, "");
                DebugLogger.Error("Drag-and-drop import failed: " + sourcePath, ex);
                MessageBox.Show("Could not import " + Path.GetFileName(sourcePath) + ":\n\n" + ex.Message,
                    "Import mod", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private Brush FindBrush(string key)
        {
            return TryFindResource(key) as Brush ?? Brushes.Black;
        }

        private sealed class Crumb
        {
            public Crumb(string label, Action activate)
            {
                Label = label;
                Activate = activate;
            }

            public string Label { get; }
            public Action Activate { get; }
        }
    }
}
