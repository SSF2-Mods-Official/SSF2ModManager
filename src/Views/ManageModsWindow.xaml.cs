using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SSF2ModManager.Services;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using ComboBox = System.Windows.Controls.ComboBox;
using Image = System.Windows.Controls.Image;
using MessageBox = System.Windows.MessageBox;
using Orientation = System.Windows.Controls.Orientation;
using TextBox = System.Windows.Controls.TextBox;

namespace SSF2ModManager.Views
{
    public partial class ManageModsWindow : Window
    {
        private readonly string _shellRoot;
        private readonly Dictionary<string, WeakReference<Image>> _previewSlots = new(StringComparer.OrdinalIgnoreCase);
        private List<(string Section, List<ExpansionModEntry> Mods)>? _cachedSections;
        private List<string>? _cachedStageOptions;
        private List<ManageCharacterList.AltParentChoice>? _cachedParentChoices;
        private int _loadGen;
        private bool _isClosed;
        private readonly HashSet<string> _previewQueued = new(StringComparer.OrdinalIgnoreCase);
        private CancellationTokenSource? _previewCts;
        private string? _section;
        private string _searchText = "";
        private string _typeFilter = "All types";
        private string _sortMode = "A-Z";

        public event Action? SectionChanged;

        public ManageModsWindow(string shellRoot)
        {
            _shellRoot = shellRoot;
            InitializeComponent();
            Closed += (_, _) =>
            {
                _isClosed = true;
                try { _previewCts?.Cancel(); } catch { /* ignore */ }
                _previewCts?.Dispose();
                _previewCts = null;
            };
            Reload();
        }

        public void ResetAndReload(bool forceRefresh = false)
        {
            _section = null;
            _searchText = "";
            _typeFilter = "All types";
            _sortMode = "A-Z";
            ReloadAsync(forceRefresh || _cachedSections == null);
        }

        public void OpenSection(string section)
        {
            _section = string.IsNullOrWhiteSpace(section)
                       || section.Equals("home", StringComparison.OrdinalIgnoreCase)
                ? null
                : section;
            _searchText = "";
            _typeFilter = "All types";
            _sortMode = "A-Z";
            Reload();
        }

        public IReadOnlyList<(string Id, string Label)> GetTrail()
        {
            var trail = new List<(string Id, string Label)> { ("home", "Manage Mods") };
            if (!string.IsNullOrEmpty(_section))
                trail.Add((_section, _section));
            return trail;
        }

        private void Reload() => ReloadAsync(true);

        private async void ReloadAsync(bool forceRefresh)
        {
            var gen = ++_loadGen;
            try
            {
                try { _previewCts?.Cancel(); } catch { /* ignore */ }
                _previewCts?.Dispose();
                _previewCts = new CancellationTokenSource();
                _previewSlots.Clear();
                _previewQueued.Clear();
                SectionsHost.Children.Clear();
                ModList.ItemsSource = null;
                ModList.Visibility = Visibility.Collapsed;
                Grid.SetRowSpan(HomeScroll, 2);

                List<(string Section, List<ExpansionModEntry> Mods)> sections;
                if (!forceRefresh && _cachedSections != null)
                {
                    sections = _cachedSections;
                }
                else
                {
                    List<string>? stageOptions = null;
                    List<ManageCharacterList.AltParentChoice>? parentChoices = null;
                    var root = _shellRoot;
                    sections = await Task.Run(() =>
                    {
                        var loaded = ExpansionModsService.Load(root);
                        try { stageOptions = ShellConfigureLaunchService.ListStages(root).ToList(); } catch { /* ignore */ }
                        var chars = loaded.FirstOrDefault(s =>
                            s.Section.Equals("character", StringComparison.OrdinalIgnoreCase)).Mods;
                        if (chars != null)
                        {
                            try { parentChoices = ManageCharacterList.ParentChoices(root, chars, ""); } catch { /* ignore */ }
                        }
                        return loaded;
                    });
                    if (_isClosed || gen != _loadGen)
                        return;
                    _cachedSections = sections;
                    _cachedStageOptions = stageOptions;
                    _cachedParentChoices = parentChoices;
                }

                RenderSections(sections);
            }
            catch (Exception ex)
            {
                if (!_isClosed && gen == _loadGen)
                    TxtStatus.Text = "Failed to load mods: " + ex.Message;
            }
            finally
            {
                if (!_isClosed && gen == _loadGen)
                    SectionChanged?.Invoke();
            }
        }

