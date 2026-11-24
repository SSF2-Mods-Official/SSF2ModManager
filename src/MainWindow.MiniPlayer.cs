using SSF2ModManager.Dialogs;
using SSF2ModManager.Models;
using SSF2ModManager.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using MessageBox = System.Windows.MessageBox;
using Button = System.Windows.Controls.Button;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using WpfRectangle = System.Windows.Shapes.Rectangle;

namespace SSF2ModManager
{
    public partial class MainWindow
    {
        private bool _miniPlayerLoading;
        private bool _miniSeekDragging;
        private DateTime _lastMiniSeekUtc = DateTime.MinValue;
        private DateTime _suppressMiniProgressUntilUtc = DateTime.MinValue;
        private async System.Threading.Tasks.Task PlayCachedSongAsync(CachedSongInfo song, IEnumerable<CachedSongInfo>? queue = null)
        {
            StopMusicPreview();
            _miniPlayerLoading = true;
            if (FindName("TxtMiniPlayerTrack") is TextBlock track)
                track.Text = "Loading track…";
            if (FindName("TxtMiniPlayerArtist") is TextBlock artist)
            {
                artist.Text = song.DisplayLabel;
                artist.Visibility = Visibility.Visible;
            }

            try
            {
                var path = await _musicCacheSvc.EnsurePreviewMp3Async(song, new Progress<string>(SetMappingsStatus));
                if (path == null || !File.Exists(path))
                    throw new InvalidOperationException($"Could not extract audio for '{song.DisplayLabel}'.");

                // Prefer currently filtered library as the next/prev context.
                var q = (queue ?? (_filteredLibrarySongs.Count > 0 ? _filteredLibrarySongs : new List<CachedSongInfo> { song })).ToList();
                if (!q.Any(s => s.Id.Equals(song.Id, StringComparison.OrdinalIgnoreCase)))
                    q.Insert(0, song);
                RememberLastPlayed(song, q);
                if (_musicCache != null) _musicCacheSvc.Save(_musicCache);
                _appPlayer.PlayTrack(song, q);
                SetMappingsStatus($"Playing: {song.DisplayLabel}");
            }
            finally
            {
                _miniPlayerLoading = false;
                UpdateMiniPlayerUi();
            }
        }

        private void RememberLastPlayed(CachedSongInfo song, IReadOnlyList<CachedSongInfo> queue)
        {
            if (_musicCache == null) return;
            _musicCache.LastPlayedSongId = song.Id;
            _musicCache.LastPlayedQueueIds = queue.Select(s => s.Id).ToList();
        }

        private void UpdateMiniPlayerUi()
        {
            var cur = _appPlayer.Current;
            if (FindName("TxtMiniPlayerTrack") is TextBlock track)
            {
                if (_miniPlayerLoading && cur == null)
                    track.Text = "Loading track…";
                else
                    track.Text = cur == null ? "No track playing" : (string.IsNullOrWhiteSpace(cur.Name) ? cur.Id : cur.Name);
            }
            if (FindName("TxtMiniPlayerArtist") is TextBlock artist)
            {
                var a = cur?.Artist ?? "";
                if (_miniPlayerLoading && cur == null) a = "Please wait";
                artist.Text = a;
                artist.Visibility = string.IsNullOrWhiteSpace(a) ? Visibility.Collapsed : Visibility.Visible;
            }
            if (FindName("MiniPlayerVisualizer") is Canvas viz)
                viz.Visibility = (_appPlayer.IsPlaying || cur != null) ? Visibility.Visible : Visibility.Collapsed;
            if (FindName("BtnMiniPlayerPlay") is Button play)
                play.Content = _appPlayer.IsPlaying ? "⏸" : "▶";
            if (FindName("BtnMiniPlayerLoop") is Button loop)
            {
                loop.Content = _appPlayer.RepeatMode switch
                {
                    MusicRepeatMode.One => "🔂",
                    MusicRepeatMode.All => "🔁",
                    MusicRepeatMode.Shuffle => "🔀",
                    _ => "➡"
                };
                loop.ToolTip = _appPlayer.RepeatMode switch
                {
                    MusicRepeatMode.One => "Loop: one track (seamless)",
                    MusicRepeatMode.All => "Loop: playlist in order",
                    MusicRepeatMode.Shuffle => "Loop: playlist shuffled",
                    _ => "Loop: off"
                };
            }
            if (FindName("BtnMiniPlayerExtend") is Button ext)
            {
                ext.ToolTip = _appPlayer.IsExtending
                    ? $"Extending to {FormatTrackTime(_appPlayer.DisplayDuration)} — click for options"
                    : "Extend loop";
            }
            UpdateMiniPlayerProgress();
        }

        private static string FormatTrackTime(TimeSpan t)
        {
            if (t < TimeSpan.Zero) t = TimeSpan.Zero;
            return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"m\:ss");
        }

