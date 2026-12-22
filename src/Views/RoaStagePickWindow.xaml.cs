using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using SSF2ModManager.Services.StagePorting;

namespace SSF2ModManager.Views
{
    public partial class RoaStagePickWindow : Window
    {
        private readonly List<RoaPickRow> _rows;
        private bool _updatingAll;

        public RoaStagePickWindow(IReadOnlyList<RoaWorkshopStageInfo> stages)
        {
            InitializeComponent();
            _rows = stages.Select(s => new RoaPickRow(s)).ToList();
            CmbSource.ItemsSource = new[] { "All Stages", "Steam Workshop", "Vanilla Rivals of Aether" };
            CmbSource.SelectedIndex = 0;
            ApplyFilter();
        }

        public List<RoaWorkshopStageInfo> SelectedStages() =>
            _rows.Where(r => r.Selected).Select(r => r.Stage).ToList();

        private void ApplyFilter()
        {
            if (_rows == null) return;
            var q = (TxtFilter.Text ?? "").Trim();
            var srcIdx = CmbSource?.SelectedIndex ?? 0;
            IEnumerable<RoaPickRow> query = _rows;
            if (srcIdx == 1) query = query.Where(r => !r.Stage.IsVanilla);
            else if (srcIdx == 2) query = query.Where(r => r.Stage.IsVanilla);
            if (!string.IsNullOrEmpty(q))
            {
                query = query.Where(r =>
                    r.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || r.Stage.Author.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || r.Stage.WorkshopId.Contains(q, StringComparison.OrdinalIgnoreCase));
            }
            LstStages.ItemsSource = query.ToList();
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
                if (LstStages.ItemsSource is IEnumerable<RoaPickRow> visible)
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
                System.Windows.MessageBox.Show(this, "Check at least one stage to import.", "Import RoA stage",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            DialogResult = true;
        }

        public sealed class RoaPickRow : INotifyPropertyChanged
        {
            private bool _selected;
            private BitmapImage? _preview;
            private bool _previewTried;

            public event PropertyChangedEventHandler? PropertyChanged;

            public RoaPickRow(RoaWorkshopStageInfo stage)
            {
                Stage = stage;
            }

            public RoaWorkshopStageInfo Stage { get; }
            public string Name => Stage.Name;
            public string Subtitle
            {
                get
                {
                    var parts = new List<string>();
                    if (!string.IsNullOrWhiteSpace(Stage.Author))
                        parts.Add("by " + Stage.Author);
                    parts.Add("#" + Stage.WorkshopId);
                    if (Stage.MusicCount > 0)
                        parts.Add($"{Stage.MusicCount} song(s)");
                    if (Stage.HasAetherVariant)
                        parts.Add("Hazards / Aether layout");
                    return string.Join(" · ", parts);
                }
            }

            public Visibility InstalledVisibility => Stage.IsAlreadyInstalled ? Visibility.Visible : Visibility.Collapsed;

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
                    if (string.IsNullOrWhiteSpace(Stage.PreviewPath) || !File.Exists(Stage.PreviewPath))
                        return null;
                    try
                    {
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.DecodePixelWidth = 192;
                        bmp.UriSource = new Uri(Stage.PreviewPath, UriKind.Absolute);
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
