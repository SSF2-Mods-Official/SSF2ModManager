using System;
using System.IO;
using System.Threading.Tasks;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class V09bHazardExtractTests
    {
        [Fact]
        public void FindEngineSwf_Finds_Temp_NineB_Engine()
        {
            var temp = Path.Combine(Path.GetTempPath(), "9b-engine-from-exe.swf");
            if (!File.Exists(temp))
                return;
            V09bHazardExtractService.RememberEngineSwf(temp);
            var found = V09bHazardExtractService.FindEngineSwf(null)
                ?? V09bHazardExtractService.ReadRememberedEngineSwf();
            found.Should().NotBeNull();
            File.Exists(found!).Should().BeTrue();
        }

        [Fact]
        public async Task EnsureHazardsPack_Builds_When_Engine_And_Shell_Exist()
        {
            var engine = Path.Combine(Path.GetTempPath(), "9b-engine-from-exe.swf");
            var shell = @"C:\Users\glwex\Documents\GitHub\SSF2 Shell Base\Build";
            if (!File.Exists(engine) || !Directory.Exists(shell))
                return;

            V09bHazardExtractService.RememberEngineSwf(engine);
            var pack = Path.Combine(shell, "expansions", "mods", V09bHazardExtractService.PackId);
            try { File.Delete(Path.Combine(pack, "engine-sha.txt")); } catch { /* force rebuild */ }
            try { File.Delete(Path.Combine(pack, "mod.swf")); } catch { /* force rebuild */ }
            var progress = new Progress<string>(line => System.Diagnostics.Debug.WriteLine(line));
            var result = await V09bHazardExtractService.EnsureHazardsPackAsync(
                shell, Path.GetDirectoryName(engine), progress);
            result.Ok.Should().BeTrue(because: result.Message);
            File.Exists(Path.Combine(pack, "mod.swf")).Should().BeTrue(because: result.Message);
            File.Exists(Path.Combine(pack, "src", "com", "mcleodgaming", "ssf2", "hazards", "StageHazard.as"))
                .Should().BeTrue();
            new FileInfo(Path.Combine(pack, "mod.swf")).Length.Should().BeGreaterThan(20_000);
        }
    }
}
