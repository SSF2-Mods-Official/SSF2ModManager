using System.Linq;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class V09bHazardMapTests
    {
        [Theory]
        [InlineData("yoshisisland2", "yoshisisland")]
        [InlineData("skysanctuary2", "skysanctuary")]
        [InlineData("dreamland", "dreamland")]
        [InlineData("battlefield23", "battlefield")]
        public void BaseStageId_Strips_Trailing_Digits(string id, string expected)
        {
            V09bHazardMap.BaseStageId(id).Should().Be(expected);
        }

        [Fact]
        public void HazardsFor_YoshisIsland_Uses_YoshisIslandHazard()
        {
            var list = V09bHazardMap.HazardsFor("yoshisisland2");
            list.Should().ContainSingle();
            list[0].ClassName.Should().Be("YoshisIslandHazard");
            list[0].Interval.Should().Be(1);
        }

        [Fact]
        public void HazardsFor_Dreamland_Uses_Whispy()
        {
            var list = V09bHazardMap.HazardsFor("dreamland");
            list.Should().ContainSingle();
            list[0].ClassName.Should().Be("Whispy");
        }

        [Fact]
        public void HazardsFor_SkySanctuary_Has_No_StageHazard_But_Platforms_Are_Listed()
        {
            V09bHazardMap.HazardsFor("skysanctuary2").Should().BeEmpty();
            V09bHazardMap.PlatformClassNames.Should().Contain("SkySanctuaryFallPlatform");
            V09bHazardMap.PlatformClassNames.Should().Contain("GooniePlatform");
        }

        [Fact]
        public void ExportClassFullNames_Includes_StageHazard_And_Platforms()
        {
            var names = V09bHazardMap.ExportClassFullNames().ToList();
            names.Should().Contain("com.mcleodgaming.ssf2.hazards.StageHazard");
            names.Should().Contain("com.mcleodgaming.ssf2.hazards.YoshisIslandHazard");
            names.Should().Contain("com.mcleodgaming.ssf2.platforms.GooniePlatform");
        }
    }
}
