using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using SSF2ModManager.Services;
using MessageBox = System.Windows.MessageBox;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;

namespace SSF2ModManager.Views
{
    public partial class CharacterAssetsWindow : Window
    {
        private readonly string _folder;
        private readonly string _assetsPath;
        private readonly string? _fighterPath;
        private readonly string _workDir;
        private int _slotLoadToken;
        private bool _suppressFighterPick;
        private bool _suppressPortraitSub;
        private string? _preferredSeriesIcon;

        private static readonly ExpansionAssetSlot[] PortraitSubs =
        {
            new("cssp", "Shared PA (cssp)", "cssp"),
            new("classic", "Classic", "classic"),
            new("event", "Event", "event"),
            new("allstar", "All-Star", "allstar"),
            new("classic_trophy", "Trophy", "classic_trophy"),
        };

        public CharacterAssetsWindow(string characterFolder)
        {
            if (string.IsNullOrWhiteSpace(characterFolder) || !Directory.Exists(characterFolder))
                throw new DirectoryNotFoundException("Character folder not found: " + characterFolder);

            _folder = characterFolder;
            _assetsPath = ExpansionAssetsEditor.AssetsPath(characterFolder);
            if (!File.Exists(_assetsPath))
                throw new FileNotFoundException("assets.swf not found in " + characterFolder, _assetsPath);

            _fighterPath = ExpansionAssetsEditor.FighterSwfPath(characterFolder);
            _workDir = Path.Combine(Path.GetTempPath(), "ssf2mm-char-assets-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_workDir);

            InitializeComponent();

            var id = Path.GetFileName(characterFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            var display = ExpansionAssetsEditor.DisplayNameForFolder(characterFolder);
            Title = "Character assets — " + display;
            TxtHeader.Text = display + " (" + id + "). Place art over the greyed placeholder. Drag to move · scroll to scale · Ctrl+scroll for pixel zoom.";

            ArtCanvas.PreviewMode = ArtPlacementPreviewMode.Plain;
            ArtCanvas.DisplayName = display;

            if (!string.IsNullOrEmpty(_fighterPath) && File.Exists(_fighterPath))
            {
                try
                {
                    var art = ExpansionArtIdentityResolver.ResolveFile(_fighterPath);
                    _preferredSeriesIcon = art.SeriesIcon;
                }
                catch { /* ignore */ }
            }

            Loaded += async (_, _) => await InitAsync();
            Closed += (_, _) =>
            {
                try { Directory.Delete(_workDir, recursive: true); } catch { /* ignore */ }
            };
        }

        private async Task InitAsync()
        {
            try
            {
                TxtStatus.Text = "Loading modes…";
                var slots = ExpansionAssetsEditor.ListEditorModes(_assetsPath);
                CmbSlot.ItemsSource = slots;
                if (slots.Count > 0)
                {
                    var select = slots.FirstOrDefault(s => s.Key.Equals("select", StringComparison.OrdinalIgnoreCase));
                    CmbSlot.SelectedItem = select ?? slots[0];
                }

                _suppressPortraitSub = true;
                CmbPortraitSub.ItemsSource = PortraitSubs;
                CmbPortraitSub.SelectedIndex = 0;
                _suppressPortraitSub = false;

                var icons = ExpansionAssetsEditor.ListSeriesIconChoices(
                    ShellWorkspaceService.FindBuildFolder(), _preferredSeriesIcon);
                CmbSeriesIcon.ItemsSource = icons;
                if (!string.IsNullOrWhiteSpace(_preferredSeriesIcon)
                    && icons.Any(i => i.Equals(_preferredSeriesIcon, StringComparison.OrdinalIgnoreCase)))
                    CmbSeriesIcon.Text = _preferredSeriesIcon;
                else if (icons.Count > 0)
                    CmbSeriesIcon.SelectedIndex = 0;

                _suppressFighterPick = true;
                var bitmaps = string.IsNullOrEmpty(_fighterPath)
                    ? Array.Empty<FighterBitmapRow>()
                    : await Task.Run(() => ExpansionAssetsEditor.ListFighterBitmaps(_fighterPath));
                CmbFighterBitmap.ItemsSource = bitmaps;
                if (bitmaps.Count > 0)
                    CmbFighterBitmap.SelectedIndex = 0;
                _suppressFighterPick = false;

                UpdateModePanels();
                TxtStatus.Text = bitmaps.Count == 0
                    ? "No fighter bitmaps found. Load a PNG or open assets.swf in JPEXS."
                    : bitmaps.Count + " fighter bitmap(s). Largest is selected for PA.";
            }
            catch (Exception ex)
            {
                TxtStatus.Text = ex.Message;
            }
        }

        private string CurrentModeKey =>
            CmbSlot.SelectedItem is ExpansionAssetSlot slot ? slot.Key : "";

        private string? CurrentPortraitLinkage =>
            CmbPortraitSub.SelectedItem is ExpansionAssetSlot sub ? sub.Linkage : "cssp";

        private void UpdateModePanels()
        {
            var key = CurrentModeKey;
            var isIcon = key.Equals("icon", StringComparison.OrdinalIgnoreCase);
            var isStock = key.Equals("stock", StringComparison.OrdinalIgnoreCase);
            var isPortrait = key.Equals("portrait", StringComparison.OrdinalIgnoreCase);
            var isSelect = key.Equals("select", StringComparison.OrdinalIgnoreCase);

            PanelFighterBitmap.Visibility = (isIcon || isStock)
                ? Visibility.Collapsed
                : Visibility.Visible;
            PanelSeriesIcon.Visibility = isIcon ? Visibility.Visible : Visibility.Collapsed;
            PanelPortraitSub.Visibility = isPortrait ? Visibility.Visible : Visibility.Collapsed;

            ArtCanvas.PreviewMode = isSelect
                ? ArtPlacementPreviewMode.CssChip
                : (isPortrait && string.Equals(CurrentPortraitLinkage, "event", StringComparison.OrdinalIgnoreCase)
                    ? ArtPlacementPreviewMode.EventPa
                    : ArtPlacementPreviewMode.Plain);
        }

        private async void CmbSlot_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbSlot.SelectedItem is not ExpansionAssetSlot slot)
                return;
            UpdateModePanels();
            await LoadPlaceholderForCurrentAsync();

            if ((slot.Key.Equals("portrait", StringComparison.OrdinalIgnoreCase)
                 || slot.Key.Equals("select", StringComparison.OrdinalIgnoreCase))
                && CmbFighterBitmap.Items.Count > 0
                && CmbFighterBitmap.SelectedIndex != 0)
            {
                _suppressFighterPick = true;
                CmbFighterBitmap.SelectedIndex = 0;
                _suppressFighterPick = false;
            }
        }

