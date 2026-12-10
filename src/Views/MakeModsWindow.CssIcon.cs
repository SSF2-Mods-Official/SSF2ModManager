using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SSF2ModManager.Services;
using MessageBox = System.Windows.MessageBox;
using Point = System.Windows.Point;

namespace SSF2ModManager.Views
{
    public partial class MakeModsWindow
    {
        private List<CssIconCharacterItem> _cssIconChars = new();
        private Bitmap? _cssIconDonor;
        private Bitmap? _cssIconBust;
        private Bitmap? _cssIconBustRecolored;
        private string? _cssIconCustomImagePath;
        private string? _cssIconPendingSelectId;
        private readonly CssIconTransform _cssIconTransform = new();
        private bool _cssIconReady;
        private bool _cssIconLoading;
        private bool _cssIconDragging;
        private Point _cssIconDragStart;
        private double _cssIconDragOriginX;
        private double _cssIconDragOriginY;
        private bool _cssIconClosedHooked;

        private void BtnEditCssIcon_Click(object sender, RoutedEventArgs e)
        {
            _cssIconPendingSelectId = null;
            Show("editCssIcon", "Edit CSS icon");
        }

        private void BtnMakeCharEditCssIcon_Click(object sender, RoutedEventArgs e)
        {
            _cssIconPendingSelectId = !string.IsNullOrWhiteSpace(_lastCreatedCharFolder)
                ? Path.GetFileName(_lastCreatedCharFolder)
                : _lastCreatedCharId;
            Show("editCssIcon", "Edit CSS icon");
        }

        private void OpenEditCssIconForFolder(string folder)
        {
            _cssIconPendingSelectId = string.IsNullOrWhiteSpace(folder)
                ? null
                : Path.GetFileName(folder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            Show("editCssIcon", "Edit CSS icon");
        }

        private async void EnsureCssIconCharacters()
        {
            if (!_cssIconClosedHooked)
            {
                _cssIconClosedHooked = true;
                Closed += (_, _) => DisposeCssIconBitmaps();
            }

            TxtCssIconStatus.Text = "";
            var preferredId = _cssIconPendingSelectId
                ?? (CmbCssIconChar.SelectedItem as CssIconCharacterItem)?.Id;
            _cssIconPendingSelectId = null;

            List<CssIconCharacterItem> items;
            string? templatePath;
            try
            {
                (items, templatePath) = await Task.Run(() =>
                    (CssIconEditorService.ListExpansionCharacters(_shell),
                     CssIconEditorService.ResolveTemplatePath(_shell)));
            }
            catch (Exception ex)
            {
                SetCssIconStatus("Could not load characters: " + ex.Message, isError: true);
                return;
            }

            if (_panel != "editCssIcon")
                return;

            _cssIconChars = items;

            if (_cssIconDonor == null && !string.IsNullOrWhiteSpace(templatePath) && File.Exists(templatePath))
            {
                try
                {
                    _cssIconDonor = await Task.Run(() => CssIconEditorService.LoadBitmapUnlocked(templatePath));
                }
                catch (Exception ex)
                {
                    SetCssIconStatus("Could not load select.png template: " + ex.Message, isError: true);
                }
            }

            _cssIconLoading = true;
            try
            {
                CmbCssIconChar.ItemsSource = _cssIconChars;
                var hasAny = _cssIconChars.Count > 0;
                TxtCssIconEmpty.Visibility = hasAny ? Visibility.Collapsed : Visibility.Visible;
                GridCssIconEditor.Visibility = hasAny ? Visibility.Visible : Visibility.Collapsed;
                BtnCssIconSave.IsEnabled = hasAny && _cssIconDonor != null;

                if (hasAny)
                {
                    var match = !string.IsNullOrWhiteSpace(preferredId)
                        ? _cssIconChars.FirstOrDefault(c => string.Equals(c.Id, preferredId, StringComparison.OrdinalIgnoreCase))
                        : null;
                    CmbCssIconChar.SelectedItem = match ?? _cssIconChars[0];
                }
            }
            finally
            {
                _cssIconLoading = false;
            }

            _cssIconReady = true;
            if (CmbCssIconChar.SelectedItem is CssIconCharacterItem selected)
                await LoadSelectedCssIconCharacterAsync(selected);
        }

        private async void CmbCssIconChar_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_cssIconReady || _cssIconLoading)
                return;
            if (CmbCssIconChar.SelectedItem is CssIconCharacterItem item)
                await LoadSelectedCssIconCharacterAsync(item);
        }

