using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Documents;
using System.Windows.Media.Imaging;
using SSF2ModManager.Models;
using Button = System.Windows.Controls.Button;
using SSF2ModManager.Services;
using MessageBox = System.Windows.MessageBox;
using SelectionChangedEventArgs = System.Windows.Controls.SelectionChangedEventArgs;

namespace SSF2ModManager.Views
{
    public partial class DownloadModsPage : System.Windows.Controls.UserControl
    {
        public const int EventsCategory = 49482;
        public const int MusicCategory = 49485;
        public const int CharactersCategory = 16597;
        public const int StagesCategory = 6672;
        public const int GeneralModsCategory = 4259;
        public const int PlaceholderCategory = 0;
        private readonly GameBananaApiClient _api = new();
        private readonly List<BrowseRow> _gbRows = new();
        private readonly Dictionary<int, BrowseRow> _gbById = new();
        private readonly List<BrowseRow> _archiveRows = new();
        private readonly HashSet<string> _suppressYoutubeIds = new(StringComparer.Ordinal);
        private readonly HashSet<string> _archiveYoutubeIds = new(StringComparer.Ordinal);
        private readonly object _suppressLock = new();
        private HashSet<string> _installedArchiveIds = new(StringComparer.OrdinalIgnoreCase);
        private HashSet<int> _installedGbIds = new();
        private readonly SemaphoreSlim _detailGate = new(8);
        private readonly CategoryFeed[] _feeds =
        [
            new("event", "Events", "Events", EventsCategory),
            new("music", "Music", "Music", MusicCategory),
            new("tutorial", "Tutorials", "Tutorial", PlaceholderCategory),
            new("character", "Characters", "Character", CharactersCategory),
            new("stage", "Stages", "Stage", StagesCategory),
            new("intro", "Intros", "Intro", PlaceholderCategory),
            new("mod", "General Mods", "Mod", GeneralModsCategory),
            new("other", "Other", "Other", PlaceholderCategory)
        ];
        private readonly CategoryFeed _gameFeed = new("all", "All", "Mod", 0);
        private bool _loading;
        private bool _ready;
        private bool _archiveLoaded;
        private bool _gbIndexComplete;
        private bool _painted;
        private bool _left;
        private bool _checking;
        private int _checkDone;
        private int _checkTotal;
        /// <summary>GameBanana + Archive rows added on the last refresh (not in the prior paint).</summary>
        private int _addedNew;
        private int _shownCount;
        private int _totalCount;

        private readonly string _shell;

        public DownloadModsPage(string shell)
        {
            _shell = shell;
            InitializeComponent();
            CmbCategory.Items.Add("All");
            CmbCategory.Items.Add("Installed");
            foreach (var feed in _feeds)
                CmbCategory.Items.Add(feed.Label);
            CmbCategory.SelectedIndex = 0;
            CmbSort.Items.Add("Newest");
            CmbSort.Items.Add("Oldest");
            CmbSort.Items.Add("Creator A–Z");
            CmbSort.Items.Add("Creator Z–A");
            CmbSort.Items.Add("Title A–Z");
            CmbSort.Items.Add("Title Z–A");
            CmbSort.SelectedIndex = 0;
            _ready = true;
            Loaded += (_, _) =>
            {
                _ = Task.Run(() => { try { ManagerTemp.Sweep(); } catch { } });
                if (Window.GetWindow(this) is LauncherWindow launcher)
                {
                    launcher.OneClickQueueChanged -= OnLauncherQueueChanged;
                    launcher.OneClickQueueChanged += OnLauncherQueueChanged;
                    RefreshQueueButton(launcher);
                }
                _ = InitializeOrResumeAsync();
            };
            Unloaded += (_, _) =>
            {
                SetLoadingSpinner(false);
                if (Window.GetWindow(this) is LauncherWindow launcher)
                    launcher.OneClickQueueChanged -= OnLauncherQueueChanged;
            };
            IsVisibleChanged += (_, _) =>
            {
                if (!IsVisible)
                {
                    _left = true;
                    SetLoadingSpinner(false);
                    return;
                }
                if (!_painted || !_left)
                    return;
                _left = false;
                _ = RefreshInstalledAsync();
                if (!_gbIndexComplete)
                    _ = CheckForNewAsync(refresh: false);
            };
        }

        private void SetLoadingSpinner(bool active)
        {
            if (TxtLoading == null || LoadingSpin == null)
                return;
            if (active)
            {
                TxtLoading.Visibility = Visibility.Visible;
                var anim = new System.Windows.Media.Animation.DoubleAnimation(0, 360, TimeSpan.FromMilliseconds(900))
                {
                    RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever
                };
                LoadingSpin.BeginAnimation(System.Windows.Media.RotateTransform.AngleProperty, anim);
            }
            else
            {
                LoadingSpin.BeginAnimation(System.Windows.Media.RotateTransform.AngleProperty, null);
                LoadingSpin.Angle = 0;
                TxtLoading.Visibility = Visibility.Collapsed;
            }
        }

        private void OnLauncherQueueChanged()
        {
            if (Window.GetWindow(this) is not LauncherWindow launcher)
                return;
            Dispatcher.BeginInvoke(() =>
            {
                RefreshQueueButton(launcher);
                ApplyFilter();
            });
        }

        public void RefreshInstalled()
        {
            _ = RefreshInstalledAsync();
        }

