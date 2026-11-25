using System.IO;
using FluentAssertions;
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
    }
}
