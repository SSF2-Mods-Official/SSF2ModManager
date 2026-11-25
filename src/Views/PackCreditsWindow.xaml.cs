using System.IO;
using System.Windows;
using System.Windows.Controls;
using SSF2ModManager.Services;
using MessageBox = System.Windows.MessageBox;
using TextBox = System.Windows.Controls.TextBox;

namespace SSF2ModManager.Views
{
    public partial class PackCreditsWindow : Window
    {
        private sealed class Row
        {
            public TextBox Name = null!;
            public TextBox Role = null!;
            public TextBox Url = null!;
        }

        private readonly List<Row> _rows = new();
        public ExpansionPackCredits.Block? Result { get; private set; }

        public PackCreditsWindow(ExpansionPackCredits.Block? existing = null)
        {
            InitializeComponent();
            if (existing?.OwnArt == true)
                RadOwnYes.IsChecked = true;
            else
            {
                RadOwnNo.IsChecked = true;
                if (existing?.Entries != null)
                {
                    foreach (var e in existing.Entries)
                        AddRow(e.Name, e.Role, e.Url);
                }
            }
            if (_rows.Count == 0)
                AddRow("", "Art", "");
            OwnArt_Changed(null!, null!);
        }

        private void OwnArt_Changed(object sender, RoutedEventArgs e)
        {
            OthersPanel.IsEnabled = RadOwnNo.IsChecked == true;
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e) => AddRow("", "Art", "");

        private void AddRow(string name, string role, string url)
        {
            var grid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.8, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
            var nameBox = new TextBox { Text = name, Margin = new Thickness(0, 0, 4, 0), ToolTip = "Name" };
            var roleBox = new TextBox { Text = role, Margin = new Thickness(0, 0, 4, 0), ToolTip = "Role (Art, Music, …)" };
            var urlBox = new TextBox { Text = url, ToolTip = "Link (optional)" };
            Grid.SetColumn(nameBox, 0);
            Grid.SetColumn(roleBox, 1);
            Grid.SetColumn(urlBox, 2);
            grid.Children.Add(nameBox);
            grid.Children.Add(roleBox);
            grid.Children.Add(urlBox);
            ListHost.Children.Add(grid);
            _rows.Add(new Row { Name = nameBox, Role = roleBox, Url = urlBox });
        }

        private void BtnContinue_Click(object sender, RoutedEventArgs e)
        {
            var own = RadOwnYes.IsChecked == true;
            var block = new ExpansionPackCredits.Block { OwnArt = own };
            if (!own)
            {
                foreach (var row in _rows)
                {
                    var name = (row.Name.Text ?? "").Trim();
                    if (name.Length == 0)
                        continue;
                    block.Entries.Add(new ExpansionPackCredits.Entry
                    {
                        Name = name,
                        Role = (row.Role.Text ?? "").Trim(),
                        Url = (row.Url.Text ?? "").Trim()
                    });
                }
                if (block.Entries.Count == 0)
                {
                    MessageBox.Show(
                        "Add at least one person you are crediting for the art (name required; link optional).",
                        "Art credits", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }
            Result = block;
            DialogResult = true;
        }

        /// <summary>Shows the prompt and writes credits onto each folder. Returns false when canceled.</summary>
        public static bool PromptAndApply(Window? owner, IReadOnlyList<string> folders)
        {
            if (folders == null || folders.Count == 0)
                return true;
            ExpansionPackCredits.Block? seed = null;
            foreach (var folder in folders)
            {
                seed = ExpansionPackCredits.Read(folder);
                if (seed != null)
                    break;
            }
            var dlg = new PackCreditsWindow(seed) { Owner = owner };
            if (dlg.ShowDialog() != true || dlg.Result == null)
                return false;
            foreach (var folder in folders)
            {
                if (!Directory.Exists(folder))
                    continue;
                ExpansionPackCredits.Apply(folder, dlg.Result);
            }
            return true;
        }
    }
}