        private async Task RefreshInstalledAsync()
        {
            var (arch, gb) = await Task.Run(() =>
                (ArchiveInstalls.InstalledIds(_shell), GameBananaInstalls.InstalledModIds(_shell)));
            _installedArchiveIds = arch;
            _installedGbIds = gb;
            if (_gbRows.Count > 0 || _archiveRows.Count > 0 || _painted)
                ApplyFilter();
        }

        private async Task InitializeOrResumeAsync()
        {
            if (!_painted)
                await PaintFromCacheAsync();
            else
                await RefreshInstalledAsync();
            await CheckForNewAsync(refresh: false);
        }

        private async Task PaintFromCacheAsync()
        {
            if (OneClickReceive.WaitForNetworkBeforePaint)
            {
                _painted = true;
                return;
            }
            var archiveTask = !_archiveLoaded ? LoadArchiveAsync(allowNetwork: false) : Task.CompletedTask;
            var snapTask = _gbRows.Count == 0
                ? Task.Run(() =>
                {
                    if (!BrowseModsCache.TryLoadSnapshot(out var cached, allowStale: true))
                        return new List<(GameBananaMod Mod, GameBananaMod? Details)>();
                    var list = new List<(GameBananaMod, GameBananaMod?)>(cached.Count);
                    foreach (var m in cached)
                    {
                        BrowseModsCache.TryGetDetails(m, out var d);
                        list.Add((m, d));
                    }
                    return list;
                })
                : Task.FromResult(new List<(GameBananaMod Mod, GameBananaMod? Details)>());
            var installedTask = Task.Run(() =>
                (ArchiveInstalls.InstalledIds(_shell), GameBananaInstalls.InstalledModIds(_shell)));

            await Task.WhenAll(archiveTask, snapTask, installedTask);
            _installedArchiveIds = installedTask.Result.Item1;
            _installedGbIds = installedTask.Result.Item2;

            if (_gbRows.Count == 0 && snapTask.Result.Count > 0)
                AddCachedRows(snapTask.Result);

            _painted = true;
            _gbIndexComplete = _gbRows.Count > 0;
            _addedNew = 0;
            ApplyFilter();
        }

        private void AddCachedRows(List<(GameBananaMod Mod, GameBananaMod? Details)> cached)
        {
            foreach (var (mod, details) in cached)
            {
                if (_gbById.ContainsKey(mod.Id))
                    continue;
                if (details != null)
                {
                    mod.FullText = details.FullText;
                    mod.Downloads = details.Downloads;
                    mod.Files = details.Files;
                    mod.EmbeddedMedia = details.EmbeddedMedia;
                    if ((mod.PreviewMedia?.Images?.Count ?? 0) == 0
                        && (details.PreviewMedia?.Images?.Count ?? 0) > 0)
                        mod.PreviewMedia = details.PreviewMedia;
                }
                var owner = FeedFor(BrowseModFilter.KindFor(mod.RootCategory?.Name)) ?? FeedFor("mod")!;
                var row = new BrowseRow
                {
                    Mod = mod,
                    CategoryName = owner.CategoryName,
                    Kind = owner.Kind,
                    CategoryLabel = string.IsNullOrWhiteSpace(mod.RootCategory?.Name)
                        ? owner.Label
                        : mod.RootCategory!.Name,
                    Checked = details != null || !string.IsNullOrWhiteSpace(mod.FullText) || (mod.Files?.Count ?? 0) > 0
                };
                if (BrowseModFilter.IsUnsupported(row.Mod))
                {
                    row.Kind = "other";
                    row.CategoryLabel = "Other";
                    row.CategoryName = "Other";
                }
                _gbRows.Add(row);
                _gbById[mod.Id] = row;
            }
            lock (_suppressLock)
                SuppressArchiveDupesLocked(_gbRows);
        }

        private async Task CheckForNewAsync(bool refresh = false)
        {
            if (_loading)
                return;
            _checking = true;
            _checkDone = 0;
            _checkTotal = Math.Max(_gbRows.Count, 1);
            SetBrowseStatus();
            try
            {
                await LoadAllAsync(refresh: refresh);
            }
            finally
            {
                _checking = false;
                _loading = false;
                SetBrowseStatus();
            }
        }

        private DispatcherTimer? _searchTimer;

