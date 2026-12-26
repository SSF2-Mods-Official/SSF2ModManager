using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using CheckBox = System.Windows.Controls.CheckBox;
using ComboBox = System.Windows.Controls.ComboBox;
using Image = System.Windows.Controls.Image;
using ListBox = System.Windows.Controls.ListBox;
using MessageBox = System.Windows.MessageBox;
using TextBox = System.Windows.Controls.TextBox;

namespace SSF2ModManager.Views
{
    public partial class OneClickReceiveWindow : Window
    {
        public sealed class PackageJob
        {
            public OneClickReceipt Receipt { get; init; } = null!;
            public string? ModName { get; init; }
            public string? ArchiveId { get; init; }
            public int GameBananaModId { get; init; }
            public int GameBananaFileId { get; init; }
            public string? Creator { get; init; }
            public string? Description { get; init; }
            public string? DownloadUrl { get; init; }
            public string? YoutubeId { get; init; }
        }

        public sealed class PackageChoice
        {
            public PackageJob Job { get; init; } = null!;
            public IReadOnlyList<OneClickItem> Chosen { get; init; } = Array.Empty<OneClickItem>();
        }

        private sealed class Row
        {
            public CheckBox Box = null!;
            public OneClickItem Item = null!;
            public OneClickReceipt Receipt = null!;
            public PackageJob Job = null!;
            public TextBox? Name;
            public TextBlock? NameLabel;
            public ComboBox? AltMode;
            public ComboBox? AltParent;
            public DockPanel? AltParentLine;
            public FrameworkElement? PortraitSection;
            public StackPanel? ClassicSection;
            public ComboBox? Universe;
            public TextBox? UniverseName;
            public ListBox? Partners;
            public bool ShowUniverse;
            public bool ShowPartners;
        }

        private readonly List<Row> _rows = new();
        private readonly List<(CheckBox Box, SandboxFmcPackService.VanillaCharacterOption Option)> _vanillaRows = new();
        private readonly List<PackageJob> _jobs = new();
        private readonly string _shellRoot;
        private readonly bool _keepMode;
        private readonly bool _namingMode;
        private bool _syncingCheckAll;

        /// <summary>True when soft-install already ran; dialog decides what to keep.</summary>
        public bool KeepMode => _keepMode;

        /// <summary>True when the dialog only renames packs that still need a name (no uncheck-to-drop).</summary>
        public bool NamingMode => _namingMode;

        public OneClickReceiveWindow(
            OneClickReceipt receipt, string shellRoot, string? modName = null,
            bool keepMode = false, bool namingMode = false)
            : this(new[]
            {
                new PackageJob { Receipt = receipt, ModName = modName }
            }, shellRoot, keepMode, namingMode)
        {
        }

        public OneClickReceiveWindow(
            IReadOnlyList<PackageJob> packages, string shellRoot,
            bool keepMode = false, bool namingMode = false)
        {
            InitializeComponent();
            if (packages == null || packages.Count == 0)
                throw new ArgumentException("No packages.", nameof(packages));
            _shellRoot = shellRoot ?? throw new ArgumentNullException(nameof(shellRoot));
            _keepMode = keepMode;
            _namingMode = keepMode && namingMode;
            _jobs.AddRange(packages);

            Title = keepMode ? "Review Imported Mods" : "1-Click Install";
            BtnImport.Content = keepMode ? "Save" : "Import";
            IntroText.Text = keepMode
                ? "Review your imported mods before saving. Edit names, drag/zoom CSS portraits, or uncheck anything you do not want to keep."
                : (packages.Count == 1
                    ? OneClickReceive.ReceiptIntro(packages[0].Receipt)
                    : $"Downloaded {packages.Count} mods. Check what to import from each.");

            var text = (System.Windows.Media.Brush)FindResource("TextPrimaryBrush");
            foreach (var job in packages)
            {
                OneClickReceive.PreferCompanionSongs(job.Receipt.Items);
                if (packages.Count > 1)
                {
                    ListHost.Children.Add(new TextBlock
                    {
                        Text = string.IsNullOrWhiteSpace(job.ModName) ? "Mod" : job.ModName!,
                        FontSize = 16,
                        FontWeight = FontWeights.SemiBold,
                        Margin = new Thickness(0, 8, 0, 8),
                        Foreground = text
                    });
                }
                AddReceiptRows(job, text);
            }
            BtnImport.IsEnabled = _rows.Count > 0;
            if (!_namingMode && _rows.Count > 1)
            {
                CheckAllBox.Visibility = Visibility.Visible;
                SyncCheckAllBox();
            }
        }

