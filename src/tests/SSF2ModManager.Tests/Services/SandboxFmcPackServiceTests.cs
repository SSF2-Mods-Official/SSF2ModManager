using System.IO;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class SandboxFmcPackServiceTests
    {
        private static string? Fmc => Environment.GetEnvironmentVariable("SSF2_FMC_BETA_ROOT");
        private static string? Sandbox => Environment.GetEnvironmentVariable("SSF2_SANDBOX_ROOT");
        private static string? MatzZip
        {
            get
            {
                var shell = Environment.GetEnvironmentVariable("SSF2_SHELL_BUILD");
                return string.IsNullOrWhiteSpace(shell)
                    ? null
                    : Path.Combine(shell, "expansions", "install", "matz-sandbox.zip");
            }
        }

        private static string? FmcInstallPack
        {
            get
            {
                var shell = Environment.GetEnvironmentVariable("SSF2_SHELL_BUILD");
                return string.IsNullOrWhiteSpace(shell)
                    ? null
                    : Path.Combine(shell, "expansions", "install", "SSF2 Beta FMC v1");
            }
        }

        [Fact]
        public void TryDetect_ThreeBuilds()
        {
            if (!string.IsNullOrWhiteSpace(Fmc) && Directory.Exists(Fmc))
                SandboxFmcPackService.TryDetect(Fmc).Should().Be(SandboxFmcPackService.PackKind.FmcBeta);
            if (!string.IsNullOrWhiteSpace(Sandbox) && Directory.Exists(Sandbox))
                SandboxFmcPackService.TryDetect(Sandbox).Should().Be(SandboxFmcPackService.PackKind.Sandbox);
            if (!string.IsNullOrWhiteSpace(MatzZip) && File.Exists(MatzZip))
                SandboxFmcPackService.TryDetect(MatzZip).Should().Be(SandboxFmcPackService.PackKind.Sandbox);
        }

        [Fact]
        public void ClassifyArchive_Matz_IsSinglePackRow()
        {
            if (string.IsNullOrWhiteSpace(MatzZip) || !File.Exists(MatzZip))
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
            var pack = FmcInstallPack;
            if (string.IsNullOrWhiteSpace(pack) || !Directory.Exists(Path.Combine(pack, "assets", "char_costume")))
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
            var pack = FmcInstallPack;
            if (string.IsNullOrWhiteSpace(pack) || !Directory.Exists(Path.Combine(pack, "assets", "char_costume")))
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

        [Fact]
        public void FilterKeepNeedsNaming_Drops_Proper_Display_Names()
        {
            var shell = Path.Combine(Path.GetTempPath(), "ssf2mm-keep-name-" + Guid.NewGuid().ToString("N"));
            try
            {
                var stages = Path.Combine(shell, "expansions", "stages");
                var named = Path.Combine(stages, "Chunin Exams Stage");
                var placeholder = Path.Combine(stages, "chunin");
                Directory.CreateDirectory(named);
                Directory.CreateDirectory(placeholder);
                File.WriteAllText(Path.Combine(named, "info.json"),
                    """{"id":"chunin","name":"Chunin Exams Stage","type":"Stage"}""");
                File.WriteAllText(Path.Combine(placeholder, "info.json"),
                    """{"id":"chunin2","name":"chunin2","type":"Stage"}""");

                var receipt = new OneClickReceipt();
                var items = new List<OneClickItem>
                {
                    new()
                    {
                        Kind = OneClickKind.Stage,
                        Id = "Chunin Exams Stage",
                        InstalledId = "Chunin Exams Stage",
                        DisplayName = "Chunin Exams Stage",
                        Selected = true
                    },
                    new()
                    {
                        Kind = OneClickKind.Stage,
                        Id = "chunin",
                        InstalledId = "chunin",
                        DisplayName = "chunin2",
                        Selected = true
                    }
                };
                var need = OneClickReceive.FilterKeepNeedsNaming(shell, receipt, items);
                need.Should().HaveCount(1);
                need[0].InstalledId.Should().Be("chunin");
                receipt.Items.Should().HaveCount(1);
            }
            finally
            {
                try { Directory.Delete(shell, true); } catch { }
            }
        }
    }
}
