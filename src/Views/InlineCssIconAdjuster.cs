using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SSF2ModManager.Services;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Cursors = System.Windows.Input.Cursors;
using Image = System.Windows.Controls.Image;
using Point = System.Windows.Point;
using Color = System.Windows.Media.Color;

namespace SSF2ModManager.Views
{
    /// <summary>
    /// Attaches inline portrait drag &amp; scroll-wheel zoom directly to a character CSS icon preview.
    /// Reuses <see cref="CssIconEditorService"/> so live rendering and saved <c>assets/select.png</c>
    /// match the full Edit CSS Icon editor pixel-for-pixel.
    /// </summary>
    public sealed class InlineCssIconAdjuster
    {
        private readonly Border _host;
        private readonly Image _image;
        private readonly string _shellRoot;
        private readonly string _characterFolder;
        private readonly Func<string?>? _getLabelOverride;
        private readonly Action<string>? _onStatus;

        private CssIconCharacterItem? _item;
        private Bitmap? _donor;
        private Bitmap? _bust;
        private CssIconTransform _transform = new();
        private bool _assetsLoaded;
        private bool _assetsLoading;
        private bool _assetsUnavailable;

        private bool _dragging;
        private bool _dragMoved;
        private Point _dragStart;
        private double _dragOriginX;
        private double _dragOriginY;

        private DispatcherTimer? _saveDebounce;
        private DispatcherTimer? _labelDebounce;
        private bool _disposed;
        private Brush? _origBorderBrush;
        private Thickness _origBorderThickness;

        private InlineCssIconAdjuster(
            Border host,
            Image image,
            string shellRoot,
            string characterFolder,
            Func<string?>? getLabelOverride,
            Action<string>? onStatus)
        {
            _host = host;
            _image = image;
            _shellRoot = shellRoot;
            _characterFolder = characterFolder;
            _getLabelOverride = getLabelOverride;
            _onStatus = onStatus;
            _origBorderBrush = host.BorderBrush;
            _origBorderThickness = host.BorderThickness;

            _host.Cursor = Cursors.SizeAll;
            _host.MouseEnter += OnMouseEnter;
            _host.MouseLeave += OnMouseLeave;
            _host.PreviewMouseLeftButtonDown += OnMouseLeftButtonDown;
            _host.PreviewMouseMove += OnMouseMove;
            _host.PreviewMouseLeftButtonUp += OnMouseLeftButtonUp;
            _host.PreviewMouseWheel += OnMouseWheel;
            _host.Unloaded += OnUnloaded;
        }

        public static InlineCssIconAdjuster Attach(
            Border host,
            Image image,
            string shellRoot,
            string characterFolder,
            Func<string?>? getLabelOverride = null,
            Action<string>? onStatus = null)
        {
            return new InlineCssIconAdjuster(host, image, shellRoot, characterFolder, getLabelOverride, onStatus);
        }