        private void UpdateMiniPlayerProgress()
        {
            var pos = _appPlayer.Position;
            var displayDur = _appPlayer.DisplayDuration;
            if (FindName("TxtMiniPlayerDuration") is TextBlock tDur)
                tDur.Text = displayDur > TimeSpan.Zero ? FormatTrackTime(displayDur) : "0:00";

            // While scrubbing / right after a seek, don't let the timer yank the thumb back.
            if (_miniSeekDragging || DateTime.UtcNow < _suppressMiniProgressUntilUtc)
            {
                if (FindName("TxtMiniPlayerTime") is TextBlock tHold && FindName("SldMiniPlayerSeek") is Slider sHold
                    && displayDur.TotalMilliseconds > 0)
                {
                    var holdMs = sHold.Value / 1000.0 * displayDur.TotalMilliseconds;
                    tHold.Text = FormatTrackTime(TimeSpan.FromMilliseconds(holdMs));
                }
                return;
            }

            if (FindName("TxtMiniPlayerTime") is TextBlock tPos)
                tPos.Text = FormatTrackTime(pos);
            if (FindName("SldMiniPlayerSeek") is Slider sld)
            {
                if (displayDur.TotalMilliseconds > 0)
                    sld.Value = Math.Clamp(pos.TotalMilliseconds / displayDur.TotalMilliseconds * 1000.0, 0, 1000);
                else
                    sld.Value = 0;
            }
        }

        private void ApplySeekFromSlider(double sliderValue, bool force = true)
        {
            var dur = _appPlayer.DisplayDuration;
            if (dur.TotalMilliseconds <= 0) return;
            if (!force && (DateTime.UtcNow - _lastMiniSeekUtc).TotalMilliseconds < 50)
                return;
            _lastMiniSeekUtc = DateTime.UtcNow;
            _suppressMiniProgressUntilUtc = DateTime.UtcNow.AddMilliseconds(1500);
            var ms = Math.Clamp(sliderValue, 0, 1000) / 1000.0 * dur.TotalMilliseconds;
            if (FindName("TxtMiniPlayerTime") is TextBlock tPos)
                tPos.Text = FormatTrackTime(TimeSpan.FromMilliseconds(ms));
            _appPlayer.SeekDisplay(TimeSpan.FromMilliseconds(ms));
        }

        private Slider? GetMiniSeekSlider() => FindName("SldMiniPlayerSeek") as Slider;

        private void SetSeekFromHitX(double x, double width, bool forceSeek)
        {
            var slider = GetMiniSeekSlider();
            if (slider == null) return;
            var ratio = Math.Clamp(x / Math.Max(1.0, width), 0, 1);
            slider.Value = slider.Minimum + ratio * (slider.Maximum - slider.Minimum);
            ApplySeekFromSlider(slider.Value, force: forceSeek);
        }

        private void EndMiniSeekDrag(UIElement? hitArea, bool seek)
        {
            if (seek && GetMiniSeekSlider() is Slider slider)
                ApplySeekFromSlider(slider.Value, force: true);
            if (hitArea != null && hitArea.IsMouseCaptured)
                hitArea.ReleaseMouseCapture();
            _miniSeekDragging = false;
            _suppressMiniProgressUntilUtc = DateTime.UtcNow.AddMilliseconds(1500);
        }

        private void UpdateMiniPlayerVisualizer()
        {
            if (FindName("MiniPlayerVisualizer") is not Canvas canvas) return;
            var w = canvas.ActualWidth;
            var h = canvas.ActualHeight;
            if (w <= 1 || h <= 1) return;
            var bars = _appPlayer.VisualizerBars;
            var n = bars.Length;
            var gap = 2.0;
            var barW = Math.Max(2, (w - gap * (n - 1)) / n);
            Brush fill;
            try { fill = (Brush)FindResource("AccentBrush"); }
            catch { fill = Brushes.DodgerBlue; }
            while (canvas.Children.Count < n)
            {
                canvas.Children.Add(new WpfRectangle
                {
                    RadiusX = 1.5,
                    RadiusY = 1.5
                });
            }
            for (var i = 0; i < n; i++)
            {
                if (canvas.Children[i] is not WpfRectangle rect) continue;
                rect.Fill = fill;
                var bh = Math.Max(2, bars[i] * h);
                rect.Width = barW;
                rect.Height = bh;
                Canvas.SetLeft(rect, i * (barW + gap));
                Canvas.SetTop(rect, h - bh);
            }
        }