        private void RenderSections(List<(string Section, List<ExpansionModEntry> Mods)> sections)
        {
            if (sections.Count == 0)
            {
                TxtStatus.Text = "No packs under expansions.";
                return;
            }

            if (string.IsNullOrEmpty(_section) || sections.All(s => s.Section != _section))
            {
                var actions = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 4) };
                AddLaunchTile(actions, "Open character select editor", ShellDirectLaunchService.ScreenCssEdit);
                AddLaunchTile(actions, "Open stage select editor", ShellDirectLaunchService.ScreenSssEdit);
                AddLaunchTile(actions, "Costume gallery", ShellDirectLaunchService.ScreenVaultCostumes,
                    new Dictionary<string, object?> { ["vaultAction"] = "manage" });
                AddLaunchTile(actions, "Open my jukebox", ShellDirectLaunchService.ScreenJukebox);
                SectionsHost.Children.Add(actions);
                var settings = new SettingsService();
                var chooseKeep = new CheckBox
                {
                    Content = "Choose what mods to keep",
                    IsChecked = settings.GetChooseWhatModsToKeep(),
                    Margin = new Thickness(4, 8, 4, 12),
                    ToolTip = "After import, show the full keep/uncheck list. Off = only name packs that still need a display name."
                };
                chooseKeep.Checked += (_, _) => settings.SetChooseWhatModsToKeep(true);
                chooseKeep.Unchecked += (_, _) => settings.SetChooseWhatModsToKeep(false);
                SectionsHost.Children.Add(chooseKeep);
                var tiles = new UniformGrid { Columns = 4 };
                foreach (var (section, mods) in sections)
                {
                    var captured = section;
                    var button = new Button
                    {
                        Margin = new Thickness(2),
                        Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x6B, 0x2D, 0x8B)),
                        Foreground = System.Windows.Media.Brushes.White,
                        MinHeight = 48,
                        Cursor = System.Windows.Input.Cursors.Hand,
                        Content = new TextBlock
                        {
                            Text = section + "\n" + mods.Count,
                            FontSize = 14,
                            FontWeight = FontWeights.Normal,
                            TextAlignment = TextAlignment.Center,
                            HorizontalAlignment = System.Windows.HorizontalAlignment.Center
                        }
                    };
                    var fill = new FrameworkElementFactory(typeof(Border));
                    fill.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
                    fill.SetValue(Border.PaddingProperty, new Thickness(4, 2, 4, 2));
                    fill.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background")
                    {
                        RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)
                    });
                    var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
                    presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
                    presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
                    fill.AppendChild(presenter);
                    button.Template = new ControlTemplate(typeof(Button)) { VisualTree = fill };
                    button.Click += (_, _) =>
                    {
                        _section = captured;
                        _searchText = "";
                        _typeFilter = "All types";
                        _sortMode = "A-Z";
                        ReloadAsync(false);
                    };
                    tiles.Children.Add(button);
                }
                SectionsHost.Children.Add(tiles);
                TxtStatus.Text = "";
                return;
            }

            var back = new Button
            {
                Content = "Back",
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                Padding = new Thickness(12, 6, 12, 6),
                Margin = new Thickness(0, 0, 8, 0),
                Style = (Style)FindResource("ModernButton")
            };
            back.Click += (_, _) =>
            {
                _section = null;
                _searchText = "";
                _typeFilter = "All types";
                _sortMode = "A-Z";
                ReloadAsync(false);
            };

            List<ExpansionModEntry>? rows = null;
            foreach (var (section, mods) in sections)
            {
                if (section == _section)
                    rows = mods;
            }
            if (rows == null || rows.Count == 0)
            {
                back.Margin = new Thickness(0, 0, 0, 12);
                SectionsHost.Children.Add(back);
                ModList.ItemsSource = null;
                ModList.Visibility = Visibility.Collapsed;
                Grid.SetRowSpan(HomeScroll, 2);
                if (rows != null)
                {
                    var empty = new TextBlock { Text = "Nothing here yet.", Margin = new Thickness(0, 0, 0, 8) };
                    empty.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
                    SectionsHost.Children.Add(empty);
                }
                return;
            }

            var isSearchableSection = _section.Equals("Characters", StringComparison.OrdinalIgnoreCase)
                || _section.Equals("Stages", StringComparison.OrdinalIgnoreCase);

            List<ExpansionModEntry> shown;
            if (isSearchableSection)
            {
                var toolbar = new Grid { Margin = new Thickness(0, 0, 0, 10) };
                toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                Grid.SetColumn(back, 0);
                toolbar.Children.Add(back);

                var btnCopyAllCredits = new Button
                {
                    Content = "Copy Credits",
                    Padding = new Thickness(10, 5, 10, 5),
                    Margin = new Thickness(8, 0, 0, 0),
                    ToolTip = "Copy a formatted credits list of enabled mods in this section for YouTube / modpacks"
                };
                if (TryFindResource("ModernButton") is Style copyStyle)
                    btnCopyAllCredits.Style = copyStyle;
                btnCopyAllCredits.Click += (_, _) => CopySectionCredits(rows.Where(m => m.Enabled).ToList());
                Grid.SetColumn(btnCopyAllCredits, 5);
                toolbar.Children.Add(btnCopyAllCredits);

                var searchBox = new TextBox
                {
                    Text = _searchText,
                    MinWidth = 180,
                    Margin = new Thickness(0, 0, 8, 0),
                    Padding = new Thickness(8, 5, 8, 5),
                    VerticalContentAlignment = VerticalAlignment.Center,
                    ToolTip = "Search by name or creator"
                };
                var placeholder = new TextBlock
                {
                    Text = "Search by name or creator...",
                    IsHitTestVisible = false,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(10, 0, 12, 0),
                    FontSize = 12,
                    Visibility = string.IsNullOrEmpty(_searchText) ? Visibility.Visible : Visibility.Collapsed
                };
                placeholder.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
                var searchWrap = new Grid();
                searchWrap.Children.Add(searchBox);
                searchWrap.Children.Add(placeholder);
                Grid.SetColumn(searchWrap, 1);
                toolbar.Children.Add(searchWrap);

                var typeOptions = ManageModsFilter.TypeOptionsFor(_section);
                if (!typeOptions.Contains(_typeFilter, StringComparer.OrdinalIgnoreCase))
                    _typeFilter = "All types";
                var cmbType = new ComboBox
                {
                    ItemsSource = typeOptions,
                    SelectedItem = typeOptions.FirstOrDefault(t => t.Equals(_typeFilter, StringComparison.OrdinalIgnoreCase)) ?? "All types",
                    MinWidth = 135,
                    Margin = new Thickness(0, 0, 8, 0),
                    ToolTip = "Filter by type"
                };
                Grid.SetColumn(cmbType, 2);
                toolbar.Children.Add(cmbType);

                var cmbSort = new ComboBox
                {
                    ItemsSource = ManageModsFilter.SortOptions,
                    SelectedItem = ManageModsFilter.SortOptions.FirstOrDefault(s => s.Equals(_sortMode, StringComparison.OrdinalIgnoreCase)) ?? "A-Z",
                    MinWidth = 96,
                    Margin = new Thickness(0, 0, 8, 0),
                    ToolTip = "Sort order"
                };
                Grid.SetColumn(cmbSort, 3);
                toolbar.Children.Add(cmbSort);

                var countLabel = new TextBlock
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    FontSize = 12
                };
                countLabel.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
                Grid.SetColumn(countLabel, 4);
                toolbar.Children.Add(countLabel);

                SectionsHost.Children.Add(toolbar);

                shown = ManageModsFilter.FilterAndSort(rows, _section, _searchText, _typeFilter, _sortMode);
                countLabel.Text = shown.Count == rows.Count ? $"{rows.Count}" : $"{shown.Count} / {rows.Count}";

                void RefreshFiltered()
                {
                    shown = ManageModsFilter.FilterAndSort(rows, _section, _searchText, _typeFilter, _sortMode);
                    countLabel.Text = shown.Count == rows.Count ? $"{rows.Count}" : $"{shown.Count} / {rows.Count}";
                    ModList.ItemsSource = shown;
                }

                searchBox.TextChanged += (_, _) =>
                {
                    _searchText = searchBox.Text ?? "";
                    placeholder.Visibility = string.IsNullOrEmpty(_searchText) ? Visibility.Visible : Visibility.Collapsed;
                    RefreshFiltered();
                };
                cmbType.SelectionChanged += (_, _) =>
                {
                    _typeFilter = cmbType.SelectedItem as string ?? "All types";
                    RefreshFiltered();
                };
                cmbSort.SelectionChanged += (_, _) =>
                {
                    _sortMode = cmbSort.SelectedItem as string ?? "A-Z";
                    RefreshFiltered();
                };
            }
            else
            {
                back.Margin = new Thickness(0, 0, 0, 12);
                SectionsHost.Children.Add(back);
                shown = rows;
            }

            Grid.SetRowSpan(HomeScroll, 1);
            ModList.CardFactory = item =>
            {
                var mod = (ExpansionModEntry)item;
                if (mod.Section.Equals("character", StringComparison.OrdinalIgnoreCase)
                    && CharacterSelectPreviewService.NeedsExport(mod.FolderPath))
                    QueuePreview(mod.FolderPath);
                return BuildCard(mod, shown);
            };
            ModList.ItemsSource = shown;
            ModList.Visibility = Visibility.Visible;
        }

        private void QueuePreview(string folder)
        {
            if (_previewQueued.Contains(folder))
                return;
            _previewQueued.Add(folder);
            _previewCts ??= new CancellationTokenSource();
            var token = _previewCts.Token;
            var batch = new List<string> { folder };
            _ = CharacterSelectPreviewService.WarmPreviewsAsync(
                batch,
                onReady: (path, preview) =>
                {
                    if (token.IsCancellationRequested)
                        return;
                    Dispatcher.BeginInvoke(() => ApplyPreview(path, preview));
                },
                progress: null,
                cancellationToken: token);
        }

        private void StartPreviewBuild(List<string> needPreview)
        {
            if (needPreview.Count == 0)
            {
                TxtStatus.Text = "Enable or disable takes effect the next time SSF2 starts.";
                return;
            }

            TxtStatus.Text = $"Building {needPreview.Count} character preview(s) in the background…";
            var cts = _previewCts;
            if (cts == null)
                return;
            var token = cts.Token;
            var progress = new Progress<string>(msg =>
            {
                if (!token.IsCancellationRequested)
                    TxtStatus.Text = msg;
            });
            var folders = needPreview.ToList();
            _ = Task.Run(async () =>
            {
                try
                {
                    await CharacterSelectPreviewService.WarmPreviewsAsync(
                        folders,
                        onReady: (folder, path) =>
                        {
                            Dispatcher.BeginInvoke(() => ApplyPreview(folder, path));
                        },
                        progress: progress,
                        cancellationToken: token);
                    if (!token.IsCancellationRequested)
                    {
                        await Dispatcher.InvokeAsync(() =>
                        {
                            TxtStatus.Text = "Enable or disable takes effect the next time SSF2 starts.";
                        });
                    }
                }
                catch (OperationCanceledException) { /* closed */ }
                catch (Exception ex)
                {
                    await Dispatcher.InvokeAsync(() =>
                    {
                        TxtStatus.Text = "Preview build issue: " + ex.Message;
                    });
                }
            }, token);
        }

        private void ApplyPreview(string folder, string path)
        {
            if (!_previewSlots.TryGetValue(folder, out var weak)
                || !weak.TryGetTarget(out _))
                return;
            var token = _previewCts?.Token ?? CancellationToken.None;
            _ = Task.Run(() =>
            {
                try
                {
                    if (token.IsCancellationRequested || !File.Exists(path))
                        return;
                    var bmp = BitmapImageCache.GetFile(path, decodePixelWidth: 88);
                    if (bmp == null || token.IsCancellationRequested)
                        return;
                    Dispatcher.BeginInvoke(() =>
                    {
                        if (!token.IsCancellationRequested && weak.TryGetTarget(out var target))
                        {
                            target.Source = bmp;
                            target.Visibility = Visibility.Visible;
                        }
                    });
                }
                catch { /* ignore bad png */ }
            });
        }

        private void AddLaunchTile(UniformGrid host, string label, string screen, IDictionary<string, object?>? extra = null)
        {
            var button = new Button
            {
                Margin = new Thickness(2),
                MinHeight = 40,
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x6B, 0x2D, 0x8B)),
                Foreground = System.Windows.Media.Brushes.White,
                Cursor = System.Windows.Input.Cursors.Hand,
                Content = new TextBlock
                {
                    Text = label,
                    TextWrapping = TextWrapping.Wrap,
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center
                },
                Tag = label
            };
            var fill = new FrameworkElementFactory(typeof(Border));
            fill.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            fill.SetValue(Border.PaddingProperty, new Thickness(4, 2, 4, 2));
            fill.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background")
            {
                RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)
            });
            var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
            presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            fill.AppendChild(presenter);
            button.Template = new ControlTemplate(typeof(Button)) { VisualTree = fill };
            button.Click += (_, _) =>
            {
                try
                {
                    ShellDirectLaunchService.Launch(_shellRoot, screen, extra);
                }
                catch (Exception ex)
                {
                    ShowOwnedMessageBox(ex.Message, label, MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };
            host.Children.Add(button);
        }

        private static void SelectAltParent(ComboBox parents, string? parentId)
        {
            if (string.IsNullOrWhiteSpace(parentId) || parents.ItemsSource is not IEnumerable<ManageCharacterList.AltParentChoice> choices)
                return;
            parents.SelectedItem = choices.FirstOrDefault(c =>
                string.Equals(c.Id, parentId, StringComparison.OrdinalIgnoreCase));
        }

        private Border BuildCard(ExpansionModEntry mod, IReadOnlyList<ExpansionModEntry> sectionRows)
        {
            var essentials = mod.Section.Equals("essentials", StringComparison.OrdinalIgnoreCase);
            var isCharacter = mod.Section.Equals("character", StringComparison.OrdinalIgnoreCase);
            var isStage = mod.Section.Equals("stages", StringComparison.OrdinalIgnoreCase);
            var isBuddy = mod.Section.Equals("buddies", StringComparison.OrdinalIgnoreCase);
            var grid = new Grid { Margin = new Thickness(10, 6, 10, 6) };
            var col = 0;
            if (!essentials)
            {
                var chipW = isStage ? 72 : (isCharacter ? 56 : (isBuddy ? 48 : 32));
                var chipH = isStage ? 46 : chipW;
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(chipW + 8) });
                var img = new Image
                {
                    Width = chipW,
                    Height = chipH,
                    Stretch = Stretch.UniformToFill,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var previewHost = new Border
                {
                    Width = chipW,
                    Height = chipH,
                    ClipToBounds = true,
                    Child = img,
                    VerticalAlignment = VerticalAlignment.Center,
                    CornerRadius = new CornerRadius(4)
                };
                previewHost.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
                Grid.SetColumn(previewHost, 0);
                grid.Children.Add(previewHost);
                var weakImg = new WeakReference<Image>(img);
                if (isCharacter)
                {
                    _previewSlots[mod.FolderPath] = weakImg;
                    InlineCssIconAdjuster.Attach(previewHost, img, _shellRoot, mod.FolderPath,
                        onStatus: msg => TxtStatus.Text = msg);
                }
                var decodeWidth = chipW * 2;
                var token = _previewCts?.Token ?? CancellationToken.None;
                var modFolder = mod.FolderPath;
                var directPreviewPath = mod.PreviewPath;
                _ = Task.Run(() =>
                {
                    try
                    {
                        if (token.IsCancellationRequested)
                            return;
                        var previewPath = isCharacter
                            ? CharacterSelectPreviewService.TryGetCachedPreview(modFolder)
                            : directPreviewPath;
                        if (string.IsNullOrWhiteSpace(previewPath) || !File.Exists(previewPath))
                            return;
                        var bmp = BitmapImageCache.GetFile(previewPath, decodePixelWidth: decodeWidth);
                        if (bmp == null || token.IsCancellationRequested)
                            return;
                        Dispatcher.BeginInvoke(() =>
                        {
                            if (!token.IsCancellationRequested && weakImg.TryGetTarget(out var target))
                                target.Source = bmp;
                        });
                    }
                    catch { /* ignore */ }
                });
                col = 1;
            }
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var textCol = new StackPanel
            {
                Orientation = Orientation.Vertical,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            Grid.SetColumn(textCol, col);
            var nameBlock = new TextBlock
            {
                Text = mod.Name,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            nameBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
            textCol.Children.Add(nameBlock);

            if (!string.IsNullOrWhiteSpace(mod.Creator))
            {
                var targetUrl = !string.IsNullOrWhiteSpace(mod.CreatorUrl) ? mod.CreatorUrl : mod.PageUrl;
                var creatorLine = new TextBlock
                {
                    FontSize = 12,
                    Margin = new Thickness(0, 1, 0, 0),
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                creatorLine.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
                creatorLine.Inlines.Add(new System.Windows.Documents.Run("Creator: "));
                if (!string.IsNullOrWhiteSpace(targetUrl))
                {
                    var link = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(mod.Creator))
                    {
                        ToolTip = "Open creator / mod page: " + targetUrl
                    };
                    link.SetResourceReference(System.Windows.Documents.Hyperlink.ForegroundProperty, "AccentBrush");
                    link.Click += (_, _) =>
                    {
                        try
                        {
                            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(targetUrl) { UseShellExecute = true });
                        }
                        catch { }
                    };
                    creatorLine.Inlines.Add(link);
                }
                else
                {
                    creatorLine.Inlines.Add(new System.Windows.Documents.Run(mod.Creator));
                }
                if (!string.IsNullOrWhiteSpace(mod.PortedFrom))
                {
                    var srcLabel = PortedContentService.NormalizeSource(mod.PortedFrom) switch
                    {
                        "roa_workshop" => " · RoA Workshop",
                        "crusade" => " · SSB Crusade",
                        _ => $" · {mod.PortedFrom}"
                    };
                    creatorLine.Inlines.Add(new System.Windows.Documents.Run(srcLabel));
                }
                textCol.Children.Add(creatorLine);
            }
            var blurb = mod.Description ?? "";
            if (mod.FolderName.Equals("music_player", StringComparison.OrdinalIgnoreCase))
                blurb = blurb.Replace("PS3-style ", "", StringComparison.OrdinalIgnoreCase);
            if (!essentials && !string.IsNullOrWhiteSpace(blurb))
            {
                var description = new TextBlock
                {
                    Text = blurb,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    FontSize = 11,
                    Margin = new Thickness(0, 2, 0, 0),
                    MaxHeight = 32,
                    TextWrapping = TextWrapping.Wrap
                };
                description.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
                textCol.Children.Add(description);
            }
            if (mod.Settings.Count > 0)
            {
                var settingsRow = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(0, 4, 0, 0)
                };
                foreach (var setting in mod.Settings)
                    settingsRow.Children.Add(BuildSetting(mod, setting));
                textCol.Children.Add(settingsRow);
            }
            grid.Children.Add(textCol);

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(buttons, col + 1);
            if (!string.IsNullOrWhiteSpace(mod.PageUrl))
            {
                var page = new Button
                {
                    Content = "Page",
                    Padding = new Thickness(10, 4, 10, 4),
                    Margin = new Thickness(4, 0, 0, 0),
                    Style = (Style)FindResource("ModernButton"),
                    ToolTip = mod.PageUrl
                };
                page.Click += (_, _) => OpenPage(mod.PageUrl!);
                buttons.Children.Add(page);
                var share = new Button
                {
                    Content = "Share",
                    Padding = new Thickness(10, 4, 10, 4),
                    Margin = new Thickness(4, 0, 0, 0),
                    Style = (Style)FindResource("ModernButton")
                };
                share.Click += (_, _) => SharePage(mod);
                buttons.Children.Add(share);
            }
            if (mod.HasCredits)
            {
                var credits = new Button
                {
                    Content = "Credits",
                    Padding = new Thickness(10, 4, 10, 4),
                    Margin = new Thickness(4, 0, 0, 0),
                    Style = (Style)FindResource("ModernButton"),
                    ToolTip = "Copy credits for GameBanana / YouTube"
                };
                credits.Click += (_, _) => ShowCredits(mod);
                buttons.Children.Add(credits);
            }
            if (mod.CanToggleEnabled)
            {
                var enabled = new CheckBox
                {
                    Content = "Enabled",
                    IsChecked = mod.Enabled,
                    Margin = new Thickness(8, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                enabled.Checked += (_, _) => SetEnabled(mod, true);
                enabled.Unchecked += (_, _) => SetEnabled(mod, false);
                buttons.Children.Add(enabled);
            }
            if (isCharacter)
            {
                var open = new Button
                {
                    Content = "Open folder",
                    Padding = new Thickness(10, 4, 10, 4),
                    Margin = new Thickness(8, 0, 0, 0),
                    Style = (Style)FindResource("ModernButton")
                };
                open.Click += (_, _) =>
                {
                    try { ManageCharacterList.OpenFolder(mod.FolderPath); }
                    catch (Exception ex)
                    {
                        ShowOwnedMessageBox(ex.Message, "Open folder", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                };
                buttons.Children.Add(open);

                var parents = new ComboBox
                {
                    Width = 140,
                    Margin = new Thickness(8, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    DisplayMemberPath = "Name",
                    ItemsSource = null,
                    Visibility = string.IsNullOrWhiteSpace(mod.AltOf) ? Visibility.Collapsed : Visibility.Visible
                };
                parents.DropDownOpened += (_, _) =>
                {
                    if (parents.ItemsSource == null)
                        parents.ItemsSource = GetAltParentChoices(mod, sectionRows);
                    SelectAltParent(parents, mod.AltOf);
                };
                if (!string.IsNullOrWhiteSpace(mod.AltOf))
                {
                    parents.ItemsSource = GetAltParentChoices(mod, sectionRows);
                    SelectAltParent(parents, mod.AltOf);
                }
                var hasEchoes = ManageCharacterList.HasEchoes(sectionRows, mod);
                var isEcho = !string.IsNullOrWhiteSpace(mod.AltOf);
                var alt = new CheckBox
                {
                    Content = "Echo",
                    IsChecked = isEcho,
                    IsEnabled = isEcho || !hasEchoes,
                    ToolTip = (!isEcho && hasEchoes)
                        ? "Characters that already have Echoes cannot become an Echo."
                        : "Stack this character as an Echo under another fighter.",
                    Margin = new Thickness(8, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                alt.Checked += (_, _) => parents.Visibility = Visibility.Visible;
                alt.Unchecked += (_, _) =>
                {
                    try
                    {
                        CharacterAltsService.ClearAlt(_shellRoot, mod.FolderPath);
                        Reload();
                    }
                    catch (Exception ex)
                    {
                        ShowOwnedMessageBox(ex.Message, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                };
                parents.SelectionChanged += (_, _) =>
                {
                    if (parents.SelectedItem is not ManageCharacterList.AltParentChoice parent
                        || string.IsNullOrWhiteSpace(parent.Id))
                        return;
                    if (string.Equals(parent.Id, mod.AltOf, StringComparison.OrdinalIgnoreCase))
                        return;
                    try
                    {
                        CharacterAltsService.MarkAsAlt(_shellRoot, mod.FolderPath, parent.Id);
                        Reload();
                    }
                    catch (Exception ex)
                    {
                        ShowOwnedMessageBox(ex.Message, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                };
                buttons.Children.Add(alt);
                buttons.Children.Add(parents);
            }
            if (mod.Section.Equals("alts", StringComparison.OrdinalIgnoreCase))
            {
                var edit = new Button
                {
                    Content = "Edit",
                    Padding = new Thickness(10, 4, 10, 4),
                    Margin = new Thickness(8, 0, 0, 0),
                    Style = (Style)FindResource("ModernButton")
                };
                edit.Click += (_, _) => EditAlt(mod);
                buttons.Children.Add(edit);
            }
            if (CanRemove(mod))
            {
                var remove = new Button
                {
                    Content = "Remove",
                    Padding = new Thickness(10, 4, 10, 4),
                    Margin = new Thickness(4, 0, 0, 0),
                    Style = (Style)FindResource("ModernButton")
                };
                remove.Click += (_, _) => RemoveMod(mod);
                buttons.Children.Add(remove);
            }
            if (buttons.Children.Count > 0)
                grid.Children.Add(buttons);

            var card = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Margin = new Thickness(0, 0, 0, 8),
                Child = grid
            };
            card.SetResourceReference(Border.BackgroundProperty, "CardBrush");
            card.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
            return card;
        }

        private void OpenPage(string url)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                ShowOwnedMessageBox(ex.Message, "Page", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void SharePage(ExpansionModEntry mod)
        {
            var url = mod.PageUrl;
            if (string.IsNullOrWhiteSpace(url))
                return;
            try
            {
                System.Windows.Clipboard.SetText(url);
                SetStatus("Copied link for " + mod.Name);
            }
            catch (Exception ex)
            {
                ShowOwnedMessageBox(ex.Message, "Share", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void CopySectionCredits(IReadOnlyList<ExpansionModEntry> mods)
        {
            var lines = new List<string>();
            foreach (var m in mods)
            {
                if (string.IsNullOrWhiteSpace(m.Creator)
                    || m.Creator.Equals("SSF2 Mod Manager", StringComparison.OrdinalIgnoreCase))
                    continue;
                var url = !string.IsNullOrWhiteSpace(m.PageUrl) ? m.PageUrl : m.CreatorUrl;
                var line = $"- {m.Name} — Creator: {m.Creator}" + (string.IsNullOrWhiteSpace(url) ? "" : $" ({url})");
                lines.Add(line);
            }
            if (lines.Count == 0)
            {
                ShowOwnedMessageBox("No enabled mods with creator info found in this section.", "Copy Credits",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var text = string.Join(Environment.NewLine, lines);
            try { System.Windows.Clipboard.SetText(text); } catch { }
            ShowOwnedMessageBox($"Copied credits for {lines.Count} mod(s) to the clipboard!", "Copy Credits",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ShowCredits(ExpansionModEntry mod)
        {
            try
            {
                var text = ExpansionPackCredits.FormatPasteFromFolder(mod.FolderPath);
                var copy = ShowOwnedMessageBox(
                    text + "\n\nCopy this to the clipboard?",
                    "Credits — " + mod.Name,
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);
                if (copy == MessageBoxResult.Yes)
                {
                    System.Windows.Clipboard.SetText(text);
                    SetStatus("Copied credits for " + mod.Name);
                }
            }
            catch (Exception ex)
            {
                ShowOwnedMessageBox(ex.Message, "Credits", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private List<ManageCharacterList.AltParentChoice> GetAltParentChoices(
            ExpansionModEntry mod, IReadOnlyList<ExpansionModEntry> sectionRows)
        {
            if (_cachedParentChoices != null)
            {
                var selfId = string.IsNullOrWhiteSpace(mod.CharacterKey) ? mod.FolderName : mod.CharacterKey;
                return _cachedParentChoices
                    .Where(c => !string.Equals(c.Id, selfId, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }
            return ManageCharacterList.ParentChoices(_shellRoot, sectionRows, mod.FolderPath);
        }

        private void SetStatus(string message)
        {
            if (IsHosted)
            {
                for (System.Windows.DependencyObject? d = this; d != null; d = VisualTreeHelper.GetParent(d))
                {
                    if (d is LauncherWindow launcher)
                    {
                        launcher.SetStatus("Manage Mods", message);
                        TxtStatus.Visibility = Visibility.Collapsed;
                        return;
                    }
                }
                if (System.Windows.Application.Current?.MainWindow is LauncherWindow main)
                {
                    main.SetStatus("Manage Mods", message);
                    TxtStatus.Visibility = Visibility.Collapsed;
                    return;
                }
            }
            TxtStatus.Text = message;
            TxtStatus.Visibility = string.IsNullOrWhiteSpace(message) ? Visibility.Collapsed : Visibility.Visible;
        }

        private static bool IsMenuBackground(ExpansionModEntry mod) =>
            mod.FolderName.Equals("menu_background", StringComparison.OrdinalIgnoreCase);

        private UIElement BuildSetting(ExpansionModEntry mod, ModSettingEntry setting)
        {
            var row = new DockPanel { Margin = new Thickness(0, 0, 8, 0), LastChildFill = true };
            if (!IsMenuBackground(mod))
            {
                var buttons = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(8, 0, 0, 0)
                };
                DockPanel.SetDock(buttons, Dock.Right);
                var save = new Button
                {
                    Content = "Save",
                    Padding = new Thickness(10, 4, 10, 4),
                    Style = (Style)FindResource("ModernButton"),
                    Margin = new Thickness(0, 0, 6, 0)
                };
                var apply = new Button
                {
                    Content = "Save and Apply",
                    Padding = new Thickness(10, 4, 10, 4),
                    Style = (Style)FindResource("ModernButton")
                };
                buttons.Children.Add(save);
                buttons.Children.Add(apply);
                row.Children.Add(buttons);
                save.Click += (_, _) => SaveMod(mod, setting.Label, applyLive: false);
                apply.Click += (_, _) => SaveMod(mod, setting.Label, applyLive: true);
            }

            if (setting.Type.Equals("bool", StringComparison.OrdinalIgnoreCase))
            {
                var on = IsBoolSettingOn(setting.Value);
                setting.Value = on ? "true" : "false";
                var box = new CheckBox { Content = setting.Label };
                // Click only fires from the user — Checked/Unchecked also fire when
                // IsChecked is assigned, which used to persist "false" on open.
                box.Click += (_, _) => setting.Value = box.IsChecked == true ? "true" : "false";
                box.IsChecked = on;
                row.Children.Add(box);
                return row;
            }

            if (IsDropdownSetting(setting))
            {
                // Normalize so Save persists type=dropdown + optionsSource.
                if (string.IsNullOrWhiteSpace(setting.Type)
                    || setting.Type.Equals("string", StringComparison.OrdinalIgnoreCase))
                {
                    setting.Type = "dropdown";
                }
                if (string.IsNullOrWhiteSpace(setting.OptionsSource)
                    && setting.Id.Equals("stageId", StringComparison.OrdinalIgnoreCase))
                {
                    setting.OptionsSource = "stages";
                }

                var boxWrap = new DockPanel();
                var label = new TextBlock
                {
                    Text = setting.Label,
                    Width = 140,
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(label, Dock.Left);
                boxWrap.Children.Add(label);

                var options = ResolveDropdownOptions(setting);
                var combo = new ComboBox
                {
                    IsEditable = false,
                    IsTextSearchEnabled = true,
                    MinWidth = 220,
                    MaxWidth = 420,
                    VerticalAlignment = VerticalAlignment.Center,
                    ItemsSource = options
                };
                var selected = options.FirstOrDefault(o =>
                    string.Equals(OptionValue(o), setting.Value ?? "", StringComparison.OrdinalIgnoreCase));
                if (selected != null)
                    combo.SelectedItem = selected;
                else if (options.Count > 0)
                    combo.SelectedIndex = 0;
                setting.Value = OptionValue(combo.SelectedItem as string ?? "");
                combo.SelectionChanged += (_, _) =>
                {
                    if (combo.SelectedItem is string selectedId)
                        setting.Value = OptionValue(selectedId);
                    if (IsMenuBackground(mod))
                        SaveMod(mod, setting.Label, applyLive: false);
                };
                boxWrap.Children.Add(combo);
                row.Children.Add(boxWrap);
                return row;
            }

            var textWrap = new DockPanel();
            var textLabel = new TextBlock
            {
                Text = setting.Label,
                Width = 140,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(textLabel, Dock.Left);
            textWrap.Children.Add(textLabel);
            var input = new TextBox { Text = setting.Value };
            input.TextChanged += (_, _) => setting.Value = input.Text;
            textWrap.Children.Add(input);
            row.Children.Add(textWrap);
            return row;
        }

        private static bool IsDropdownSetting(ModSettingEntry setting)
        {
            if (setting.Type.Equals("dropdown", StringComparison.OrdinalIgnoreCase)
                || setting.Type.Equals("select", StringComparison.OrdinalIgnoreCase)
                || setting.Type.Equals("combo", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (!string.IsNullOrWhiteSpace(setting.OptionsSource))
                return true;
            if (setting.Options is { Count: > 0 })
                return true;
            return setting.Id.Equals("stageId", StringComparison.OrdinalIgnoreCase);
        }

        private static string OptionValue(string? display) =>
            string.IsNullOrWhiteSpace(display) || display == "(None)" ? "" : display;

        private List<string> ResolveDropdownOptions(ModSettingEntry setting)
        {
            var list = new List<string>();
            if (setting.Options is { Count: > 0 })
                list.AddRange(setting.Options.Where(o => !string.IsNullOrWhiteSpace(o)));
            if (setting.OptionsSource.Equals("stages", StringComparison.OrdinalIgnoreCase)
                || setting.Id.Equals("stageId", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    foreach (var id in (IEnumerable<string>)(_cachedStageOptions ?? ShellConfigureLaunchService.ListStages(_shellRoot).ToList()))
                    {
                        if (!list.Any(x => x.Equals(id, StringComparison.OrdinalIgnoreCase)))
                            list.Add(id);
                    }
                }
                catch { /* ignore */ }
            }
            list = list
                .Where(x => !string.IsNullOrWhiteSpace(x) && x != "(None)")
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (!string.IsNullOrWhiteSpace(setting.Value)
                && !list.Any(x => x.Equals(setting.Value, StringComparison.OrdinalIgnoreCase)))
            {
                list.Insert(0, setting.Value);
            }
            list.Insert(0, "(None)");
            return list;
        }

        private void SetEnabled(ExpansionModEntry mod, bool enabled)
        {
            mod.Enabled = enabled;
            ExpansionModsService.Save(mod);
            TxtStatus.Text = (enabled ? "Enabled " : "Disabled ") + mod.Name + ". Restart SSF2 to apply.";
        }

        private static bool CanRemove(ExpansionModEntry mod) =>
            !mod.Section.Equals("essentials", StringComparison.OrdinalIgnoreCase);

        private void EditAlt(ExpansionModEntry mod)
        {
            try
            {
                var entry = CharacterAltsService.List(_shellRoot)
                    .FirstOrDefault(a => string.Equals(
                        Path.GetFullPath(a.Folder).TrimEnd('\\', '/'),
                        Path.GetFullPath(mod.FolderPath).TrimEnd('\\', '/'),
                        StringComparison.OrdinalIgnoreCase));
                if (entry == null)
                {
                    ShowOwnedMessageBox("Could not find that alt in alts.json.", "Edit alt",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                var dlg = new AltEditWindow(_shellRoot, entry);
                var owner = ResolveDialogOwner();
                if (owner != null)
                    dlg.Owner = owner;
                if (dlg.ShowDialog() == true)
                {
                    TxtStatus.Text = "Updated " + mod.Name + ".";
                    Reload();
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[alts] edit failed " + ex);
                ShowOwnedMessageBox(ex.Message, "Edit alt", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void RemoveMod(ExpansionModEntry mod)
        {
            var text = "Are you sure you want to remove \"" + mod.Name + "\"? This deletes it from the build.";
            var ask = ShowOwnedMessageBox(text, "Remove", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (ask != MessageBoxResult.Yes)
                return;
            try
            {
                if (mod.Section.Equals("intros", StringComparison.OrdinalIgnoreCase))
                    ShellConfigureLaunchService.RemoveIntroFile(_shellRoot, mod.FolderName);
                else
                    ExpansionModsService.Delete(mod);
                TxtStatus.Text = "Removed " + mod.Name + ".";
                Reload();
            }
            catch (Exception ex)
            {
                ShowOwnedMessageBox(ex.Message, "Remove", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private MessageBoxResult ShowOwnedMessageBox(string text, string caption, MessageBoxButton buttons, MessageBoxImage icon)
        {
            var owner = ResolveDialogOwner();
            return owner != null
                ? MessageBox.Show(owner, text, caption, buttons, icon)
                : MessageBox.Show(text, caption, buttons, icon);
        }

        /// <summary>
        /// Bool settings default on unless explicitly false / 0 / off (matches the in-game poll).
        /// </summary>
        private static bool IsBoolSettingOn(string? value)
        {
            var raw = (value ?? "").Trim();
            if (raw.Length == 0)
                return true;
            return !raw.Equals("false", StringComparison.OrdinalIgnoreCase)
                && raw != "0"
                && !raw.Equals("off", StringComparison.OrdinalIgnoreCase);
        }

        private void SaveMod(ExpansionModEntry mod, string label, bool applyLive)
        {
            ExpansionModsService.Save(mod);
            if (!applyLive)
            {
                TxtStatus.Text = "Saved " + label + " for " + mod.Name + ".";
                return;
            }
            if (!ShellConfigureLaunchService.IsGameRunning())
            {
                TxtStatus.Text = "Saved " + label + " for " + mod.Name + ". SSF2 is not running — will apply on next menu.";
                return;
            }
            // Touch info.json so the in-game mod's poll sees a change; settings already written.
            try
            {
                var path = Path.Combine(mod.FolderPath, "info.json");
                if (File.Exists(path))
                    File.SetLastWriteTimeUtc(path, DateTime.UtcNow);
            }
            catch { /* ignore */ }
            try
            {
                ShellConfigureLaunchService.FocusGameWindow();
            }
            catch { /* ignore */ }
            TxtStatus.Text = "Saved and applied " + label + " for " + mod.Name + " (live).";
        }

        public bool IsHosted { get; set; }
        public event EventHandler? HostedClose;

        /// <summary>
        /// Hosted Manage Mods is a Window that was never shown — cannot be a dialog Owner.
        /// Prefer an already-visible ancestor (Launcher / Main), else MainWindow.
        /// </summary>
        private Window? ResolveDialogOwner()
        {
            for (System.Windows.DependencyObject? d = this; d != null; d = System.Windows.Media.VisualTreeHelper.GetParent(d))
            {
                if (d is Window w && w.IsLoaded && w.IsVisible)
                    return w;
            }
            var main = System.Windows.Application.Current?.MainWindow;
            if (main != null && main.IsLoaded)
                return main;
            return null;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            if (IsHosted)
            {
                HostedClose?.Invoke(this, EventArgs.Empty);
                return;
            }
            Close();
        }
    }
}
