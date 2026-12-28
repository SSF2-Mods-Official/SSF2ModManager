using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Forms = System.Windows.Forms;
using MessageBox = System.Windows.MessageBox;
using SSF2ModManager.Services;

namespace SSF2ModManager.Views
{
    public partial class SettingsWindow : Window
    {
        private readonly SettingsService _settings = new();
        private bool _ready;

        public SettingsWindow()
        {
            InitializeComponent();
            foreach (var theme in LauncherWindow.Themes.GetAvailableThemes())
                CmbTheme.Items.Add(new ComboBoxItem { Content = theme, Tag = theme });
            var current = _settings.GetTheme();
            foreach (ComboBoxItem item in CmbTheme.Items)
            {
                if ((string?)item.Tag == current)
                    CmbTheme.SelectedItem = item;
            }
            ChkUpdateAuto.IsChecked = _settings.GetUpdateAutomatically();
            ChkAutoUpdateMods.IsChecked = _settings.GetAutoUpdateInstalledMods();
            ChkClockAmPm.IsChecked = _settings.GetClockUseAmPm();
            ChkPauseMusic.IsChecked = _settings.GetPauseMusicOnLaunch();
            ChkSyncMusic.IsChecked = _settings.GetSyncMusicWithGame();
            SelectUpdateChannelUi();
            RefreshPathBoxes();
            RefreshDevSetupStatus();
            LoadMenuBackgrounds();
            ChkManagerBgMatch.IsChecked = _settings.GetManagerBackgroundMatchesMenu();
            ApplyManagerBgMatchUi();
            _ready = true;
        }

        private void RefreshPathBoxes()
        {
            var path = _settings.GetLauncherInstallFolder();
            if (string.IsNullOrWhiteSpace(path))
                path = ResolveShell() ?? "";
            TxtShellFolder.Text = path;
            TxtNext2Flash.Text = CurrentNext2FlashFolder() ?? "";
        }

        private string? ResolveShell()
        {
            var root = _settings.GetLauncherInstallFolder();
            if (!string.IsNullOrWhiteSpace(root))
            {
                if (ShellWorkspaceService.IsShellFolder(root))
                    return root;
                var nested = Path.Combine(root, "SSF2 Shell");
                if (ShellWorkspaceService.IsShellFolder(nested))
                    return nested;
            }
            return ShellWorkspaceService.FindShellFolder();
        }

        private void LoadMenuBackgrounds()
        {
            var shell = ResolveShell();
            var stages = string.IsNullOrWhiteSpace(shell) ? new List<string>() : MenuStageIds(shell);
            FillStageCombo(CmbMenuBg, stages, shell == null);
            FillStageCombo(CmbManagerBg, stages, shell == null);
            if (string.IsNullOrWhiteSpace(shell))
                return;
            SelectStage(CmbMenuBg, MenuBackgroundStore.ReadStageId(shell));
            SelectStage(CmbManagerBg, _settings.GetManagerBackgroundStageId());
        }

        private static void FillStageCombo(System.Windows.Controls.ComboBox combo, List<string> stages, bool disabled)
        {
            combo.Items.Clear();
            combo.Items.Add(new ComboBoxItem { Content = "None", Tag = "" });
            combo.IsEnabled = !disabled;
            foreach (var id in stages)
                combo.Items.Add(new ComboBoxItem { Content = id, Tag = id });
        }

        private static void SelectStage(System.Windows.Controls.ComboBox combo, string stageId)
        {
            foreach (ComboBoxItem item in combo.Items)
            {
                if (string.Equals(item.Tag as string, stageId, StringComparison.OrdinalIgnoreCase))
                {
                    combo.SelectedItem = item;
                    return;
                }
            }
            combo.SelectedIndex = 0;
        }

        private void ApplyManagerBgMatchUi()
        {
            var match = ChkManagerBgMatch.IsChecked == true;
            LblManagerBg.Visibility = match ? Visibility.Collapsed : Visibility.Visible;
            LblManagerBgHint.Visibility = match ? Visibility.Collapsed : Visibility.Visible;
            ManagerBgRow.Visibility = match ? Visibility.Collapsed : Visibility.Visible;
            RefreshManagerBgHint();
        }

        private static List<string> MenuStageIds(string shell)
        {
            var ids = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var id in ShellConfigureLaunchService.ListStages(shell))
                ids.Add(id);
            var exp = ShellWorkspaceService.StageExpansionsDirectory(shell);
            if (Directory.Exists(exp))
            {
                foreach (var dir in Directory.GetDirectories(exp))
                {
                    foreach (var swf in Directory.GetFiles(dir, "*.swf"))
                    {
                        var id = Path.GetFileNameWithoutExtension(swf);
                        if (!id.Equals("assets", StringComparison.OrdinalIgnoreCase))
                            ids.Add(id);
                    }
                }
            }
            return ids.ToList();
        }

