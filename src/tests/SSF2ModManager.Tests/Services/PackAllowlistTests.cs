using System.IO;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class PackAllowlistTests
    {
        [Theory]
        [InlineData("mod.swf", true)]
        [InlineData("info.json", true)]
        [InlineData("assets/select.png", true)]
        [InlineData("readme.md", true)]
        [InlineData("payload.exe", false)]
        [InlineData("setup.bat", false)]
        [InlineData("hook.dll", false)]
        [InlineData("inner.zip", false)]
        [InlineData("src/Main.as", false)]
        [InlineData("build.bat", false)]
        public void KeepInPack_Allowlist(string relative, bool keep)
        {
            ModPackageService.KeepInPack(relative).Should().Be(keep);
        }

        [Fact]
        public void DeployExtracted_DropsExecutables()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-pack-allow-" + Guid.NewGuid().ToString("N"));
            var shell = Path.Combine(root, "shell");
            var pack = Path.Combine(root, "extract", "EvilMod");
            try
            {
                Directory.CreateDirectory(shell);
                Directory.CreateDirectory(pack);
                File.WriteAllText(Path.Combine(pack, "info.json"),
                    "{\"name\":\"EvilMod\",\"creator\":\"Tester\",\"type\":\"Mod\"}");
                File.WriteAllBytes(Path.Combine(pack, "mod.swf"), new byte[] { 0x46, 0x57, 0x53, 0x00 });
                File.WriteAllText(Path.Combine(pack, "payload.exe"), "MZ-not-really");
                File.WriteAllText(Path.Combine(pack, "run.bat"), "@echo off");
                Directory.CreateDirectory(Path.Combine(pack, "assets"));
                File.WriteAllText(Path.Combine(pack, "assets", "chip.png"), "png");

                var placed = ModPackageService.DeployExtracted(shell, Path.Combine(root, "extract"),
                    includeSingleGenericMod: true);
                placed.Should().HaveCount(1);
                var dest = Path.Combine(shell, "expansions", "mods", "EvilMod");
                File.Exists(Path.Combine(dest, "mod.swf")).Should().BeTrue();
                File.Exists(Path.Combine(dest, "info.json")).Should().BeTrue();
                File.Exists(Path.Combine(dest, "assets", "chip.png")).Should().BeTrue();
                File.Exists(Path.Combine(dest, "payload.exe")).Should().BeFalse();
                File.Exists(Path.Combine(dest, "run.bat")).Should().BeFalse();
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }
    }
}