        private void AddReceiptRows(PackageJob job, System.Windows.Media.Brush text)
        {
            var receipt = job.Receipt;
            var modName = job.ModName;
            var previews = receipt.IsPack ? new List<string>() : OneClickReceive.PreviewCandidates(receipt);
            var universes = ClassicUniverses.ListForPicker(_shellRoot);
            var partners = ClassicUniverses.ListPartnerCandidates(_shellRoot);
            // Exclude characters being soft-installed in this same import batch so they don't appear as existing roster parents.
            HashSet<string>? batchCharIds = null;
            if (_keepMode)
            {
                batchCharIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var ci in receipt.Items.Where(i => i.Kind == OneClickKind.Character))
                {
                    foreach (var sid in CharacterAltIdentity.CollectSelfIds(_shellRoot, ci))
                        batchCharIds.Add(sid);
                }
            }
            var parentChoices = CharacterAltIdentity.ListParentChoices(_shellRoot, batchCharIds);

            foreach (var item in receipt.Items)
            {
                // Keep mode only lists what soft-install actually placed.
                if (_keepMode && string.IsNullOrWhiteSpace(item.InstalledId))
                    continue;
                var row = new Row { Item = item, Receipt = receipt, Job = job };
                var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                row.Box = new CheckBox
                {
                    Content = item.Label,
                    IsChecked = true,
                    Foreground = text,
                    // Naming mode: list is only for names — packs already stay.
                    Visibility = _namingMode ? Visibility.Collapsed : Visibility.Visible
                };
                if (!_namingMode)
                {
                    row.Box.IsChecked = item.Selected;
                    if (item.Kind == OneClickKind.Stage)
                        row.Box.Checked += (_, _) => SyncCompanionSongs(receipt, selected: true);
                    if (item.Kind == OneClickKind.Stage)
                        row.Box.Unchecked += (_, _) => SyncCompanionSongs(receipt, selected: false);
                    row.Box.Checked += (_, _) => SyncCheckAllBox();
                    row.Box.Unchecked += (_, _) => SyncCheckAllBox();
                }
                if (_namingMode)
                {
                    panel.Children.Add(new TextBlock
                    {
                        Text = item.Label,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = text
                    });
                }
                else
                    panel.Children.Add(row.Box);

                if (item.Kind is OneClickKind.Stage or OneClickKind.Character or OneClickKind.Alt)
                {
                    var line = new DockPanel { Margin = new Thickness(24, 6, 0, 0) };
                    row.NameLabel = new TextBlock
                    {
                        Text = item.Kind == OneClickKind.Alt ? "Alt label:" : "Name in game:",
                        Width = 110, Foreground = text, VerticalAlignment = VerticalAlignment.Center
                    };
                    line.Children.Add(row.NameLabel);
                    var nameText = !string.IsNullOrWhiteSpace(item.DisplayName)
                        ? item.DisplayName
                        : OneClickReceive.DefaultDisplayName(receipt, item, modName);
                    if (_keepMode && item.Kind == OneClickKind.Character
                        && (CharacterFolderNormalize.IsExactPackIdPlaceholder(nameText, item.InstalledId)
                            || CharacterFolderNormalize.IsExactPackIdPlaceholder(nameText, item.Id)))
                    {
                        var folder = OneClickReceive.ResolveKeepFolder(_shellRoot, item);
                        if (Directory.Exists(folder))
                        {
                            var info = ExpansionInfo.Load(folder);
                            var infoName = info["name"]?.ToString()?.Trim();
                            if (!string.IsNullOrWhiteSpace(infoName)
                                && !CharacterFolderNormalize.IsExactPackIdPlaceholder(infoName, item.InstalledId)
                                && !CharacterFolderNormalize.IsExactPackIdPlaceholder(infoName, item.Id))
                            {
                                nameText = infoName;
                            }
                            else
                            {
                                var swf = Directory.GetFiles(folder, "*.swf").FirstOrDefault();
                                if (!string.IsNullOrEmpty(swf))
                                {
                                    try
                                    {
                                        var swfDisp = ExpansionArtIdentity.ResolveFile(swf, item.Id).DisplayName?.Trim();
                                        // Guard against characters cloned from a vanilla fighter (e.g. Hollow Knight
                                        // cloned from Mr. Game & Watch): never replace a clean pack name like "Knight"
                                        // with an unrelated vanilla character's leftover displayName.
                                        var swfNorm = System.Text.RegularExpressions.Regex.Replace(swfDisp ?? "", @"[^a-zA-Z0-9]", "").ToLowerInvariant();
                                        var idNorm = System.Text.RegularExpressions.Regex.Replace(item.Id ?? "", @"[^a-zA-Z0-9]", "").ToLowerInvariant();
                                        var looksLikeStaleCloneBase = !string.IsNullOrWhiteSpace(swfNorm)
                                            && !string.IsNullOrWhiteSpace(idNorm)
                                            && !swfNorm.Contains(idNorm) && !idNorm.Contains(swfNorm)
                                            && !string.IsNullOrWhiteSpace(infoName);
                                        if (!string.IsNullOrWhiteSpace(swfDisp) && !looksLikeStaleCloneBase)
                                            nameText = swfDisp;
                                        else if (!string.IsNullOrWhiteSpace(infoName))
                                            nameText = infoName;
                                    }
                                    catch { }
                                }
                            }
                        }
                    }
                    row.Name = new TextBox { Text = nameText, MinWidth = 240 };
                    line.Children.Add(row.Name);
                    panel.Children.Add(line);

                    if (item.Kind is OneClickKind.Character or OneClickKind.Alt && parentChoices.Count > 0)
                    {
                        var suggested = CharacterAltIdentity.FindSuggestedParent(_shellRoot, item, nameText, batchCharIds);
                        var modeLine = new DockPanel { Margin = new Thickness(24, 6, 0, 0) };
                        modeLine.Children.Add(new TextBlock
                        {
                            Text = "Install as:", Width = 110, Foreground = text, VerticalAlignment = VerticalAlignment.Center
                        });
                        var modeCombo = new ComboBox { MinWidth = 240, IsEditable = false };
                        modeCombo.Items.Add(new ComboBoxItem { Content = "Standalone Character", Tag = "" });
                        modeCombo.Items.Add(new ComboBoxItem { Content = "Tweaked / Voice Alt (shares PA)", Tag = CharacterAltsService.AltKindFull });
                        modeCombo.Items.Add(new ComboBoxItem { Content = "Character Alt / Echo (own PA)", Tag = CharacterAltsService.AltKindEcho });
                        row.AltMode = modeCombo;
                        modeLine.Children.Add(modeCombo);
                        panel.Children.Add(modeLine);

                        var parentLine = new DockPanel { Margin = new Thickness(24, 4, 0, 0), Visibility = Visibility.Collapsed };
                        parentLine.Children.Add(new TextBlock
                        {
                            Text = "Under:", Width = 110, Foreground = text, VerticalAlignment = VerticalAlignment.Center
                        });
                        var parentCombo = new ComboBox { MinWidth = 240, IsEditable = false };
                        var selfIds = item.Kind == OneClickKind.Alt
                            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                            : CharacterAltIdentity.CollectSelfIds(_shellRoot, item);
                        int preselectIdx = 0;
                        int idxCounter = 0;
                        foreach (var pc in parentChoices)
                        {
                            if (selfIds.Contains(pc.Id))
                                continue;
                            parentCombo.Items.Add(new ComboBoxItem { Content = pc.DisplayName, Tag = pc.Id });
                            if (!string.IsNullOrWhiteSpace(suggested.ParentId)
                                && pc.Id.Equals(suggested.ParentId, StringComparison.OrdinalIgnoreCase))
                            {
                                preselectIdx = idxCounter;
                            }
                            idxCounter++;
                        }
                        if (parentCombo.Items.Count > 0)
                            parentCombo.SelectedIndex = preselectIdx;
                        row.AltParent = parentCombo;
                        row.AltParentLine = parentLine;
                        parentLine.Children.Add(parentCombo);
                        panel.Children.Add(parentLine);

                        // Pre-select suggested alt mode when matched (or existing Alt).
                        if (item.Kind == OneClickKind.Alt
                            || (!string.IsNullOrWhiteSpace(suggested.ParentId)
                                && suggested.SuggestedAltKind == CharacterAltsService.AltKindFull))
                        {
                            modeCombo.SelectedIndex = 1;
                            parentLine.Visibility = Visibility.Visible;
                            if (row.NameLabel != null)
                                row.NameLabel.Text = "Alt label:";
                        }
                        else if (!string.IsNullOrWhiteSpace(suggested.ParentId)
                            && suggested.SuggestedAltKind == CharacterAltsService.AltKindEcho)
                        {
                            modeCombo.SelectedIndex = 2;
                            parentLine.Visibility = Visibility.Visible;
                        }
                        else
                        {
                            modeCombo.SelectedIndex = 0;
                        }

                        modeCombo.SelectionChanged += (_, _) =>
                        {
                            var tag = (modeCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? "";
                            var isAlt = tag.Length > 0;
                            var isTweaked = tag == CharacterAltsService.AltKindFull;
                            parentLine.Visibility = isAlt ? Visibility.Visible : Visibility.Collapsed;
                            if (row.NameLabel != null)
                                row.NameLabel.Text = isTweaked ? "Alt label:" : "Name in game:";
                            if (row.PortraitSection != null)
                                row.PortraitSection.Visibility = isTweaked ? Visibility.Collapsed : Visibility.Visible;
                            if (row.ClassicSection != null)
                                row.ClassicSection.Visibility = isTweaked ? Visibility.Collapsed : Visibility.Visible;
                        };
                    }
                    if (!_keepMode && !string.IsNullOrWhiteSpace(item.OriginalName))
                    {
                        panel.Children.Add(new TextBlock
                        {
                            Text = item.Kind == OneClickKind.Alt
                                ? $"From the folder \"{item.OriginalName}\". Leave empty to show \"<character> Alt 1\", \"Alt 2\"…"
                                : $"The file calls it \"{item.OriginalName}\".",
                            Margin = new Thickness(134, 2, 0, 0),
                            Opacity = 0.7,
                            Foreground = text
                        });
                    }
                }

                // Soft-install Keep: real select.png / stagepreview.png. Legacy: listing shots only.
                if (_keepMode && item.Kind is OneClickKind.Character or OneClickKind.Stage)
                {
                    var shot = Load(item.PreviewPath);
                    var chip = item.Kind == OneClickKind.Character;
                    if (shot != null || chip)
                    {
                        var line = new DockPanel { Margin = new Thickness(24, 6, 0, 0) };
                        line.Children.Add(new TextBlock
                        {
                            Text = chip ? "Select:" : "Preview:",
                            Width = 110, Foreground = text, VerticalAlignment = VerticalAlignment.Top
                        });
                        var previewImg = new Image
                        {
                            Source = shot,
                            Width = chip ? 88 : 160,
                            Height = chip ? 88 : 90,
                            Stretch = System.Windows.Media.Stretch.Uniform,
                            Opacity = 0.95
                        };
                        if (chip && !string.IsNullOrWhiteSpace(item.InstalledId))
                        {
                            var chipStack = new StackPanel { Orientation = System.Windows.Controls.Orientation.Vertical };
                            var chipBorder = new Border
                            {
                                Width = 88,
                                Height = 88,
                                ClipToBounds = true,
                                CornerRadius = new CornerRadius(4),
                                HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                                Child = previewImg
                            };
                            chipBorder.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
                            var folder = OneClickReceive.ResolveKeepFolder(_shellRoot, item);
                            if (Directory.Exists(folder))
                            {
                                var adjuster = InlineCssIconAdjuster.Attach(chipBorder, previewImg, _shellRoot, folder,
                                    getLabelOverride: () => row.Name?.Text);
                                if (row.Name != null)
                                    row.Name.TextChanged += (_, _) => adjuster.RefreshLabelPreview();
                            }
                            chipStack.Children.Add(chipBorder);
                            chipStack.Children.Add(new TextBlock
                            {
                                Text = "Drag portrait to move • Scroll wheel to zoom • Double-click to reset",
                                FontSize = 11,
                                Opacity = 0.72,
                                Margin = new Thickness(0, 3, 0, 0),
                                Foreground = text
                            });
                            line.Children.Add(chipStack);
                        }
                        else
                        {
                            line.Children.Add(previewImg);
                        }
                        panel.Children.Add(line);
                    }
                }
                else if (!_keepMode && item.Kind == OneClickKind.Stage && previews.Count > 0)
                {
                    var prefer = previews.FindIndex(p => OneClickReceive.IsYoutubeShot(receipt, p));
                    if (prefer < 0) prefer = 0;
                    var shot = Load(previews[prefer]);
                    if (shot != null)
                    {
                        var line = new DockPanel { Margin = new Thickness(24, 6, 0, 0) };
                        line.Children.Add(new TextBlock
                        {
                            Text = "Listing shot:", Width = 110, Foreground = text, VerticalAlignment = VerticalAlignment.Top
                        });
                        line.Children.Add(new Image
                        {
                            Source = shot,
                            Width = 160,
                            Height = 90,
                            Stretch = System.Windows.Media.Stretch.Uniform,
                            Opacity = 0.9
                        });
                        panel.Children.Add(line);
                        row.PortraitSection = line;
                        if (row.AltMode != null && ((row.AltMode.SelectedItem as ComboBoxItem)?.Tag as string) == CharacterAltsService.AltKindFull)
                            line.Visibility = Visibility.Collapsed;
                    }
                }

                var classicHost = new StackPanel();
                row.ClassicSection = classicHost;
                AddClassicPickers(row, classicHost, text, universes, partners);
                if (row.AltMode != null && ((row.AltMode.SelectedItem as ComboBoxItem)?.Tag as string) == CharacterAltsService.AltKindFull)
                    classicHost.Visibility = Visibility.Collapsed;
                panel.Children.Add(classicHost);

                ListHost.Children.Add(panel);
                _rows.Add(row);
            }

            if (_keepMode)
            {
                var vanillaAll = _jobs
                    .SelectMany(j => j.Receipt.VanillaCharacterOptions)
                    .GroupBy(v => v.Id, StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First())
                    .OrderBy(v => v.DisplayName, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                if (vanillaAll.Count > 0)
                {
                    var expander = new Expander
                    {
                        Header = $"Show vanilla characters in pack ({vanillaAll.Count}) — install as Alts",
                        IsExpanded = false,
                        Margin = new Thickness(0, 14, 0, 4),
                        Foreground = text,
                        FontWeight = FontWeights.SemiBold
                    };
                    var inner = new StackPanel { Margin = new Thickness(16, 6, 0, 4) };
                    inner.Children.Add(new TextBlock
                    {
                        Text = "Check any vanilla character below to install this pack's version as an Alt under that fighter.",
                        Foreground = text,
                        Opacity = 0.78,
                        FontWeight = FontWeights.Normal,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 0, 0, 8)
                    });
                    foreach (var v in vanillaAll)
                    {
                        var cb = new CheckBox
                        {
                            Content = $"{v.DisplayName}  (Alt under {v.DisplayName} — \"{v.PackLabel}\")",
                            IsChecked = false,
                            Foreground = text,
                            FontWeight = FontWeights.Normal,
                            Margin = new Thickness(0, 2, 0, 2)
                        };
                        inner.Children.Add(cb);
                        _vanillaRows.Add((cb, v));
                    }
                    expander.Content = inner;
                    ListHost.Children.Add(expander);
                }
            }
        }