        private async Task LoadSelectedCssIconCharacterAsync(CssIconCharacterItem item)
        {
            _cssIconLoading = true;
            try
            {
                _cssIconCustomImagePath = null;
                var saved = CssIconEditorService.LoadSavedTransform(item.FolderPath);
                _cssIconTransform.Zoom = saved.Zoom;
                _cssIconTransform.OffsetX = saved.OffsetX;
                _cssIconTransform.OffsetY = saved.OffsetY;
                _cssIconTransform.FlipHorizontal = saved.FlipHorizontal;

                TxtCssIconName.Text = item.DisplayName;
                ChkCssIconUpdateName.IsChecked = false;
                ChkCssIconReplacePortrait.IsChecked = false;
                ChkCssIconReplacePortrait.IsEnabled = false;
                ChkCssIconBaseRecolor.IsEnabled = item.HasBaseRecolor;
                ChkCssIconBaseRecolor.IsChecked = item.IsBeta && item.HasBaseRecolor;
                BtnCssIconRevertImage.IsEnabled = false;
                SldCssIconZoom.Value = saved.Zoom;
                ChkCssIconFlip.IsChecked = saved.FlipHorizontal;
                UpdateCssIconReadouts();
                TxtCssIconStatus.Text = "";
                TxtCssIconImageName.Text = !string.IsNullOrWhiteSpace(item.BustPath)
                    ? "Current: " + Path.GetFileName(item.BustPath)
                    : "No bust image found — choose a PNG to add one.";
            }
            finally
            {
                _cssIconLoading = false;
            }

            await LoadCssIconCurrentSelectAsync(item.SelectPath);
            await LoadCssIconBustBitmapAsync(item.BustPath, item.BaseRecolor);
            RenderCssIconPreview();
        }

        private async Task LoadCssIconCurrentSelectAsync(string? selectPath)
        {
            if (ImgCssIconCurrent == null || TxtCssIconCurrentMissing == null)
                return;

            if (string.IsNullOrWhiteSpace(selectPath) || !File.Exists(selectPath))
            {
                ImgCssIconCurrent.Source = null;
                TxtCssIconCurrentMissing.Visibility = Visibility.Visible;
                return;
            }

            try
            {
                var src = await Task.Run(() =>
                {
                    using var bmp = CssIconEditorService.LoadBitmapUnlocked(selectPath);
                    return ToBitmapSource(bmp);
                });
                ImgCssIconCurrent.Source = src;
                TxtCssIconCurrentMissing.Visibility = Visibility.Collapsed;
            }
            catch
            {
                ImgCssIconCurrent.Source = null;
                TxtCssIconCurrentMissing.Visibility = Visibility.Visible;
            }
        }

        private async Task LoadCssIconBustBitmapAsync(string? path, CssIconBaseRecolor? baseRecolor)
        {
            var old = _cssIconBust;
            _cssIconBust = null;
            old?.Dispose();

            var oldRec = _cssIconBustRecolored;
            _cssIconBustRecolored = null;
            oldRec?.Dispose();

            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return;

            try
            {
                var (raw, recolored) = await Task.Run(() =>
                {
                    var loaded = CssIconEditorService.LoadBitmapUnlocked(path);
                    var rec = baseRecolor?.HasEffect == true
                        ? CssIconEditorService.ApplyBaseRecolor(loaded, baseRecolor)
                        : null;
                    return (loaded, rec);
                });
                _cssIconBust = raw;
                _cssIconBustRecolored = recolored;
            }
            catch (Exception ex)
            {
                SetCssIconStatus("Could not load image: " + ex.Message, isError: true);
            }
        }

