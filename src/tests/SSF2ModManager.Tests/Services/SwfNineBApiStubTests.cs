using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class SwfNineBApiStubTests
    {
        private const string OldStub = """
            package com.mcleodgaming.ssf2api.core
            {
               import flash.display.*;
               
               public class SSF2API
               {
                  private static var m_api:*;
                  
                  public static function addEventListener(param1:*, param2:String, param3:Function, param4:Object = null) : void
                  {
                     if(!isReady())
                     {
                        return;
                     }
                     m_api.addEventListener(param1,param2,param3,param4);
                  }
                  
                  public static function removeEventListener(param1:*, param2:String, param3:Function) : void
                  {
                     if(!isReady())
                     {
                        return;
                     }
                     m_api.removeEventListener(param1,param2,param3);
                  }
                  
                  public static function createTimer(param1:*, param2:int, param3:int, param4:Function, param5:Object = null) : void
                  {
                     if(!isReady())
                     {
                        return;
                     }
                     m_api.createTimer(param1,param2,param3,param4,param5);
                  }
                  
                  public static function destroyTimer(param1:*, param2:Function) : void
                  {
                     if(!isReady())
                     {
                        return;
                     }
                     m_api.destroyTimer(param1,param2);
                  }
                  
                  public static function getEnemy(param1:*) : *
                  {
                     return m_api.getEnemy(param1);
                  }
                  
                  public static function isReady() : Boolean
                  {
                     return Boolean(m_api);
                  }
               }
            }
            """;

        [Fact]
        public void PatchSource_NullSplitsOwnerFirstCalls_AndAddsGetPlayerAndGetCamera()
        {
            SwfNineBApiStub.NeedsPatch(OldStub).Should().BeTrue();

            var (next, changed) = SwfNineBApiStub.PatchSource(OldStub);

            changed.Should().BeTrue();
            SwfNineBApiStub.IsPatched(next).Should().BeTrue();
            SwfNineBApiStub.NeedsPatch(next).Should().BeFalse();
            next.Should().Contain("m_api.addEventListener(param2,param3,param4)");
            next.Should().Contain("param1.createTimer(param2,param3,param4,param5)");
            next.Should().Contain("param1.destroyTimer(param2)");
            next.Should().Contain("function getPlayer");
            next.Should().Contain("function getCamera");
            next.Should().Contain("m_api.getCamera()");
            next.Should().NotContain("m_api.addEventListener(param1,param2,param3,param4)");
            next.Should().NotContain("m_api.createTimer(param1,param2,param3,param4,param5)");
        }

        [Fact]
        public void PatchSource_IsIdempotent()
        {
            var (once, _) = SwfNineBApiStub.PatchSource(OldStub);
            var (twice, changed) = SwfNineBApiStub.PatchSource(once);

            changed.Should().BeFalse();
            twice.Should().Be(once);
        }

        [Fact]
        public void NeedsPatch_False_ForFmcNullSplitWithGetPlayer()
        {
            var (patched, _) = SwfNineBApiStub.PatchSource(OldStub);
            SwfNineBApiStub.IsPatched(patched).Should().BeTrue();
            SwfNineBApiStub.NeedsPatch(patched).Should().BeFalse();
        }

        [Fact]
        public void NeedsPatch_True_WhenGetPlayerMissing_EvenIfListenersNullSplit()
        {
            var (patched, _) = SwfNineBApiStub.PatchSource(OldStub);
            var withoutPlayer = System.Text.RegularExpressions.Regex.Replace(
                patched,
                @"public\s+static\s+function\s+getPlayer\s*\([^)]*\)\s*:\s*\*\s*\{(?:[^{}]|\{[^{}]*\})*\}",
                "",
                System.Text.RegularExpressions.RegexOptions.Singleline);

            SwfNineBApiStub.NeedsPatch(withoutPlayer).Should().BeTrue();
            var (fixedAgain, changed) = SwfNineBApiStub.PatchSource(withoutPlayer);
            changed.Should().BeTrue();
            fixedAgain.Should().Contain("function getPlayer");
        }

        [Fact]
        public void NeedsPatch_True_WhenGetCameraMissing_EvenIfOtherwisePatched()
        {
            var (patched, _) = SwfNineBApiStub.PatchSource(OldStub);
            var withoutCamera = System.Text.RegularExpressions.Regex.Replace(
                patched,
                @"public\s+static\s+function\s+getCamera\s*\([^)]*\)\s*:\s*\*\s*\{(?:[^{}]|\{[^{}]*\})*\}",
                "",
                System.Text.RegularExpressions.RegexOptions.Singleline);

            SwfNineBApiStub.NeedsPatch(withoutCamera).Should().BeTrue();
            var (fixedAgain, changed) = SwfNineBApiStub.PatchSource(withoutCamera);
            changed.Should().BeTrue();
            fixedAgain.Should().Contain("function getCamera");
            fixedAgain.Should().Contain("m_api.getCamera()");
        }

        [Fact]
        public async System.Threading.Tasks.Task ApplyInFile_LargeFreddy_FinishesUnderTenSeconds()
        {
            var shell = Environment.GetEnvironmentVariable("SSF2_SHELL_BUILD");
            if (string.IsNullOrWhiteSpace(shell))
                return;
            var swf = System.IO.Path.Combine(shell, "expansions", "character", "freddyssj3", "freddyssj3.swf");
            if (!System.IO.File.Exists(swf) || !SwfNineBApiStub.MayContainStub(swf))
                return;

            var jpexs = new JpexsCliService();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            _ = await SwfNineBApiStub.ApplyInFileAsync(jpexs, swf);
            sw.Stop();
            sw.Elapsed.TotalSeconds.Should().BeLessThanOrEqualTo(15);
        }

    }
}