        private void AddClassicPickers(
            Row row,
            StackPanel panel,
            System.Windows.Media.Brush text,
            List<(string Key, string Label)> universes,
            List<string> partners)
        {
            var item = row.Item;
            if (item.Kind is not (OneClickKind.Character or OneClickKind.Stage))
                return;

            JObject? info = null;
            if (_keepMode && !string.IsNullOrWhiteSpace(item.InstalledId))
            {
                var folder = item.Kind == OneClickKind.Character
                    ? Path.Combine(ShellWorkspaceService.CharacterExpansionsDirectory(_shellRoot), item.InstalledId)
                    : Path.Combine(ShellWorkspaceService.StageExpansionsDirectory(_shellRoot), item.InstalledId);
                if (Directory.Exists(folder))
                    info = ExpansionInfo.Load(folder);
            }
            info ??= ClassicUniverses.PeekInfoBeside(item.FullPath);
            var needUniverse = item.Kind == OneClickKind.Character
                ? !ClassicUniverses.HasSeries(info)
                : !ClassicUniverses.HasClassicUniverse(info);
            var needPartners = item.Kind == OneClickKind.Character && !ClassicUniverses.HasTeammates(info);
            row.ShowUniverse = needUniverse;
            row.ShowPartners = needPartners;
            if (!needUniverse && !needPartners)
                return;

            if (needUniverse)
            {
                var line = new DockPanel { Margin = new Thickness(24, 6, 0, 0) };
                line.Children.Add(new TextBlock
                {
                    Text = "Universe:", Width = 110, Foreground = text, VerticalAlignment = VerticalAlignment.Center
                });
                var combo = new ComboBox { MinWidth = 240, IsEditable = false };
                foreach (var (key, label) in universes)
                    combo.Items.Add(new ComboBoxItem { Content = label, Tag = key });
                combo.SelectedIndex = Math.Min(1, combo.Items.Count - 1); // skip + New by default → first vanilla
                if (combo.SelectedIndex < 0 && combo.Items.Count > 0)
                    combo.SelectedIndex = 0;
                row.Universe = combo;
                line.Children.Add(combo);
                panel.Children.Add(line);

                var nameLine = new DockPanel { Margin = new Thickness(24, 4, 0, 0), Visibility = Visibility.Collapsed };
                nameLine.Children.Add(new TextBlock
                {
                    Text = "New name:", Width = 110, Foreground = text, VerticalAlignment = VerticalAlignment.Center
                });
                row.UniverseName = new TextBox { MinWidth = 240, Text = "" };
                nameLine.Children.Add(row.UniverseName);
                panel.Children.Add(nameLine);

                combo.SelectionChanged += (_, _) =>
                {
                    var key = (combo.SelectedItem as ComboBoxItem)?.Tag as string;
                    nameLine.Visibility = key == ClassicUniverses.NewKey ? Visibility.Visible : Visibility.Collapsed;
                };
            }

            if (needPartners)
            {
                var line = new DockPanel { Margin = new Thickness(24, 6, 0, 0) };
                line.Children.Add(new TextBlock
                {
                    Text = "Partners:", Width = 110, Foreground = text, VerticalAlignment = VerticalAlignment.Top
                });
                var list = new ListBox
                {
                    MinWidth = 240,
                    Height = 88,
                    SelectionMode = System.Windows.Controls.SelectionMode.Multiple
                };
                foreach (var id in partners)
                    list.Items.Add(id);
                row.Partners = list;
                line.Children.Add(list);
                panel.Children.Add(line);
                panel.Children.Add(new TextBlock
                {
                    Text = "Optional — pick up to 4. Leave empty for a random default later.",
                    Margin = new Thickness(134, 2, 0, 0),
                    Opacity = 0.7,
                    Foreground = text
                });
            }
        }

