using System.Drawing;
using System.IO;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class SandboxRenderPaTests
    {
        private static string? PeachRender
        {
            get
            {
                var shell = Environment.GetEnvironmentVariable("SSF2_SHELL_BUILD");
                return string.IsNullOrWhiteSpace(shell)
                    ? null
                    : Path.Combine(shell, "expansions", "install", "ssf2-sandbox-overhaul", "workshop", "character", "(9b) Peach", "render.png");
            }
        }

        [Fact]
        public void TrimNearBlackPng_Removes_Peach_Bottom_Gap()
        {
            if (string.IsNullOrWhiteSpace(PeachRender) || !File.Exists(PeachRender))
                return;
            var raw = File.ReadAllBytes(PeachRender);
            using var before = new Bitmap(new MemoryStream(raw));
            var trimmed = SandboxRenderPa.TrimNearBlackPng(raw);
            using var after = new Bitmap(new MemoryStream(trimmed));
            after.Height.Should().BeLessThan(before.Height);
            after.Height.Should().BeLessThan(200);
            after.Width.Should().BeLessThanOrEqualTo(before.Width);
        }

        [Fact]
        public void InstallFromWorkshop_Writes_Trimmed_Charselect()
        {
            var shell = Environment.GetEnvironmentVariable("SSF2_SHELL_BUILD");
            if (string.IsNullOrWhiteSpace(shell))
                return;
            var zeroWs = Path.Combine(shell, "expansions", "install", "ssf2-sandbox-overhaul", "workshop", "character", "Zero");
            if (!File.Exists(Path.Combine(zeroWs, "render.png")))
                return;
            var dest = Path.Combine(Path.GetTempPath(), "ssf2mm-render-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dest);
            try
            {
                SandboxRenderPa.InstallFromWorkshop(zeroWs, dest).Should().BeGreaterThanOrEqualTo(1);
                File.Exists(Path.Combine(dest, "assets", "render.png")).Should().BeFalse();
                File.Exists(Path.Combine(dest, "assets", "charselect.png")).Should().BeTrue();
                File.Exists(Path.Combine(dest, "assets", "select_src.png")).Should().BeFalse();
            }
            finally
            {
                try { Directory.Delete(dest, true); } catch { }
            }
        }
    }
}
