using System.IO;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class FmcMiscArtTests
    {
        private static readonly string FmcRoot =
            @"C:\Users\glwex\Home\SSF2\Builds\SSF2 Beta FMC v1";

        [Fact]
        public void Compose_MarioCircuit_StageSelect_From_MiscFmcStage()
        {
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
            if (!Directory.Exists(FmcRoot))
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
            }
            finally
            {
                try { Directory.Delete(shell, recursive: true); } catch { /* ignore */ }
            }
        }
    }
}
