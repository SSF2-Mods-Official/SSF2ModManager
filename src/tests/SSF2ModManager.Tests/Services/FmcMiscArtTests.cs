using System.IO;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class FmcMiscArtTests
    {
        private static readonly string? FmcRoot =
            Environment.GetEnvironmentVariable("SSF2_FMC_BETA_ROOT");

        [Fact]
        public void Compose_MarioCircuit_StageSelect_From_MiscFmcStage()
        {
            if (string.IsNullOrWhiteSpace(FmcRoot))
                return;
            var misc = Path.Combine(FmcRoot, "data", "misc", "misc_fmc_stage.ssf");
            if (!File.Exists(misc))
                return;
            var bytes = File.ReadAllBytes(misc);
            var bmp = StageBackdrop.ComposeSymbol(bytes, "mariocircuit_stage_select");
            bmp.Should().NotBeNull();
            bmp!.Value.Width.Should().BeGreaterThan(40);
            bmp.Value.Height.Should().BeGreaterThan(20);
        }

        [Fact]
        public void Compose_Gohan_Select_From_MiscFmcCharacter()
        {
            if (string.IsNullOrWhiteSpace(FmcRoot))
                return;
            var misc = Path.Combine(FmcRoot, "data", "misc", "misc_fmc_character.ssf");
            if (!File.Exists(misc))
                return;
            var bytes = File.ReadAllBytes(misc);
            var select = StageBackdrop.ComposeSymbol(bytes, "gohan_select");
            select.Should().NotBeNull();
            select!.Value.Width.Should().BeGreaterThan(20);
            var pa = StageBackdrop.ComposeSymbol(bytes, "gohan_charselect");
            pa.Should().NotBeNull();
            pa!.Value.Width.Should().BeGreaterThan(20);
        }

        [Fact]
        public void StampFromPack_Writes_Select_And_Stagepreview()
        {
            if (string.IsNullOrWhiteSpace(FmcRoot) || !Directory.Exists(FmcRoot))
                return;
            var shell = Path.Combine(Path.GetTempPath(), "ssf2mm-fmc-art-" + Guid.NewGuid().ToString("N"));
            var charDir = Path.Combine(shell, "expansions", "character", "Gohan");
            var stageDir = Path.Combine(shell, "expansions", "stages", "Mario Circuit");
            Directory.CreateDirectory(charDir);
            Directory.CreateDirectory(stageDir);
            File.WriteAllText(Path.Combine(charDir, "info.json"), """{"id":"gohan","name":"Gohan","type":"Character"}""");
            File.WriteAllText(Path.Combine(stageDir, "info.json"), """{"id":"mariocircuit","name":"Mario Circuit","type":"Stage"}""");
            try
            {
                var (chars, stages) = FmcMiscArt.StampFromPack(
                    FmcRoot, shell, new[] { "Gohan" }, new[] { "Mario Circuit" });
                chars.Should().Be(1);
                stages.Should().Be(1);
                new FileInfo(Path.Combine(charDir, "assets", "select.png")).Length.Should().BeGreaterThan(500);
                new FileInfo(Path.Combine(charDir, "assets", "charselect.png")).Length.Should().BeGreaterThan(500);
                new FileInfo(Path.Combine(stageDir, "stagepreview.png")).Length.Should().BeGreaterThan(1000);
                var info = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.Combine(charDir, "info.json")));
                info["selectFromHead"].Should().NotBeNull();
                info["selectFromHead"]!.ToString().Should().NotBeNullOrWhiteSpace();
                info["selectFromHead"]!.ToString().Should().NotBe("False");
            }
            finally
            {
                try { Directory.Delete(shell, recursive: true); } catch { /* ignore */ }
            }
        }

        [Fact]
        public void StampFromPack_SmashFanCut_Extracts_Knuckles_And_Knight_PA_From_Misc2()
        {
            const string sfcRoot = @"C:\Users\glwex\Home\SSF2\Builds\Smash Fan Cut";
            if (!Directory.Exists(sfcRoot))
                return;
            var shell = Path.Combine(Path.GetTempPath(), "ssf2mm-sfc-pa-" + Guid.NewGuid().ToString("N"));
            var knuxDir = Path.Combine(shell, "expansions", "character", "Knuckles 2");
            var knightDir = Path.Combine(shell, "expansions", "character", "Knight");
            Directory.CreateDirectory(knuxDir);
            Directory.CreateDirectory(knightDir);
            File.WriteAllText(Path.Combine(knuxDir, "info.json"), """{"id":"knuckles_2","name":"Knuckles","type":"Character"}""");
            File.WriteAllText(Path.Combine(knightDir, "info.json"), """{"id":"knight","name":"Knight","type":"Character"}""");
            var charMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Knuckles 2"] = "knuckles",
                ["Knight"] = "knight"
            };
            try
            {
                FmcMiscArt.StampFromPack(
                    sfcRoot, shell, new[] { "Knuckles 2", "Knight" }, Array.Empty<string>(), null, null, charMap);
                var knuxPa = Path.Combine(knuxDir, "assets", "charselect.png");
                var knightPa = Path.Combine(knightDir, "assets", "charselect.png");
                File.Exists(knuxPa).Should().BeTrue("knuckles_charselect should be extracted from misc2.ssf");
                File.Exists(knightPa).Should().BeTrue("knight_charselect should be extracted from misc2.ssf");
                new FileInfo(knuxPa).Length.Should().BeGreaterThan(500);
                new FileInfo(knightPa).Length.Should().BeGreaterThan(500);
            }
            finally
            {
                try { Directory.Delete(shell, recursive: true); } catch { /* ignore */ }
            }
        }
    }
}