        private void OnMouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (_disposed) return;
            _origBorderBrush = _host.BorderBrush;
            _origBorderThickness = _host.BorderThickness;
            _host.BorderBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xA7, 0x26));
            _host.BorderThickness = new Thickness(1.5);
            _onStatus?.Invoke("Drag portrait to move • Scroll wheel to zoom • Double-click to reset");
            if (!_assetsLoaded && !_assetsLoading && !_assetsUnavailable)
                _ = EnsureAssetsAsync();
        }

        private void OnMouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (_disposed || _dragging) return;
            _host.BorderBrush = _origBorderBrush;
            _host.BorderThickness = _origBorderThickness;
        }

        private async void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_disposed) return;

            if (e.ClickCount >= 2)
            {
                e.Handled = true;
                if (!await EnsureAssetsAsync())
                    return;
                _transform = new CssIconTransform { FlipHorizontal = _transform.FlipHorizontal };
                RenderLive();
                SaveNow();
                _onStatus?.Invoke($"Reset CSS icon for {_item?.DisplayName ?? "character"}.");
                return;
            }

            e.Handled = true;
            if (!_assetsLoaded)
            {
                if (!await EnsureAssetsAsync() || _disposed)
                    return;
                if (Mouse.LeftButton != MouseButtonState.Pressed)
                    return;
            }

            _dragging = true;
            _dragMoved = false;
            _dragStart = Mouse.GetPosition(_host);
            _dragOriginX = _transform.OffsetX;
            _dragOriginY = _transform.OffsetY;
            _host.CaptureMouse();
        }

        private void OnMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (_disposed || !_dragging || !_assetsLoaded || _donor == null)
                return;

            var pos = e.GetPosition(_host);
            var viewW = Math.Max(24.0, _host.ActualWidth > 0 ? _host.ActualWidth : _host.Width);
            var viewH = Math.Max(24.0, _host.ActualHeight > 0 ? _host.ActualHeight : _host.Height);
            if (!double.IsFinite(viewW) || viewW <= 0) viewW = 56;
            if (!double.IsFinite(viewH) || viewH <= 0) viewH = 56;

            var scaleX = CssIconEditorService.ChipSize / viewW;
            var scaleY = CssIconEditorService.ChipSize / viewH;
            var dx = (pos.X - _dragStart.X) * scaleX;
            var dy = (pos.Y - _dragStart.Y) * scaleY;
            if (Math.Abs(dx) > 0.5 || Math.Abs(dy) > 0.5)
                _dragMoved = true;

            _transform.OffsetX = _dragOriginX + dx;
            _transform.OffsetY = _dragOriginY + dy;
            RenderLive();
        }

        private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_disposed || !_dragging)
                return;

            _dragging = false;
            _host.ReleaseMouseCapture();
            if (!_host.IsMouseOver)
            {
                _host.BorderBrush = _origBorderBrush;
                _host.BorderThickness = _origBorderThickness;
            }

            if (_dragMoved && _assetsLoaded)
                SaveNow();
        }

        private async void OnMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (_disposed) return;
            e.Handled = true;

            if (!await EnsureAssetsAsync())
                return;

            var factor = e.Delta > 0 ? 1.1 : 1.0 / 1.1;
            _transform.Zoom = Math.Clamp(_transform.Zoom * factor, 0.25, 4.0);
            RenderLive();
            ScheduleSave();
        }

        private async Task<bool> EnsureAssetsAsync()
        {
            if (_assetsLoaded)
                return true;
            if (_assetsUnavailable || _assetsLoading)
                return false;

            _assetsLoading = true;
            try
            {
                var shell = _shellRoot;
                var folder = _characterFolder;
                var loaded = await Task.Run(() =>
                {
                    var item = CssIconEditorService.LoadCharacterItem(folder);
                    var templatePath = CssIconEditorService.ResolveTemplatePath(shell);
                    if (item == null || string.IsNullOrWhiteSpace(templatePath) || !File.Exists(templatePath))
                        return ((CssIconCharacterItem?)null, (Bitmap?)null, (Bitmap?)null, new CssIconTransform());

                    var donor = CssIconEditorService.LoadBitmapUnlocked(templatePath);
                    Bitmap? bust = null;
                    if (!string.IsNullOrWhiteSpace(item.BustPath) && File.Exists(item.BustPath))
                    {
                        var raw = CssIconEditorService.LoadBitmapUnlocked(item.BustPath);
                        if (item.IsBeta && item.HasBaseRecolor)
                        {
                            bust = CssIconEditorService.ApplyBaseRecolor(raw, item.BaseRecolor);
                            raw.Dispose();
                        }
                        else
                        {
                            bust = raw;
                        }
                    }

                    var transform = CssIconEditorService.LoadSavedTransform(folder);
                    return (item, donor, bust, transform);
                });

                if (_disposed)
                {
                    loaded.Item2?.Dispose();
                    loaded.Item3?.Dispose();
                    return false;
                }

                if (loaded.Item1 == null || loaded.Item2 == null)
                {
                    _assetsUnavailable = true;
                    return false;
                }

                _item = loaded.Item1;
                _donor = loaded.Item2;
                _bust = loaded.Item3;
                _transform = loaded.Item4;
                _assetsLoaded = true;
                return true;
            }
            catch
            {
                _assetsUnavailable = true;
                return false;
            }
            finally
            {
                _assetsLoading = false;
            }
        }

        private string ActiveLabel()
        {
            var custom = _getLabelOverride?.Invoke()?.Trim();
            if (!string.IsNullOrWhiteSpace(custom))
                return custom!;
            return _item?.DisplayName ?? "";
        }

        private void RenderLive()
        {
            if (_disposed || _donor == null)
                return;
            try
            {
                using var rendered = CssIconEditorService.RenderChip(_donor, _bust, ActiveLabel(), _transform);
                _image.Source = ToBitmapSource(rendered);
                _image.Visibility = Visibility.Visible;
            }
            catch { /* ignore transient render issue */ }
        }

        public void RefreshLabelPreview(bool saveAfter = true)
        {
            if (_disposed) return;
            if (_labelDebounce == null)
            {
                _labelDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
                _labelDebounce.Tick += async (_, _) =>
                {
                    _labelDebounce.Stop();
                    if (_disposed) return;
                    if (await EnsureAssetsAsync() && !_disposed)
                    {
                        RenderLive();
                        if (saveAfter)
                            ScheduleSave();
                    }
                };
            }
            _labelDebounce.Stop();
            _labelDebounce.Start();
        }

        private void ScheduleSave()
        {
            if (_disposed) return;
            if (_saveDebounce == null)
            {
                _saveDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
                _saveDebounce.Tick += (_, _) =>
                {
                    _saveDebounce.Stop();
                    SaveNow();
                };
            }
            _saveDebounce.Stop();
            _saveDebounce.Start();
        }

        private void SaveNow()
        {
            if (_disposed || _item == null)
                return;
            _saveDebounce?.Stop();

            var item = _item;
            var shell = _shellRoot;
            var label = ActiveLabel();
            var snapshot = _transform.Clamp();
            var applyRecolor = item.IsBeta && item.HasBaseRecolor;

            _ = Task.Run(() =>
            {
                try
                {
                    CssIconEditorService.SaveCssIcon(shell, item, new CssIconSaveOptions
                    {
                        DisplayLabel = label,
                        ApplyBaseRecolor = applyRecolor,
                        Transform = snapshot
                    });
                    DebugLogger.Log($"[cssicon] inline save id={item.Id} zoom={snapshot.Zoom:0.##} x={snapshot.OffsetX:0.#} y={snapshot.OffsetY:0.#}");
                }
                catch (Exception ex)
                {
                    DebugLogger.Log($"[cssicon] inline save fail id={item.Id} {ex.Message}");
                }
            });
            _onStatus?.Invoke($"Saved CSS icon for {item.DisplayName} ({Math.Round(snapshot.Zoom * 100)}%).");
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            _disposed = true;
            _saveDebounce?.Stop();
            _saveDebounce = null;
            _labelDebounce?.Stop();
            _labelDebounce = null;
            _donor?.Dispose();
            _donor = null;
            _bust?.Dispose();
            _bust = null;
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
    }
}
