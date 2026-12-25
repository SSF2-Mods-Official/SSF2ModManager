using System;
using System.IO;
using System.Reflection;
using FluentAssertions;
using Newtonsoft.Json;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class PlugAndPlayLayoutTests
    {
        [Fact]
        public void PlugAndPlay_UnsavedPath_UsesSiblingBuild_NotMachineCheckout()
        {
            const string machineCheckout = @"C:\Users\<you>\Documents\GitHub";
            var root = Path.Combine(Path.GetTempPath(), "plug-play-" + Guid.NewGuid().ToString("N"));
            var exeDir = Path.Combine(root, "manager");
            var shell = Path.Combine(exeDir, "SSF2 Shell");
            var beside = Path.Combine(exeDir, "Next2Flash");
            var parentDecoy = Path.Combine(root, "Next2Flash");
            try
            {
                Directory.CreateDirectory(Path.Combine(shell, "data"));
                File.WriteAllBytes(Path.Combine(shell, "SSF2.exe"), Array.Empty<byte>());
                WriteNext2FlashMarkers(beside);
                WriteNext2FlashMarkers(parentDecoy);

                var picked = ShellWorkspaceService.SelectShell(exeDir, savedPath: null);
                picked.Should().Be(Path.GetFullPath(shell));
                picked.Should().NotStartWith(machineCheckout);

                var n2f = AppPaths.SelectNext2Flash(exeDir, saved: null, environmentHome: null);
                n2f.Should().Be(Path.GetFullPath(beside));
                n2f.Should().NotStartWith(machineCheckout);
                n2f.Should().NotBe(Path.GetFullPath(parentDecoy));
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void SavedRelativeInstallFolder_ReadsBackAsFullPath_RegardlessOfWorkingDirectory()
        {
            var root = Path.Combine(Path.GetTempPath(), "plug-rel-" + Guid.NewGuid().ToString("N"));
            var shell = Path.Combine(root, "SSF2 Shell");
            var otherCwd = Path.Combine(root, "elsewhere");
            var settingsPath = Path.Combine(root, "user-settings.json");
            var oldCwd = Environment.CurrentDirectory;
            try
            {
                Directory.CreateDirectory(shell);
                Directory.CreateDirectory(otherCwd);
                File.WriteAllBytes(Path.Combine(shell, "SSF2.exe"), Array.Empty<byte>());

                // StorePath writes paths under the exe folder relative to it. Simulate that raw value.
                var relative = Path.GetRelativePath(AppPaths.ExeDirectory, shell);
                File.WriteAllText(settingsPath,
                    JsonConvert.SerializeObject(new { LauncherInstallFolder = relative, Next2FlashFolder = relative }));

                Environment.CurrentDirectory = otherCwd;
                var settings = (SettingsService)Activator.CreateInstance(
                    typeof(SettingsService),
                    BindingFlags.NonPublic | BindingFlags.Instance,
                    binder: null,
                    args: new object[] { settingsPath },
                    culture: null)!;

                var saved = settings.GetLauncherInstallFolder();
                saved.Should().NotBeNull();
                Path.IsPathRooted(saved!).Should().BeTrue();
                saved.Should().Be(Path.GetFullPath(shell));
                settings.GetNext2FlashFolder().Should().Be(Path.GetFullPath(shell));

                var exe = ShellWorkspaceService.FindGameExecutableAtRoot(relative);
                exe.Should().Be(Path.Combine(Path.GetFullPath(shell), "SSF2.exe"));
            }
            finally
            {
                Environment.CurrentDirectory = oldCwd;
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void FullPath_ResolvesRelativeAgainstExeDirectory_NotWorkingDirectory()
        {
            var oldCwd = Environment.CurrentDirectory;
            try
            {
                Environment.CurrentDirectory = Path.GetTempPath();
                AppPaths.FullPath("SSF2 Shell")
                    .Should().Be(Path.GetFullPath(Path.Combine(AppPaths.ExeDirectory, "SSF2 Shell")));
            }
            finally
            {
                Environment.CurrentDirectory = oldCwd;
            }
        }

        [Fact]
        public void TesterBuild_Next2Flash_OnlyUsesCopyBesideExe()
        {
            var root = Path.Combine(Path.GetTempPath(), "tester-n2f-" + Guid.NewGuid().ToString("N"));
            var exeDir = Path.Combine(root, "manager");
            var beside = Path.Combine(exeDir, "Next2Flash");
            var parentDecoy = Path.Combine(root, "Next2Flash");
            try
            {
                Directory.CreateDirectory(exeDir);
                WriteNext2FlashMarkers(parentDecoy);

                // Missing beside the exe: no fallback to a parent checkout.
                AppPaths.SelectBundledNext2Flash(exeDir).Should().BeNull();

                WriteNext2FlashMarkers(beside);
                AppPaths.SelectBundledNext2Flash(exeDir).Should().Be(Path.GetFullPath(beside));
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        private static void WriteNext2FlashMarkers(string root)
        {
            Directory.CreateDirectory(Path.Combine(root, "app"));
            Directory.CreateDirectory(Path.Combine(root, "toolchain", "ffdec"));
            File.WriteAllText(Path.Combine(root, "app", "n2f.py"), "# marker");
            File.WriteAllText(Path.Combine(root, "toolchain", "ffdec", "ffdec.jar"), "");
        }
    }
}
