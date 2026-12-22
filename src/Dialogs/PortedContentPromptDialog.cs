using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Button = System.Windows.Controls.Button;
using Color = System.Windows.Media.Color;
using SSF2ModManager.Services;
using SSF2ModManager.Services.BuddyPorting;
using SSF2ModManager.Services.StagePorting;

namespace SSF2ModManager.Dialogs
{
    /// <summary>
    /// Shown when a build contains RoA/Crusade ported stages or buddies from another machine
    /// (mismatched local install token) or a <c>ported-manifest.json</c> / modpack <c>externalItems</c>
    /// reference list so the user can re-fetch from original creators or remove unavailable copies.
    /// </summary>
    public sealed class PortedContentPromptDialog : Window
    {
        private readonly string _shellRoot;
        private readonly List<PortedItemRef> _items;
        private readonly bool _fromManifestOrPack;
        private readonly TextBlock _statusText;
        private readonly StackPanel _listPanel;
        private readonly Button _btnReimportRoa;
        private readonly Button _btnRemove;

        public PortedContentPromptDialog(
            string shellRoot,
            IReadOnlyList<PortedItemRef> items,
            bool fromManifestOrPack = false)
        {
            _shellRoot = shellRoot;
            _items = items.Where(i => i.IsMismatched).ToList();
            _fromManifestOrPack = fromManifestOrPack;

            Title = "Ported RoA Workshop Content";
            Width = 640;
            Height = 480;
            MinWidth = 520;
            MinHeight = 360;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.CanResizeWithGrip;

            SetResourceReference(BackgroundProperty, "WindowBackgroundBrush");
            SetResourceReference(ForegroundProperty, "TextPrimaryBrush");

            var root = new Grid { Margin = new Thickness(18) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var headerText = fromManifestOrPack
                ? $"This pack/build references {_items.Count} Rivals of Aether Workshop item(s) that are not installed on this PC. Subscribe on Steam Workshop (requires owning Rivals of Aether), then click Re-import."
                : $"This build contains {_items.Count} Rivals of Aether Workshop item(s) copied from another machine that could not be verified locally. Subscribe on Steam Workshop (requires owning Rivals of Aether) and click Re-import, or remove the unavailable copies.";

            var header = new TextBlock
            {
                Text = headerText,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12),
                FontSize = 12.5
            };
            header.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            Grid.SetRow(header, 0);
            root.Children.Add(header);

            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(0, 0, 0, 10)
            };
            _listPanel = new StackPanel();
            scroll.Content = _listPanel;
            Grid.SetRow(scroll, 1);
            root.Children.Add(scroll);

            _statusText = new TextBlock
            {
                Text = "",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10),
                FontSize = 12
            };
            _statusText.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            Grid.SetRow(_statusText, 2);
            root.Children.Add(_statusText);

            var buttons = new WrapPanel { HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
            Grid.SetRow(buttons, 3);

            var btnOpenLinks = new Button
            {
                Content = "Open Source Pages",
                Padding = new Thickness(12, 7, 12, 7),
                Margin = new Thickness(0, 0, 8, 4)
            };
            btnOpenLinks.Click += (_, _) => OpenAllSources();
            buttons.Children.Add(btnOpenLinks);

            _btnReimportRoa = new Button
            {
                Content = "Re-import Subscribed RoA",
                Padding = new Thickness(12, 7, 12, 7),
                Margin = new Thickness(0, 0, 8, 4)
            };
            _btnReimportRoa.Click += async (_, _) => await ReimportSubscribedRoaAsync();
            buttons.Children.Add(_btnReimportRoa);

            _btnRemove = new Button
            {
                Content = fromManifestOrPack ? "Clear Manifest" : "Remove Unavailable Copies",
                Padding = new Thickness(12, 7, 12, 7),
                Margin = new Thickness(0, 0, 8, 4)
            };
            _btnRemove.Click += (_, _) => RemoveUnavailable();
            buttons.Children.Add(_btnRemove);

            var btnClose = new Button
            {
                Content = "Continue",
                Padding = new Thickness(14, 7, 14, 7),
                Margin = new Thickness(0, 0, 0, 4),
                IsDefault = true
            };
            btnClose.Click += (_, _) => Close();
            buttons.Children.Add(btnClose);

            root.Children.Add(buttons);
            Content = root;

            RenderRows();
        }

        private void RenderRows()
        {
            _listPanel.Children.Clear();
            var hasRoa = _items.Any(i => i.Source == "roa_workshop" && !string.IsNullOrWhiteSpace(i.SourceId));
            _btnReimportRoa.Visibility = hasRoa ? Visibility.Visible : Visibility.Collapsed;

            foreach (var item in _items)
            {
                var row = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var meta = new StackPanel();
                var title = new TextBlock
                {
                    Text = $"{item.Name} ({item.Kind})",
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 13
                };
                title.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
                meta.Children.Add(title);

                var subText = item.SourceDisplay
                    + (string.IsNullOrWhiteSpace(item.Author) ? "" : $" · by {item.Author}")
                    + (string.IsNullOrWhiteSpace(item.SourceId) ? "" : $" · ID {item.SourceId}");
                var sub = new TextBlock
                {
                    Text = subText,
                    FontSize = 11.5
                };
                sub.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
                meta.Children.Add(sub);
                Grid.SetColumn(meta, 0);
                row.Children.Add(meta);

                if (!string.IsNullOrWhiteSpace(item.SourceUrl))
                {
                    var btn = new Button
                    {
                        Content = "Open Source",
                        Padding = new Thickness(10, 4, 10, 4),
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(8, 0, 0, 0)
                    };
                    var url = item.SourceUrl;
                    btn.Click += (_, _) => OpenUrl(url);
                    Grid.SetColumn(btn, 1);
                    row.Children.Add(btn);
                }

                var border = new Border
                {
                    Padding = new Thickness(10, 8, 10, 8),
                    Margin = new Thickness(0, 0, 0, 6),
                    CornerRadius = new CornerRadius(6),
                    BorderThickness = new Thickness(1),
                    BorderBrush = new SolidColorBrush(Color.FromArgb(45, 255, 255, 255)),
                    Child = row
                };
                _listPanel.Children.Add(border);
            }
        }

