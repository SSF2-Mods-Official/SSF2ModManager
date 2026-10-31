using System.Collections.Generic;
using System.Linq;
using System.Windows;
using SSF2ModManager.Services;
using CheckBox = System.Windows.Controls.CheckBox;

namespace SSF2ModManager.Views
{
    public partial class BuilderPickWindow : Window
    {
        private readonly List<BuilderFile> _files;
        private bool _syncing;

        public BuilderPickWindow(IReadOnlyList<BuilderFile> files, string title, string intro)
        {
            _files = new List<BuilderFile>(files);
            InitializeComponent();
            Title = title;
            IntroText.Text = intro;
            foreach (var file in _files)
            {
                var box = new CheckBox
                {
                    Content = file.DisplayName == file.Id
                        ? file.DisplayName
                        : $"{file.DisplayName}  ({file.Id})",
                    Tag = file,
                    Margin = new Thickness(0, 0, 0, 8),
                    Foreground = TryFindResource("TextPrimaryBrush") as System.Windows.Media.Brush
                };
                box.Checked += Row_Changed;
                box.Unchecked += Row_Changed;
                ListHost.Children.Add(box);
            }
        }

        public IReadOnlyList<BuilderFile> Selected()
        {
            var picked = new List<BuilderFile>();
            foreach (var box in RowBoxes())
            {
                if (box.IsChecked == true && box.Tag is BuilderFile file)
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

        private void BtnImport_Click(object sender, RoutedEventArgs e)
        {
            if (Selected().Count == 0)
            {
                System.Windows.MessageBox.Show("Check at least one row.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
        }

        private IEnumerable<CheckBox> RowBoxes()
        {
            foreach (var child in ListHost.Children)
            {
                if (child is CheckBox box)
                    yield return box;
            }
        }
    }
}