        private static BitmapImage? Load(string? path) =>
            string.IsNullOrEmpty(path) ? null : BitmapImageCache.GetFile(path, 320);

        public IReadOnlyList<OneClickItem> Chosen =>
            CollectChoices().SelectMany(c => c.Chosen).ToList();

        public IReadOnlyList<SandboxFmcPackService.VanillaCharacterOption> SelectedVanillaAlts =>
            _vanillaRows.Where(r => r.Box.IsChecked == true).Select(r => r.Option).ToList();

        public IReadOnlyList<PackageChoice> CollectChoices()
        {
            var byJob = new Dictionary<PackageJob, List<OneClickItem>>();
            foreach (var row in _rows)
            {
                row.Item.Selected = row.Box.IsChecked == true;
                if (row.Name != null && (!string.IsNullOrWhiteSpace(row.Name.Text) || row.Item.Kind == OneClickKind.Alt))
                    row.Item.DisplayName = OneClickReceive.DecodeDisplayLabel(row.Name.Text);
                if (row.AltMode != null)
                {
                    var modeTag = (row.AltMode.SelectedItem as ComboBoxItem)?.Tag as string ?? "";
                    if (modeTag.Length > 0 && row.AltParent?.SelectedItem is ComboBoxItem pItem && pItem.Tag is string pid && pid.Length > 0)
                    {
                        row.Item.AltKind = modeTag;
                        row.Item.AltParentId = pid;
                    }
                    else
                    {
                        row.Item.AltKind = null;
                        row.Item.AltParentId = null;
                    }
                }
                row.Item.PreviewPath = null;

                if (row.ShowUniverse && row.Universe != null)
                {
                    var key = (row.Universe.SelectedItem as ComboBoxItem)?.Tag as string;
                    row.Item.ClassicSeries = key;
                    if (key == ClassicUniverses.NewKey)
                        row.Item.ClassicUniverseNewName = row.UniverseName?.Text?.Trim();
                    else
                        row.Item.ClassicUniverseNewName = null;
                }
                if (row.ShowPartners && row.Partners != null)
                {
                    var picked = row.Partners.SelectedItems.Cast<object>()
                        .Select(o => o.ToString()!)
                        .Where(s => !string.IsNullOrWhiteSpace(s))
                        .Take(4)
                        .ToList();
                    row.Item.ClassicPartners = picked.Count > 0 ? picked : null;
                }

                if (!byJob.TryGetValue(row.Job, out var list))
                {
                    list = new List<OneClickItem>();
                    byJob[row.Job] = list;
                }
                list.Add(row.Item);
            }
            return _jobs.Select(j => new PackageChoice
            {
                Job = j,
                Chosen = byJob.TryGetValue(j, out var items) ? items : Array.Empty<OneClickItem>()
            }).ToList();
        }

