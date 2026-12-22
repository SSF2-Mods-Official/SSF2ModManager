using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using SSF2ModManager.Services.BuddyPorting;

namespace SSF2ModManager.Views
{
    public partial class RoaBuddyPickWindow : Window
    {
        private readonly List<BuddyPickRow> _rows;
        private bool _updatingAll;

        public RoaBuddyPickWindow(IReadOnlyList<RoaWorkshopBuddyInfo> buddies)
        {
            InitializeComponent();
            _rows = buddies.Select(b => new BuddyPickRow(b)).ToList();
            ApplyFilter();
        }

        public List<RoaWorkshopBuddyInfo> SelectedBuddies() =>
            _rows.Where(r => r.Selected).Select(r => r.Buddy).ToList();

        private void ApplyFilter()
        {
            if (_rows == null) return;
            var q = (TxtFilter.Text ?? "").Trim();
            IEnumerable<BuddyPickRow> query = _rows;
            if (!string.IsNullOrEmpty(q))
            {
                query = query.Where(r =>
                    r.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || r.Buddy.Author.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || r.Buddy.WorkshopId.Contains(q, StringComparison.OrdinalIgnoreCase));
            }
            LstBuddies.ItemsSource = query.ToList();
        }

        private void TxtFilter_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

        private void ChkAll_Changed(object sender, RoutedEventArgs e)
        {
            if (_updatingAll) return;
            _updatingAll = true;
            try
            {
                var check = ChkAll.IsChecked == true;
                if (LstBuddies.ItemsSource is IEnumerable<BuddyPickRow> visible)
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
                System.Windows.MessageBox.Show(this, "Check at least one buddy to import.", "Import RoA buddy",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            DialogResult = true;
        }

        public sealed class BuddyPickRow : INotifyPropertyChanged
        {
            private bool _selected;
            private BitmapImage? _preview;
            private bool _previewTried;

            public event PropertyChangedEventHandler? PropertyChanged;

            public BuddyPickRow(RoaWorkshopBuddyInfo buddy)
            {
                Buddy = buddy;
                _selected = !buddy.IsAlreadyInstalled;
            }

            public RoaWorkshopBuddyInfo Buddy { get; }
            public string Name => Buddy.Name;

            public string Subtitle
            {
                get
                {
                    var parts = new List<string>();
                    if (!string.IsNullOrWhiteSpace(Buddy.Author))
                        parts.Add("by " + Buddy.Author);
                    if (!string.IsNullOrWhiteSpace(Buddy.Description))
                        parts.Add(Buddy.Description);
                    return string.Join(" · ", parts);
                }
            }

            public Visibility InstalledVisibility =>
                Buddy.IsAlreadyInstalled ? Visibility.Visible : Visibility.Collapsed;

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
                    if (!string.IsNullOrWhiteSpace(Buddy.PreviewPath) && File.Exists(Buddy.PreviewPath))
                    {
                        try
                        {
                            var bmp = new BitmapImage();
                            bmp.BeginInit();
                            bmp.UriSource = new Uri(Buddy.PreviewPath, UriKind.Absolute);
                            bmp.CacheOption = BitmapCacheOption.OnLoad;
                            bmp.DecodePixelWidth = 96;
                            bmp.EndInit();
                            bmp.Freeze();
                            _preview = bmp;
                        }
                        catch { }
                    }
                    return _preview;
                }
            }
        }
    }
}
