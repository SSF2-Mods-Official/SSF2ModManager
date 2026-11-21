using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using SSF2ModManager.Models;
using Button = System.Windows.Controls.Button;
using SSF2ModManager.Services;
using MessageBox = System.Windows.MessageBox;

namespace SSF2ModManager.Views
{
    public partial class DownloadModsPage : System.Windows.Controls.UserControl
    {
        public const int EventsCategory = 49482;
        /// <summary>Reserved on GameBanana; currently empty (no Music/Sounds root mods for SSF2).</summary>
        public const int MusicCategory = 49485;
        public const int CharactersCategory = 16597;
        /// <summary>GameBanana calls stages Maps.</summary>
        public const int StagesCategory = 6672;
        /// <summary>Game files root — engines, announcers, packs that are not Characters/Maps.</summary>
        public const int GeneralModsCategory = 4259;
        /// <summary>No Mod category on GameBanana yet (Tutorials are Tutorial items; Intros has none). Zero uses the game feed.</summary>
        public const int PlaceholderCategory = 0;
        private const int ShowPerLoad = 200;

        private readonly GameBananaApiClient _api = new();
        private readonly List<BrowseRow> _gbRows = new();
        private readonly List<BrowseRow> _archiveRows = new();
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
        /// <summary>Every SSF2 mod. Categories without their own id filter this feed by root category.</summary>
        private readonly CategoryFeed _gameFeed = new("all", "All", "Mod", 0);
        private bool _loading;
        private bool _ready;
        private bool _archiveLoaded;
        private bool _suppressFilter;
        private int _loadGen;

        private readonly string _shell;

        private List<BrowseRow> ActiveRows => IsArchiveSource ? _archiveRows : _gbRows;

        public DownloadModsPage(string shell)
        {
            _shell = shell;
            InitializeComponent();
            CmbCategory.Items.Add("All");
            foreach (var feed in _feeds)
                CmbCategory.Items.Add(feed.Label);
            CmbCategory.SelectedIndex = 0;
            _ready = true;
            Loaded += async (_, _) =>
            {
                if (ActiveRows.Count == 0)
                    await LoadMoreAsync();
            };
            IsVisibleChanged += (_, _) =>
            {
                if (IsVisible && ActiveRows.Count > 0)
                    ApplyFilter();
            };
        }

        private bool IsArchiveSource =>
            CmbSource.SelectedItem is System.Windows.Controls.ComboBoxItem item
            && string.Equals(item.Tag as string, "archive", StringComparison.OrdinalIgnoreCase);

        public void RefreshInstalled()
        {
            if (ActiveRows.Count > 0)
                ApplyFilter();
        }

        private async void Source_Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (!_ready)
                return;
            _loadGen++;
            _loading = false;
            LstMods.ItemsSource = null;
            ChkSemi.Visibility = IsArchiveSource ? Visibility.Collapsed : Visibility.Visible;
            ChkNineB.Visibility = IsArchiveSource ? Visibility.Collapsed : Visibility.Visible;
            BtnMore.Visibility = IsArchiveSource ? Visibility.Collapsed : Visibility.Visible;
            if (IsArchiveSource)
            {
                _suppressFilter = true;
                try
                {
                    if (CmbCategory.SelectedIndex != 0)
                        CmbCategory.SelectedIndex = 0;
                }
                finally { _suppressFilter = false; }
            }
            else
            {
                foreach (var feed in _feeds.Concat(new[] { _gameFeed }))
                {
                    feed.Page = 0;
                    feed.More = true;
                }
                _gbRows.Clear();
            }
            ApplyFilter();
            await LoadMoreAsync();
        }

        private async void Filter_Changed(object sender, RoutedEventArgs e)
        {
            if (!_ready || _suppressFilter)
                return;
            ApplyFilter();
            BtnMore.IsEnabled = !_loading && HasMoreForFilter();
            if (!IsArchiveSource && LstMods.Items.Count == 0 && HasMoreForFilter())
                await LoadMoreAsync();
        }

        private async void BtnMore_Click(object sender, RoutedEventArgs e) => await LoadMoreAsync();

