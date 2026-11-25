using System.IO;
using System.Windows;
using SSF2ModManager.Services;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;

namespace SSF2ModManager.Views
{
    public partial class ImportCostumeWindow : Window
    {
        public bool ApplyBaseRecolor { get; private set; }
        public string? CostumeSourcePath { get; private set; }

        public ImportCostumeWindow(string? suggestedPath = null)
        {
            InitializeComponent();
            if (!string.IsNullOrWhiteSpace(suggestedPath) && File.Exists(suggestedPath))
            {
                TxtPath.Text = suggestedPath;
                RefreshStatus();
            }
            else
                TxtStatus.Text = "No costume file selected yet. Continue still works — bootstrap will try the fighter SWF, then skip recolor if empty.";
        }

        public static Window? PickOwner(Window? prefer, System.Windows.WindowCollection? windows) =>
            KeepCloneAssetsWindow.PickOwner(prefer, windows);

        private void BtnBrowse_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Costume Misc.as or JSON",
                Filter = "Costume data|*.as;*.json;*.txt|All files|*.*"
            };
            if (dlg.ShowDialog(this) == true)
            {
                TxtPath.Text = dlg.FileName;
                RefreshStatus();
            }
        }

        private void RefreshStatus()
        {
            var path = TxtPath.Text?.Trim();
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                TxtStatus.Text = "No file — base recolor will only run if the fighter embeds paletteSwapPA.";
                return;
            }
            var pairs = CostumePaletteRecolor.LoadFromFile(path);
            TxtStatus.Text = pairs.Count == 0
                ? "No base paletteSwapPA pairs found in that file."
                : "Found " + pairs.Count + " base palette pair(s).";
        }

        private void BtnContinue_Click(object sender, RoutedEventArgs e)
        {
            ApplyBaseRecolor = ChkApplyBase.IsChecked == true;
            CostumeSourcePath = string.IsNullOrWhiteSpace(TxtPath.Text) ? null : TxtPath.Text.Trim();
            DialogResult = true;
            Close();
        }

        private void BtnSkip_Click(object sender, RoutedEventArgs e)
        {
            ApplyBaseRecolor = false;
            CostumeSourcePath = null;
            DialogResult = true;
            Close();
        }
    }
}