        private void SyncCompanionSongs(OneClickReceipt receipt, bool selected)
        {
            if (selected)
            {
                foreach (var row in _rows.Where(r => r.Receipt == receipt && r.Item.Kind == OneClickKind.Song))
                    row.Box.IsChecked = true;
                return;
            }
            var anyStage = _rows.Any(r =>
                r.Receipt == receipt && r.Item.Kind == OneClickKind.Stage && r.Box.IsChecked == true);
            if (anyStage)
                return;
            foreach (var row in _rows.Where(r => r.Receipt == receipt && r.Item.Kind == OneClickKind.Song))
                row.Box.IsChecked = false;
        }

        private void CheckAllBox_Changed(object sender, RoutedEventArgs e)
        {
            if (_syncingCheckAll)
                return;
            _syncingCheckAll = true;
            try
            {
                var check = CheckAllBox.IsChecked == true;
                foreach (var row in _rows)
                    row.Box.IsChecked = check;
            }
            finally
            {
                _syncingCheckAll = false;
            }
        }

        private void SyncCheckAllBox()
        {
            if (_syncingCheckAll || CheckAllBox.Visibility != Visibility.Visible)
                return;
            _syncingCheckAll = true;
            try
            {
                CheckAllBox.IsChecked = _rows.Count > 0 && _rows.All(r => r.Box.IsChecked == true);
            }
            finally
            {
                _syncingCheckAll = false;
            }
        }

        private void BtnImport_Click(object sender, RoutedEventArgs e)
        {
            if (!_keepMode && !_rows.Any(r => r.Box.IsChecked == true))
            {
                MessageBox.Show("Check at least one file.", Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            // Keep mode: zero checked = remove everything soft-installed.
            foreach (var row in _rows.Where(r => r.Box.IsChecked == true && r.ShowUniverse))
            {
                var key = (row.Universe?.SelectedItem as ComboBoxItem)?.Tag as string;
                if (key == ClassicUniverses.NewKey && string.IsNullOrWhiteSpace(row.UniverseName?.Text))
                {
                    MessageBox.Show("Name the new universe, or pick an existing one.", Title,
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
            }
            DialogResult = true;
        }
    }
}
