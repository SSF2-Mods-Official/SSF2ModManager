using System.Diagnostics;
using System.IO;
using System.Threading;
using FluentAssertions;
using SSF2ModManager.Models;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class ShellDirectLaunchServiceTests
    {
        [Fact]
        public void WriteCommand_CreatesLaunchJson()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-launch-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                ShellDirectLaunchService.WriteCommand(root, "css");
                var path = ShellDirectLaunchService.GetLaunchFilePath(root);
                File.Exists(path).Should().BeTrue();
                File.ReadAllText(path).Should().Contain("\"screen\": \"css\"");
                ShellDirectLaunchService.ClearCommand(root);
                File.Exists(path).Should().BeFalse();
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }

        [Fact]
        public void StartGame_StartsBetaExeAndLeavesState()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-play-" + Guid.NewGuid().ToString("N"));
            var state = Path.Combine(root, "expansions", "state");
            Directory.CreateDirectory(state);
            var launch = Path.Combine(state, "launch.json");
            File.WriteAllText(launch, "{\"screen\":\"css\"}");
            File.WriteAllText(Path.Combine(root, ShellWorkspaceService.GameExeName), "");
            var previous = ShellDirectLaunchService.StartProcess;
            ProcessStartInfo? started = null;
            var entered = new ManualResetEventSlim(false);
            try
            {
                ShellDirectLaunchService.StartProcess = psi =>
                {
                    started = psi;
                    entered.Set();
                    return null;
                };

                ShellDirectLaunchService.StartGame(root);
                entered.Wait(TimeSpan.FromSeconds(2)).Should().BeTrue();

                started.Should().NotBeNull();
                Path.GetFileName(started!.FileName).Should().Be(ShellWorkspaceService.GameExeName);
                File.ReadAllText(launch).Should().Be("{\"screen\":\"css\"}");
                File.Exists(Path.Combine(state, "boot.json")).Should().BeFalse();
            }
            finally
            {
                ShellDirectLaunchService.StartProcess = previous;
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }

        [Fact]
        public void StartGame_StartsAnyExeInTheFolder()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-play-any-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            File.WriteAllText(Path.Combine(root, "CustomGame.exe"), "");
            var previous = ShellDirectLaunchService.StartProcess;
            ProcessStartInfo? started = null;
            var entered = new ManualResetEventSlim(false);
            try
            {
                ShellDirectLaunchService.StartProcess = psi =>
                {
                    started = psi;
                    entered.Set();
                    return null;
                };

                ShellDirectLaunchService.StartGame(root);
                entered.Wait(TimeSpan.FromSeconds(2)).Should().BeTrue();
                Path.GetFileName(started!.FileName).Should().Be("CustomGame.exe");
            }
            finally
            {
                ShellDirectLaunchService.StartProcess = previous;
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }

        [Fact]
        public void StoreRemember_WritesStateThePlayLabelReads()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-remember-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var prefs = new LaunchConfigurePrefs { UseOnEveryLaunch = true, StartingMenu = "home" };
                prefs.EnsureDefaults();
                ShellConfigureLaunchService.StoreRemember(root, prefs);
                ShellConfigureLaunchService.TryReadRemember(root, out var on).Should().BeTrue();
                on.Should().BeTrue();
                File.Exists(Path.Combine(root, "expansions", "state", "boot.json")).Should().BeTrue();
                File.Exists(Path.Combine(root, "expansions", "state", "launch.json")).Should().BeTrue();
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }
    }
}