        private void Search_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_ready)
                return;
            if (BrowseSearchInput.RefetchOnKeystroke)
                return;
            if (TryStartPasteDownload())
                return;
            _searchTimer ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(BrowseSearchInput.DebounceMs) };
            _searchTimer.Stop();
            _searchTimer.Tick -= OnSearchTick;
            _searchTimer.Tick += OnSearchTick;
            _searchTimer.Start();
        }

        private void OnSearchTick(object? sender, EventArgs e)
        {
            _searchTimer?.Stop();
            ApplyFilter();
        }

        private async void Filter_Changed(object sender, RoutedEventArgs e)
        {
            if (!_ready)
                return;
            if (TryStartPasteDownload())
                return;
            ApplyFilter();
            if (!_gbIndexComplete && HasMoreForFilter() && BrowseModsCache.ShouldFetchNetwork(refreshRequested: false))
                await LoadAllAsync(refresh: false);
        }

        /// <summary>
        /// Paste a MediaFire / Drive / Dropbox / archive.org (or direct zip/swf) URL into search to 1-Click it.
        /// </summary>
        private bool TryStartPasteDownload()
        {
            var text = (TxtSearch.Text ?? "").Trim();
            if (!HostUrlResolver.IsPasteDownloadUrl(text))
                return false;
            if (Window.GetWindow(this) is not LauncherWindow launcher)
                return false;
            text = HostUrlResolver.UnwrapRedirectTarget(text) ?? text;
            var host = HostUrlResolver.HostName(text);
            var name = PasteDownloadLabel(text, host);
            DebugLogger.Log($"[browse] paste download host={host}");
            TxtSearch.Text = "";
            TxtStatus.Text = "Downloading pasted " + host + " link…";
            launcher.ReceiveOneClick(text, name);
            return true;
        }

        private static string PasteDownloadLabel(string url, string host)
        {
            try
            {
                var path = Uri.UnescapeDataString(new Uri(url).AbsolutePath);
                var leaf = Path.GetFileName(path.TrimEnd('/'));
                if (!string.IsNullOrWhiteSpace(leaf))
                    return leaf;
            }
            catch { /* ignore */ }
            return host + " download";
        }

        private void BtnPage_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: BrowseRow row })
                return;
            var url = row.PageUrl;
            if (!string.IsNullOrWhiteSpace(url))
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }

        private void Author_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            if (sender is not System.Windows.Documents.Hyperlink { Tag: BrowseRow row })
                return;
            var token = BrowseSearchQuery.FromAuthorToken(row.AuthorName);
            if (token.Length == 0)
                return;
            TxtSearch.Text = token;
            ApplyFilter();
        }

        private async void BtnDownload_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: BrowseRow row })
                return;
            if (Window.GetWindow(this) is not LauncherWindow launcher)
                return;
            try
            {
                var jobs = await BuildOneClickJobsAsync(row);
                if (jobs == null || jobs.Count == 0)
                    return;
                // Several files: one batch confirm (same as View queue → Start). Firing
                // ReceiveOneClick per file raced and often left only one archive installed.
                if (jobs.Count == 1)
                {
                    launcher.ReceiveOneClick(jobs[0].Url, jobs[0].Name, jobs[0].ArchiveId);
                    return;
                }
                var queued = 0;
                var browseKey = row.BrowseKey;
                foreach (var job in jobs)
                {
                    if (launcher.EnqueueOneClick(job.Url, job.Name, job.ArchiveId, browseKey))
                        queued++;
                }
                DebugLogger.Log($"[browse] download batch mod={row.Mod.Id} queued={queued}");
                if (queued > 0)
                    launcher.StartOneClickQueue();
                RefreshQueueButton(launcher);
            }
            catch (Exception ex)
            {
                DebugLogger.Error("Download Mods file lookup failed", ex);
                MessageBox.Show("Could not start download for " + row.Name + ".\n\n" + ex.Message, "Download Mods",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnQueue_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: BrowseRow row })
                return;
            if (Window.GetWindow(this) is not LauncherWindow launcher)
                return;
            try
            {
                var jobs = await BuildOneClickJobsAsync(row);
                if (jobs == null || jobs.Count == 0)
                    return;
                var queued = 0;
                var skipped = 0;
                var browseKey = row.BrowseKey;
                foreach (var job in jobs)
                {
                    if (launcher.EnqueueOneClick(job.Url, job.Name, job.ArchiveId, browseKey))
                        queued++;
                    else
                        skipped++;
                }
                if (queued == 0 && skipped > 0)
                    TxtStatus.Text = row.Name + " is already in the queue";
                else if (queued > 0)
                    TxtStatus.Text = $"Queued {queued} file(s)" + (skipped > 0 ? $" ({skipped} already queued)" : "");
                RefreshQueueButton(launcher);
                ApplyFilter();
            }
            catch (Exception ex)
            {
                DebugLogger.Error("Download Mods queue add failed", ex);
                MessageBox.Show("Could not queue " + row.Name + ".\n\n" + ex.Message, "Download Mods",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnDequeue_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: BrowseRow row })
                return;
            if (Window.GetWindow(this) is not LauncherWindow launcher)
                return;
            var n = launcher.RemoveOneClickByBrowseKey(row.BrowseKey);
            TxtStatus.Text = n > 0 ? $"Removed {n} from queue" : "Not in queue";
            RefreshQueueButton(launcher);
            ApplyFilter();
        }

        private void BtnUninstall_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: BrowseRow row })
                return;
            var ask = MessageBox.Show(
                "Uninstall \"" + row.Name + "\" from this Shell build? This deletes its recorded files.",
                "Uninstall", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (ask != MessageBoxResult.Yes)
                return;
            try
            {
                int n;
                if (row.Archive != null)
                    n = ArchiveInstalls.Uninstall(_shell, row.Archive.Id);
                else
                    n = GameBananaInstalls.Uninstall(_shell, row.Mod.Id);
                TxtStatus.Text = n > 0
                    ? $"Uninstalled {row.Name} ({n} item(s))"
                    : $"No files left for {row.Name}; cleared install record";
                if (row.Archive != null)
                    _installedArchiveIds.Remove(row.Archive.Id);
                else
                    _installedGbIds.Remove(row.Mod.Id);
                ApplyFilter();
            }
            catch (Exception ex)
            {
                DebugLogger.Error("Download Mods uninstall failed", ex);
                MessageBox.Show(ex.Message, "Uninstall", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnShare_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: BrowseRow row })
                return;
            var url = row.PageUrl;
            if (string.IsNullOrWhiteSpace(url))
            {
                MessageBox.Show("No page link for this mod.", "Share", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            try
            {
                System.Windows.Clipboard.SetText(url);
                TxtStatus.Text = "Copied link";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Share", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnViewQueue_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is not LauncherWindow launcher)
                return;
            var existing = System.Windows.Application.Current.Windows
                .OfType<DownloadQueueWindow>()
                .FirstOrDefault();
            if (existing != null)
            {
                existing.Activate();
                return;
            }
            new DownloadQueueWindow(launcher) { Owner = launcher }.Show();
            RefreshQueueButton(launcher);
        }

        private void RefreshQueueButton(LauncherWindow launcher)
        {
            var n = launcher.OneClickQueuePending;
            BtnViewQueue.Content = n > 0 ? $"View queue ({n})" : "View queue";
        }

        private async Task<List<(string Url, string Name, string? ArchiveId)>?> BuildOneClickJobsAsync(BrowseRow row)
        {
            if (row.Archive != null)
            {
                var url = row.Archive.DownloadUrl;
                if (string.IsNullOrWhiteSpace(url))
                {
                    MessageBox.Show(row.Name + " has no download link.", "Download Mods",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return null;
                }
                return new List<(string, string, string?)> { ($"ssf2mm:{url},Mod,0", row.Name, row.Archive.Id) };
            }
            var files = (row.Mod.Files ?? await _api.GetModFilesAsync(row.Mod.Id))
                ?.Where(f => f != null && f.Id > 0)
                .ToList()
                ?? new List<GameBananaFile>();
            if (files.Count == 0)
            {
                MessageBox.Show(row.Name + " has no file to download on GameBanana.", "Download Mods",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return null;
            }
            IReadOnlyList<GameBananaFile> picked = files;
            if (files.Count > 1)
            {
                DebugLogger.Log($"[browse] pick files mod={row.Mod.Id} n={files.Count}");
                var owner = Window.GetWindow(this);
                var pick = new GameBananaFilePickWindow(files, row.Name) { Owner = owner };
                if (pick.ShowDialog() != true)
                    return null;
                picked = pick.Selected();
                if (picked.Count == 0)
                    return null;
            }
            var jobs = new List<(string Url, string Name, string? ArchiveId)>();
            foreach (var file in picked)
            {
                var label = JobLabelForFile(row.Name, file);
                jobs.Add(($"ssf2mm:https://gamebanana.com/mmdl/{file.Id},Mod,{row.Mod.Id}", label, null));
            }
            return jobs;
        }

        private static string JobLabelForFile(string modName, GameBananaFile file) =>
            OneClickReceive.DownloadJobLabel(modName, file.Description, file.FileName);

        private async Task LoadAllAsync(bool refresh)
        {
            if (_loading)
                return;
            _loading = true;
            if (_gbRows.Count == 0)
                SetLoadingSpinner(true);
            try
            {
                _addedNew = 0;
                if (!_archiveLoaded || refresh)
                    await LoadArchiveAsync(allowNetwork: true);

                var priorIds = new HashSet<int>(_gbById.Keys);
                var cachePaint = false;
                if (_gbRows.Count == 0)
                {
                    var cachedList = await Task.Run(() =>
                    {
                        if (!BrowseModsCache.TryLoadSnapshot(out var cached, allowStale: true))
                            return new List<(GameBananaMod Mod, GameBananaMod? Details)>();
                        var list = new List<(GameBananaMod, GameBananaMod?)>(cached.Count);
                        foreach (var m in cached)
                        {
                            BrowseModsCache.TryGetDetails(m, out var d);
                            list.Add((m, d));
                        }
                        return list;
                    });
                    if (cachedList.Count > 0)
                    {
                        AddCachedRows(cachedList);
                        foreach (var r in _gbRows)
                            priorIds.Add(r.Mod.Id);
                        ApplyFilter();
                        cachePaint = true;
                    }
                }

                if (!BrowseModsCache.ShouldFetchNetwork(refresh) && _gbRows.Count > 0)
                {
                    _gbIndexComplete = true;
                    _addedNew = 0;
                    ApplyFilter();
                    DebugLogger.Log(
                        $"[browse] load pages=0 shown={VisibleCount()} added=0 cache=fresh");
                    return;
                }

                ResetFeeds();
                var pages = 0;
                var addedNew = 0;
                while (HasMoreForFilter())
                {
                    var added = new List<BrowseRow>();
                    foreach (var feed in FeedsForFilter())
                    {
                        if (feed.More)
                            added.AddRange(await PullAsync(feed));
                    }
                    if (added.Count == 0)
                        break;
                    pages++;
                    if (priorIds.Count > 0)
                    {
                        foreach (var row in added)
                        {
                            if (!priorIds.Contains(row.Mod.Id))
                                addedNew++;
                        }
                    }
                    _checkDone += added.Count;
                    _checkTotal = Math.Max(_checkTotal, _checkDone);
                    SetBrowseStatus();
                    await LoadDetailsAsync(added);
                    ApplyFilter();
                }
                _addedNew += addedNew;
                var snapshotMods = _gbRows.Select(r => r.Mod).ToList();
                _ = Task.Run(() => BrowseModsCache.SaveSnapshot(snapshotMods));
                // Finished walking feeds (even if one still claims more) — status can show N new.
                _gbIndexComplete = true;
                ApplyFilter();
                DebugLogger.Log(
                    $"[browse] load pages={pages} shown={VisibleCount()} added={_addedNew} gbNew={addedNew} cache={(cachePaint ? "paint" : "miss")}");
            }
            catch (Exception ex)
            {
                TxtStatus.Text = "Could not load mods: " + ex.Message;
            }
            finally
            {
                _loading = false;
                SetLoadingSpinner(false);
            }
        }

        private void ResetFeeds()
        {
            _gameFeed.Page = 0;
            _gameFeed.More = true;
            foreach (var feed in _feeds)
            {
                feed.Page = 0;
                feed.More = true;
            }
        }

        private async Task LoadArchiveAsync(bool allowNetwork)
        {
            var priorIds = new HashSet<string>(
                _archiveRows.Select(r => (r.Archive?.Id ?? "").Trim())
                    .Where(id => id.Length > 0),
                StringComparer.OrdinalIgnoreCase);
            TxtStatus.Text = "Loading YouTube Archive…";
            var sync = allowNetwork
                ? await ArchiveModsSyncService.SyncAsync(forceRemote: false)
                : new ArchiveModsSyncResult { Success = true, Source = "cache" };
            if (!sync.Success && !string.IsNullOrWhiteSpace(sync.ErrorMessage))
                DebugLogger.Log("[archive] sync soft-fail " + sync.ErrorMessage);

            var (entries, fileSuppressIds) = await Task.Run(() =>
            {
                var installable = ArchiveModsCatalog.Installable();
                var suppressIds = ReadSuppressFileIds();
                return (installable, suppressIds);
            });

            lock (_suppressLock)
            {
                foreach (var id in fileSuppressIds)
                    _suppressYoutubeIds.Add(id);
            }

            _archiveRows.Clear();
            _archiveYoutubeIds.Clear();
            var archiveNew = 0;
            foreach (var entry in entries)
            {
                var kind = (entry.ModType ?? "").Trim().ToLowerInvariant();
                var label = kind switch
                {
                    "stage" => "Stage",
                    "pack" => "Pack",
                    _ => "Character"
                };
                var yt = (entry.YoutubeId ?? entry.Id ?? "").Trim();
                if (yt.Length > 0)
                    _archiveYoutubeIds.Add(yt);
                var id = (entry.Id ?? "").Trim();
                if (id.Length > 0 && priorIds.Count > 0 && !priorIds.Contains(id))
                    archiveNew++;
                _archiveRows.Add(new BrowseRow
                {
                    Archive = entry,
                    Kind = kind,
                    CategoryName = label,
                    CategoryLabel = label,
                    Checked = true
                });
            }
            if (priorIds.Count > 0)
                _addedNew += archiveNew;
            _archiveLoaded = true;
            ApplyFilter();
            DebugLogger.Log(
                $"[browse] archive rows={_archiveRows.Count} new={archiveNew} suppress={_suppressYoutubeIds.Count} source={sync.Source}");
        }

        private static List<string> ReadSuppressFileIds()
        {
            var ids = new List<string>();
            try
            {
                foreach (var path in SuppressCandidatePaths())
                {
                    if (!File.Exists(path))
                        continue;
                    var json = File.ReadAllText(path);
                    var doc = Newtonsoft.Json.JsonConvert.DeserializeObject<SuppressDoc>(json);
                    if (doc?.YoutubeIds == null)
                        continue;
                    foreach (var id in doc.YoutubeIds)
                    {
                        if (!string.IsNullOrWhiteSpace(id))
                            ids.Add(id.Trim());
                    }
                    DebugLogger.Log($"[browse] suppress file ids={doc.YoutubeIds.Count} path={path}");
                    return ids;
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[browse] suppress file skip " + ex.Message);
            }
            return ids;
        }

        private static List<string> SuppressCandidatePaths()
        {
            var paths = new List<string>
            {
                Path.Combine(AppPaths.ArchiveModsCacheFolder, "archive-gb-youtube-ids.json"),
                Path.Combine(AppPaths.ExeDirectory, "ArchiveMods", "archive-gb-youtube-ids.json")
            };
            try
            {
                var dir = new DirectoryInfo(AppPaths.ExeDirectory);
                for (var i = 0; i < 6 && dir != null; i++, dir = dir.Parent)
                {
                    paths.Add(Path.Combine(dir.FullName, "src", "ArchiveMods", "archive-gb-youtube-ids.json"));
                    paths.Add(Path.Combine(dir.FullName, "ArchiveMods", "archive-gb-youtube-ids.json"));
                }
            }
            catch { /* ignore */ }
            return paths;
        }

        private sealed class SuppressDoc
        {
            [Newtonsoft.Json.JsonProperty("youtubeIds")]
            public List<string>? YoutubeIds { get; set; }
        }

        private int VisibleCount() =>
            EnumerateVisible(SelectedFilter(), BrowseSearchQuery.Parse(TxtSearch.Text)).Count();

        private IEnumerable<BrowseRow> EnumerateCandidates()
        {
            foreach (var r in _gbRows)
                yield return r;
            HashSet<string> suppressed;
            lock (_suppressLock)
                suppressed = new HashSet<string>(_suppressYoutubeIds, StringComparer.Ordinal);
            foreach (var r in _archiveRows)
            {
                var yt = (r.Archive?.YoutubeId ?? r.Archive?.Id ?? "").Trim();
                if (yt.Length > 0 && suppressed.Contains(yt))
                    continue;
                yield return r;
            }
        }

        private IEnumerable<BrowseRow> EnumerateVisible(string filter, BrowseSearchQuery query) =>
            EnumerateCandidates().Where(r => r.Visible(filter, query));

        private async Task<List<BrowseRow>> PullAsync(CategoryFeed feed)
        {
            feed.Page++;
            var fromGame = feed == _gameFeed;
            var (mods, more, _) = fromGame
                ? await _api.BrowseIndexAsync(feed.Page)
                : await _api.SearchCategoryAsync(feed.CategoryId, feed.Page, 50);
            feed.More = more;
            var added = new List<BrowseRow>();
            foreach (var mod in mods)
            {
                var owner = fromGame ? FeedFor(BrowseModFilter.KindFor(mod.RootCategory?.Name)) ?? FeedFor("mod")! : feed;
                if (_gbById.TryGetValue(mod.Id, out var existing))
                {
                    if (!fromGame && existing.Kind != "other")
                    {
                        existing.Kind = owner.Kind;
                        existing.CategoryName = owner.CategoryName;
                    }
                    continue;
                }
                var row = new BrowseRow
                {
                    Mod = mod,
                    CategoryName = owner.CategoryName,
                    Kind = owner.Kind,
                    CategoryLabel = string.IsNullOrWhiteSpace(mod.RootCategory?.Name) ? owner.Label : mod.RootCategory!.Name
                };
                _gbRows.Add(row);
                _gbById[mod.Id] = row;
                added.Add(row);
            }
            return added;
        }

        private async Task LoadDetailsAsync(List<BrowseRow> rows)
        {
            var failed = 0;
            var suppressHits = 0;
            await Task.WhenAll(rows.Select(async row =>
            {
                await _detailGate.WaitAsync();
                try
                {
                    GameBananaMod? details;
                    if (BrowseModsCache.TryGetDetails(row.Mod, out details) && details != null)
                    {
                        // use cache
                    }
                    else
                    {
                        details = await _api.GetModDetailsAsync(row.Mod.Id);
                        if (details != null)
                            BrowseModsCache.PutDetails(row.Mod, details);
                    }
                    if (details == null)
                        return;
                    row.Mod.FullText = details.FullText;
                    row.Mod.Downloads = details.Downloads;
                    row.Mod.Files = details.Files;
                    row.Mod.EmbeddedMedia = details.EmbeddedMedia;
                    if ((row.Mod.PreviewMedia?.Images?.Count ?? 0) == 0
                        && (details.PreviewMedia?.Images?.Count ?? 0) > 0)
                        row.Mod.PreviewMedia = details.PreviewMedia;
                    if (BrowseModFilter.IsUnsupported(row.Mod))
                    {
                        row.Kind = "other";
                        row.CategoryLabel = "Other";
                        row.CategoryName = "Other";
                    }
                    int hits;
                    lock (_suppressLock)
                        hits = SuppressArchiveDupesLocked(new[] { row });
                    Interlocked.Add(ref suppressHits, hits);
                    _ = Dispatcher.BeginInvoke(() => row.Refresh());
                }
                catch
                {
                    Interlocked.Increment(ref failed);
                }
                finally
                {
                    row.Checked = true;
                    _detailGate.Release();
                }
            }));
            DebugLogger.Log($"[browse] details mods={rows.Count} failed={failed} suppressNew={suppressHits}");
        }

        /// <summary>
        /// Hides Archive cards whose YouTube id appears on a GameBanana mod (text or embedded media).
        /// Caller must hold <see cref="_suppressLock"/>.
        /// </summary>
        private int SuppressArchiveDupesLocked(IEnumerable<BrowseRow> rows)
        {
            var added = 0;
            foreach (var row in rows)
            {
                if (row.Mod == null)
                    continue;
                foreach (var yt in YoutubeIdParser.ExtractIdsFromMod(row.Mod))
                {
                    if (!_archiveYoutubeIds.Contains(yt))
                        continue;
                    if (!_suppressYoutubeIds.Add(yt))
                        continue;
                    added++;
                    DebugLogger.Log($"[browse] suppress yt={yt} via=gb-{row.Mod.Id}");
                }
            }
            return added;
        }

        private void ApplyFilter()
        {
            var filter = SelectedFilter();
            var query = BrowseSearchQuery.Parse(TxtSearch.Text);

            var installed = _installedArchiveIds;
            foreach (var row in _archiveRows)
                row.Installed = row.Archive != null && installed.Contains(row.Archive.Id);
            var gbInstalled = _installedGbIds;
            foreach (var row in _gbRows)
                row.Installed = gbInstalled.Contains(row.Mod.Id);

            var shown = SortRows(EnumerateVisible(filter, query), SelectedSort(), SelectedSortAscending()).ToList();

            var launcher = Window.GetWindow(this) as LauncherWindow;
            var queuedKeys = launcher?.SnapshotOneClickBrowseKeys();
            foreach (var row in _gbRows.Concat(_archiveRows))
                row.Queued = queuedKeys != null && queuedKeys.Contains(row.BrowseKey);

            LstMods.ItemsSource = shown;
            _shownCount = shown.Count;
            _totalCount = EnumerateCandidates().Count(r => r.Checked);
            SetBrowseStatus();
            DebugLogger.Log(
                $"[browse] shown={shown.Count} added={_addedNew} gb={_gbRows.Count} archive={_archiveRows.Count} " +
                $"suppress={_suppressYoutubeIds.Count}");
            if (launcher != null)
                RefreshQueueButton(launcher);
        }

        private void SetBrowseStatus()
        {
            TxtStatus.Text = _checking
                ? OneClickReceive.CheckingStatus(_checkDone, _checkTotal)
                : OneClickReceive.FinishedStatus(_shownCount, _totalCount, _addedNew);
        }

        private IEnumerable<CategoryFeed> FeedsForFilter()
        {
            var filter = SelectedFilter();
            // Installed is a local filter over already-loaded rows; still walk All feeds when loading.
            if (filter is "all" or "other" or "installed")
                return new[] { _gameFeed }.Concat(_feeds.Where(f => f.CategoryId > 0));
            var feed = FeedFor(filter);
            return new[] { feed != null && feed.CategoryId > 0 ? feed : _gameFeed };
        }

        private string SelectedFilter()
        {
            var text = CmbCategory.SelectedItem as string ?? "All";
            if (text.Equals("Installed", StringComparison.OrdinalIgnoreCase))
                return "installed";
            var feed = _feeds.FirstOrDefault(f => f.Label.Equals(text, StringComparison.OrdinalIgnoreCase));
            return feed?.Kind ?? "all";
        }

        /// <summary>Field key for <see cref="SortRows"/>: date, creator, or title.</summary>
        private string SelectedSort()
        {
            var text = CmbSort.SelectedItem as string ?? "Newest";
            if (text.StartsWith("Creator", StringComparison.OrdinalIgnoreCase))
                return "creator";
            if (text.StartsWith("Title", StringComparison.OrdinalIgnoreCase))
                return "title";
            return "date";
        }

        /// <summary>True for Oldest / A–Z; false for Newest / Z–A.</summary>
        private bool SelectedSortAscending()
        {
            var text = CmbSort.SelectedItem as string ?? "Newest";
            if (text.Equals("Oldest", StringComparison.OrdinalIgnoreCase))
                return true;
            if (text.Equals("Newest", StringComparison.OrdinalIgnoreCase))
                return false;
            return text.Contains("A–Z", StringComparison.OrdinalIgnoreCase)
                || text.Contains("A-Z", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Orders visible browse rows. See browse-mods wiki.</summary>
        private static IEnumerable<BrowseRow> SortRows(IEnumerable<BrowseRow> rows, string sort, bool ascending)
        {
            var list = rows ?? Enumerable.Empty<BrowseRow>();
            return sort switch
            {
                "creator" => ascending
                    ? list.OrderBy(r => r.AuthorName, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
                    : list.OrderByDescending(r => r.AuthorName, StringComparer.OrdinalIgnoreCase)
                        .ThenByDescending(r => r.Name, StringComparer.OrdinalIgnoreCase),
                "title" => ascending
                    ? list.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(r => r.AuthorName, StringComparer.OrdinalIgnoreCase)
                    : list.OrderByDescending(r => r.Name, StringComparer.OrdinalIgnoreCase)
                        .ThenByDescending(r => r.AuthorName, StringComparer.OrdinalIgnoreCase),
                _ => ascending
                    ? list.OrderBy(r => r.SortDay ?? DateTime.MinValue)
                        .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
                    : list.OrderByDescending(r => r.SortDay ?? DateTime.MinValue)
                        .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase),
            };
        }

        private CategoryFeed? FeedFor(string kind) => _feeds.FirstOrDefault(f => f.Kind == kind);

        private bool HasMoreForFilter() => FeedsForFilter().Any(f => f.More);

        private sealed class CategoryFeed
        {
            public CategoryFeed(string kind, string label, string categoryName, int categoryId)
            {
                Kind = kind;
                Label = label;
                CategoryName = categoryName;
                CategoryId = categoryId;
            }

            public string Kind { get; }
            public string Label { get; }
            public string CategoryName { get; }
            public int CategoryId { get; }
            public int Page { get; set; }
            public bool More { get; set; } = true;
        }

        private sealed class BrowseRow : INotifyPropertyChanged
        {
            public event PropertyChangedEventHandler? PropertyChanged;

            public GameBananaMod Mod { get; set; } = new();
            public ArchiveModEntry? Archive { get; set; }
            public string CategoryLabel { get; set; } = "";
            public string CategoryName { get; set; } = "";
            public string Kind { get; set; } = "";

            public string Name => Archive != null
                ? (string.IsNullOrWhiteSpace(Archive.Name) ? Archive.Id : Archive.Name)
                : (string.IsNullOrWhiteSpace(Mod.Name) ? "Mod " + Mod.Id : Mod.Name);

            public string AuthorName => Archive != null
                ? (string.IsNullOrWhiteSpace(Archive.Creator) ? "Unknown" : Archive.Creator!)
                : (string.IsNullOrWhiteSpace(Mod.Submitter?.Name) ? "Unknown" : Mod.Submitter!.Name);

            public string BylineRest
            {
                get
                {
                    if (Archive != null)
                    {
                        return string.IsNullOrWhiteSpace(Archive.Host) ? "" : " · " + Archive.Host;
                    }
                    return string.IsNullOrWhiteSpace(Mod.Version) ? "" : " · version " + Mod.Version;
                }
            }

            public string PageUrl => Archive != null
                ? (Archive.YoutubeUrl ?? "")
                : (Mod.ProfileUrl ?? "");

            public string BrowseKey => Archive != null
                ? "a:" + Archive.Id
                : "gb:" + Mod.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);

            private bool _installed;
            public bool Installed
            {
                get => _installed;
                set
                {
                    if (_installed == value) return;
                    _installed = value;
                    NotifyActionVisibility();
                }
            }

            private bool _queued;
            public bool Queued
            {
                get => _queued;
                set
                {
                    if (_queued == value) return;
                    _queued = value;
                    NotifyActionVisibility();
                }
            }

            private void NotifyActionVisibility()
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(InstalledVisibility)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DownloadVisibility)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(QueueVisibility)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DequeueVisibility)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(UninstallVisibility)));
            }

            public Visibility InstalledVisibility => Installed ? Visibility.Visible : Visibility.Collapsed;
            public Visibility DownloadVisibility => !Installed && !Queued ? Visibility.Visible : Visibility.Collapsed;
            public Visibility QueueVisibility => !Installed && !Queued ? Visibility.Visible : Visibility.Collapsed;
            public Visibility DequeueVisibility => !Installed && Queued ? Visibility.Visible : Visibility.Collapsed;
            public Visibility UninstallVisibility => Installed ? Visibility.Visible : Visibility.Collapsed;
            public Visibility ShareVisibility =>
                string.IsNullOrWhiteSpace(PageUrl) ? Visibility.Collapsed : Visibility.Visible;
            public bool Checked { get; set; }

            public bool Visible(string filter, BrowseSearchQuery query)
            {
                if (!Checked) return false;
                if (filter == "installed")
                {
                    if (!Installed)
                        return false;
                }
                else if (filter is "event" or "music" or "tutorial" or "intro" or "mod")
                {
                    if (Archive != null) return false;
                }
                if (filter == "other")
                {
                    if (Kind != "other")
                        return false;
                }
                else if (filter != "installed")
                {
                    if (Kind == "other" && filter != "all")
                        return false;
                    var packOk = Kind == "pack" && filter is "all" or "character" or "stage" or "pack";
                    if (!(filter == "all" || Kind == filter || packOk))
                        return false;
                }
                if (!query.MatchesAuthor(AuthorName))
                    return false;
                if (!query.MatchesFreeText(Name, AuthorName, CategoryLabel))
                    return false;
                if (!query.MatchesDate(RowDay()))
                    return false;
                var gbId = Archive != null ? 0 : Mod.Id;
                var yt = Archive?.YoutubeId ?? Archive?.Id;
                if (!query.MatchesLink(gbId, PageUrl, Archive?.Id, yt))
                    return false;
                return true;
            }

            private bool _hasSortDay;
            private DateTime? _cachedSortDay;

            public DateTime? SortDay => RowDay();

            private DateTime? RowDay()
            {
                if (_hasSortDay)
                    return _cachedSortDay;
                _hasSortDay = true;
                if (Archive != null)
                {
                    _cachedSortDay = BrowseSearchQuery.TryParseDay(Archive.Uploaded, out var day) ? day : null;
                    return _cachedSortDay;
                }
                var ts = Mod.DateModifiedTimestamp > 0 ? Mod.DateModifiedTimestamp : Mod.DateAddedTimestamp;
                _cachedSortDay = ts <= 0 ? null : DateTimeOffset.FromUnixTimeSeconds(ts).LocalDateTime.Date;
                return _cachedSortDay;
            }

            public string? PreviewUrl
            {
                get
                {
                    if (Archive != null)
                    {
                        var yt = Archive.PreviewUrl;
                        return string.IsNullOrWhiteSpace(yt) ? null : yt;
                    }
                    return Mod.PreviewMedia?.Images?.FirstOrDefault()?.ThumbnailUrl;
                }
            }

            private BitmapImage? _previewImage;
            private bool _previewTried;

            public BitmapImage? PreviewImage
            {
                get
                {
                    if (_previewTried)
                        return _previewImage;
                    _previewTried = true;
                    var url = PreviewUrl;
                    if (string.IsNullOrWhiteSpace(url))
                        return null;
                    try
                    {
                        _previewImage = BitmapImageCache.GetUri(url, 176);
                        return _previewImage;
                    }
                    catch
                    {
                        return null;
                    }
                }
            }

            public string Stats
            {
                get
                {
                    if (Archive != null)
                    {
                        var parts = new List<string> { "YouTube Archive" };
                        if (!string.IsNullOrWhiteSpace(Archive.Uploaded))
                            parts.Add("uploaded " + Archive.Uploaded);
                        return string.Join(" · ", parts);
                    }
                    var gb = new List<string> { Count(Mod.Likes) + " likes", Count(Mod.Views) + " views" };
                    if (Mod.Downloads > 0)
                        gb.Add(Count(Mod.Downloads) + " downloads");
                    var ts = Mod.DateModifiedTimestamp > 0 ? Mod.DateModifiedTimestamp : Mod.DateAddedTimestamp;
                    if (ts > 0)
                        gb.Add("updated " + DateTimeOffset.FromUnixTimeSeconds(ts).LocalDateTime.ToString("MMM d, yyyy"));
                    return string.Join(" · ", gb);
                }
            }

            private string? _cachedSnippet;
            private string? _cachedFileSummary;

            public string Snippet
            {
                get
                {
                    if (_cachedSnippet != null)
                        return _cachedSnippet;
                    if (Archive != null)
                    {
                        var text = Archive.Summary ?? "";
                        _cachedSnippet = text.Length > 220 ? text[..220] + "…" : text;
                        return _cachedSnippet;
                    }
                    var plain = BrowseModFilter.PlainText(Mod.FullText);
                    _cachedSnippet = plain.Length > 220 ? plain[..220] + "…" : plain;
                    return _cachedSnippet;
                }
            }

            public string FileSummary
            {
                get
                {
                    if (_cachedFileSummary != null)
                        return _cachedFileSummary;
                    if (Archive != null)
                    {
                        _cachedFileSummary = string.IsNullOrWhiteSpace(Archive.DownloadUrl) ? "" : Archive.Host + " · " + Archive.DownloadUrl;
                        return _cachedFileSummary;
                    }
                    var file = Mod.Files?.OrderByDescending(f => f.DateAdded).FirstOrDefault();
                    _cachedFileSummary = file == null ? "" : file.FileName + " · " + file.FileSizeFormatted;
                    return _cachedFileSummary;
                }
            }

            public void Refresh()
            {
                _hasSortDay = false;
                _cachedSnippet = null;
                _cachedFileSummary = null;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
            }

            private static string Count(int n) =>
                n >= 1_000_000 ? (n / 1_000_000.0).ToString("0.#") + "M"
                : n >= 1_000 ? (n / 1_000.0).ToString("0.#") + "k"
                : n.ToString();
        }
    }
}
