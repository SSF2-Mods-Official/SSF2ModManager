using System;
using System.IO;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class PlugAndPlayLayoutTests
    {
        [Fact]
        public void PlugAndPlay_UnsavedPath_UsesSiblingBuild_NotMachineCheckout()
        {
            const string machineCheckout = @"C:\Users\glwex\Documents\GitHub";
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

        private static void WriteNext2FlashMarkers(string root)
        {
            Directory.CreateDirectory(Path.Combine(root, "app"));
            Directory.CreateDirectory(Path.Combine(root, "toolchain", "ffdec"));
            File.WriteAllText(Path.Combine(root, "app", "n2f.py"), "# marker");
            File.WriteAllText(Path.Combine(root, "toolchain", "ffdec", "ffdec.jar"), "");
        }
    }
}
