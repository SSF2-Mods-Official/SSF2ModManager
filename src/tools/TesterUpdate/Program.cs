using System.Diagnostics;
using System.Runtime.InteropServices;

internal static class Program
{
    private const string Caption = "SSF2 Test Build";

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

    private static int Main(string[] args)
    {
        var repo = RepoRoot(args);
        if (repo == null)
        {
            Tell("This update check has to stay in the test build folder.", warn: true);
            return 1;
        }

        if (!args.Contains("--from-temp"))
        {
            var temp = Path.Combine(Path.GetTempPath(), "ssf2-check-updates.exe");
            File.Copy(Environment.ProcessPath!, temp, overwrite: true);
            var again = new ProcessStartInfo(temp)
            {
                UseShellExecute = false
            };
            again.ArgumentList.Add("--from-temp");
            again.ArgumentList.Add(repo);
            Process.Start(again);
            return 0;
        }

        var git = FindGit();
        if (git == null)
        {
            Tell("Install GitHub Desktop, sign in with the GitHub account that was invited to this test, then try Check for Updates again.\n\nhttps://desktop.github.com", warn: true);
            try { Process.Start(new ProcessStartInfo("https://desktop.github.com") { UseShellExecute = true }); }
            catch { /* the message already has the address */ }
            return 1;
        }

        if (Run(git, repo, "rev-parse", "--abbrev-ref", "@{u}") == null)
        {
            Tell("This folder is not connected to the GitHub test yet. The person who shared it needs to finish the setup.", warn: true);
            return 1;
        }

        Tell("Checking for a newer test build.");
        if (Run(git, repo, "fetch", "origin") == null)
        {
            Tell("GitHub did not let this folder download updates. Open GitHub Desktop, sign in with the invited account, then try again.", warn: true);
            return 1;
        }

        var local = Run(git, repo, "rev-parse", "HEAD");
        var remote = Run(git, repo, "rev-parse", "@{u}");
        if (local == null || remote == null)
        {
            Tell("Could not tell whether a newer test build is available. Open GitHub Desktop and click Fetch origin.", warn: true);
            return 1;
        }
        if (local == remote)
        {
            Tell("You are up to date.");
            return 0;
        }

        Run(git, repo, "restore", "--", "SSF2 Shell/Credits.txt");
        var pull = Run(git, repo, "pull", "--ff-only");
        if (pull == null)
        {
            Tell("The update could not finish. Close SSF2 Mod Manager and the game, then try Check for Updates again.", warn: true);
            return 1;
        }

        Tell("The latest test build is downloaded. Close SSF2 Mod Manager if it is open, then start it again.");
        return 0;
    }

    private static string? RepoRoot(string[] args)
    {
        var flagged = Array.IndexOf(args, "--from-temp");
        var start = flagged >= 0 && flagged + 1 < args.Length
            ? args[flagged + 1]
            : Path.GetDirectoryName(Environment.ProcessPath);
        var dir = start;
        for (var i = 0; i < 6 && !string.IsNullOrWhiteSpace(dir); i++)
        {
            if (Directory.Exists(Path.Combine(dir, ".git")) || File.Exists(Path.Combine(dir, ".git")))
                return dir;
            dir = Path.GetDirectoryName(dir);
        }
        return null;
    }

    private static string? FindGit()
    {
        var candidates = new List<string>
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Git", "cmd", "git.exe")
        };
        var desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GitHubDesktop");
        if (Directory.Exists(desktop))
        {
            candidates.AddRange(Directory.GetDirectories(desktop, "app-*")
                .OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase)
                .Select(d => Path.Combine(d, "resources", "app", "git", "cmd", "git.exe")));
        }
        var path = Environment.GetEnvironmentVariable("PATH");
        if (!string.IsNullOrWhiteSpace(path))
        {
            foreach (var entry in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                candidates.Add(Path.Combine(entry.Trim('"'), "git.exe"));
        }
        return candidates.FirstOrDefault(File.Exists);
    }

    private static string? Run(string git, string repo, params string[] arguments)
    {
        var psi = new ProcessStartInfo(git)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("-C");
        psi.ArgumentList.Add(repo);
        foreach (var argument in arguments)
            psi.ArgumentList.Add(argument);
        psi.Environment["GIT_TERMINAL_PROMPT"] = "0";
        using var proc = Process.Start(psi);
        if (proc == null)
            return null;
        var output = proc.StandardOutput.ReadToEnd().Trim();
        proc.StandardError.ReadToEnd();
        proc.WaitForExit();
        return proc.ExitCode == 0 ? output : null;
    }

    private static void Tell(string text, bool warn = false) =>
        MessageBoxW(IntPtr.Zero, text, Caption, warn ? 0x30u : 0x40u);
}
