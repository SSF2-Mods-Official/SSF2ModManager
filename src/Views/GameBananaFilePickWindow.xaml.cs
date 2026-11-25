using System.Collections.Generic;
using System.Linq;
using System.Windows;
using SSF2ModManager.Models;
using CheckBox = System.Windows.Controls.CheckBox;

namespace SSF2ModManager.Views
{
    public partial class GameBananaFilePickWindow : Window
    {
        private readonly List<GameBananaFile> _files;
        private bool _syncing;

        public GameBananaFilePickWindow(IReadOnlyList<GameBananaFile> files, string modName)
        {
            _files = new List<GameBananaFile>(files ?? System.Array.Empty<GameBananaFile>());
            // ChkAll must not start checked in XAML — Checked fires during InitializeComponent
            // before ListHost exists and NullReferenceException's the multi-file download path.
            InitializeComponent();
            Title = "Choose files — " + (modName ?? "Mod");
            IntroText.Text = "This GameBanana mod has more than one file. Check which archives to install.";
            _syncing = true;
            foreach (var file in _files)
            {
                if (file == null)
                    continue;
                var label = string.IsNullOrWhiteSpace(file.Description)
                    ? (file.FileName ?? "file")
                    : file.Description.Trim() + "  (" + (file.FileName ?? "file") + ")";
                if (!string.IsNullOrWhiteSpace(file.FileSizeFormatted))
                    label += "  ·  " + file.FileSizeFormatted;
                var box = new CheckBox
                {
                    Content = label,
                    Tag = file,
                    IsChecked = true,
                    Margin = new Thickness(0, 0, 0, 8),
                    Foreground = TryFindResource("TextPrimaryBrush") as System.Windows.Media.Brush
                };
                box.Checked += Row_Changed;
                box.Unchecked += Row_Changed;
                ListHost.Children.Add(box);
            }
            ChkAll.IsChecked = _files.Count > 0;
            _syncing = false;
        }

        public IReadOnlyList<GameBananaFile> Selected()
        {
            var picked = new List<GameBananaFile>();
            foreach (var box in RowBoxes())
            {
                if (box.IsChecked == true && box.Tag is GameBananaFile file)
                    picked.Add(file);
            }
            return picked;
        }

        private void ChkAll_Changed(object sender, RoutedEventArgs e)
        {
            if (_syncing)
                return;
            _syncing = true;
            foreach (var box in RowBoxes())
                box.IsChecked = ChkAll.IsChecked == true;
            _syncing = false;
        }

        private void Row_Changed(object sender, RoutedEventArgs e)
        {
            if (_syncing)
                return;
            _syncing = true;
            var rows = RowBoxes().ToList();
            ChkAll.IsChecked = rows.Count > 0 && rows.All(box => box.IsChecked == true);
            _syncing = false;
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (Selected().Count == 0)
            {
                System.Windows.MessageBox.Show("Check at least one file.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
        }

        private IEnumerable<CheckBox> RowBoxes()
        {
            if (ListHost == null)
                yield break;
            foreach (var child in ListHost.Children)
            {
                if (child is CheckBox box)
                    yield return box;
            }
        }
    }
}
