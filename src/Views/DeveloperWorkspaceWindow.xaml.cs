using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Forms = System.Windows.Forms;
using MessageBox = System.Windows.MessageBox;
using SSF2ModManager.Services;

namespace SSF2ModManager.Views
{
    public partial class DeveloperWorkspaceWindow : Window
    {
        private const string RepoModManager = "https://github.com/SSF2-Mods-Official/SSF2ModManager.git";
        private const string RepoShellBase = "https://github.com/SSF2-Mods-Official/SSF2-Shell-Base.git";
        private const string RepoNext2Flash = "https://github.com/SSF2-Mods-Official/Next2Flash.git";
        public const string WikiUrl = "https://ssf2-mods-official.github.io/SSF2ModManager/developer-setup.html";

        public static void OpenWikiGuide()
        {
            try
            {
                Process.Start(new ProcessStartInfo(WikiUrl) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not open Wiki:\n" + ex.Message, "Wiki", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnWikiGuide_Click(object sender, RoutedEventArgs e) => OpenWikiGuide();

        private readonly SettingsService _settings = new();
        private readonly string? _shellFolder;
        private CancellationTokenSource? _cts;
        private bool _busy;

        public DeveloperWorkspaceWindow(string? shellFolder)
        {
            _shellFolder = shellFolder;
            InitializeComponent();
            TxtModManager.Text = ResolveModManagerDir(_settings);
            TxtShellBase.Text = ResolveShellBaseDir(_settings);
            TxtNext2Flash.Text = ResolveNext2FlashDir(_settings);
            RefreshStatus();
        }

        public static string DefaultWorkspacePath()
        {
            var docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            var github = Path.Combine(docs, "GitHub");
            if (Directory.Exists(Path.Combine(github, "SSF2ModManager"))
                || Directory.Exists(Path.Combine(github, "SSF2 Shell Base")))
                return github;
            return Path.Combine(docs, "SSF2-Dev");
        }

        public static string ResolveModManagerDir(SettingsService settings)
        {
            var saved = settings.GetDevModManagerFolder();
            if (!string.IsNullOrWhiteSpace(saved)) return saved;
            var root = settings.GetDevWorkspaceFolder();
            return Path.Combine(string.IsNullOrWhiteSpace(root) ? DefaultWorkspacePath() : root, "SSF2ModManager");
        }

        public static string ResolveShellBaseDir(SettingsService settings)
        {
            var saved = settings.GetDevShellBaseFolder();
            if (!string.IsNullOrWhiteSpace(saved)) return saved;
            var root = settings.GetDevWorkspaceFolder();
            return Path.Combine(string.IsNullOrWhiteSpace(root) ? DefaultWorkspacePath() : root, "SSF2 Shell Base");
        }

        public static string ResolveNext2FlashDir(SettingsService settings)
        {
            var saved = settings.GetDevNext2FlashFolder();
            if (!string.IsNullOrWhiteSpace(saved)) return saved;
            var root = settings.GetDevWorkspaceFolder();
            return Path.Combine(string.IsNullOrWhiteSpace(root) ? DefaultWorkspacePath() : root, "Next2Flash");
        }

        public static bool IsReady(string mmDir, string sbDir, string n2fDir) =>
            Directory.Exists(Path.Combine(mmDir, "src"))
            && Directory.Exists(Path.Combine(sbDir, "tools"))
            && Directory.Exists(n2fDir);

        private string ModManagerDir => (TxtModManager.Text ?? "").Trim();
        private string ShellBaseDir => (TxtShellBase.Text ?? "").Trim();
        private string Next2FlashDir => (TxtNext2Flash.Text ?? "").Trim();
        private string DevOutExe => Path.Combine(ModManagerDir, "out", "SSF2ModManager.exe");

        private void RefreshStatus()
        {
            var hasGit = ToolOnPath("git");
            var hasDotnet = ToolOnPath("dotnet");
            var hasPython = ToolOnPath("python") || ToolOnPath("py");
            var hasJava = ToolOnPath("java");

            TxtToolsStatus.Text =
                $"Tools:  git {(hasGit ? "OK" : "MISSING")}  •  dotnet {(hasDotnet ? "OK" : "MISSING")}  •  python {(hasPython ? "OK" : "MISSING")}  •  java {(hasJava ? "OK" : "MISSING")}";

            var hasMm = Directory.Exists(Path.Combine(ModManagerDir, "src"));
            var hasSb = Directory.Exists(Path.Combine(ShellBaseDir, "tools"));
            var hasN2f = Directory.Exists(Next2FlashDir);
            var hasEng2 = Directory.Exists(Path.Combine(ShellBaseDir, "work", "build", "engine2", "src"));

            TxtReposStatus.Text =
                $"Status:  SSF2ModManager {(hasMm ? "Ready" : "Not cloned")}  •  SSF2 Shell Base {(hasSb ? "Ready" : "Not cloned")}  •  Next2Flash {(hasN2f ? "Ready" : "Not cloned")}  •  engine2 {(hasEng2 ? "Decompiled" : "Not built yet")}";

            BtnRunSetup.Content = (hasMm && hasSb && hasN2f && hasEng2) ? "Re-run Developer Setup" : "Run Developer Setup";
            BtnPullLatest.IsEnabled = !_busy && (hasMm || hasSb || hasN2f);
            BtnCompileManager.IsEnabled = !_busy && hasMm && hasDotnet;
            BtnLaunchDev.IsEnabled = !_busy && File.Exists(DevOutExe);
            BtnCompileEngine.IsEnabled = !_busy && hasSb && hasN2f && hasPython && !string.IsNullOrWhiteSpace(_shellFolder);

            PopulateShellMods();
        }

        private void PopulateShellMods()
        {
            var prev = CmbShellMod.SelectedItem as string;
            CmbShellMod.Items.Clear();
            var modsDir = Path.Combine(ShellBaseDir, "ssf2mm-src", "mods");
            if (Directory.Exists(modsDir))
            {
                foreach (var dir in Directory.GetDirectories(modsDir).OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
                {
                    var name = Path.GetFileName(dir);
                    if (!string.IsNullOrWhiteSpace(name))
                        CmbShellMod.Items.Add(name);
                }
            }
            if (CmbShellMod.Items.Count > 0)
            {
                if (!string.IsNullOrEmpty(prev) && CmbShellMod.Items.Contains(prev))
                    CmbShellMod.SelectedItem = prev;
                else
                    CmbShellMod.SelectedIndex = 0;
            }
            BtnCompileMod.IsEnabled = !_busy && CmbShellMod.Items.Count > 0;
        }

        private void SetBusy(bool busy, string status = "")
        {
            _busy = busy;
            BtnBrowseMm.IsEnabled = !busy;
            BtnBrowseSb.IsEnabled = !busy;
            BtnBrowseN2f.IsEnabled = !busy;
            BtnRunSetup.IsEnabled = !busy;
            BtnCancel.IsEnabled = busy;
            TxtStatus.Text = status;
            if (!busy)
                RefreshStatus();
            else
            {
                BtnPullLatest.IsEnabled = false;
                BtnCompileManager.IsEnabled = false;
                BtnLaunchDev.IsEnabled = false;
                BtnCompileEngine.IsEnabled = false;
                BtnCompileMod.IsEnabled = false;
            }
        }

        private void AppendLog(string line)
        {
            Dispatcher.BeginInvoke(() =>
            {
                TxtLog.AppendText(line + Environment.NewLine);
                TxtLog.ScrollToEnd();
            });
        }

        private string? BrowseFolder(string title, string current)
        {
            using var dlg = new Forms.FolderBrowserDialog
            {
                Description = title,
                UseDescriptionForTitle = true
            };
            if (Directory.Exists(current))
                dlg.SelectedPath = current;
            return dlg.ShowDialog() == Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath)
                ? dlg.SelectedPath
                : null;
        }

        private static void OpenExplorer(string path)
        {
            try
            {
                var target = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
                if (!string.IsNullOrWhiteSpace(target) && Directory.Exists(target))
                    Process.Start(new ProcessStartInfo("explorer.exe", $"\"{target}\"") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Open folder", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnBrowseMm_Click(object sender, RoutedEventArgs e)
        {
            var picked = BrowseFolder("Select SSF2ModManager repo folder", ModManagerDir);
            if (picked == null) return;
            TxtModManager.Text = picked;
            _settings.SetDevModManagerFolder(picked);
            RefreshStatus();
        }

        private void BtnBrowseSb_Click(object sender, RoutedEventArgs e)
        {
            var picked = BrowseFolder("Select SSF2 Shell Base repo folder", ShellBaseDir);
            if (picked == null) return;
            TxtShellBase.Text = picked;
            _settings.SetDevShellBaseFolder(picked);
            RefreshStatus();
        }

        private void BtnBrowseN2f_Click(object sender, RoutedEventArgs e)
        {
            var picked = BrowseFolder("Select Next2Flash repo folder", Next2FlashDir);
            if (picked == null) return;
            TxtNext2Flash.Text = picked;
            _settings.SetDevNext2FlashFolder(picked);
            RefreshStatus();
        }

        private void BtnOpenMm_Click(object sender, RoutedEventArgs e) => OpenExplorer(ModManagerDir);
        private void BtnOpenSb_Click(object sender, RoutedEventArgs e) => OpenExplorer(ShellBaseDir);
        private void BtnOpenN2f_Click(object sender, RoutedEventArgs e) => OpenExplorer(Next2FlashDir);

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            try { _cts?.Cancel(); } catch { }
            AppendLog("[dev] Cancellation requested…");
        }

        private async void BtnRunSetup_Click(object sender, RoutedEventArgs e)
        {
            if (_busy) return;
            if (!ToolOnPath("git"))
            {
                MessageBox.Show("Git is required for Developer Setup. Install Git from https://git-scm.com/ and try again.",
                    "Developer Setup", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _settings.SetDevModManagerFolder(ModManagerDir);
            _settings.SetDevShellBaseFolder(ShellBaseDir);
            _settings.SetDevNext2FlashFolder(Next2FlashDir);
            TxtLog.Clear();
            _cts = new CancellationTokenSource();
            SetBusy(true, "Setting up developer workspace…");
            try
            {
                var repos = new (string Name, string Dest, string Url)[]
                {
                    ("SSF2ModManager", ModManagerDir, RepoModManager),
                    ("SSF2 Shell Base", ShellBaseDir, RepoShellBase),
                    ("Next2Flash", Next2FlashDir, RepoNext2Flash)
                };

                foreach (var (name, dest, url) in repos)
                {
                    if (Directory.Exists(Path.Combine(dest, ".git")))
                    {
                        AppendLog($"[dev] {name} already cloned at {dest} — skipping clone.");
                        continue;
                    }
                    var parent = Path.GetDirectoryName(dest)!;
                    Directory.CreateDirectory(parent);
                    AppendLog($"[dev] Cloning {name} → {dest}…");
                    var code = await RunProcessAsync("git", $"clone \"{url}\" \"{dest}\"", parent, _cts.Token);
                    if (code != 0)
                    {
                        SetBusy(false, $"Failed cloning {name} (exit {code}).");
                        return;
                    }
                }

                if (!string.IsNullOrWhiteSpace(_shellFolder) && Directory.Exists(_shellFolder))
                {
                    var py = ToolOnPath("python") ? "python" : (ToolOnPath("py") ? "py" : null);
                    if (py != null)
                    {
                        AppendLog("[dev] Decompiling & verifying engine2 (this can take a minute)…");
                        var script = Path.Combine(ShellBaseDir, "tools", "shellbase.py");
                        var args = $"\"{script}\" engine --vanilla \"{_shellFolder}\" --n2f \"{Next2FlashDir}\" --out \"{_shellFolder}\"";
                        var code = await RunProcessAsync(py, args, ShellBaseDir, _cts.Token);
                        if (code != 0)
                        {
                            SetBusy(false, $"Repos ready, but engine2 setup exited with code {code}. Check log above.");
                            return;
                        }
                    }
                    else
                    {
                        AppendLog("[dev] Python not found on PATH — skipping engine2 decompile. Install Python 3 to build engine2.");
                    }
                }
                else
                {
                    AppendLog("[dev] SSF2 Shell folder not set — skipping engine2 decompile.");
                }

                AppendLog("[dev] Developer setup complete!");
                SetBusy(false, "Developer setup complete.");
            }
            catch (OperationCanceledException)
            {
                SetBusy(false, "Setup cancelled.");
            }
            catch (Exception ex)
            {
                AppendLog("[dev] Error: " + ex.Message);
                SetBusy(false, ex.Message);
            }
        }

        private async void BtnPullLatest_Click(object sender, RoutedEventArgs e)
        {
            if (_busy) return;
            TxtLog.Clear();
            _cts = new CancellationTokenSource();
            SetBusy(true, "Pulling latest changes…");
            try
            {
                foreach (var dir in new[] { ModManagerDir, ShellBaseDir, Next2FlashDir })
                {
                    if (!Directory.Exists(Path.Combine(dir, ".git")))
                        continue;
                    AppendLog($"[dev] git pull in {Path.GetFileName(dir)}…");
                    await RunProcessAsync("git", "pull --ff-only", dir, _cts.Token);
                }
                SetBusy(false, "Pull complete.");
            }
            catch (OperationCanceledException)
            {
                SetBusy(false, "Cancelled.");
            }
        }

        private async void BtnCompileManager_Click(object sender, RoutedEventArgs e)
        {
            if (_busy) return;
            TxtLog.Clear();
            _cts = new CancellationTokenSource();
            SetBusy(true, "Compiling SSF2ModManager…");
            try
            {
                var csproj = Path.Combine(ModManagerDir, "src", "SSF2ModManager.csproj");
                var outDir = Path.Combine(ModManagerDir, "out");
                var args = $"publish \"{csproj}\" -c Release -r win-x64 -p:SkipRuntimeSidecars=true -o \"{outDir}\"";
                var code = await RunProcessAsync("dotnet", args, ModManagerDir, _cts.Token);
                SetBusy(false, code == 0
                    ? $"Compiled Mod Manager → {DevOutExe}"
                    : $"Compile Mod Manager failed (exit {code}).");
            }
            catch (OperationCanceledException)
            {
                SetBusy(false, "Cancelled.");
            }
        }

        private void BtnLaunchDev_Click(object sender, RoutedEventArgs e)
        {
            if (!File.Exists(DevOutExe))
            {
                MessageBox.Show("Compile Mod Manager first.", "Launch Dev Build", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            try
            {
                Process.Start(new ProcessStartInfo(DevOutExe)
                {
                    WorkingDirectory = Path.GetDirectoryName(DevOutExe)!,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Launch Dev Build", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnCompileEngine_Click(object sender, RoutedEventArgs e)
        {
            if (_busy || string.IsNullOrWhiteSpace(_shellFolder)) return;
            TxtLog.Clear();
            _cts = new CancellationTokenSource();
            SetBusy(true, "Compiling engine2…");
            try
            {
                var py = ToolOnPath("python") ? "python" : "py";
                var script = Path.Combine(ShellBaseDir, "tools", "shellbase.py");
                var args = $"\"{script}\" engine --vanilla \"{_shellFolder}\" --n2f \"{Next2FlashDir}\" --out \"{_shellFolder}\"";
                var code = await RunProcessAsync(py, args, ShellBaseDir, _cts.Token);
                SetBusy(false, code == 0
                    ? "Compiled engine2.swf into SSF2 Shell!"
                    : $"Compile Engine2 failed (exit {code}).");
            }
            catch (OperationCanceledException)
            {
                SetBusy(false, "Cancelled.");
            }
        }

        private async void BtnCompileMod_Click(object sender, RoutedEventArgs e)
        {
            if (_busy || CmbShellMod.SelectedItem is not string modName) return;
            TxtLog.Clear();
            _cts = new CancellationTokenSource();
            SetBusy(true, $"Compiling mod '{modName}'…");
            try
            {
                var script = Path.Combine(ShellBaseDir, "tools", "build-mod.ps1");
                var args = $"-NoProfile -ExecutionPolicy Bypass -File \"{script}\" \"{modName}\"";
                await RunProcessAsync("powershell.exe", args, ShellBaseDir, _cts.Token);

                var builtSwf = Path.Combine(ShellBaseDir, "shell", "data", "ssf2mm", modName + ".swf");
                if (File.Exists(builtSwf) && !string.IsNullOrWhiteSpace(_shellFolder))
                {
                    var destDir = Path.Combine(_shellFolder, "data", "ssf2mm");
                    Directory.CreateDirectory(destDir);
                    var destSwf = Path.Combine(destDir, modName + ".swf");
                    File.Copy(builtSwf, destSwf, overwrite: true);
                    AppendLog($"[dev] Copied {modName}.swf → {destSwf}");
                    SetBusy(false, $"Built & deployed {modName}.swf!");
                }
                else
                {
                    SetBusy(false, "Build finished — check output log above.");
                }
            }
            catch (OperationCanceledException)
            {
                SetBusy(false, "Cancelled.");
            }
        }

        private async Task<int> RunProcessAsync(string fileName, string arguments, string workingDir, CancellationToken ct)
        {
            AppendLog($"> {fileName} {arguments}");
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                WorkingDirectory = workingDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using var proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
            var tcs = new TaskCompletionSource<int>();
            proc.OutputDataReceived += (_, e) => { if (e.Data != null) AppendLog(e.Data); };
            proc.ErrorDataReceived += (_, e) => { if (e.Data != null) AppendLog(e.Data); };
            proc.Exited += (_, _) => tcs.TrySetResult(proc.ExitCode);
            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();

            using (ct.Register(() =>
            {
                try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { }
                tcs.TrySetCanceled(ct);
            }))
            {
                return await tcs.Task;
            }
        }

        private static bool ToolOnPath(string exe)
        {
            try
            {
                var psi = new ProcessStartInfo("where.exe", exe)
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                using var p = Process.Start(psi);
                if (p == null) return false;
                p.WaitForExit(2000);
                return p.ExitCode == 0;
            }
            catch
            {
                return false;
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            try { _cts?.Cancel(); } catch { }
            base.OnClosed(e);
        }
    }
}