        private void RenderCssIconPreview()
        {
            if (ImgCssIconPreview == null || ImgCssIconActual == null || TxtCssIconName == null)
                return;
            if (_cssIconDonor == null)
            {
                ImgCssIconPreview.Source = null;
                ImgCssIconActual.Source = null;
                return;
            }

            try
            {
                var activeBust = ChkCssIconBaseRecolor?.IsChecked == true && _cssIconBustRecolored != null
                    ? _cssIconBustRecolored
                    : _cssIconBust;
                using var rendered = CssIconEditorService.RenderChip(
                    _cssIconDonor,
                    activeBust,
                    TxtCssIconName.Text,
                    _cssIconTransform);
                var src = ToBitmapSource(rendered);
                ImgCssIconPreview.Source = src;
                ImgCssIconActual.Source = src;
            }
            catch (Exception ex)
            {
                SetCssIconStatus("Preview failed: " + ex.Message, isError: true);
            }
        }

        private static BitmapSource ToBitmapSource(Bitmap bmp)
        {
            var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
            var data = bmp.LockBits(rect, ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try
            {
                var stride = Math.Abs(data.Stride);
                var bytes = new byte[stride * bmp.Height];
                Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
                var src = BitmapSource.Create(
                    bmp.Width,
                    bmp.Height,
                    96,
                    96,
                    PixelFormats.Bgra32,
                    null,
                    bytes,
                    stride);
                src.Freeze();
                return src;
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        private void UpdateCssIconReadouts()
        {
            if (TxtCssIconZoomVal != null)
                TxtCssIconZoomVal.Text = $"{Math.Round(_cssIconTransform.Zoom * 100)}%";
            if (TxtCssIconOffsetVal != null)
                TxtCssIconOffsetVal.Text = $"X: {Math.Round(_cssIconTransform.OffsetX)}  Y: {Math.Round(_cssIconTransform.OffsetY)}";
        }

        private void TxtCssIconName_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_cssIconReady || _cssIconLoading)
                return;
            RenderCssIconPreview();
        }

        private void SldCssIconZoom_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_cssIconReady || _cssIconLoading || SldCssIconZoom == null)
                return;
            _cssIconTransform.Zoom = SldCssIconZoom.Value;
            UpdateCssIconReadouts();
            RenderCssIconPreview();
        }

        private void ChkCssIconFlip_Changed(object sender, RoutedEventArgs e)
        {
            if (!_cssIconReady || _cssIconLoading || ChkCssIconFlip == null)
                return;
            _cssIconTransform.FlipHorizontal = ChkCssIconFlip.IsChecked == true;
            RenderCssIconPreview();
        }

        private void ChkCssIconBaseRecolor_Changed(object sender, RoutedEventArgs e)
        {
            if (!_cssIconReady || _cssIconLoading)
                return;
            RenderCssIconPreview();
        }

        private void BtnCssIconNudge_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not System.Windows.Controls.Button btn || btn.Tag is not string tag)
                return;
            var parts = tag.Split(',');
            if (parts.Length != 2 || !double.TryParse(parts[0], out var dx) || !double.TryParse(parts[1], out var dy))
                return;

            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
            {
                dx = Math.Sign(dx);
                dy = Math.Sign(dy);
            }

            _cssIconTransform.OffsetX += dx;
            _cssIconTransform.OffsetY += dy;
            UpdateCssIconReadouts();
            RenderCssIconPreview();
        }

        private void BtnCssIconReset_Click(object sender, RoutedEventArgs e)
        {
            _cssIconLoading = true;
            try
            {
                _cssIconTransform.Zoom = 1.0;
                _cssIconTransform.OffsetX = 0;
                _cssIconTransform.OffsetY = 0;
                _cssIconTransform.FlipHorizontal = false;
                SldCssIconZoom.Value = 1.0;
                ChkCssIconFlip.IsChecked = false;
                UpdateCssIconReadouts();
            }
            finally
            {
                _cssIconLoading = false;
            }
            RenderCssIconPreview();
        }

        private async void BtnCssIconChooseImage_Click(object sender, RoutedEventArgs e)
        {
            string? initialDir = null;
            if (CmbCssIconChar.SelectedItem is CssIconCharacterItem item)
            {
                var assetsDir = Path.Combine(item.FolderPath, "assets");
                if (Directory.Exists(assetsDir))
                    initialDir = assetsDir;
                else if (Directory.Exists(item.FolderPath))
                    initialDir = item.FolderPath;
            }

            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Choose portrait / bust image",
                Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files|*.*"
            };
            if (!string.IsNullOrWhiteSpace(initialDir))
                dlg.InitialDirectory = initialDir;
            if (dlg.ShowDialog() != true || string.IsNullOrWhiteSpace(dlg.FileName))
                return;

            _cssIconCustomImagePath = dlg.FileName;
            TxtCssIconImageName.Text = "New image: " + Path.GetFileName(dlg.FileName);
            BtnCssIconRevertImage.IsEnabled = true;
            ChkCssIconReplacePortrait.IsEnabled = true;
            TxtCssIconStatus.Text = "";

            var recolor = (CmbCssIconChar.SelectedItem as CssIconCharacterItem)?.BaseRecolor;
            await LoadCssIconBustBitmapAsync(_cssIconCustomImagePath, recolor);
            RenderCssIconPreview();
        }

        private async void BtnCssIconRevertImage_Click(object sender, RoutedEventArgs e)
        {
            if (CmbCssIconChar.SelectedItem is not CssIconCharacterItem item)
                return;
            _cssIconCustomImagePath = null;
            BtnCssIconRevertImage.IsEnabled = false;
            ChkCssIconReplacePortrait.IsChecked = false;
            ChkCssIconReplacePortrait.IsEnabled = false;
            TxtCssIconImageName.Text = !string.IsNullOrWhiteSpace(item.BustPath)
                ? "Current: " + Path.GetFileName(item.BustPath)
                : "No bust image found — choose a PNG to add one.";
            await LoadCssIconBustBitmapAsync(item.BustPath, item.BaseRecolor);
            RenderCssIconPreview();
        }

        private void BrdCssIconPreview_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _cssIconDragging = true;
            _cssIconDragStart = e.GetPosition(BrdCssIconPreview);
            _cssIconDragOriginX = _cssIconTransform.OffsetX;
            _cssIconDragOriginY = _cssIconTransform.OffsetY;
            BrdCssIconPreview.CaptureMouse();
        }

        private void BrdCssIconPreview_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (!_cssIconDragging)
                return;
            var cur = e.GetPosition(BrdCssIconPreview);
            var scaleToChip = CssIconEditorService.ChipSize / Math.Max(1.0, BrdCssIconPreview.ActualWidth);
            _cssIconTransform.OffsetX = _cssIconDragOriginX + (cur.X - _cssIconDragStart.X) * scaleToChip;
            _cssIconTransform.OffsetY = _cssIconDragOriginY + (cur.Y - _cssIconDragStart.Y) * scaleToChip;
            UpdateCssIconReadouts();
            RenderCssIconPreview();
        }

        private void BrdCssIconPreview_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_cssIconDragging)
                return;
            _cssIconDragging = false;
            BrdCssIconPreview.ReleaseMouseCapture();
        }

        private void BrdCssIconPreview_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            var step = e.Delta > 0 ? 0.10 : -0.10;
            var next = Math.Clamp(_cssIconTransform.Zoom + step, SldCssIconZoom.Minimum, SldCssIconZoom.Maximum);
            _cssIconLoading = true;
            try
            {
                _cssIconTransform.Zoom = next;
                SldCssIconZoom.Value = next;
                UpdateCssIconReadouts();
            }
            finally
            {
                _cssIconLoading = false;
            }
            RenderCssIconPreview();
            e.Handled = true;
        }

        private async void BtnCssIconSave_Click(object sender, RoutedEventArgs e)
        {
            if (CmbCssIconChar.SelectedItem is not CssIconCharacterItem item)
                return;

            var options = new CssIconSaveOptions
            {
                DisplayLabel = TxtCssIconName.Text,
                CustomBustPath = _cssIconCustomImagePath,
                ReplaceCharselect = ChkCssIconReplacePortrait.IsChecked == true && !string.IsNullOrWhiteSpace(_cssIconCustomImagePath),
                UpdateInfoDisplayName = ChkCssIconUpdateName.IsChecked == true,
                ApplyBaseRecolor = ChkCssIconBaseRecolor.IsChecked == true,
                Transform = _cssIconTransform.Clamp()
            };

            BtnCssIconSave.IsEnabled = false;
            SetCssIconStatus("Saving…", isError: false);
            try
            {
                var savedPath = await Task.Run(() => CssIconEditorService.SaveCssIcon(_shell, item, options));
                InvalidateRosterCache();
                await LoadCssIconCurrentSelectAsync(savedPath);

                var extras = new List<string>();
                if (options.ReplaceCharselect)
                    extras.Add("charselect.png");
                if (options.UpdateInfoDisplayName)
                    extras.Add("info.json");
                var suffix = extras.Count > 0 ? " + " + string.Join(", ", extras) : "";
                SetCssIconStatus($"Saved select.png{suffix}!", isError: false);

                if (options.ReplaceCharselect)
                {
                    _cssIconCustomImagePath = null;
                    BtnCssIconRevertImage.IsEnabled = false;
                    ChkCssIconReplacePortrait.IsChecked = false;
                    ChkCssIconReplacePortrait.IsEnabled = false;
                    TxtCssIconImageName.Text = "Current: charselect.png";
                }

                if (options.UpdateInfoDisplayName || options.ReplaceCharselect)
                {
                    var keepId = item.Id;
                    var refreshed = await Task.Run(() => CssIconEditorService.ListExpansionCharacters(_shell));
                    if (_panel == "editCssIcon")
                    {
                        _cssIconLoading = true;
                        try
                        {
                            _cssIconChars = refreshed;
                            CmbCssIconChar.ItemsSource = _cssIconChars;
                            var reselect = _cssIconChars.FirstOrDefault(c => string.Equals(c.Id, keepId, StringComparison.OrdinalIgnoreCase));
                            if (reselect != null)
                                CmbCssIconChar.SelectedItem = reselect;
                        }
                        finally
                        {
                            _cssIconLoading = false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                SetCssIconStatus("Save failed: " + ex.Message, isError: true);
                MessageBox.Show(ex.Message, "Edit CSS icon", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnCssIconSave.IsEnabled = _cssIconChars.Count > 0 && _cssIconDonor != null;
            }
        }

        private void BtnCssIconOpenAssets_Click(object sender, RoutedEventArgs e)
        {
            if (CmbCssIconChar.SelectedItem is not CssIconCharacterItem item)
                return;
            var assetsDir = Path.Combine(item.FolderPath, "assets");
            var dir = Directory.Exists(assetsDir) ? assetsDir : item.FolderPath;
            if (Directory.Exists(dir))
                Process.Start(new ProcessStartInfo("explorer.exe", dir) { UseShellExecute = true });
        }

        private void SetCssIconStatus(string text, bool isError)
        {
            TxtCssIconStatus.Text = text;
            TxtCssIconStatus.Foreground = isError
                ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xE0, 0x70, 0x70))
                : new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x6B, 0xD4, 0x8A));
        }

        private void DisposeCssIconBitmaps()
        {
            _cssIconBust?.Dispose();
            _cssIconBust = null;
            _cssIconBustRecolored?.Dispose();
            _cssIconBustRecolored = null;
            _cssIconDonor?.Dispose();
            _cssIconDonor = null;
        }
    }
}
