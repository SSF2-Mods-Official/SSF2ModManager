using System.IO;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class SandboxFmcPackServiceTests
    {
        private static readonly string Fmc =
            @"C:\Users\glwex\Home\SSF2\Builds\SSF2 Beta FMC v1";

        private static readonly string Sandbox =
            @"C:\Users\glwex\Home\SSF2\Builds\ssf2-sandbox-overhaul-full-u1 -public (2)";

        private static readonly string MatzZip =
            @"C:\Users\glwex\Documents\GitHub\SSF2 Shell Base\Build\expansions\install\matz-sandbox.zip";

        [Fact]
        public void TryDetect_ThreeBuilds()
        {
            if (Directory.Exists(Fmc))
                SandboxFmcPackService.TryDetect(Fmc).Should().Be(SandboxFmcPackService.PackKind.FmcBeta);
            if (Directory.Exists(Sandbox))
                SandboxFmcPackService.TryDetect(Sandbox).Should().Be(SandboxFmcPackService.PackKind.Sandbox);
            if (File.Exists(MatzZip))
                SandboxFmcPackService.TryDetect(MatzZip).Should().Be(SandboxFmcPackService.PackKind.Sandbox);
        }

        [Fact]
        public void ClassifyArchive_Matz_IsSinglePackRow()
        {
            if (!File.Exists(MatzZip))
                return;
            var receipt = OneClickReceive.ClassifyArchive(MatzZip);
            receipt.Items.Should().ContainSingle();
            receipt.Items[0].Kind.Should().Be(OneClickKind.Pack);
            receipt.Items[0].Id.Should().Be("sandbox-pack");
            receipt.IsPack.Should().BeTrue();
        }

        [Fact]
        public void TryClassifySwf_V9BKnuckles_IsCharacter()
        {
            var sample = Path.Combine(Path.GetTempPath(), "ssf2mm-loose-sample", "V9BKnuckles.swf");
            if (!File.Exists(sample))
                return;
            var item = OneClickReceive.TryClassifySwf(sample);
            item.Should().NotBeNull();
            item!.Kind.Should().Be(OneClickKind.Character);
            item.Id.Should().Be("knuckles");
        }

        [Fact]
        public void FindFmcCharCostumeAs_Matches_Gohan_Chickenz()
        {
            var pack = @"C:\Users\glwex\Documents\GitHub\SSF2 Shell Base\Build\expansions\install\SSF2 Beta FMC v1";
            if (!Directory.Exists(Path.Combine(pack, "assets", "char_costume")))
                return;
            var hit = BuilderImportService.FindFmcCharCostumeAs(pack, "gohan", "gohan_ChickenZ.swf");
            hit.Should().NotBeNull();
            Path.GetFileName(hit!).Should().Be("gohan_chickenz.as");
            var exact = BuilderImportService.FindFmcCharCostumeAs(pack, "mmzero", null);
            exact.Should().NotBeNull();
            Path.GetFileName(exact!).Should().Be("mmzero.as");
        }

        [Fact]
        public void InstallFmcCharCostume_Writes_Palette_CostumesJson()
        {
            var pack = @"C:\Users\glwex\Documents\GitHub\SSF2 Shell Base\Build\expansions\install\SSF2 Beta FMC v1";
            if (!Directory.Exists(Path.Combine(pack, "assets", "char_costume")))
                return;
            var dest = Path.Combine(Path.GetTempPath(), "ssf2mm-fmc-cos-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dest);
            try
            {
                BuilderImportService.InstallFmcCharCostume(pack, "gohan", dest, "gohan_ChickenZ.swf")
                    .Should().BeTrue();
                var json = File.ReadAllText(Path.Combine(dest, "costumes.json"));
                json.Length.Should().BeGreaterThan(5000);
                json.Should().Contain("paletteSwap");
                json.Should().NotContain("\"info\"");
            }
            finally
            {
                try { Directory.Delete(dest, true); } catch { }
            }
        }

        [Fact]
        public void PackRowDisplayName_Prefers_Mappings_Name()
        {
            var row = JObject.Parse(
                "{\"name\":\"Training Room (Project M)\",\"file\":\"trainingroompm_Draco.ssf\"}");
            SandboxFmcPackService.PackRowDisplayName(row, "trainingroompm")
                .Should().Be("Training Room (Project M)");
            SandboxFmcPackService.PackRowDisplayName(new JObject(), "trainingroompm")
                .Should().Be("trainingroompm");
        }

        [Fact]
        public void MissingStagePreviewIds_Lists_Folders_Without_Png()
        {
            var shell = Path.Combine(Path.GetTempPath(), "ssf2mm-soft-" + Guid.NewGuid().ToString("N"));
            var stages = Path.Combine(shell, "expansions", "stages");
            var a = Path.Combine(stages, "Alpha");
            var b = Path.Combine(stages, "Beta");
            Directory.CreateDirectory(a);
            Directory.CreateDirectory(b);
            File.WriteAllText(Path.Combine(a, "info.json"), "{\"id\":\"alpha\"}");
            File.WriteAllText(Path.Combine(b, "info.json"), "{\"id\":\"beta\"}");
            File.WriteAllBytes(Path.Combine(a, "stagepreview.png"), new byte[] { 1, 2, 3 });
            try
            {
                var missing = SoftExtractService.MissingStagePreviewIds(shell, new[] { "Alpha", "Beta" });
                missing.Should().Contain(s => s.Equals("Beta", StringComparison.OrdinalIgnoreCase));
                missing.Should().NotContain(s => s.Equals("Alpha", StringComparison.OrdinalIgnoreCase));
                SoftExtractService.ResolveStageResourceId(shell, "Beta").Should().Be("beta");
            }
            finally
            {
                try { Directory.Delete(shell, true); } catch { }
            }
        }

        [Fact]
        public void ExpandKeepItemsFromPlaced_Replaces_Pack_Rows()
        {
            var receipt = new OneClickReceipt
            {
                Items =
                {
                    new OneClickItem
                    {
                        Kind = OneClickKind.Pack,
                        Id = "sandbox-pack",
                        InstalledId = "sandbox-pack",
                        Selected = true
                    }
                }
            };
            var placed = new List<(OneClickKind Kind, string Id)>
            {
                (OneClickKind.Character, "Knuckles"),
                (OneClickKind.Stage, "Windy Hill"),
                (OneClickKind.Alt, "character/Mario (pack)"),
                (OneClickKind.Pack, "sandbox-pack")
            };
            var keep = OneClickReceive.ExpandKeepItemsFromPlaced(@"C:\no-shell", receipt, placed);
            keep.Should().HaveCount(3);
            keep.Select(i => i.Kind).Should().Equal(
                OneClickKind.Character, OneClickKind.Stage, OneClickKind.Alt);
            keep.Should().OnlyContain(i => !string.IsNullOrWhiteSpace(i.InstalledId));
            receipt.Items.Should().HaveCount(3);
            receipt.Items.Should().NotContain(i => i.Kind == OneClickKind.Pack);
        }
    }
}