        private void OpenAllSources()
        {
            var urls = _items
                .Select(i => i.SourceUrl)
                .Where(u => !string.IsNullOrWhiteSpace(u))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(10)
                .ToList();
            if (urls.Count == 0)
            {
                _statusText.Text = "No direct source links were recorded for these items.";
                return;
            }
            foreach (var url in urls)
                OpenUrl(url);
            _statusText.Text = $"Opened {urls.Count} source page(s) in your browser.";
        }

        private async Task ReimportSubscribedRoaAsync()
        {
            _btnReimportRoa.IsEnabled = false;
            _statusText.Text = "Checking local Steam Workshop subscriptions for Rivals of Aether…";
            var imported = 0;
            var missing = 0;
            try
            {
                var roaItems = _items.Where(i => i.Source == "roa_workshop" && !string.IsNullOrWhiteSpace(i.SourceId)).ToList();
                var buddiesScanned = roaItems.Any(i => i.Kind == "buddy")
                    ? await Task.Run(() => RoaBuddyScanner.ScanBuddies(_shellRoot))
                    : new List<RoaWorkshopBuddyInfo>();

                var completed = new List<PortedItemRef>();
                foreach (var item in roaItems)
                {
                    var localDir = RoaWorkshopSearchService.FindLocalWorkshopItemDir(item.SourceId);
                    if (string.IsNullOrWhiteSpace(localDir))
                    {
                        missing++;
                        continue;
                    }

                    if (item.Kind == "buddy")
                    {
                        var match = buddiesScanned.FirstOrDefault(b =>
                            string.Equals(b.WorkshopId, item.SourceId, StringComparison.OrdinalIgnoreCase));
                        if (match != null)
                        {
                            _statusText.Text = $"Re-importing RoA buddy '{item.Name}'…";
                            await RoaBuddyImporter.ImportAsync(_shellRoot, match);
                            imported++;
                            completed.Add(item);
                        }
                        else
                        {
                            missing++;
                        }
                    }
                    else
                    {
                        _statusText.Text = $"Re-porting RoA stage '{item.Name}'…";
                        var receipt = new OneClickReceipt { ExtractedRoot = "", DeleteExtractOnCleanup = false };
                        var suggestedId = CrusadeStageParser.SanitizeId(item.Name);
                        receipt.Items.Add(new OneClickItem
                        {
                            Kind = OneClickKind.Stage,
                            ExternalStageKind = ExternalStageSourceKind.RivalsOfAether,
                            ExternalStageRoot = localDir,
                            RoaWorkshopId = item.SourceId,
                            RelativePath = localDir,
                            FullPath = localDir,
                            Id = string.IsNullOrWhiteSpace(suggestedId) ? "roa_" + item.SourceId : suggestedId,
                            OriginalName = item.Name,
                            DisplayName = item.Name,
                            HasExplicitName = true,
                            Selected = true,
                            Note = "Ported from Rivals of Aether"
                        });
                        await OneClickReceive.InstallAsync(_shellRoot, receipt, receipt.Items);
                        imported++;
                        completed.Add(item);
                    }
                }

                foreach (var c in completed)
                    _items.Remove(c);
                if (_items.Count == 0 && _fromManifestOrPack)
                    PortedContentService.ClearPortedManifest(_shellRoot);

                RenderRows();
                _statusText.Text = imported > 0
                    ? $"Re-imported {imported} RoA item(s)." + (missing > 0 ? $" {missing} item(s) not subscribed in Steam Workshop yet." : "")
                    : "None of the listed RoA Workshop items were found in your local Steam Workshop folder. Make sure you own Rivals of Aether on Steam and subscribe to them first.";
            }
            catch (Exception ex)
            {
                _statusText.Text = "Re-import error: " + ex.Message;
            }
            finally
            {
                _btnReimportRoa.IsEnabled = true;
            }
        }

        private void RemoveUnavailable()
        {
            var removed = 0;
            foreach (var item in _items.ToList())
            {
                if (!string.IsNullOrWhiteSpace(item.FolderPath) && Directory.Exists(item.FolderPath))
                {
                    PortedContentService.RemovePortedItem(_shellRoot, item);
                    removed++;
                }
            }
            PortedContentService.ClearPortedManifest(_shellRoot);
            _items.Clear();
            RenderRows();
            _statusText.Text = removed > 0
                ? $"Removed {removed} unavailable ported folder(s) and freed disk space."
                : "Cleared ported manifest.";
        }

        private static void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch { }
        }
    }
}
