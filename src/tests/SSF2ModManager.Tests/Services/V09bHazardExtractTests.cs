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
        public void SoftAdaptAsContent_Rewrites_PlayerList_And_GetPlayer()
        {
            // FFDec style: package name and brace on separate lines.
            const string src = "package com.mcleodgaming.ssf2.platforms\r\n{\r\n   import com.mcleodgaming.ssf2.engine.*;\r\n\r\n   public class SkySanctuaryFallPlatform\r\n   {\r\n      public function SkySanctuaryFallPlatform()\r\n      {\r\n         while(_loc3_ < STAGEDATA.PlayerList.length)\r\n         {\r\n            this.m_opponents.push(STAGEDATA.PlayerList[_loc3_]);\r\n            if (STAGEDATA.getPlayer(STAGEDATA.PlayerList[_loc3_]) != null)\r\n               break;\r\n            _loc3_++;\r\n         }\r\n      }\r\n   }\r\n}\r\n";
            var adapted = V09bHazardExtractService.SoftAdaptAsContent(src);
            adapted.Should().NotContain("STAGEDATA.PlayerList");
            adapted.Should().NotContain("STAGEDATA.getPlayer(");
            adapted.Should().Contain("V09bStagePlayers.list(STAGEDATA)");
            adapted.Should().Contain("STAGEDATA.getPlayerByID(");
            adapted.Should().Contain("import com.mcleodgaming.ssf2.v09b.V09bStagePlayers");
            adapted.Should().StartWith("package ");
        }

        [Fact]
        public void SoftAdaptAsContent_Inserts_Import_Inside_Multiline_Package()
        {
            const string src = "package com.mcleodgaming.ssf2.platforms\r\n{\r\n   import com.mcleodgaming.ssf2.engine.*;\r\n\r\n   public class X\r\n   {\r\n      public function X()\r\n      {\r\n         var n:int = STAGEDATA.PlayerList.length;\r\n      }\r\n   }\r\n}\r\n";
            var adapted = V09bHazardExtractService.SoftAdaptAsContent(src);
            adapted.Should().StartWith("package ");
            adapted.IndexOf("import com.mcleodgaming.ssf2.v09b.V09bStagePlayers", StringComparison.Ordinal)
                .Should().BeGreaterThan(adapted.IndexOf('{'));
            adapted.Should().NotContain("STAGEDATA.PlayerList");
        }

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
            var pack = V09bHazardExtractService.PackDirectory(shell);
            try { File.Delete(Path.Combine(pack, "engine-sha.txt")); } catch { /* force rebuild */ }
            try { File.Delete(Path.Combine(pack, "soft-adapt.txt")); } catch { /* force rebuild */ }
            try { File.Delete(Path.Combine(pack, "mod.swf")); } catch { /* force rebuild */ }
            // SoftAdaptVersion must land in soft-adapt.txt after a successful build.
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
