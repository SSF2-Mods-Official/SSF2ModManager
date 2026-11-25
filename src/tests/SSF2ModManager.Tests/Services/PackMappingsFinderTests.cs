using System.IO;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class PackMappingsFinderTests
    {
        private static readonly string Fmc =
            @"C:\Users\glwex\Home\SSF2\Builds\SSF2 Beta FMC v1";

        private static readonly string Sandbox =
            @"C:\Users\glwex\Home\SSF2\Builds\ssf2-sandbox-overhaul-full-u1 -public (2)";

        private static readonly string MatzZip =
            @"C:\Users\glwex\Documents\GitHub\SSF2 Shell Base\Build\expansions\install\matz-sandbox.zip";

        [Fact]
        public void Find_Fmc_HasRosterMaps()
        {
            if (!Directory.Exists(Fmc))
                return;
            var hit = PackMappingsFinder.Find(Fmc);
            hit.Should().NotBeNull();
            hit!.HasContent.Should().BeTrue();
            hit.Characters.Should().BeGreaterThan(20);
            hit.Via.Should().StartWith("json:");
        }

        [Fact]
        public void Find_SandboxOverhaul_HasRosterMaps()
        {
            if (!Directory.Exists(Sandbox))
                return;
            var hit = PackMappingsFinder.Find(Sandbox);
            hit.Should().NotBeNull($"sandbox overhaul at {Sandbox}");
            hit!.HasContent.Should().BeTrue($"via={hit.Via} chars={hit.Characters}");
            hit.Characters.Should().BeGreaterThan(10);
        }

        [Fact]
        public void Find_MatzZip_HasRosterMaps()
        {
            if (!File.Exists(MatzZip))
                return;
            var hit = PackMappingsFinder.Find(MatzZip);
            hit.Should().NotBeNull("matz-sandbox.zip must yield mappings");
            hit!.HasContent.Should().BeTrue($"via={hit.Via} chars={hit.Characters} stages={hit.Stages}");
            hit.Characters.Should().BeGreaterThan(10);
        }
    }
}
