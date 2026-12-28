using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace TesterUpdate
{
    public partial class MainWindow : Window
    {
        private readonly string _root;
        private BuildCheckResult? _check;
        private bool _busy;
        private bool _completed;
        private CancellationTokenSource? _cts;

        public MainWindow(string root, BuildCheckResult? preChecked)
        {
            _root = root;
            _check = preChecked;
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_check != null)
            {
                ApplyCheckResult(_check);
                return;
            }
            await RunCheckAsync();
        }

        private async Task RunCheckAsync()
        {
            _busy = true;
            var branch = BuildUpdater.ReadBranch(_root);
            var label = BuildUpdater.BranchLabel(branch);
            TxtStatus.Text = $"Checking GitHub for the latest {label} build…";
            TxtSubStatus.Text = $"SSF2-Mods-Official/SSF2-Mod-Manager-Build ({branch})";
            BarProgress.IsIndeterminate = true;
            BtnPrimary.Content = "Checking…";
            BtnPrimary.IsEnabled = false;
            BtnRepair.IsEnabled = false;
            BtnClose.IsEnabled = true;

            _cts = new CancellationTokenSource();
            _check = await BuildUpdater.CheckAsync(_root, _cts.Token);
            _busy = false;
            ApplyCheckResult(_check);
        }

        private void ApplyCheckResult(BuildCheckResult res)
        {
            BarProgress.IsIndeterminate = false;
            if (!res.Ok)
            {
                BarProgress.Value = 0;
                TxtStatus.Text = res.Headline;
                TxtSubStatus.Text = "";
                TxtLog.Text = res.Details;
                BtnPrimary.Content = "Retry";
                BtnPrimary.IsEnabled = true;
                BtnRepair.IsEnabled = false;
                BtnClose.IsEnabled = true;
                return;
            }

            var label = BuildUpdater.BranchLabel(res.Branch);
            var remoteTag = BuildUpdater.FormatBuild(res.RemoteBuildNumber, res.RemoteSha);
            var localTag = res.LocalBuildNumber > 0
                ? $"Build {res.LocalBuildNumber}"
                : string.IsNullOrWhiteSpace(res.LocalSha)
                    ? ""
                    : $"Build {res.LocalSha.Substring(0, Math.Min(7, res.LocalSha.Length))}";
            if (!res.UpdateAvailable)
            {
                BarProgress.Value = 100;
                TxtStatus.Text = res.Headline;
                TxtSubStatus.Text = $"{label} · {remoteTag}";
                TxtLog.Text = res.ChangelogText;
                BtnPrimary.Content = "Launch Mod Manager";
                BtnPrimary.IsEnabled = true;
                BtnRepair.IsEnabled = true;
                BtnClose.IsEnabled = true;
                return;
            }

            var running = BuildUpdater.FindRunningTargets();
            BarProgress.Value = 0;
            TxtStatus.Text = res.Headline;
            TxtSubStatus.Text = running.Count > 0
                ? $"Running: {string.Join(", ", running.Distinct())}"
                : string.IsNullOrEmpty(localTag)
                    ? $"{label} · Latest {remoteTag}"
                    : $"{label} · {localTag} → {remoteTag}";
            TxtLog.Text = res.ChangelogText;
            BtnPrimary.Content = running.Count > 0 ? "Close SSF2 & Update" : "Download & Install";
            BtnPrimary.IsEnabled = true;
            BtnRepair.IsEnabled = true;
            BtnClose.IsEnabled = true;
        }

        private async void BtnRepair_Click(object sender, RoutedEventArgs e)
        {
            if (_busy || _check == null || !_check.Ok) return;
            await RunInstallOrRepairAsync(isRepair: true);
        }

        private async void BtnPrimary_Click(object sender, RoutedEventArgs e)
        {
            if (_busy) return;
            if (_check == null || !_check.Ok)
            {
                await RunCheckAsync();
                return;
            }
            if (_completed || !_check.UpdateAvailable)
            {
                LaunchModManager();
                Close();
                return;
            }

            await RunInstallOrRepairAsync(isRepair: false);
        }

        private async Task RunInstallOrRepairAsync(bool isRepair)
        {
            if (_check == null) return;
            _busy = true;
            BtnPrimary.Content = isRepair ? "Repairing…" : "Updating…";
            BtnPrimary.IsEnabled = false;
            BtnRepair.IsEnabled = false;
            BtnClose.IsEnabled = false;
            BarProgress.IsIndeterminate = true;
            TxtStatus.Text = "Closing SSF2 Mod Manager and SSF2…";

            _cts = new CancellationTokenSource();
            var progress = new Progress<(string Status, string Sub, int Percent, string? LogLine)>(p =>
            {
                TxtStatus.Text = p.Status;
                if (!string.IsNullOrEmpty(p.Sub)) TxtSubStatus.Text = p.Sub;
                if (p.Percent >= 0)
                {
                    BarProgress.IsIndeterminate = false;
                    BarProgress.Value = Math.Max(0, Math.Min(100, p.Percent));
                }
                if (!string.IsNullOrEmpty(p.LogLine))
                {
                    TxtLog.AppendText(p.LogLine + Environment.NewLine);
                    TxtLog.ScrollToEnd();
                }
            });

            TxtLog.Clear();
            var result = await BuildUpdater.InstallAsync(_root, _check, progress, _cts.Token, forceFullVerify: isRepair);
            _busy = false;
            BarProgress.IsIndeterminate = false;

            if (!result.Ok)
            {
                BarProgress.Value = 0;
                TxtStatus.Text = isRepair ? "Verify & Repair failed." : "Update failed.";
                TxtLog.AppendText(Environment.NewLine + result.Message);
                BtnPrimary.Content = isRepair ? "Retry" : "Retry Update";
                BtnPrimary.IsEnabled = true;
                BtnRepair.IsEnabled = true;
                BtnClose.IsEnabled = true;
                return;
            }

            _completed = true;
            BarProgress.Value = 100;
            TxtStatus.Text = isRepair ? "Verify & Repair complete!" : "Update complete!";
            TxtSubStatus.Text = result.Message;
            TxtLog.AppendText(Environment.NewLine + result.Message + " Click Launch Mod Manager to start.");
            BtnPrimary.Content = "Launch Mod Manager";
            BtnPrimary.IsEnabled = true;
            BtnRepair.IsEnabled = true;
            BtnClose.IsEnabled = true;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            if (_busy) return;
            Close();
        }

        private void LaunchModManager()
        {
            var exe = Path.Combine(_root, "SSF2ModManager.exe");
            if (!File.Exists(exe)) return;
            try
            {
                Process.Start(new ProcessStartInfo(exe)
                {
                    WorkingDirectory = _root,
                    UseShellExecute = true
                });
            }
            catch { }
        }

        protected override void OnClosed(EventArgs e)
        {
            try { _cts?.Cancel(); } catch { }
            base.OnClosed(e);
        }
    }
}