        private void BtnPage_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: BrowseRow row })
                return;
            var url = row.PageUrl;
            if (!string.IsNullOrWhiteSpace(url))
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }

        private async void BtnDownload_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: BrowseRow row })
                return;
            if (Window.GetWindow(this) is not LauncherWindow launcher)
                return;
            try
            {
                if (row.Archive != null)
                {
                    var url = row.Archive.DownloadUrl;
                    if (string.IsNullOrWhiteSpace(url))
                    {
                        MessageBox.Show(row.Name + " has no download link.", "Download Mods",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                    launcher.ReceiveOneClick($"ssf2mm:{url},Mod,0", row.Name, row.Archive.Id);
                    return;
                }
                var files = row.Mod.Files ?? await _api.GetModFilesAsync(row.Mod.Id);
                var file = files.OrderByDescending(f => f.DateAdded).FirstOrDefault();
                if (file == null)
                {
                    MessageBox.Show(row.Name + " has no file to download on GameBanana.", "Download Mods",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                launcher.ReceiveOneClick($"ssf2mm:https://gamebanana.com/mmdl/{file.Id},Mod,{row.Mod.Id}", row.Name);
            }
            catch (Exception ex)
            {
                DebugLogger.Error("Download Mods file lookup failed", ex);
                MessageBox.Show("Could not start download for " + row.Name + ".\n\n" + ex.Message, "Download Mods",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>Reads pages until <see cref="ShowPerLoad"/> more mods are shown or the feeds end.</summary>
        private async Task LoadMoreAsync()
        {
            if (_loading)
                return;
            var gen = _loadGen;
            _loading = true;
            BtnMore.IsEnabled = false;
            if (ActiveRows.Count == 0)
                TxtLoading.Visibility = Visibility.Visible;
            try
            {
                if (IsArchiveSource)
                {
                    await LoadArchiveAsync(gen);
                    return;
                }
                var target = ShownCount() + ShowPerLoad;
                var pages = 0;
                while (gen == _loadGen && !IsArchiveSource && ShownCount() < target && HasMoreForFilter())
                {
                    var added = new List<BrowseRow>();
                    foreach (var feed in FeedsForFilter())
                    {
                        if (feed.More)
                            added.AddRange(await PullAsync(feed));
                    }
                    if (gen != _loadGen || IsArchiveSource)
                        return;
                    pages++;
                    TxtStatus.Text = $"Loading… {ShownCount()} mod(s) so far, checking {added.Count} more";
                    await LoadDetailsAsync(added);
                    if (gen != _loadGen || IsArchiveSource)
                        return;
                    ApplyFilter();
                }
                if (gen == _loadGen)
                    DebugLogger.Log($"[browse] load pages={pages} shown={ShownCount()} more={(HasMoreForFilter() ? 1 : 0)}");
            }
            catch (Exception ex)
            {
                if (gen == _loadGen)
                    TxtStatus.Text = "Could not load mods: " + ex.Message;
            }
            finally
            {
                if (gen == _loadGen)
                {
                    _loading = false;
                    TxtLoading.Visibility = Visibility.Collapsed;
                    BtnMore.IsEnabled = !IsArchiveSource && HasMoreForFilter();
                }
            }
        }

        private async Task LoadArchiveAsync(int gen)
        {
            if (_archiveLoaded && _archiveRows.Count > 0)
            {
                if (gen == _loadGen)
                    ApplyFilter();
                return;
            }
            TxtStatus.Text = "Loading YouTube Archive…";
            var sync = await ArchiveModsSyncService.SyncAsync();
            if (gen != _loadGen)
                return;
            if (!sync.Success && !string.IsNullOrWhiteSpace(sync.ErrorMessage))
                DebugLogger.Log("[archive] sync soft-fail " + sync.ErrorMessage);
            _archiveRows.Clear();
            foreach (var entry in ArchiveModsCatalog.Installable())
            {
                var kind = (entry.ModType ?? "").Trim().ToLowerInvariant();
                var label = kind switch
                {
                    "stage" => "Stage",
                    "pack" => "Pack",
                    _ => "Character"
                };
                _archiveRows.Add(new BrowseRow
                {
                    Archive = entry,
                    Kind = kind,
                    CategoryName = label,
                    CategoryLabel = label,
                    Checked = true
                });
            }
            _archiveLoaded = true;
            if (gen != _loadGen)
                return;
            ApplyFilter();
            DebugLogger.Log($"[browse] archive rows={_archiveRows.Count}");
            if (_archiveRows.Count == 0)
                TxtStatus.Text = "No YouTube Archive mods found (local index empty).";
        }

        private int ShownCount() =>
            ActiveRows.Count(r => r.Visible(SelectedFilter(), "", ChkNineB.IsChecked == true, ChkSemi.IsChecked == true));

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
                var existing = _gbRows.FirstOrDefault(r => r.Mod.Id == mod.Id);
                if (existing != null)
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
                added.Add(row);
            }
            return added;
        }

        /// <summary>The list feed has no description; the 9B check and the card text need it.</summary>
        private async Task LoadDetailsAsync(List<BrowseRow> rows)
        {
            var failed = 0;
            await Task.WhenAll(rows.Select(async row =>
            {
                await _detailGate.WaitAsync();
                try
                {
                    var details = await _api.GetModDetailsAsync(row.Mod.Id);
                    if (details == null)
                        return;
                    row.Mod.FullText = details.FullText;
                    row.Mod.Downloads = details.Downloads;
                    row.Mod.Files = details.Files;
                    row.Refresh();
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
            DebugLogger.Log($"[browse] details mods={rows.Count} failed={failed}");
        }

        private void ApplyFilter()
        {
            var filter = SelectedFilter();
            var q = (TxtSearch.Text ?? "").Trim();
            var showNineB = ChkNineB.IsChecked == true;
            var showSemi = ChkSemi.IsChecked == true;
            var rows = ActiveRows;
            var shown = rows.Where(r => r.Visible(filter, q, showNineB, showSemi)).ToList();
            if (IsArchiveSource)
            {
                var installed = ArchiveInstalls.InstalledIds(_shell);
                foreach (var row in _archiveRows)
                    row.Installed = row.Archive != null && installed.Contains(row.Archive.Id);
                LstMods.ItemsSource = shown;
                TxtStatus.Text = shown.Count + " YouTube Archive mod(s)";
                DebugLogger.Log($"[browse] archive shown={shown.Count} rows={_archiveRows.Count}");
                return;
            }
            var hidden = _gbRows.Count(r => r.Visible(filter, q, true, true) && BrowseModFilter.IsUnsupported(r.Mod));
            var hiddenSemi = _gbRows.Count(r => r.Checked && BrowseModFilter.IsSemiSupported(r.Mod) && !showSemi);
            var gbInstalled = GameBananaInstalls.InstalledModIds(_shell);
            foreach (var row in _gbRows)
                row.Installed = gbInstalled.Contains(row.Mod.Id);
            LstMods.ItemsSource = shown;
            TxtStatus.Text = shown.Count + " mod(s)"
                + (hidden > 0 ? $", {hidden} unsupported mod(s) hidden" : "")
                + (hiddenSemi > 0 ? $", {hiddenSemi} semi-supported mod(s) hidden" : "")
                + (HasMoreForFilter() ? "" : " — end of the list");
            DebugLogger.Log($"[browse] shown={shown.Count} hiddenUnsupported={hidden} rows={_gbRows.Count}");
        }

        /// <summary>All reads the game feed plus every category with its own id; a category without one reads the game feed.</summary>
        private IEnumerable<CategoryFeed> FeedsForFilter()
        {
            var filter = SelectedFilter();
            if (filter == "all")
                return new[] { _gameFeed }.Concat(_feeds.Where(f => f.CategoryId > 0));
            var feed = FeedFor(filter);
            return new[] { feed != null && feed.CategoryId > 0 ? feed : _gameFeed };
        }

        private string SelectedFilter()
        {
            var text = CmbCategory.SelectedItem as string ?? "All";
            var feed = _feeds.FirstOrDefault(f => f.Label.Equals(text, StringComparison.OrdinalIgnoreCase));
            return feed?.Kind ?? "all";
        }

        private CategoryFeed? FeedFor(string kind) => _feeds.FirstOrDefault(f => f.Kind == kind);

        private bool HasMoreForFilter() => !IsArchiveSource && FeedsForFilter().Any(f => f.More);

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

            public string PageUrl => Archive != null
                ? (Archive.YoutubeUrl ?? "")
                : (Mod.ProfileUrl ?? "");

            private bool _installed;
            /// <summary>Recorded in the loaded build's installs json and its items still exist.</summary>
            public bool Installed
            {
                get => _installed;
                set
                {
                    if (_installed == value) return;
                    _installed = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(InstalledVisibility)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DownloadVisibility)));
                }
            }
            public Visibility InstalledVisibility => Installed ? Visibility.Visible : Visibility.Collapsed;
            public Visibility DownloadVisibility => Installed ? Visibility.Collapsed : Visibility.Visible;
            /// <summary>Details loaded or failed; until then the description has not been checked for 9B.</summary>
            public bool Checked { get; set; }
            public bool NineB => Archive == null && BrowseModFilter.MentionsNineB(Mod);

            public bool Visible(string filter, string query, bool showNineB, bool showSemi)
            {
                if (!Checked) return false;
                if (filter is "event" or "music" or "tutorial" or "intro" or "mod")
                {
                    if (Archive != null) return false;
                }
                // Packs are multi character/stage zips — show under All, Pack, Characters, and Stages.
                var packOk = Kind == "pack" && filter is "all" or "character" or "stage" or "pack";
                if (!(filter == "all" || Kind == filter || packOk))
                    return false;
                if (query.Length > 0
                    && !Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                    && !Byline.Contains(query, StringComparison.OrdinalIgnoreCase))
                    return false;
                if (Archive != null)
                    return true;
                return (showNineB || !BrowseModFilter.IsUnsupported(Mod))
                    && (showSemi || !BrowseModFilter.IsSemiSupported(Mod));
            }

            /// <summary>GameBanana preview, or YouTube hqdefault for every archive row (character and stage).</summary>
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

            /// <summary>Cached thumbnail. OnDemand so YouTube CDN fetch is not sync on the UI thread.</summary>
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
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.UriSource = new Uri(url, UriKind.Absolute);
                        bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                        bmp.CacheOption = BitmapCacheOption.OnDemand;
                        bmp.DecodePixelWidth = 176;
                        bmp.EndInit();
                        _previewImage = bmp;
                        return _previewImage;
                    }
                    catch
                    {
                        return null;
                    }
                }
            }

            public string Byline
            {
                get
                {
                    if (Archive != null)
                    {
                        var parts = new List<string> { CategoryLabel };
                        if (!string.IsNullOrWhiteSpace(Archive.Creator))
                            parts.Add("by " + Archive.Creator);
                        if (!string.IsNullOrWhiteSpace(Archive.Host))
                            parts.Add(Archive.Host);
                        return string.Join(" · ", parts);
                    }
                    var gb = new List<string> { CategoryLabel };
                    if (!string.IsNullOrWhiteSpace(Mod.Submitter?.Name))
                        gb.Add("by " + Mod.Submitter!.Name);
                    if (!string.IsNullOrWhiteSpace(Mod.Version))
                        gb.Add("version " + Mod.Version);
                    return string.Join(" · ", gb);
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

            public string Snippet
            {
                get
                {
                    if (Archive != null)
                    {
                        var text = Archive.Summary ?? "";
                        return text.Length > 220 ? text[..220] + "…" : text;
                    }
                    var plain = BrowseModFilter.PlainText(Mod.FullText);
                    return plain.Length > 220 ? plain[..220] + "…" : plain;
                }
            }

            public string FileSummary
            {
                get
                {
                    if (Archive != null)
                        return string.IsNullOrWhiteSpace(Archive.DownloadUrl) ? "" : Archive.Host + " · " + Archive.DownloadUrl;
                    var file = Mod.Files?.OrderByDescending(f => f.DateAdded).FirstOrDefault();
                    return file == null ? "" : file.FileName + " · " + file.FileSizeFormatted;
                }
            }

            public void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));

            private static string Count(int n) =>
                n >= 1_000_000 ? (n / 1_000_000.0).ToString("0.#") + "M"
                : n >= 1_000 ? (n / 1_000.0).ToString("0.#") + "k"
                : n.ToString();
        }
    }
}