        private void MiniSeekHitArea_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is not UIElement hit) return;
            _miniSeekDragging = true;
            var pos = e.GetPosition(hit);
            var width = hit is FrameworkElement fe ? fe.ActualWidth : 0;
            SetSeekFromHitX(pos.X, width, forceSeek: true);
            hit.CaptureMouse();
            e.Handled = true;
        }

        private void MiniSeekHitArea_PreviewMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (!_miniSeekDragging || sender is not UIElement hit) return;
            if (e.LeftButton != MouseButtonState.Pressed) return;
            var pos = e.GetPosition(hit);
            var width = hit is FrameworkElement fe ? fe.ActualWidth : 0;
            SetSeekFromHitX(pos.X, width, forceSeek: false);
        }

        private void MiniSeekHitArea_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            EndMiniSeekDrag(sender as UIElement, seek: true);
            e.Handled = true;
        }

        private void MiniSeekHitArea_LostMouseCapture(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (_miniSeekDragging)
                EndMiniSeekDrag(sender as UIElement, seek: true);
        }

        private async void MiniPlayerBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount < 2) return;
            // Ignore double-clicks on controls inside the bar.
            if (e.OriginalSource is DependencyObject d &&
                (FindAncestor<Button>(d) != null || FindAncestor<Slider>(d) != null))
                return;
            e.Handled = true;
            await OpenPlayMusicFromMiniPlayerAsync();
        }

        private static T? FindAncestor<T>(DependencyObject? start) where T : DependencyObject
        {
            while (start != null)
            {
                if (start is T match) return match;
                start = System.Windows.Media.VisualTreeHelper.GetParent(start);
            }
            return null;
        }

        private async System.Threading.Tasks.Task OpenPlayMusicFromMiniPlayerAsync()
        {
            try
            {
                var last = _settingsService?.GetPressorLastDirectory();
                if (!string.IsNullOrWhiteSpace(last))
                    SetMappingsInstallRoot(last!);
                else if (!string.IsNullOrWhiteSpace(TxtPressorInstallRoot.Text))
                    SetMappingsInstallRoot(TxtPressorInstallRoot.Text.Trim());

                SetActivePage("mappings");
                OpenCategory("music");
                ShowMapPanel("playMusic");
                if (_mappingsDoc == null)
                    await RefreshMappingsPageAsync();
                // Keep play music visible after refresh.
                OpenCategory("music");
                ShowMapPanel("playMusic");
                await EnsureMusicCacheAsync(force: false);
                BindPlayMusicLibrary();
                BindUserPlaylistsCombo();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Play music", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void AttachSystemMediaControls()
        {
            try
            {
                var hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd == IntPtr.Zero) return;
                _systemMedia.Attach(hwnd, _appPlayer, Dispatcher);
                _hwndSource = HwndSource.FromHwnd(hwnd);
                _hwndSource?.AddHook(WndProc);
            }
            catch (Exception ex)
            {
                DebugLogger.Error("Attach system media controls failed", ex);
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            // Backup path when the window is focused (SMTC covers the global case).
            const int wmAppCommand = 0x0319;
            if (msg != wmAppCommand) return IntPtr.Zero;

            int cmd = ((int)((long)lParam >> 16)) & 0xFFF;
            switch (cmd)
            {
                case 14: // APPCOMMAND_MEDIA_PLAY_PAUSE
                    _appPlayer.TogglePlayPause();
                    handled = true;
                    break;
                case 46: // APPCOMMAND_MEDIA_PLAY
                    _appPlayer.Play();
                    handled = true;
                    break;
                case 47: // APPCOMMAND_MEDIA_PAUSE
                    _appPlayer.Pause();
                    handled = true;
                    break;
                case 11: // APPCOMMAND_MEDIA_NEXTTRACK
                    _appPlayer.Next();
                    handled = true;
                    break;
                case 12: // APPCOMMAND_MEDIA_PREVIOUSTRACK
                    _appPlayer.Previous();
                    handled = true;
                    break;
                case 13: // APPCOMMAND_MEDIA_STOP
                    _appPlayer.Stop();
                    handled = true;
                    break;
            }
            return IntPtr.Zero;
        }

        private void BtnMiniPlayerPrev_Click(object sender, RoutedEventArgs e) => _appPlayer.Previous();
        private async void BtnMiniPlayerPlay_Click(object sender, RoutedEventArgs e)
        {
            if (_appPlayer.Current != null)
            {
                _appPlayer.TogglePlayPause();
                return;
            }
            try { await PlayDefaultOrLastAsync(); }
            catch (Exception ex)
            {
                _miniPlayerLoading = false;
                UpdateMiniPlayerUi();
                MessageBox.Show(ex.Message, "Play", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        private void BtnMiniPlayerNext_Click(object sender, RoutedEventArgs e) => _appPlayer.Next();
        private void BtnMiniPlayerLoop_Click(object sender, RoutedEventArgs e)
        {
            _appPlayer.ToggleRepeat();
            UpdateMiniPlayerUi();
        }

        private void BtnMiniPlayerExtend_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.ContextMenu != null)
            {
                btn.ContextMenu.PlacementTarget = btn;
                btn.ContextMenu.IsOpen = true;
            }
        }

        private void BtnPlayMusicExtendMenu_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.ContextMenu != null)
            {
                btn.ContextMenu.PlacementTarget = btn;
                btn.ContextMenu.IsOpen = true;
            }
        }

        private void MiniExtend15_Click(object sender, RoutedEventArgs e) => ApplyExtendMinutes(15);
        private void MiniExtend30_Click(object sender, RoutedEventArgs e) => ApplyExtendMinutes(30);
        private void MiniExtend60_Click(object sender, RoutedEventArgs e) => ApplyExtendMinutes(60);
        private void MiniExtendStop_Click(object sender, RoutedEventArgs e) => ApplyExtendMinutes(0);

        private void MiniExtendCustom_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new InputDialog("Extend track", "Minutes to keep looping (seamless):") { Owner = this };
            if (dlg.ShowDialog() != true) return;
            if (!int.TryParse(dlg.InputText.Trim(), out var mins) || mins <= 0)
            {
                MessageBox.Show("Enter a positive number of minutes.", "Extend", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            ApplyExtendMinutes(mins);
        }

        private void ApplyExtendMinutes(int minutes)
        {
            if (minutes <= 0)
            {
                _appPlayer.ExtendMinutes(0);
                SetMappingsStatus("Extend cleared — back to normal track length.");
                UpdateMiniPlayerUi();
                return;
            }
            if (_appPlayer.Current == null)
            {
                MessageBox.Show("Play a track first, then extend.", "Extend", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            _appPlayer.ExtendMinutes(minutes);
            SetMappingsStatus($"Extending current track for {minutes} minutes (seamless loop).");
            UpdateMiniPlayerUi();
        }

        private async System.Threading.Tasks.Task PlayDefaultOrLastAsync()
        {
            _miniPlayerLoading = true;
            UpdateMiniPlayerUi();

            try
            {
                var last = _settingsService?.GetPressorLastDirectory();
                if (!string.IsNullOrWhiteSpace(last))
                    SetMappingsInstallRoot(last!);
                else if (!string.IsNullOrWhiteSpace(TxtPressorInstallRoot.Text))
                    SetMappingsInstallRoot(TxtPressorInstallRoot.Text.Trim());
            }
            catch { /* ignore */ }

            var root = GetMappingsInstallRoot();
            if (string.IsNullOrWhiteSpace(root))
            {
                _miniPlayerLoading = false;
                UpdateMiniPlayerUi();
                throw new InvalidOperationException("Set a prepared install on the Mappings page first.");
            }

            // Go straight to Play Music (not the mappings hub).
            SetActivePage("mappings");
            OpenCategory("music");
            ShowMapPanel("playMusic");

            if (_mappingsDoc == null ||
                !string.Equals(_mappingsLoadedRoot, root, StringComparison.OrdinalIgnoreCase))
            {
                _mappingsDoc = await _mappingsEdit.LoadDocumentAsync(root!, exportIfMissing: true);
                _mappingsLoadedRoot = root;
            }

            OpenCategory("music");
            ShowMapPanel("playMusic");
            await EnsureMusicCacheAsync(force: false);
            BindPlayMusicLibrary();
            BindUserPlaylistsCombo();

            if (_musicCache == null || _musicCache.Songs.Count == 0)
                _musicCache = _musicCacheSvc.Load(root!) ?? _musicCache;

            var songs = (_musicCache?.Songs ?? new List<CachedSongInfo>())
                .Where(s => !string.IsNullOrWhiteSpace(s.SwfPath) && File.Exists(s.SwfPath))
                .ToList();
            if (songs.Count == 0)
            {
                _miniPlayerLoading = false;
                UpdateMiniPlayerUi();
                throw new InvalidOperationException("No playable songs found (SWF files missing under data/sound).");
            }

            try
            {
                var context = _filteredLibrarySongs.Count > 0 ? _filteredLibrarySongs : songs;
                if (!string.IsNullOrWhiteSpace(_musicCache?.LastPlayedSongId))
                {
                    var lastId = _musicCache!.LastPlayedSongId!;
                    var song = context.FirstOrDefault(s => s.Id.Equals(lastId, StringComparison.OrdinalIgnoreCase))
                               ?? songs.FirstOrDefault(s => s.Id.Equals(lastId, StringComparison.OrdinalIgnoreCase));
                    if (song != null)
                    {
                        await PlayCachedSongAsync(song, context);
                        return;
                    }
                }

                var pick = context[Random.Shared.Next(context.Count)];
                await PlayCachedSongAsync(pick, context);
            }
            finally
            {
                _miniPlayerLoading = false;
                UpdateMiniPlayerUi();
            }
        }

    }
}
