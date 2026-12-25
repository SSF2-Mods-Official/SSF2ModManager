using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;

namespace TesterUpdate
{
    public partial class App : Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            var args = e.Args ?? Array.Empty<string>();
            var ifAvailable = args.Contains("--if-available", StringComparer.OrdinalIgnoreCase);

            var root = BuildUpdater.ResolveRoot(args);
            if (root == null)
            {
                if (!ifAvailable)
                {
                    MessageBox.Show(
                        "Place Check for Updates.exe inside your SSF2 Mod Manager folder.",
                        "SSF2 Beta Mod Manager — Updates",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
                Shutdown(1);
                return;
            }

            // Copy ourselves to %TEMP% so we can update Check for Updates.exe in place without a file lock.
            if (!args.Contains("--from-temp", StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    var exe = Assembly.GetExecutingAssembly().Location;
                    if (!string.IsNullOrWhiteSpace(exe) && File.Exists(exe))
                    {
                        var temp = Path.Combine(Path.GetTempPath(), "ssf2-check-updates.exe");
                        File.Copy(exe, temp, overwrite: true);
                        var quotedRoot = "\"" + root.Replace("\"", "\\\"") + "\"";
                        var argLine = "--from-temp " + quotedRoot + (ifAvailable ? " --if-available" : "");
                        var psi = new ProcessStartInfo(temp, argLine) { UseShellExecute = false };
                        Process.Start(psi);
                        Shutdown(0);
                        return;
                    }
                }
                catch
                {
                    // Fall through and run in place if temp copy fails
                }
            }

            // Silent background check: only open the UI if an update is actually available.
            if (ifAvailable)
            {
                var check = await BuildUpdater.CheckAsync(root, CancellationToken.None);
                if (!check.Ok || !check.UpdateAvailable)
                {
                    Shutdown(0);
                    return;
                }
                var win = new MainWindow(root, check);
                MainWindow = win;
                win.Show();
                return;
            }

            var main = new MainWindow(root, null);
            MainWindow = main;
            main.Show();
        }
    }
}
