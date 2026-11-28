using System.IO;
using System.Text;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class ShellStageCloneServiceTests
    {
        [Fact]
        public void ReadStageImportIdentity_UsesIdAndSkipsMusic()
        {
            var bytes = Encoding.ASCII.GetBytes(
                "\0id\0bgm_finaldestination\0id\0LastDestination\0stage_LastDestination\0LastDestination_bg\0");
            var (linkage, display) = ShellStageCloneService.ReadStageImportIdentity(bytes);
            linkage.Should().Be("LastDestination");
            display.Should().Be("LastDestination");
        }

        [Fact]
        public void ReadStageImportIdentity_UsesDisplayName()
        {
            var bytes = Encoding.ASCII.GetBytes(
                "\0displayName\0Last Destination\0id\0LastDestination\0");
            var (linkage, display) = ShellStageCloneService.ReadStageImportIdentity(bytes);
            linkage.Should().Be("LastDestination");
            display.Should().Be("Last Destination");
        }

        [Fact]
        public void ReadStageImportIdentity_UsesStageClipOverHudNoise()
        {
            var bytes = Encoding.ASCII.GetBytes(
                "\0stage_effects\0id\0bG\0displayName\0toUpperCase\0stage_boxingring\0backgrounds\0");
            var (linkage, display) = ShellStageCloneService.ReadStageImportIdentity(bytes);
            linkage.Should().Be("boxingring");
            display.Should().Be("boxingring");
        }

        [Fact]
        public void ReadStageImportIdentity_UsesDisplayNameInsideTheStageRecord()
        {
            var bytes = Encoding.ASCII.GetBytes(
                "\0displayName\0toUpperCase\0id\0boxingring\0displayName\0Boxing Ring\0resources\0movieclips\0backgrounds\0stage_boxingring\0");
            var (linkage, display) = ShellStageCloneService.ReadStageImportIdentity(bytes);
            linkage.Should().Be("boxingring");
            display.Should().Be("Boxing Ring");
        }

        [Fact]
        public void ReadStageImportIdentity_FallsBackToStageClip()
        {
            var bytes = Encoding.ASCII.GetBytes("\0stage_battlefield\0battlefield_bg\0");
            var (linkage, display) = ShellStageCloneService.ReadStageImportIdentity(bytes);
            linkage.Should().Be("battlefield");
            display.Should().Be("battlefield");
        }

        [Fact]
        public void ResolveImportPlacement_FolderMatchesDisplayName()
        {
            var (assigned, folder) = ShellStageCloneService.ResolveImportPlacement(
                "Fountain of Dreams", "fod", Array.Empty<string>());
            assigned.Should().Be("Fountain_of_Dreams");
            folder.Should().Be("Fountain of Dreams");
        }

        [Fact]
        public void ResolveImportPlacement_TakenIdGetsNumberedFolder()
        {
            var (assigned, folder) = ShellStageCloneService.ResolveImportPlacement(
                "Battlefield", "battlefield", new[] { "Battlefield" });
            assigned.Should().Be("Battlefield2");
            folder.Should().Be("Battlefield2");
        }

        [Fact]
        public void PreviewBesideSwf_ReturnsThePngBesideTheSwf()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-stage-preview-" + Path.GetRandomFileName());
            Directory.CreateDirectory(dir);
            try
            {
                var swf = Path.Combine(dir, "battlefield.swf");
                File.WriteAllBytes(swf, new byte[] { 1 });
                ShellStageCloneService.PreviewBesideSwf(swf).Should().BeNull();
                var png = Path.Combine(dir, "stagepreview.png");
                File.WriteAllBytes(png, new byte[] { 2 });
                ShellStageCloneService.PreviewBesideSwf(swf).Should().Be(png);
            }
            finally
            {
                Directory.Delete(dir, recursive: true);
            }
        }

        [Fact]
        public void ParkStockStageId_LeavesVanillaIdAndParksThePack()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-stock-stage-" + Path.GetRandomFileName());
            Directory.CreateDirectory(Path.Combine(root, "data", "stage"));
            File.WriteAllBytes(Path.Combine(root, "data", "stage", "finaldestination.swf"), new byte[] { 1 });
            try
            {
                SandboxFmcPackService.ParkStockStageId(root, "finaldestination")
                    .Should().Be("finaldestination2");
                SandboxFmcPackService.ParkStockStageId(root, "gamer").Should().Be("gamer");

                var taken = Path.Combine(root, "expansions", "stages", "Other");
                Directory.CreateDirectory(taken);
                File.WriteAllText(Path.Combine(taken, "info.json"), "{\"id\":\"finaldestination2\"}");
                SandboxFmcPackService.ParkStockStageId(root, "finaldestination")
                    .Should().Be("finaldestination3");

                var maps = new JObject
                {
                    ["stage"] = new JObject
                    {
                        ["finaldestination"] = new JObject
                        {
                            ["file"] = "expansions/stages/Final Destination/Final Destination.swf",
                            ["file_pub"] = "DAT_CUSTOM_finaldestination.ssf",
                            ["name"] = "finaldestination"
                        },
                        ["kingdom2"] = new JObject
                        {
                            ["file"] = "kingdom2.swf",
                            ["name"] = "kingdom2"
                        }
                    }
                };
                OneClickReceive.RestoreStockStageFile(maps, "finaldestination", "Final Destination");
                maps["stage"]!["finaldestination"]!["file"]!.ToString().Should().Be("finaldestination.swf");
                maps["stage"]!["finaldestination"]!["file_pub"]!.ToString().Should().Be("DAT_CUSTOM_finaldestination.ssf");
                maps["stage"]!["finaldestination"]!["name"]!.ToString().Should().Be("Final Destination");
                OneClickReceive.RestoreStockStageFile(maps, "finaldestination", "finaldestination");
                maps["stage"]!["finaldestination"]!["name"]!.ToString().Should().Be("Final Destination");
                OneClickReceive.RestoreStockStageFile(maps, "kingdom2", "Waiting Room");
                maps["stage"]!["kingdom2"]!["name"]!.ToString().Should().Be("kingdom2");
                maps["stage"]!["battlefield"] = new JObject
                {
                    ["file"] = "battlefield.swf",
                    ["name"] = "battlefield"
                };
                OneClickReceive.RestoreStockStageFile(maps, "battlefield", "Battlefield");
                maps["stage"]!["battlefield"]!["name"]!.ToString().Should().Be("Battlefield");
                OneClickReceive.RestoreStockStageFile(maps, "battlefield", "battlefield");
                maps["stage"]!["battlefield"]!["name"]!.ToString().Should().Be("Battlefield");
            }
            finally
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