        private void CmbTheme_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            if (CmbTheme.SelectedItem is not ComboBoxItem item || item.Tag is not string theme)
                return;
            LauncherWindow.Themes.ApplyTheme(theme);
            _settings.SetTheme(theme);
        }

        private void ChkUpdateAuto_Changed(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            _settings.SetUpdateAutomatically(ChkUpdateAuto.IsChecked == true);
        }

        private void ChkAutoUpdateMods_Changed(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            _settings.SetAutoUpdateInstalledMods(ChkAutoUpdateMods.IsChecked == true);
        }

        private void ChkPauseMusic_Changed(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            _settings.SetPauseMusicOnLaunch(ChkPauseMusic.IsChecked == true);
        }

        private void ChkSyncMusic_Changed(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            _settings.SetSyncMusicWithGame(ChkSyncMusic.IsChecked == true);
        }

        private void ChkClockAmPm_Changed(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            _settings.SetClockUseAmPm(ChkClockAmPm.IsChecked == true);
        }

        private void SelectUpdateChannelUi()
        {
            var branch = BuildChannelService.GetBranch();
            foreach (ComboBoxItem item in CmbUpdateChannel.Items)
            {
                if (string.Equals(item.Tag as string, branch, StringComparison.OrdinalIgnoreCase))
                {
                    CmbUpdateChannel.SelectedItem = item;
                    return;
                }
            }
            CmbUpdateChannel.SelectedIndex = 0;
        }

        private void CmbUpdateChannel_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            if (CmbUpdateChannel.SelectedItem is not ComboBoxItem item || item.Tag is not string branch)
                return;
            var wantExp = string.Equals(branch, BuildChannelService.ExperimentalBranch, StringComparison.OrdinalIgnoreCase);
            if (wantExp == BuildChannelService.IsExperimental())
                return;

            try
            {
                BuildChannelService.SetExperimental(wantExp);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not save update channel:\n" + ex.Message,
                    "Update Channel", MessageBoxButton.OK, MessageBoxImage.Warning);
                _ready = false;
                SelectUpdateChannelUi();
                _ready = true;
                return;
            }

            if (Owner is LauncherWindow launcher)
                launcher.RefreshBuildChannelUi();

            var label = wantExp ? "Experimental" : "Stable";
            var ask = MessageBox.Show(this,
                $"Switched to the {label} update channel.\n\nLaunch Check for Updates now to switch your build to {label}?",
                "Update Channel", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (ask == MessageBoxResult.Yes)
                LaunchUpdaterAndExit();
        }

        private void BtnCheckUpdatesNow_Click(object sender, RoutedEventArgs e)
        {
            LaunchUpdaterAndExit();
        }

        private void LaunchUpdaterAndExit()
        {
            var root = BuildChannelService.ResolveBuildRoot();
            var updaterExe = Path.Combine(root, "Check for Updates.exe");
            if (!File.Exists(updaterExe))
            {
                MessageBox.Show(this,
                    "Check for Updates.exe was not found in the Mod Manager folder.",
                    "Updates", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(updaterExe)
                {
                    WorkingDirectory = root,
                    UseShellExecute = true
                });
                Close();
                if (Owner is LauncherWindow launcher)
                    launcher.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not launch Check for Updates.exe:\n" + ex.Message,
                    "Updates", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnShellFolder_Click(object sender, RoutedEventArgs e)
        {
            using var dlg = new Forms.FolderBrowserDialog
            {
                Description = "Select the SSF2 Mod Manager install folder",
                UseDescriptionForTitle = true
            };
            var current = _settings.GetLauncherInstallFolder();
            if (!string.IsNullOrWhiteSpace(current) && Directory.Exists(current))
                dlg.SelectedPath = current;
            if (dlg.ShowDialog() != Forms.DialogResult.OK || string.IsNullOrWhiteSpace(dlg.SelectedPath))
                return;
            _settings.SetLauncherInstallFolder(dlg.SelectedPath);
            RefreshPathBoxes();
            var wasReady = _ready;
            _ready = false;
            LoadMenuBackgrounds();
            _ready = wasReady;
        }

        /// <summary>Next2Flash folder shown in Settings. Tester builds always show the bundled copy.</summary>
        private string? CurrentNext2FlashFolder() =>
            AppPaths.IsTesterBuild
                ? AppPaths.Next2FlashRoot ?? Next2FlashSetup.InstallDirectory
                : _settings.GetNext2FlashFolder()
                  ?? AppPaths.Next2FlashRoot
                  ?? Next2FlashSetup.InstallDirectory;

        private void BtnNext2Flash_Click(object sender, RoutedEventArgs e)
        {
            if (AppPaths.IsTesterBuild)
            {
                MessageBox.Show("This test build always uses the Next2Flash folder that came with it.",
                    "Next2Flash", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            using var dialog = new Forms.FolderBrowserDialog
            {
                Description = "Next2Flash folder",
                UseDescriptionForTitle = true
            };
            var current = _settings.GetNext2FlashFolder() ?? AppPaths.Next2FlashRoot ?? "";
            if (Directory.Exists(current))
                dialog.SelectedPath = current;
            if (dialog.ShowDialog() != Forms.DialogResult.OK || string.IsNullOrWhiteSpace(dialog.SelectedPath))
                return;
            _settings.SetNext2FlashFolder(dialog.SelectedPath);
            RefreshPathBoxes();
        }

        private void BtnTempFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ManagerTemp.Open();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Temp folder", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void RefreshDevSetupStatus()
        {
            var mm = DeveloperWorkspaceWindow.ResolveModManagerDir(_settings);
            var sb = DeveloperWorkspaceWindow.ResolveShellBaseDir(_settings);
            var n2f = DeveloperWorkspaceWindow.ResolveNext2FlashDir(_settings);
            var ready = DeveloperWorkspaceWindow.IsReady(mm, sb, n2f);
            BtnDevSetup.Content = ready ? "Manage" : "Developer Setup";
            TxtDevSetupStatus.Text = ready
                ? $"Mod Manager: {mm}\nShell Base: {sb}"
                : "Clone the Mod Manager, SSF2 Shell Base, and Next2Flash repos and decompile engine2 to contribute.";
        }

        private void BtnDevSetup_Click(object sender, RoutedEventArgs e)
        {
            var owner = Window.GetWindow(BtnDevSetup) ?? System.Windows.Application.Current?.MainWindow;
            var win = new DeveloperWorkspaceWindow(ResolveShell());
            if (owner != null && owner.IsLoaded)
                win.Owner = owner;
            win.ShowDialog();
            RefreshDevSetupStatus();
        }

        private void BtnDevWiki_Click(object sender, RoutedEventArgs e)
        {
            DeveloperWorkspaceWindow.OpenWikiGuide();
        }

        private void CmbMenuBg_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            if (CmbMenuBg.SelectedItem is not ComboBoxItem item || item.Tag is not string stageId)
                return;
            var shell = ResolveShell();
            if (string.IsNullOrWhiteSpace(shell))
                return;
            try
            {
                MenuBackgroundStore.WriteStageId(shell, stageId);
                SettingsService.NotifyChanged();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Menu background", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ChkManagerBgMatch_Changed(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            var match = ChkManagerBgMatch.IsChecked == true;
            if (!match && string.IsNullOrEmpty(_settings.GetManagerBackgroundStageId()))
            {
                var menuId = (CmbMenuBg.SelectedItem as ComboBoxItem)?.Tag as string ?? "";
                _ready = false;
                SelectStage(CmbManagerBg, menuId);
                _ready = true;
                _settings.SetManagerBackgroundStageId(menuId);
            }
            _settings.SetManagerBackgroundMatchesMenu(match);
            ApplyManagerBgMatchUi();
        }

        private void CmbManagerBg_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            if (CmbManagerBg.SelectedItem is not ComboBoxItem item || item.Tag is not string stageId)
                return;
            _settings.SetManagerBackgroundCustomPath("");
            _settings.SetManagerBackgroundStageId(stageId);
            RefreshManagerBgHint();
        }

        private void BtnManagerBgUpload_Click(object sender, RoutedEventArgs e)
        {
            using var dlg = new Forms.OpenFileDialog
            {
                Title = "Mod Manager background",
                Filter = "Pictures and video|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.tif;*.tiff;*.mp4;*.m4v;*.wmv;*.avi;*.mov;*.mkv;*.webm|All files|*.*"
            };
            if (dlg.ShowDialog() != Forms.DialogResult.OK || string.IsNullOrWhiteSpace(dlg.FileName))
                return;
            try
            {
                var dest = ManagerBackgroundMedia.Install(dlg.FileName, AppPaths.AppDataDir);
                _settings.SetManagerBackgroundCustomPath(dest);
                RefreshManagerBgHint();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Mod Manager background", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void RefreshManagerBgHint()
        {
            var path = _settings.GetManagerBackgroundCustomPath();
            LblManagerBgHint.Text = !string.IsNullOrWhiteSpace(path) && File.Exists(path)
                ? "Custom: " + Path.GetFileName(path) + ". Pick a stage to use the dropdown again."
                : "None is the SSF2 logo. A stage shows its Stage Select preview.";
        }
    }
}
