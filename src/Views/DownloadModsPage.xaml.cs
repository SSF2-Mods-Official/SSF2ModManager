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
using SSF2ModManager.Dialogs;
using SSF2ModManager.Models;
using Button = System.Windows.Controls.Button;
using SSF2ModManager.Services;
using SSF2ModManager.Services.CharacterPorting;
using SSF2ModManager.Services.StagePorting;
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
        private HashSet<int> _installedStageGbIds = new();
        private HashSet<string> _installedRoaStageIds = new(StringComparer.OrdinalIgnoreCase);
        private HashSet<string> _installedRoaBuddyIds = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _activeRoaDownloads = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<BrowseRow> _crusadeRows = new();
        private readonly List<BrowseRow> _mugenRows = new();
        private readonly List<BrowseRow> _roaStageRows = new();
        private readonly List<BrowseRow> _roaBuddyRows = new();
        private readonly List<BrowseRow> _localPortedInstalledRows = new();
        private bool _externalCachesLoaded;
        private int _externalPage = 1;
        private bool _externalHasMore;
        private int _externalTotal;
        private readonly SemaphoreSlim _detailGate = new(8);
        private readonly CategoryFeed[] _feeds =
        [
            new("event", "Events", "Events", EventsCategory),
            new("music", "Music", "Music", MusicCategory),
            new("tutorial", "Tutorials", "Tutorial", PlaceholderCategory),
            new("character", "Characters", "Character", CharactersCategory),
            new("stage", "Stages", "Stage", StagesCategory),
            new("intro", "Intros", "Intro", PlaceholderCategory),
            new("mod", "General Mods", "Mod", GeneralModsCategory)
        ];
        private readonly CategoryFeed _gameFeed = new("all", "All", "Mod", 0);
        private bool _loading;
        private bool _ready;
        private bool _archiveLoaded;
        private bool _archiveSyncedRemote;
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
        private CancellationTokenSource? _roaAuthorCts;
        private DispatcherTimer? _roaScrollTimer;
        private int _roaScrollOffset;

        public DownloadModsPage(string shell)
        {
            _shell = shell;
            InitializeComponent();
            WineEnvironment.ApplyWineIconFallbacks(this);
            CmbCategory.Items.Add("All");
            CmbCategory.Items.Add("Installed");
            CmbCategory.Items.Add("Crusade Stages");
            CmbCategory.Items.Add("MUGEN Stages");
            CmbCategory.Items.Add("RoA Stages");
            CmbCategory.Items.Add("RoA Buddies");
            CmbCategory.SelectedIndex = 0;
            CmbSort.Items.Add("Newest");
            CmbSort.Items.Add("Oldest");
            CmbSort.Items.Add("Creator A–Z");
            CmbSort.Items.Add("Creator Z–A");
            CmbSort.Items.Add("Title A–Z");
            CmbSort.Items.Add("Title Z–A");
            CmbSort.SelectedIndex = 0;
            _ready = true;
            LstMods.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(LstMods_ScrollChanged));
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
                _roaAuthorCts?.Cancel();
                _roaScrollTimer?.Stop();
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
            var (arch, gb, stageGb, roaStages, roaBuddies, localPorted) = await Task.Run(() => CollectInstalledSnapshot(_shell));
            _installedArchiveIds = arch;
            _installedGbIds = gb;
            _installedStageGbIds = stageGb;
            _installedRoaStageIds = roaStages;
            _installedRoaBuddyIds = roaBuddies;
            _localPortedInstalledRows.Clear();
            _localPortedInstalledRows.AddRange(localPorted);
            if (_gbRows.Count > 0 || _archiveRows.Count > 0 || _externalRows.Count > 0 || _crusadeRows.Count > 0 || _mugenRows.Count > 0 || _roaStageRows.Count > 0 || _roaBuddyRows.Count > 0 || _painted)
                ApplyFilter();
        }

        private async Task EnsureExternalCachesLoadedAsync()
        {
            if (_externalCachesLoaded)
                return;
            _externalCachesLoaded = true;
            var (crusade, mugen, roaS, roaB) = await Task.Run(() =>
            {
                var c = ExternalCatalogStore.LoadCrusadeStagesCatalog();
                var mg = ExternalCatalogStore.LoadMugenStagesCatalog();
                var rs = ExternalCatalogStore.LoadRoaCatalog(false);
                var rb = ExternalCatalogStore.LoadRoaCatalog(true);
                return (c, mg, rs, rb);
            });
            _crusadeRows.Clear();
            foreach (var m in crusade)
            {
                _crusadeRows.Add(new BrowseRow
                {
                    Mod = m,
                    CategoryLabel = "Crusade Stage",
                    CategoryName = "Crusade Stages",
                    Kind = "crusadeStages",
                    Checked = true
                });
            }
            _mugenRows.Clear();
            foreach (var m in mugen)
            {
                _mugenRows.Add(new BrowseRow
                {
                    Mod = m,
                    CategoryLabel = "MUGEN Stage",
                    CategoryName = "MUGEN Stages",
                    Kind = "mugenStages",
                    Checked = true
                });
            }
            _roaStageRows.Clear();
            foreach (var item in roaS)
            {
                _roaStageRows.Add(new BrowseRow
                {
                    RoaItem = item,
                    CategoryLabel = "RoA Stage",
                    CategoryName = "RoA Stages",
                    Kind = "roaStages",
                    Checked = true
                });
            }
            _roaBuddyRows.Clear();
            foreach (var item in roaB)
            {
                _roaBuddyRows.Add(new BrowseRow
                {
                    RoaItem = item,
                    CategoryLabel = "RoA Buddy",
                    CategoryName = "RoA Buddies",
                    Kind = "roaBuddies",
                    Checked = true
                });
            }
        }

        private static (HashSet<string> Arch, HashSet<int> Gb, HashSet<int> StageGb, HashSet<string> RoaStages, HashSet<string> RoaBuddies, List<BrowseRow> LocalPorted) CollectInstalledSnapshot(string shell)
        {
            var arch = ArchiveInstalls.InstalledIds(shell);
            var gb = GameBananaInstalls.InstalledModIds(shell);
            var stageGb = new HashSet<int>();
            var roaStages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var roaBuddies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var localPorted = new List<BrowseRow>();
            try
            {
                var stagesDir = ShellWorkspaceService.StageExpansionsDirectory(shell);
                if (Directory.Exists(stagesDir))
                {
                    foreach (var dir in Directory.GetDirectories(stagesDir))
                    {
                        var infoPath = Path.Combine(dir, "info.json");
                        if (!File.Exists(infoPath)) continue;
                        try
                        {
                            var info = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(infoPath));
                            if (int.TryParse(info["gamebanana"]?.ToString(), out var modId) && modId > 0)
                                stageGb.Add(modId);
                            var dl = info["download"]?.ToString() ?? "";
                            var m = System.Text.RegularExpressions.Regex.Match(dl, @"gamebanana\.com/mods/(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                            if (m.Success && int.TryParse(m.Groups[1].Value, out var dlId) && dlId > 0)
                                stageGb.Add(dlId);
                            var rwid = info["roaWorkshopId"]?.ToString()?.Trim();
                            if (!string.IsNullOrWhiteSpace(rwid))
                                roaStages.Add(rwid);

                            var portedFrom = info["portedFrom"]?.ToString() ?? "";
                            var previewFile = Path.Combine(dir, "stagepreview.png");
                            var previewUri = File.Exists(previewFile) ? new Uri(previewFile).AbsoluteUri : null;
                            var title = info["name"]?.ToString()?.Trim();
                            if (string.IsNullOrWhiteSpace(title)) title = Path.GetFileName(dir);
                            var author = info["originalAuthor"]?.ToString()?.Trim()
                                ?? info["creator"]?.ToString()?.Trim()
                                ?? info["author"]?.ToString()?.Trim()
                                ?? "Unknown";

                            if (!string.IsNullOrWhiteSpace(rwid))
                            {
                                localPorted.Add(new BrowseRow
                                {
                                    RoaItem = new RoaWorkshopCatalogItem
                                    {
                                        WorkshopId = rwid,
                                        Title = title,
                                        Author = author,
                                        PreviewUrl = previewUri ?? "",
                                        IsBuddy = false,
                                        IsSubscribed = true,
                                        LocalFolderPath = dir
                                    },
                                    CategoryLabel = "RoA Stage",
                                    CategoryName = "RoA Stages",
                                    Kind = "roaStages",
                                    Checked = true,
                                    Installed = true
                                });
                            }
                            else if (portedFrom.Contains("Crusade", StringComparison.OrdinalIgnoreCase)
                                     || portedFrom.Contains("Mugen", StringComparison.OrdinalIgnoreCase))
                            {
                                var isMugen = portedFrom.Contains("Mugen", StringComparison.OrdinalIgnoreCase);
                                var gbId = int.TryParse(info["gamebanana"]?.ToString(), out var gid) && gid > 0 ? gid : 0;
                                if (gbId == 0 && m.Success && int.TryParse(m.Groups[1].Value, out var dgid))
                                    gbId = dgid;
                                if (gbId > 0)
                                {
                                    localPorted.Add(new BrowseRow
                                    {
                                        Mod = new GameBananaMod
                                        {
                                            Id = gbId,
                                            Name = title,
                                            Submitter = new GameBananaSubmitter { Name = author },
                                            ProfileUrl = $"https://gamebanana.com/mods/{gbId}"
                                        },
                                        CategoryLabel = isMugen ? "MUGEN Stage" : "Crusade Stage",
                                        CategoryName = isMugen ? "MUGEN Stages" : "Crusade Stages",
                                        Kind = isMugen ? "mugenStages" : "crusadeStages",
                                        Checked = true,
                                        Installed = true
                                    });
                                }
                            }
                        }
                        catch { }
                    }
                }
                var buddiesDir = Path.Combine(ShellWorkspaceService.ExpansionsDirectory(shell), "buddies");
                if (Directory.Exists(buddiesDir))
                {
                    foreach (var dir in Directory.GetDirectories(buddiesDir))
                    {
                        var bj = Path.Combine(dir, "buddy.json");
                        if (!File.Exists(bj)) continue;
                        try
                        {
                            var info = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(bj));
                            var wid = info["roaWorkshopId"]?.ToString()?.Trim();
                            if (string.IsNullOrWhiteSpace(wid))
                                wid = info["workshopId"]?.ToString()?.Trim();
                            if (!string.IsNullOrWhiteSpace(wid))
                            {
                                roaBuddies.Add(wid);
                                var previewFile = Path.Combine(dir, "preview.png");
                                var previewUri = File.Exists(previewFile) ? new Uri(previewFile).AbsoluteUri : null;
                                localPorted.Add(new BrowseRow
                                {
                                    RoaItem = new RoaWorkshopCatalogItem
                                    {
                                        WorkshopId = wid,
                                        Title = info["name"]?.ToString()?.Trim() ?? Path.GetFileName(dir),
                                        Author = info["originalAuthor"]?.ToString()?.Trim() ?? info["author"]?.ToString()?.Trim() ?? "Workshop Creator",
                                        PreviewUrl = previewUri ?? "",
                                        IsBuddy = true,
                                        IsSubscribed = true,
                                        LocalFolderPath = dir
                                    },
                                    CategoryLabel = "RoA Buddy",
                                    CategoryName = "RoA Buddies",
                                    Kind = "roaBuddies",
                                    Checked = true,
                                    Installed = true
                                });
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return (arch, gb, stageGb, roaStages, roaBuddies, localPorted);
        }

        private async Task InitializeOrResumeAsync()
        {
            await EnsureExternalCachesLoadedAsync();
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
            var installedTask = Task.Run(() => CollectInstalledSnapshot(_shell));

            await Task.WhenAll(archiveTask, snapTask, installedTask);
            _installedArchiveIds = installedTask.Result.Arch;
            _installedGbIds = installedTask.Result.Gb;
            _installedStageGbIds = installedTask.Result.StageGb;
            _installedRoaStageIds = installedTask.Result.RoaStages;
            _installedRoaBuddyIds = installedTask.Result.RoaBuddies;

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
                    if (!string.IsNullOrWhiteSpace(details.Description))
                        mod.Description = details.Description;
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
            var filter = SelectedFilter();
            if (IsExternalCatalogFilter(filter))
            {
                if (!_externalIsLive && _externalRows.Count > 0)
                    ApplyFilter();
                else
                    _ = LoadExternalCatalogAsync();
                return;
            }
            ApplyFilter();
        }

        private async void Filter_Changed(object sender, RoutedEventArgs e)
        {
            if (!_ready)
                return;
            if (TryStartPasteDownload())
                return;
            var filter = SelectedFilter();
            if (IsExternalCatalogFilter(filter))
            {
                await LoadExternalCatalogAsync();
                return;
            }
            ApplyFilter();
            if (!_gbIndexComplete && HasMoreForFilter() && BrowseModsCache.ShouldFetchNetwork(refreshRequested: false))
                await LoadAllAsync(refresh: false);
        }

        private int _resolvingPasteModId;

        /// <summary>
        /// Paste a MediaFire / Drive / Dropbox / archive.org / direct zip-swf URL, or a
        /// Crusade GameBanana mod link (<c>https://gamebanana.com/mods/…</c> or <c>cmcmm:…</c>), into search to 1-Click it.
        /// </summary>
        private bool TryStartPasteDownload()
        {
            var text = (TxtSearch.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(text) || text.Contains(' ') || text.Contains('\n') || text.Contains('\t'))
                return false;
            if (Window.GetWindow(this) is not LauncherWindow launcher)
                return false;

            if (ProtocolService.IsOneClickLaunch(text) && ProtocolService.TryParse(text, out _))
            {
                DebugLogger.Log("[browse] paste 1-click protocol");
                TxtSearch.Text = "";
                TxtStatus.Text = "Downloading pasted 1-Click link…";
                launcher.ReceiveOneClick(text);
                return true;
            }

            if ((text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                 text.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) &&
                text.Contains("gamebanana.com/", StringComparison.OrdinalIgnoreCase))
            {
                BrowseSearchQuery.TryExtractLinks(text, out var gbModId, out _);
                if (gbModId is int modId && modId > 0 && !_gbById.ContainsKey(modId))
                {
                    if (_resolvingPasteModId != modId)
                    {
                        _resolvingPasteModId = modId;
                        _ = TryStartExternalGameBananaModPasteAsync(modId, launcher);
                    }
                    return true;
                }
            }

            if (!HostUrlResolver.IsPasteDownloadUrl(text))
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

        private async Task TryStartExternalGameBananaModPasteAsync(int modId, LauncherWindow launcher)
        {
            try
            {
                TxtStatus.Text = $"Checking GameBanana mod #{modId}…";
                var details = await _api.GetModDetailsAsync(modId);
                if (details == null)
                {
                    TxtStatus.Text = $"Could not find GameBanana mod #{modId}.";
                    return;
                }

                var gameId = details.Game?.Id ?? 0;
                if (gameId != 0
                    && gameId != GameBananaApiClient.SSBC_GAME_ID
                    && gameId != GameBananaApiClient.MUGEN_GAME_ID
                    && gameId != 5789)
                {
                    TxtStatus.Text = $"Mod #{modId} is for {details.Game?.Name ?? "another game"}, not SSF2, SSBC, or M.U.G.E.N.";
                    return;
                }

                var files = (details.Files ?? await _api.GetModFilesAsync(modId))
                    ?.Where(f => f != null && f.Id > 0)
                    .ToList()
                    ?? new List<GameBananaFile>();
                if (files.Count == 0)
                {
                    TxtStatus.Text = $"\"{details.Name}\" has no downloadable files on GameBanana.";
                    return;
                }

                IReadOnlyList<GameBananaFile> picked = files;
                if (files.Count > 1)
                {
                    var pick = new GameBananaFilePickWindow(files, details.Name)
                    {
                        Owner = Window.GetWindow(this)
                    };
                    if (pick.ShowDialog() != true)
                    {
                        SetBrowseStatus();
                        return;
                    }
                    picked = pick.Selected();
                    if (picked.Count == 0)
                    {
                        SetBrowseStatus();
                        return;
                    }
                }

                TxtSearch.Text = "";
                TxtStatus.Text = gameId == GameBananaApiClient.SSBC_GAME_ID
                    ? $"Downloading & porting Crusade stage \"{details.Name}\"…"
                    : gameId == GameBananaApiClient.MUGEN_GAME_ID
                        ? $"Downloading & porting MUGEN stage \"{details.Name}\"…"
                        : $"Downloading \"{details.Name}\"…";

                if (picked.Count == 1)
                {
                    var f = picked[0];
                    var label = JobLabelForFile(details.Name, f);
                    launcher.ReceiveOneClick($"ssf2mm:https://gamebanana.com/mmdl/{f.Id},Mod,{details.Id}", label);
                    return;
                }

                var queued = 0;
                foreach (var f in OrderStageFilesBeforeMusicPacks(picked))
                {
                    var label = JobLabelForFile(details.Name, f);
                    if (launcher.EnqueueOneClick($"ssf2mm:https://gamebanana.com/mmdl/{f.Id},Mod,{details.Id}", label, null, $"gb:{details.Id}"))
                        queued++;
                }
                if (queued > 0)
                    launcher.StartOneClickQueue();
                RefreshQueueButton(launcher);
            }
            catch (Exception ex)
            {
                DebugLogger.Error("External GameBanana paste failed", ex);
                TxtStatus.Text = "Could not load GameBanana mod #" + modId + ": " + ex.Message;
            }
            finally
            {
                if (_resolvingPasteModId == modId)
                    _resolvingPasteModId = 0;
            }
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
            if (row.RoaItem != null)
            {
                await DownloadOrSubscribeRoaItemAsync(row.RoaItem, launcher);
                return;
            }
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
            if (row.RoaItem != null)
            {
                await DownloadOrSubscribeRoaItemAsync(row.RoaItem, launcher);
                return;
            }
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
                    if (launcher.EnqueueOneClick(
                        job.Url,
                        job.Name,
                        job.ArchiveId,
                        browseKey,
                        row.PreviewUrl,
                        row.AuthorName,
                        row.CategoryLabel))
                        queued++;
                    else
                        skipped++;
                }
                row.Queued = true;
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
            row.Queued = false;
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
                int n = 0;
                if (row.Archive != null)
                {
                    n = ArchiveInstalls.Uninstall(_shell, row.Archive.Id);
                    _installedArchiveIds.Remove(row.Archive.Id);
                }
                else if (row.RoaItem != null)
                {
                    n = UninstallRoaItem(_shell, row.RoaItem);
                    if (row.RoaItem.IsBuddy)
                        _installedRoaBuddyIds.Remove(row.RoaItem.WorkshopId);
                    else
                        _installedRoaStageIds.Remove(row.RoaItem.WorkshopId);
                    _localPortedInstalledRows.RemoveAll(r =>
                        r.RoaItem != null
                        && r.RoaItem.IsBuddy == row.RoaItem.IsBuddy
                        && string.Equals(r.RoaItem.WorkshopId, row.RoaItem.WorkshopId, StringComparison.OrdinalIgnoreCase));
                }
                else
                {
                    n = GameBananaInstalls.Uninstall(_shell, row.Mod.Id);
                    if (n == 0 && row.Mod.Id > 0)
                        n = UninstallStageByGameBananaId(_shell, row.Mod.Id);
                    _installedGbIds.Remove(row.Mod.Id);
                    _installedStageGbIds.Remove(row.Mod.Id);
                    _localPortedInstalledRows.RemoveAll(r => r.RoaItem == null && r.Mod != null && r.Mod.Id == row.Mod.Id);
                }
                row.Installed = false;
                ApplyFilter();
                TxtStatus.Text = n > 0
                    ? $"Uninstalled {row.Name} ({n} item(s))"
                    : $"No files left for {row.Name}; cleared install record";
            }
            catch (Exception ex)
            {
                DebugLogger.Error("Download Mods uninstall failed", ex);
                MessageBox.Show(ex.Message, "Uninstall", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private static int UninstallRoaItem(string shell, RoaWorkshopCatalogItem item)
        {
            if (string.IsNullOrWhiteSpace(shell) || item == null)
                return 0;
            var removed = 0;
            if (item.IsBuddy)
            {
                var buddiesDir = Path.Combine(ShellWorkspaceService.ExpansionsDirectory(shell), "buddies");
                if (!string.IsNullOrWhiteSpace(item.LocalFolderPath) && Directory.Exists(item.LocalFolderPath))
                {
                    Directory.Delete(item.LocalFolderPath, recursive: true);
                    removed++;
                }
                if (Directory.Exists(buddiesDir))
                {
                    foreach (var dir in Directory.GetDirectories(buddiesDir))
                    {
                        var bj = Path.Combine(dir, "buddy.json");
                        if (!File.Exists(bj)) continue;
                        try
                        {
                            var info = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(bj));
                            var wid = info["roaWorkshopId"]?.ToString()?.Trim();
                            if (string.IsNullOrWhiteSpace(wid))
                                wid = info["workshopId"]?.ToString()?.Trim();
                            if (string.Equals(wid, item.WorkshopId, StringComparison.OrdinalIgnoreCase))
                            {
                                Directory.Delete(dir, recursive: true);
                                removed++;
                            }
                        }
                        catch { }
                    }
                }
                return removed;
            }

            var stagesDir = ShellWorkspaceService.StageExpansionsDirectory(shell);
            var deletedDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void DeleteStageDir(string dir)
            {
                if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir) || !deletedDirs.Add(dir))
                    return;
                var folderName = Path.GetFileName(dir);
                ExpansionModsService.Delete(new ExpansionModEntry
                {
                    Section = "Stages",
                    FolderPath = dir,
                    FolderName = folderName,
                    Name = folderName
                });
                removed++;
            }

            if (!string.IsNullOrWhiteSpace(item.LocalFolderPath) && Directory.Exists(item.LocalFolderPath))
                DeleteStageDir(item.LocalFolderPath);

            if (Directory.Exists(stagesDir))
            {
                foreach (var dir in Directory.GetDirectories(stagesDir))
                {
                    var infoPath = Path.Combine(dir, "info.json");
                    if (!File.Exists(infoPath)) continue;
                    try
                    {
                        var info = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(infoPath));
                        var rwid = info["roaWorkshopId"]?.ToString()?.Trim();
                        if (string.Equals(rwid, item.WorkshopId, StringComparison.OrdinalIgnoreCase))
                            DeleteStageDir(dir);
                    }
                    catch { }
                }
            }
            return removed;
        }

        private static int UninstallStageByGameBananaId(string shell, int modId)
        {
            if (string.IsNullOrWhiteSpace(shell) || modId <= 0)
                return 0;
            var stagesDir = ShellWorkspaceService.StageExpansionsDirectory(shell);
            if (!Directory.Exists(stagesDir))
                return 0;
            var removed = 0;
            foreach (var dir in Directory.GetDirectories(stagesDir))
            {
                var infoPath = Path.Combine(dir, "info.json");
                if (!File.Exists(infoPath)) continue;
                try
                {
                    var info = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(infoPath));
                    var match = int.TryParse(info["gamebanana"]?.ToString(), out var gid) && gid == modId;
                    if (!match)
                    {
                        var dl = info["download"]?.ToString() ?? "";
                        var m = System.Text.RegularExpressions.Regex.Match(dl, @"gamebanana\.com/mods/(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                        match = m.Success && int.TryParse(m.Groups[1].Value, out var dgid) && dgid == modId;
                    }
                    if (match)
                    {
                        var folderName = Path.GetFileName(dir);
                        ExpansionModsService.Delete(new ExpansionModEntry
                        {
                            Section = "Stages",
                            FolderPath = dir,
                            FolderName = folderName,
                            Name = folderName
                        });
                        removed++;
                    }
                }
                catch { }
            }
            return removed;
        }

        private void BtnShare_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: BrowseRow row })
                return;
            var url = row.ShareUrl;
            if (string.IsNullOrWhiteSpace(url))
            {
                MessageBox.Show("No link available for this mod.", "Share", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            try
            {
                System.Windows.Clipboard.SetText(url);
                TxtStatus.Text = row.Archive != null ? "Copied download link" : "Copied link";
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
            if (row.Mod.Id == AlternateVoicesPlus.GameBananaModId)
            {
                var details = row.Mod.AlternateFileSources?.Count > 0
                    ? row.Mod
                    : await _api.GetModDetailsAsync(row.Mod.Id) ?? row.Mod;
                var compactUrl = AlternateVoicesPlus.GetCompactDriveFolderUrl(details);
                DebugLogger.Log($"[browse] voices plus auto-compact mod={row.Mod.Id} url={compactUrl}");
                return new List<(string, string, string?)>
                {
                    ($"ssf2mm:{compactUrl},Mod,{AlternateVoicesPlus.GameBananaModId}", row.Name + " (Compact)", null)
                };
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
            foreach (var file in OrderStageFilesBeforeMusicPacks(picked))
            {
                var label = JobLabelForFile(row.Name, file);
                jobs.Add(($"ssf2mm:https://gamebanana.com/mmdl/{file.Id},Mod,{row.Mod.Id}", label, null));
            }
            return jobs;
        }

        private static IReadOnlyList<GameBananaFile> OrderStageFilesBeforeMusicPacks(IReadOnlyList<GameBananaFile> files)
        {
            if (files.Count <= 1)
                return files;
            return files
                .OrderBy(f => LooksLikeMusicPackFile(f) ? 1 : 0)
                .ToList();
        }

        private static bool LooksLikeMusicPackFile(GameBananaFile f)
        {
            var text = ((f.FileName ?? "") + " " + (f.Description ?? "")).ToLowerInvariant();
            return text.Contains("music") || text.Contains("ost") || text.Contains("bgm")
                || text.Contains("soundtrack") || text.Contains("song") || text.Contains("track");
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
                if (!_archiveLoaded || !_archiveSyncedRemote || refresh)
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
            if (allowNetwork)
                _archiveSyncedRemote = true;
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
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in _gbRows)
            {
                if (seen.Add(r.BrowseKey))
                    yield return r;
            }
            HashSet<string> suppressed;
            lock (_suppressLock)
                suppressed = new HashSet<string>(_suppressYoutubeIds, StringComparer.Ordinal);
            foreach (var r in _archiveRows)
            {
                var yt = (r.Archive?.YoutubeId ?? r.Archive?.Id ?? "").Trim();
                if (yt.Length > 0 && suppressed.Contains(yt))
                    continue;
                if (seen.Add(r.BrowseKey))
                    yield return r;
            }
            foreach (var r in _crusadeRows)
            {
                if (seen.Add(r.BrowseKey))
                    yield return r;
            }
            foreach (var r in _mugenRows)
            {
                if (seen.Add(r.BrowseKey))
                    yield return r;
            }
            foreach (var r in _roaStageRows)
            {
                if (seen.Add(r.BrowseKey))
                    yield return r;
            }
            foreach (var r in _roaBuddyRows)
            {
                if (seen.Add(r.BrowseKey))
                    yield return r;
            }
            foreach (var r in _localPortedInstalledRows)
            {
                if (seen.Add(r.BrowseKey))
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
                    if (!fromGame)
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
                    if (!string.IsNullOrWhiteSpace(details.Description))
                        row.Mod.Description = details.Description;
                    row.Mod.FullText = details.FullText;
                    row.Mod.Downloads = details.Downloads;
                    row.Mod.Files = details.Files;
                    row.Mod.EmbeddedMedia = details.EmbeddedMedia;
                    if ((row.Mod.PreviewMedia?.Images?.Count ?? 0) == 0
                        && (details.PreviewMedia?.Images?.Count ?? 0) > 0)
                        row.Mod.PreviewMedia = details.PreviewMedia;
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

        private readonly List<BrowseRow> _externalRows = new();
        private CancellationTokenSource? _externalSearchCts;
        private bool _externalIsLive;

        private static bool IsExternalCatalogFilter(string filter) =>
            filter is "crusadeStages" or "mugenStages" or "roaStages" or "roaBuddies";

        private void BtnLoadMore_Click(object sender, RoutedEventArgs e)
        {
            _ = LoadExternalCatalogAsync(append: true);
        }

        private async Task LoadExternalCatalogAsync(bool append = false)
        {
            var filter = SelectedFilter();
            if (!IsExternalCatalogFilter(filter))
                return;

            _externalSearchCts?.Cancel();
            var cts = new CancellationTokenSource();
            _externalSearchCts = cts;
            var ct = cts.Token;
            var queryText = (TxtSearch.Text ?? "").Trim();

            if (!append)
            {
                _externalPage = 1;
                _externalHasMore = false;
                _externalTotal = 0;

                if (filter == "crusadeStages")
                {
                    var localCrusade = await Task.Run(() => ExternalCatalogStore.LoadCrusadeStagesCatalog(), ct);
                    if (ct.IsCancellationRequested) return;
                    if (localCrusade.Count > 0)
                    {
                        _externalIsLive = false;
                        _externalRows.Clear();
                        foreach (var m in localCrusade)
                        {
                            _externalRows.Add(new BrowseRow
                            {
                                Mod = m,
                                CategoryLabel = "Crusade Stage",
                                CategoryName = "Crusade Stages",
                                Kind = "crusadeStages",
                                Checked = true
                            });
                        }
                        _externalTotal = _externalRows.Count;
                        ApplyFilter();
                        return;
                    }
                }
                else if (filter == "mugenStages")
                {
                    var localMugen = await Task.Run(() => ExternalCatalogStore.LoadMugenStagesCatalog(), ct);
                    if (ct.IsCancellationRequested) return;
                    if (localMugen.Count > 0)
                    {
                        _externalIsLive = false;
                        _externalRows.Clear();
                        foreach (var m in localMugen)
                        {
                            _externalRows.Add(new BrowseRow
                            {
                                Mod = m,
                                CategoryLabel = "MUGEN Stage",
                                CategoryName = "MUGEN Stages",
                                Kind = "mugenStages",
                                Checked = true
                            });
                        }
                        _externalTotal = _externalRows.Count;
                        ApplyFilter();
                        return;
                    }
                }
                else
                {
                    var isBuddies = filter == "roaBuddies";
                    var localRoa = await Task.Run(() => ExternalCatalogStore.LoadRoaCatalog(isBuddies), ct);
                    if (ct.IsCancellationRequested) return;
                    if (localRoa.Count > 0)
                    {
                        _externalIsLive = false;
                        _externalRows.Clear();
                        foreach (var item in localRoa)
                        {
                            _externalRows.Add(new BrowseRow
                            {
                                RoaItem = item,
                                CategoryLabel = isBuddies ? "RoA Buddy" : "RoA Stage",
                                CategoryName = isBuddies ? "RoA Buddies" : "RoA Stages",
                                Kind = filter,
                                Checked = true
                            });
                        }
                        _externalTotal = _externalRows.Count;
                        ApplyFilter();
                        _ = ResolveVisibleRoaAuthorsAsync(localRoa.Take(40).ToList(), ct);
                        return;
                    }
                }
            }

            async Task ResolveVisibleRoaAuthorsAsync(List<RoaWorkshopCatalogItem> batch, CancellationToken token)
            {
                try
                {
                    if (await RoaWorkshopSearchService.ResolveAuthorsAsync(batch, token).ConfigureAwait(false))
                    {
                        await Dispatcher.InvokeAsync(() => LstMods.Items.Refresh());
                    }
                }
                catch { }
            }

            _externalIsLive = true;
            var targetPage = append ? (_externalPage + 1) : 1;
            if (!append)
            {
                _externalPage = 1;
                _externalHasMore = false;
                _externalTotal = 0;
            }

            SetLoadingSpinner(true);
            BtnLoadMore.IsEnabled = false;
            TxtStatus.Text = filter switch
            {
                "crusadeStages" => append ? $"Loading page {targetPage} of Crusade stages…" : "Searching Smash Bros. Crusade stages on GameBanana…",
                "mugenStages" => append ? $"Loading page {targetPage} of MUGEN stages…" : "Searching M.U.G.E.N stages on GameBanana…",
                "roaStages" => append ? $"Loading page {targetPage} of RoA stages…" : "Searching Rivals of Aether stages on Steam Workshop…",
                "roaBuddies" => append ? $"Loading page {targetPage} of RoA buddies…" : "Searching Rivals of Aether buddies on Steam Workshop…",
                _ => "Searching…"
            };

            try
            {
                var rows = new List<BrowseRow>();
                bool hasMore = false;
                int totalCount = 0;
                if (filter == "crusadeStages")
                {
                    var (mods, more, total) = await _api.SearchCrusadeStagesAsync(queryText, page: targetPage, perPage: 30, ct);
                    hasMore = more;
                    totalCount = total;
                    foreach (var m in mods)
                    {
                        rows.Add(new BrowseRow
                        {
                            Mod = m,
                            CategoryLabel = "Crusade Stage",
                            CategoryName = "Crusade Stages",
                            Kind = "crusadeStages",
                            Checked = true
                        });
                    }
                }
                else if (filter == "mugenStages")
                {
                    var (mods, more, total) = await _api.SearchMugenStagesAsync(queryText, page: targetPage, perPage: 30, ct);
                    hasMore = more;
                    totalCount = total;
                    foreach (var m in mods)
                    {
                        rows.Add(new BrowseRow
                        {
                            Mod = m,
                            CategoryLabel = "MUGEN Stage",
                            CategoryName = "MUGEN Stages",
                            Kind = "mugenStages",
                            Checked = true
                        });
                    }
                }
                else
                {
                    var isBuddies = filter == "roaBuddies";
                    var sortMode = SelectedSort() == "date" && !SelectedSortAscending() ? "mostrecent" : "trend";
                    var (items, more, total) = await RoaWorkshopSearchService.SearchPageAsync(isBuddies, queryText, sortMode, page: targetPage, ct);
                    hasMore = more;
                    totalCount = total;
                    foreach (var item in items)
                    {
                        rows.Add(new BrowseRow
                        {
                            RoaItem = item,
                            CategoryLabel = isBuddies ? "RoA Buddy" : "RoA Stage",
                            CategoryName = isBuddies ? "RoA Buddies" : "RoA Stages",
                            Kind = filter,
                            Checked = true
                        });
                    }
                }

                if (ct.IsCancellationRequested)
                    return;

                _externalPage = targetPage;
                _externalHasMore = hasMore;
                if (totalCount > 0)
                    _externalTotal = totalCount;

                if (!append)
                {
                    _externalRows.Clear();
                    _externalRows.AddRange(rows);
                }
                else
                {
                    var existingKeys = new HashSet<string>(_externalRows.Select(r => r.BrowseKey), StringComparer.OrdinalIgnoreCase);
                    foreach (var r in rows)
                    {
                        if (existingKeys.Add(r.BrowseKey))
                            _externalRows.Add(r);
                    }
                }
                ApplyFilter();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                DebugLogger.Error("External catalog search failed", ex);
                TxtStatus.Text = "Search failed: " + ex.Message;
            }
            finally
            {
                BtnLoadMore.IsEnabled = true;
                if (!ct.IsCancellationRequested)
                    SetLoadingSpinner(false);
            }
        }

        private async void BtnImportRoaStage_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is not LauncherWindow launcher) return;
            BtnImportRoaStage.IsEnabled = false;
            try
            {
                TxtStatus.Text = "Scanning local Rivals of Aether stages…";
                var stages = await Task.Run(() => RoaWorkshopScanner.ScanStages(_shell));
                SetBrowseStatus();
                if (stages.Count == 0)
                {
                    MessageBox.Show(
                        launcher,
                        "No local Rivals of Aether stages were found in your Steam libraries.\n\nSubscribe to stages on the Rivals of Aether Steam Workshop (or install Rivals of Aether) and try again.",
                        "Import RoA stages",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    return;
                }

                var picker = new RoaStagePickWindow(stages) { Owner = launcher };
                if (picker.ShowDialog() != true)
                    return;

                var selected = picker.SelectedStages();
                if (selected.Count == 0)
                    return;

                var receipt = new OneClickReceipt
                {
                    ExtractedRoot = "",
                    DeleteExtractOnCleanup = false
                };
                foreach (var s in selected)
                {
                    var id = string.IsNullOrWhiteSpace(s.SuggestedId) ? "roa_" + s.WorkshopId : s.SuggestedId;
                    receipt.Items.Add(new OneClickItem
                    {
                        Kind = OneClickKind.Stage,
                        ExternalStageKind = ExternalStageSourceKind.RivalsOfAether,
                        ExternalStageRoot = s.FolderPath,
                        RoaWorkshopId = s.IsVanilla ? "" : s.WorkshopId,
                        RelativePath = s.FolderPath,
                        FullPath = s.FolderPath,
                        Id = id,
                        OriginalName = s.Name,
                        DisplayName = s.Name,
                        HasExplicitName = true,
                        Selected = true,
                        Note = s.IsVanilla ? "Ported from Rivals of Aether (Vanilla)" : "Ported from Rivals of Aether"
                    });
                }

                var kept = await launcher.SoftInstallAndKeepAsync(receipt, "Import Rivals of Aether Stages");
                if (kept != null)
                    await RefreshInstalledAsync();
                SetBrowseStatus();
            }
            catch (Exception ex)
            {
                DebugLogger.Error("Import RoA stages failed", ex);
                SetBrowseStatus();
                MessageBox.Show(launcher, "Could not import RoA stages:\n\n" + ex.Message, "Import RoA stages",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                BtnImportRoaStage.IsEnabled = true;
            }
        }

        private async void BtnImportRoaBuddy_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is not LauncherWindow launcher) return;
            BtnImportRoaBuddy.IsEnabled = false;
            try
            {
                TxtStatus.Text = "Scanning local Rivals of Aether buddies…";
                var buddies = await Task.Run(() => SSF2ModManager.Services.BuddyPorting.RoaBuddyScanner.ScanBuddies(_shell));
                SetBrowseStatus();
                if (buddies.Count == 0)
                {
                    MessageBox.Show(
                        launcher,
                        "No supported local Rivals of Aether Workshop buddies were found in your Steam libraries.\n\nSubscribe to basic buddies on the Rivals of Aether Steam Workshop and try again.",
                        "Import RoA buddies",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    return;
                }

                var picker = new RoaBuddyPickWindow(buddies) { Owner = launcher };
                if (picker.ShowDialog() != true)
                    return;

                var selected = picker.SelectedBuddies();
                if (selected.Count == 0)
                    return;

                var imported = 0;
                foreach (var b in selected)
                {
                    TxtStatus.Text = $"Importing RoA buddy: {b.Name}…";
                    await SSF2ModManager.Services.BuddyPorting.RoaBuddyImporter.ImportAsync(_shell, b);
                    imported++;
                }

                await RefreshInstalledAsync();
                SetBrowseStatus();
                MessageBox.Show(
                    launcher,
                    $"Imported {imported} RoA {(imported == 1 ? "buddy" : "buddies")}.\n\nOpen the + icon on your Character Select HUD in-game to equip!",
                    "Import RoA buddies",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                DebugLogger.Error("Import RoA buddies failed", ex);
                SetBrowseStatus();
                MessageBox.Show(launcher, "Could not import RoA buddies:\n\n" + ex.Message, "Import RoA buddies",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                BtnImportRoaBuddy.IsEnabled = true;
            }
        }

        private async Task DownloadOrSubscribeRoaItemAsync(RoaWorkshopCatalogItem item, LauncherWindow launcher)
        {
            if (!_activeRoaDownloads.Add(item.WorkshopId))
            {
                TxtStatus.Text = $"Already waiting for '{item.Title}' from Steam…";
                return;
            }
            try
            {
                var localDir = (!string.IsNullOrWhiteSpace(item.LocalFolderPath) && Directory.Exists(item.LocalFolderPath)
                                && File.Exists(Path.Combine(item.LocalFolderPath, "config.ini")))
                    ? item.LocalFolderPath
                    : RoaWorkshopSearchService.FindLocalWorkshopItemDir(item.WorkshopId);
                if (localDir == null)
                {
                    var roaInstall = RoaDataWinReader.FindRoaInstallDirectory();
                    var wsRoot = RoaWorkshopScanner.FindWorkshopRoot();
                    if (string.IsNullOrWhiteSpace(roaInstall) && string.IsNullOrWhiteSpace(wsRoot))
                    {
                        SetBrowseStatus();
                        MessageBox.Show(
                            launcher,
                            $"Rivals of Aether is not installed on this PC.\n\nSteam only downloads Workshop items when Rivals of Aether is installed locally (owning it on Steam is not enough by itself).\n\nInstall Rivals of Aether via Steam on this PC, then click Download again.",
                            "Rivals of Aether Required",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                        return;
                    }

                    var steamUrl = $"steam://url/CommunityFilePage/{item.WorkshopId}";
                    try
                    {
                        Process.Start(new ProcessStartInfo(steamUrl) { UseShellExecute = true });
                    }
                    catch
                    {
                        Process.Start(new ProcessStartInfo($"https://steamcommunity.com/sharedfiles/filedetails/?id={item.WorkshopId}")
                        {
                            UseShellExecute = true
                        });
                    }

                    TxtStatus.Text = $"Opened '{item.Title}' in Steam — click Subscribe; waiting for Steam download…";
                    using var waitCts = new CancellationTokenSource();
                    launcher.LockForWork(true,
                        $"Waiting for Steam to download '{item.Title}'…\nClick Subscribe in Steam (or Cancel).",
                        onCancel: () => waitCts.Cancel());
                    try
                    {
                        var deadline = DateTime.UtcNow.AddMinutes(3);
                        var lastCount = -1;
                        long lastBytes = -1;
                        while (DateTime.UtcNow < deadline && !waitCts.IsCancellationRequested)
                        {
                            await Task.Delay(2000, waitCts.Token);
                            var probe = RoaWorkshopSearchService.FindLocalWorkshopItemDir(item.WorkshopId);
                            if (probe != null)
                            {
                                try
                                {
                                    var files = Directory.GetFiles(probe, "*", SearchOption.AllDirectories);
                                    long totalBytes = 0;
                                    foreach (var f in files) totalBytes += new FileInfo(f).Length;
                                    if (files.Length > 0 && files.Length == lastCount && totalBytes == lastBytes)
                                    {
                                        localDir = probe;
                                        break;
                                    }
                                    lastCount = files.Length;
                                    lastBytes = totalBytes;
                                }
                                catch { /* Steam still writing/moving files */ }
                            }
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        SetBrowseStatus();
                        TxtStatus.Text = "RoA Workshop download canceled.";
                        return;
                    }
                    finally
                    {
                        launcher.LockForWork(false, "");
                    }

                    if (localDir == null)
                    {
                        SetBrowseStatus();
                        MessageBox.Show(
                            launcher,
                            $"Timed out waiting for Steam to download '{item.Title}'.\n\nOnce Steam finishes downloading it, click Download again or use Import RoA {(item.IsBuddy ? "buddy" : "stage")}.",
                            "RoA Workshop",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                        return;
                    }
                }

                if (item.IsBuddy)
                {
                    TxtStatus.Text = $"Importing RoA buddy: {item.Title}…";
                    var buddies = await Task.Run(() => SSF2ModManager.Services.BuddyPorting.RoaBuddyScanner.ScanBuddies(_shell));
                    var match = buddies.FirstOrDefault(b => b.WorkshopId == item.WorkshopId)
                        ?? buddies.FirstOrDefault(b => string.Equals(b.FolderPath, localDir, StringComparison.OrdinalIgnoreCase));
                    if (match == null)
                    {
                        SetBrowseStatus();
                        MessageBox.Show(
                            launcher,
                            $"'{item.Title}' uses advanced RoA buddy scripting that is not supported (only basic buddies are supported).",
                            "Import RoA buddy",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }
                    var importedId = await SSF2ModManager.Services.BuddyPorting.RoaBuddyImporter.ImportAsync(_shell, match);
                    SetBrowseStatus();
                    MessageBox.Show(
                        launcher,
                        $"Imported RoA buddy '{item.Title}' ({importedId}).\n\nOpen the + icon on your Character Select HUD in-game to equip it!",
                        "Import RoA buddy",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                else
                {
                    TxtStatus.Text = $"Porting RoA stage: {item.Title}…";
                    var receipt = new OneClickReceipt
                    {
                        ExtractedRoot = "",
                        DeleteExtractOnCleanup = false
                    };
                    var suggestedId = CrusadeStageParser.SanitizeId(item.Title);
                    receipt.Items.Add(new OneClickItem
                    {
                        Kind = OneClickKind.Stage,
                        ExternalStageKind = ExternalStageSourceKind.RivalsOfAether,
                        ExternalStageRoot = localDir,
                        RoaWorkshopId = item.WorkshopId,
                        RelativePath = localDir,
                        FullPath = localDir,
                        Id = string.IsNullOrWhiteSpace(suggestedId) ? "roa_" + item.WorkshopId : suggestedId,
                        OriginalName = item.Title,
                        DisplayName = item.Title,
                        HasExplicitName = true,
                        Selected = true,
                        Note = "Ported from Rivals of Aether"
                    });
                    var kept = await launcher.SoftInstallAndKeepAsync(receipt, "Import Rivals of Aether Stage");
                    if (kept != null)
                        await RefreshInstalledAsync();
                    SetBrowseStatus();
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Error("RoA Workshop install failed", ex);
                SetBrowseStatus();
                MessageBox.Show(launcher, "Could not import RoA Workshop item:\n\n" + ex.Message, "RoA Workshop",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                _activeRoaDownloads.Remove(item.WorkshopId);
            }
        }

        private void ApplyFilter()
        {
            var filter = SelectedFilter();
            if (IsExternalCatalogFilter(filter))
            {
                var q = (TxtSearch.Text ?? "").Trim();
                IEnumerable<BrowseRow> extSeq = _externalRows;
                if (!_externalIsLive && q.Length > 0)
                {
                    extSeq = extSeq.Where(r =>
                        r.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || r.AuthorName.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || (r.RoaItem?.Description ?? r.Mod?.Description ?? "").Contains(q, StringComparison.OrdinalIgnoreCase));
                }
                var extLauncher = Window.GetWindow(this) as LauncherWindow;
                var extQueuedKeys = extLauncher?.SnapshotOneClickBrowseKeys();
                var extShown = SortRows(extSeq, SelectedSort(), SelectedSortAscending()).ToList();
                foreach (var row in extShown)
                {
                    row.Installed = filter switch
                    {
                        "crusadeStages" => _installedGbIds.Contains(row.Mod.Id) || _installedStageGbIds.Contains(row.Mod.Id),
                        "mugenStages" => _installedGbIds.Contains(row.Mod.Id) || _installedStageGbIds.Contains(row.Mod.Id),
                        "roaStages" => row.RoaItem != null && _installedRoaStageIds.Contains(row.RoaItem.WorkshopId),
                        "roaBuddies" => row.RoaItem != null && _installedRoaBuddyIds.Contains(row.RoaItem.WorkshopId),
                        _ => false
                    };
                    row.Queued = extQueuedKeys != null && extQueuedKeys.Contains(row.BrowseKey);
                }
                LstMods.ItemsSource = extShown;
                ScheduleVisibleRoaAuthorResolve(extShown);
                if (extLauncher != null)
                    RefreshQueueButton(extLauncher);
                _shownCount = extShown.Count;
                _totalCount = _externalTotal > 0 ? _externalTotal : extShown.Count;
                BtnLoadMore.Visibility = (_externalIsLive && _externalHasMore) ? Visibility.Visible : Visibility.Collapsed;
                TxtStatus.Text = _externalTotal > extShown.Count
                    ? $"Showing {extShown.Count:N0} of {_externalTotal:N0} result(s)"
                    : $"{extShown.Count:N0} result(s)";
                return;
            }
            BtnLoadMore.Visibility = Visibility.Collapsed;
            var query = BrowseSearchQuery.Parse(TxtSearch.Text);

            var installed = _installedArchiveIds;
            foreach (var row in _archiveRows)
                row.Installed = row.Archive != null && installed.Contains(row.Archive.Id);
            var gbInstalled = _installedGbIds;
            foreach (var row in _gbRows)
                row.Installed = gbInstalled.Contains(row.Mod.Id);
            foreach (var row in _crusadeRows)
                row.Installed = _installedGbIds.Contains(row.Mod.Id) || _installedStageGbIds.Contains(row.Mod.Id);
            foreach (var row in _mugenRows)
                row.Installed = _installedGbIds.Contains(row.Mod.Id) || _installedStageGbIds.Contains(row.Mod.Id);
            foreach (var row in _roaStageRows)
                row.Installed = row.RoaItem != null && _installedRoaStageIds.Contains(row.RoaItem.WorkshopId);
            foreach (var row in _roaBuddyRows)
                row.Installed = row.RoaItem != null && _installedRoaBuddyIds.Contains(row.RoaItem.WorkshopId);
            foreach (var row in _localPortedInstalledRows)
            {
                row.Installed = row.RoaItem != null
                    ? (row.RoaItem.IsBuddy
                        ? _installedRoaBuddyIds.Contains(row.RoaItem.WorkshopId)
                        : _installedRoaStageIds.Contains(row.RoaItem.WorkshopId))
                    : (_installedGbIds.Contains(row.Mod.Id) || _installedStageGbIds.Contains(row.Mod.Id));
            }

            var launcher = Window.GetWindow(this) as LauncherWindow;
            var queuedKeys = launcher?.SnapshotOneClickBrowseKeys();
            foreach (var row in EnumerateCandidates())
                row.Queued = queuedKeys != null && queuedKeys.Contains(row.BrowseKey);

            var shown = SortRows(EnumerateVisible(filter, query), SelectedSort(), SelectedSortAscending()).ToList();

            LstMods.ItemsSource = shown;
            ScheduleVisibleRoaAuthorResolve(shown);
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

        private void LstMods_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (Math.Abs(e.VerticalChange) < 0.5)
                return;
            _roaScrollOffset = Math.Max(0, (int)e.VerticalOffset);
            if (_roaScrollTimer == null)
            {
                _roaScrollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
                _roaScrollTimer.Tick += (_, _) =>
                {
                    _roaScrollTimer?.Stop();
                    ScheduleVisibleRoaAuthorResolve(LstMods.ItemsSource as IList<BrowseRow>, _roaScrollOffset);
                };
            }
            _roaScrollTimer.Stop();
            _roaScrollTimer.Start();
        }

        private void ScheduleVisibleRoaAuthorResolve(IList<BrowseRow>? rows, int startIndex = 0)
        {
            if (rows == null || rows.Count == 0)
                return;
            var begin = Math.Clamp(startIndex - 5, 0, Math.Max(0, rows.Count - 1));
            var targetRows = new List<BrowseRow>();
            var targetItems = new List<RoaWorkshopCatalogItem>();
            for (var i = begin; i < rows.Count && targetRows.Count < 50; i++)
            {
                var r = rows[i];
                if (r.RoaItem == null || !RoaWorkshopSearchService.IsSteamId64(r.RoaItem.Author))
                    continue;
                var cached = RoaWorkshopSearchService.TryGetCachedSteamName(r.RoaItem.Author);
                if (!string.IsNullOrWhiteSpace(cached))
                {
                    r.RoaItem.Author = cached;
                    r.Refresh();
                    continue;
                }
                targetRows.Add(r);
                targetItems.Add(r.RoaItem);
            }
            if (targetItems.Count == 0)
                return;

            _roaAuthorCts?.Cancel();
            var cts = new CancellationTokenSource();
            _roaAuthorCts = cts;
            var token = cts.Token;
            _ = Task.Run(async () =>
            {
                try
                {
                    if (await RoaWorkshopSearchService.ResolveAuthorsAsync(targetItems, token).ConfigureAwait(false)
                        && !token.IsCancellationRequested)
                    {
                        _ = Dispatcher.BeginInvoke(() =>
                        {
                            foreach (var row in targetRows)
                            {
                                if (row.RoaItem != null && !RoaWorkshopSearchService.IsSteamId64(row.RoaItem.Author))
                                    row.Refresh();
                            }
                        });
                    }
                }
                catch { }
            }, token);
        }

        private IEnumerable<CategoryFeed> FeedsForFilter()
        {
            var filter = SelectedFilter();
            // Installed is a local filter over already-loaded rows; still walk All feeds when loading.
            if (filter is "all" or "installed")
                return new[] { _gameFeed }.Concat(_feeds.Where(f => f.CategoryId > 0));
            var feed = FeedFor(filter);
            return new[] { feed != null && feed.CategoryId > 0 ? feed : _gameFeed };
        }

        private string SelectedFilter()
        {
            var text = CmbCategory.SelectedItem as string ?? "All";
            if (text.Equals("Installed", StringComparison.OrdinalIgnoreCase))
                return "installed";
            if (text.Equals("Crusade Stages", StringComparison.OrdinalIgnoreCase))
                return "crusadeStages";
            if (text.Equals("MUGEN Stages", StringComparison.OrdinalIgnoreCase))
                return "mugenStages";
            if (text.Equals("RoA Stages", StringComparison.OrdinalIgnoreCase))
                return "roaStages";
            if (text.Equals("RoA Buddies", StringComparison.OrdinalIgnoreCase))
                return "roaBuddies";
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
            public RoaWorkshopCatalogItem? RoaItem { get; set; }
            public string CategoryLabel { get; set; } = "";
            public string CategoryName { get; set; } = "";
            public string Kind { get; set; } = "";

            public string Name => RoaItem != null
                ? RoaItem.Title
                : Archive != null
                    ? (string.IsNullOrWhiteSpace(Archive.Name) ? Archive.Id : Archive.Name)
                    : (string.IsNullOrWhiteSpace(Mod.Name) ? "Mod " + Mod.Id : Mod.Name);

            public string AuthorName => RoaItem != null
                ? FormatRoaAuthor(RoaItem)
                : Archive != null
                    ? (string.IsNullOrWhiteSpace(Archive.Creator) ? "Unknown" : Archive.Creator!)
                    : (string.IsNullOrWhiteSpace(Mod.Submitter?.Name) ? "Unknown" : Mod.Submitter!.Name);

            private static string FormatRoaAuthor(RoaWorkshopCatalogItem item)
            {
                var raw = item.Author;
                if (RoaWorkshopSearchService.IsSteamId64(raw))
                {
                    var cached = RoaWorkshopSearchService.TryGetCachedSteamName(raw);
                    if (!string.IsNullOrWhiteSpace(cached))
                    {
                        item.Author = cached;
                        return cached;
                    }
                    return "Workshop Creator";
                }
                return string.IsNullOrWhiteSpace(raw) ? "Workshop Creator" : raw;
            }

            public string BylineRest
            {
                get
                {
                    if (RoaItem != null)
                        return RoaItem.IsSubscribed ? " · subscribed locally" : " · Steam Workshop";
                    if (Archive != null)
                    {
                        return string.IsNullOrWhiteSpace(Archive.Host) ? "" : " · " + Archive.Host;
                    }
                    return string.IsNullOrWhiteSpace(Mod.Version) ? "" : " · version " + Mod.Version;
                }
            }

            public string PageUrl => RoaItem != null
                ? $"https://steamcommunity.com/sharedfiles/filedetails/?id={RoaItem.WorkshopId}"
                : Archive != null
                    ? (Archive.YoutubeUrl ?? "")
                    : (Mod.ProfileUrl ?? "");

            public string BrowseKey => RoaItem != null
                ? "roa:" + RoaItem.WorkshopId
                : Archive != null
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
            public Visibility QueueVisibility => RoaItem == null && !Installed && !Queued ? Visibility.Visible : Visibility.Collapsed;
            public Visibility DequeueVisibility => !Installed && Queued ? Visibility.Visible : Visibility.Collapsed;
            public Visibility UninstallVisibility => Installed ? Visibility.Visible : Visibility.Collapsed;
            public string ShareUrl => Archive != null
                ? (!string.IsNullOrWhiteSpace(Archive.DownloadUrl)
                    ? HostUrlResolver.NormalizeMediaFire(Archive.DownloadUrl!)
                    : PageUrl)
                : PageUrl;

            public Visibility ShareVisibility =>
                string.IsNullOrWhiteSpace(ShareUrl) ? Visibility.Collapsed : Visibility.Visible;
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
                if (filter != "installed")
                {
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
                if (RoaItem != null)
                {
                    _cachedSortDay = RoaItem.TimeUpdated <= 0 ? null : DateTimeOffset.FromUnixTimeSeconds(RoaItem.TimeUpdated).LocalDateTime.Date;
                    return _cachedSortDay;
                }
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
                    if (RoaItem != null)
                        return string.IsNullOrWhiteSpace(RoaItem.PreviewUrl) ? null : RoaItem.PreviewUrl;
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
                    if (RoaItem != null)
                    {
                        var rParts = new List<string> { RoaItem.Subscriptions.ToString("N0") + " subscribers" };
                        if (RoaItem.TimeUpdated > 0)
                            rParts.Add("updated " + DateTimeOffset.FromUnixTimeSeconds(RoaItem.TimeUpdated).LocalDateTime.ToString("MMM d, yyyy"));
                        return string.Join(" · ", rParts);
                    }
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
                    if (RoaItem != null)
                    {
                        var rText = BrowseModFilter.PlainText(RoaItem.Description);
                        _cachedSnippet = rText.Length > 220 ? rText[..220] + "…" : rText;
                        return _cachedSnippet;
                    }
                    if (Archive != null)
                    {
                        var text = Archive.Summary ?? "";
                        _cachedSnippet = text.Length > 220 ? text[..220] + "…" : text;
                        return _cachedSnippet;
                    }
                    var subtitle = BrowseModFilter.PlainText(Mod.Description);
                    var body = BrowseModFilter.PlainText(Mod.FullText);
                    string plain;
                    if (!string.IsNullOrWhiteSpace(subtitle))
                    {
                        plain = !string.IsNullOrWhiteSpace(body) && !body.StartsWith(subtitle, StringComparison.OrdinalIgnoreCase)
                            ? subtitle + " — " + body
                            : subtitle;
                    }
                    else
                    {
                        plain = body;
                    }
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
                    if (RoaItem != null)
                    {
                        var mb = RoaItem.FileSizeBytes > 0 ? $"{RoaItem.FileSizeBytes / (1024.0 * 1024.0):0.##} MB" : "";
                        _cachedFileSummary = $"Workshop ID {RoaItem.WorkshopId}" + (string.IsNullOrEmpty(mb) ? "" : " · " + mb);
                        return _cachedFileSummary;
                    }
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
