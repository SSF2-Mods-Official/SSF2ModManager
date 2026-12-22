using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using SSF2ModManager.Services.CharacterPorting;

namespace SSF2ModManager.Views
{
    public partial class RoaCharacterPickWindow : Window
    {
        private readonly List<RoaCharPickRow> _rows;
        private bool _updatingAll;

        public RoaCharacterPickWindow(IReadOnlyList<RoaWorkshopCharacterInfo> chars)
        {
            InitializeComponent();
            _rows = chars.Select(c => new RoaCharPickRow(c)).ToList();
            CmbSource.ItemsSource = new[] { "All Characters", "Steam Workshop", "Vanilla Rivals of Aether" };
            CmbSource.SelectedIndex = 0;
            ApplyFilter();
        }

        public List<RoaWorkshopCharacterInfo> SelectedCharacters() =>
            _rows.Where(r => r.Selected).Select(r => r.Character).ToList();

        private void ApplyFilter()
        {
            if (_rows == null) return;
            var q = (TxtFilter.Text ?? "").Trim();
            var srcIdx = CmbSource?.SelectedIndex ?? 0;
            IEnumerable<RoaCharPickRow> query = _rows;
            if (srcIdx == 1) query = query.Where(r => !r.Character.IsVanilla);
            else if (srcIdx == 2) query = query.Where(r => r.Character.IsVanilla);
            if (!string.IsNullOrEmpty(q))
            {
                query = query.Where(r =>
                    r.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || r.Character.Author.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || r.Character.WorkshopId.Contains(q, StringComparison.OrdinalIgnoreCase));
            }
            LstCharacters.ItemsSource = query.ToList();
        }

        private void CmbSource_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilter();

        private void TxtFilter_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

        private void ChkAll_Changed(object sender, RoutedEventArgs e)
        {
            if (_updatingAll) return;
            _updatingAll = true;
            try
            {
                var check = ChkAll.IsChecked == true;
                if (LstCharacters.ItemsSource is IEnumerable<RoaCharPickRow> visible)
                {
                    foreach (var row in visible)
                        row.Selected = check;
                }
            }
            finally
            {
                _updatingAll = false;
            }
        }

        private void BtnImport_Click(object sender, RoutedEventArgs e)
        {
            if (!_rows.Any(r => r.Selected))
            {
                System.Windows.MessageBox.Show(this, "Check at least one character to import.", "Import RoA character",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            DialogResult = true;
        }

        public sealed class RoaCharPickRow : INotifyPropertyChanged
        {
            private bool _selected;
            private BitmapImage? _preview;
            private bool _previewTried;

            public event PropertyChangedEventHandler? PropertyChanged;

            public RoaCharPickRow(RoaWorkshopCharacterInfo character)
            {
                Character = character;
            }

            public RoaWorkshopCharacterInfo Character { get; }
            public string Name => Character.Name;
            public string Subtitle
            {
                get
                {
                    var parts = new List<string>();
                    if (!string.IsNullOrWhiteSpace(Character.Author))
                        parts.Add("by " + Character.Author);
                    parts.Add(Character.IsVanilla ? "Vanilla RoA" : "#" + Character.WorkshopId);
                    return string.Join(" · ", parts);
                }
            }

            public Visibility InstalledVisibility => Character.IsAlreadyInstalled ? Visibility.Visible : Visibility.Collapsed;

            public bool Selected
            {
                get => _selected;
                set
                {
                    if (_selected == value) return;
                    _selected = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
                }
            }

            public BitmapImage? PreviewImage
            {
                get
                {
                    if (_previewTried) return _preview;
                    _previewTried = true;
                    if (string.IsNullOrWhiteSpace(Character.PreviewPath) || !File.Exists(Character.PreviewPath))
                        return null;
                    try
                    {
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.DecodePixelWidth = 128;
                        bmp.UriSource = new Uri(Character.PreviewPath, UriKind.Absolute);
                        bmp.EndInit();
                        bmp.Freeze();
                        _preview = bmp;
                    }
                    catch { }
                    return _preview;
                }
            }
        }
    }
}