        private async void CmbPortraitSub_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressPortraitSub)
                return;
            if (!CurrentModeKey.Equals("portrait", StringComparison.OrdinalIgnoreCase))
                return;
            UpdateModePanels();
            await LoadPlaceholderForCurrentAsync();
        }

        private async Task LoadPlaceholderForCurrentAsync()
        {
            var key = CurrentModeKey;
            if (string.IsNullOrEmpty(key))
                return;
            if (key.Equals("portrait", StringComparison.OrdinalIgnoreCase))
            {
                var link = CurrentPortraitLinkage ?? "cssp";
                await LoadPlaceholderLinkageAsync(link);
            }
            else
                await LoadPlaceholderAsync(key);
        }

        private async Task LoadPlaceholderAsync(string slotKey)
        {
            var token = ++_slotLoadToken;
            TxtStatus.Text = "Loading placeholder…";
            var dest = Path.Combine(_workDir, slotKey + "_placeholder.png");
            try
            {
                var path = await ExpansionAssetsEditor.ExportSlotPngAsync(
                    _assetsPath, slotKey, dest).ConfigureAwait(true);
                if (token != _slotLoadToken)
                    return;
                if (path != null && File.Exists(path))
                {
                    ArtCanvas.LoadPlaceholder(path);
                    TxtStatus.Text = "Placeholder ready.";
                }
                else
                {
                    ArtCanvas.LoadPlaceholder(null);
                    TxtStatus.Text = "Could not export placeholder for " + slotKey + ".";
                }
            }
            catch (Exception ex)
            {
                if (token == _slotLoadToken)
                    TxtStatus.Text = ex.Message;
            }
        }

        private async Task LoadPlaceholderLinkageAsync(string linkage)
        {
            var token = ++_slotLoadToken;
            TxtStatus.Text = "Loading placeholder…";
            var dest = Path.Combine(_workDir, linkage + "_placeholder.png");
            try
            {
                var path = await ExpansionAssetsEditor.ExportLinkagePngAsync(
                    _assetsPath, linkage, dest).ConfigureAwait(true);
                if (token != _slotLoadToken)
                    return;
                if (path != null && File.Exists(path))
                {
                    ArtCanvas.LoadPlaceholder(path);
                    TxtStatus.Text = "Placeholder ready (" + linkage + ").";
                }
                else
                {
                    ArtCanvas.LoadPlaceholder(null);
                    TxtStatus.Text = "Could not export placeholder for " + linkage + ".";
                }
            }
            catch (Exception ex)
            {
                if (token == _slotLoadToken)
                    TxtStatus.Text = ex.Message;
            }
        }

        private void CmbFighterBitmap_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressFighterPick)
                return;
            if (CmbFighterBitmap.SelectedItem is not FighterBitmapRow row)
                return;
            if (row.Bgra == null || row.Width < 1 || row.Height < 1)
            {
                TxtStatus.Text = "That bitmap has no decoded pixels.";
                return;
            }
            try
            {
                var png = Path.Combine(_workDir, "fighter_" + row.CharacterId + ".png");
                ExpansionAssetsEditor.WriteBgraPng(png, row.Bgra, row.Width, row.Height);
                ArtCanvas.SetTransform(null);
                ArtCanvas.LoadOverlay(png);
                ArtCanvas.FitOverlay();
                TxtStatus.Text = "Loaded fighter bitmap " + row.Label + ".";
            }
            catch (Exception ex)
            {
                TxtStatus.Text = ex.Message;
            }
        }

        private async void BtnUseSeriesIcon_Click(object sender, RoutedEventArgs e)
        {
            var name = (CmbSeriesIcon.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Pick a series icon name.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            try
            {
                TxtStatus.Text = "Exporting " + name + "…";
                IsEnabled = false;
                var dest = Path.Combine(_workDir, "series_" + name + ".png");
                var assets = new CharacterAssetService();
                var root = ShellWorkspaceService.FindBuildFolder();
                string? path = null;
                if (!string.IsNullOrWhiteSpace(root))
                {
                    path = await assets.ExportSeriesSymbolPngAsync(
                        root, name, dest, null, null, default);
                }
                if ((path == null || !File.Exists(path))
                    && !string.IsNullOrEmpty(_fighterPath)
                    && File.Exists(_fighterPath))
                {
                    // Fall back: export from this fighter when the symbol lives there.
                    path = await ExpansionAssetsEditor.ExportLinkagePngAsync(
                        _fighterPath, name, dest);
                }
                if (path == null || !File.Exists(path))
                {
                    TxtStatus.Text = "Could not export series icon " + name + ".";
                    MessageBox.Show("Could not export " + name + " from Shell or the fighter SWF.",
                        Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                ArtCanvas.SetTransform(null);
                ArtCanvas.LoadOverlay(path);
                ArtCanvas.FitOverlay();
                TxtStatus.Text = "Loaded series icon " + name + ".";
            }
            catch (Exception ex)
            {
                TxtStatus.Text = ex.Message;
                MessageBox.Show(ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                IsEnabled = true;
            }
        }

        private void BtnLoadPng_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Load art PNG",
                Filter = "Images|*.png;*.jpg;*.jpeg;*.gif;*.bmp|All files|*.*"
            };
            if (dlg.ShowDialog(this) != true)
                return;
            try
            {
                var dest = Path.Combine(_workDir, "overlay.png");
                File.Copy(dlg.FileName, dest, overwrite: true);
                ArtCanvas.SetTransform(null);
                ArtCanvas.LoadOverlay(dest);
                ArtCanvas.FitOverlay();
                TxtStatus.Text = "Loaded " + Path.GetFileName(dlg.FileName) + ".";
            }
            catch (Exception ex)
            {
                TxtStatus.Text = ex.Message;
            }
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e) => ArtCanvas.ClearOverlay();
        private void BtnFit_Click(object sender, RoutedEventArgs e) => ArtCanvas.FitOverlay();
        private void BtnReset_Click(object sender, RoutedEventArgs e) => ArtCanvas.ResetTransform();

        private void ChkFlip_Changed(object sender, RoutedEventArgs e)
        {
            ArtCanvas.FlipH = ChkFlipH.IsChecked == true;
            ArtCanvas.FlipV = ChkFlipV.IsChecked == true;
        }

        private async void BtnApply_Click(object sender, RoutedEventArgs e)
        {
            if (CmbSlot.SelectedItem is not ExpansionAssetSlot slot)
            {
                MessageBox.Show("Pick a mode.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var flat = Path.Combine(_workDir, "apply_" + slot.Key + ".png");
            try
            {
                ArtCanvas.ExportFlattenedPng(flat);
                if (!File.Exists(flat) || new FileInfo(flat).Length < 32)
                {
                    MessageBox.Show("Load art before Apply.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                TxtStatus.Text = "Applying…";
                IsEnabled = false;
                var progress = new Progress<string>(m => TxtStatus.Text = m);
                string? portraitOverride = null;
                if (slot.Key.Equals("portrait", StringComparison.OrdinalIgnoreCase))
                    portraitOverride = CurrentPortraitLinkage;
                await ExpansionAssetsEditor.ApplySlotAsync(
                    _assetsPath, slot.Key, flat, progress, default, portraitOverride);

                // Keep assets/ sources in sync; select re-assemble refreshes DefineText fit.
                var assetsDir = Path.Combine(_folder, "assets");
                Directory.CreateDirectory(assetsDir);
                if (slot.Key.Equals("select", StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(flat, Path.Combine(assetsDir, CssSelectChipPng.SelectSrcFileName), overwrite: true);
                    await ExpansionAssetsBootstrap.AssembleFromFolderAsync(_folder, progress)
                        .ConfigureAwait(true);
                }
                else if (slot.Key.Equals("portrait", StringComparison.OrdinalIgnoreCase)
                         || slot.Key.Equals("cssp", StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(flat, Path.Combine(assetsDir, "cssp.png"), overwrite: true);
                }
                else if (slot.Key.Equals("icon", StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(flat, Path.Combine(assetsDir, "icon.png"), overwrite: true);
                }
                else if (slot.Key.Equals("stock", StringComparison.OrdinalIgnoreCase)
                         || slot.Key.Equals("charselect", StringComparison.OrdinalIgnoreCase))
                {
                    var destName = slot.Key.Equals("stock", StringComparison.OrdinalIgnoreCase)
                        ? "stock.png" : "charselect.png";
                    File.Copy(flat, Path.Combine(assetsDir, destName), overwrite: true);
                }

                if (slot.Key.Equals("icon", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        var iconName = (CmbSeriesIcon.Text ?? "").Trim();
                        if (!string.IsNullOrWhiteSpace(iconName))
                        {
                            var info = ExpansionInfo.Load(_folder);
                            info["seriesIcon"] = iconName;
                            ExpansionInfo.Save(_folder, info);
                            var legacy = Path.Combine(_folder, "css_meta.json");
                            if (File.Exists(legacy))
                            {
                                try { File.Delete(legacy); } catch { /* ignore */ }
                            }
                        }
                    }
                    catch { /* ignore */ }
                }

                await LoadPlaceholderForCurrentAsync();
                ArtCanvas.ClearOverlay();
                TxtStatus.Text = "Applied " + slot.DisplayName + ".";
                MessageBox.Show("Updated assets/ for " + slot.DisplayName + ".", Title,
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                TxtStatus.Text = ex.Message;
                MessageBox.Show(ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                IsEnabled = true;
            }
        }

        private void BtnOpenJpexs_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ExpansionAssetsEditor.OpenInJpexs(_assetsPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
    }
}
